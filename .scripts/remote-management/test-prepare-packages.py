#!/usr/bin/env python3
"""Regression checks for the package publication boundary."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

spec = importlib.util.spec_from_file_location('prepare_packages', Path(__file__).with_name('prepare-packages.py'))
publisher = importlib.util.module_from_spec(spec)
spec.loader.exec_module(publisher)
VERSION = '4.0.0'


class PreparePackagesTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = self.root / 'input'
        self.source.mkdir()
        self.output = self.root / 'output'
        for key in publisher.REQUIRED:
            self.package(publisher.THEMES.get(key, 'OrchardCore.' + key.removeprefix('orchardcore.')))

    def package(self, package_id, version=VERSION, template_version=VERSION, dependency=None, folder='', dependency_version='0.0.1'):
        path = self.source / folder / f'{package_id}.{version}.nupkg'
        path.parent.mkdir(parents=True, exist_ok=True)
        dependencies = '' if dependency is None else f'<dependencies><dependency id="{dependency}" version="{dependency_version}" /></dependencies>'
        with zipfile.ZipFile(path, 'w') as archive:
            archive.writestr(package_id + '.nuspec', f'<package><metadata><id>{package_id}</id><version>{version}</version>{dependencies}</metadata></package>')
            if package_id.lower() == 'orchardcore.projecttemplates':
                for i in range(5):
                    archive.writestr(f'content/template{i}/.template.config/template.json', json.dumps({
                        'symbols': {'OrchardVersion': {'defaultValue': template_version}},
                    }))
        return path

    def test_complete_set_deduplicates_pointer_and_publishes_it_last(self):
        self.package('OrchardCore.cli', folder='another-native-runner')
        publisher.prepare(self.source, self.output, VERSION)
        ordered = (self.output / 'publish-order.txt').read_text().splitlines()
        self.assertEqual(len(publisher.REQUIRED), len(ordered))
        self.assertEqual('OrchardCore.cli.' + VERSION + '.nupkg', Path(ordered[-1]).name)

    def test_themes_match_the_packable_themes_of_the_repository(self):
        themes = Path(__file__).resolve().parents[2] / 'src' / 'OrchardCore.Themes'
        projects = sorted(project.stem for project in themes.glob('*/*.csproj') if '<IsPackable>false' not in project.read_text(encoding='utf-8-sig'))
        self.assertEqual(sorted(publisher.THEMES.values()), projects)

    def remove_native(self):
        for path in self.source.glob('OrchardCore.cli*'):
            path.unlink()

    def remove_server(self):
        for path in self.source.glob('*.nupkg'):
            if not path.name.lower().startswith('orchardcore.cli'):
                path.unlink()

    def test_server_set_is_complete_without_native_packages(self):
        self.remove_native()
        publisher.prepare(self.source, self.output, VERSION, 'server')
        packages = json.loads((self.output / 'packages.json').read_text())['packages']
        self.assertEqual(sorted(publisher.SERVER), sorted(packages))

    def test_server_set_rejects_native_packages(self):
        with self.assertRaisesRegex(ValueError, 'Unexpected package for server publication'):
            publisher.prepare(self.source, self.output, VERSION, 'server')
        self.assertFalse(self.output.exists())

    def test_server_set_still_requires_its_packages(self):
        self.remove_native()
        next(self.source.glob('TheBlogTheme.*')).unlink()
        with self.assertRaisesRegex(ValueError, 'Missing required packages: theblogtheme'):
            publisher.prepare(self.source, self.output, VERSION, 'server')

    def test_native_set_publishes_pointer_last(self):
        self.remove_server()
        self.package('OrchardCore.cli', folder='another-native-runner')
        publisher.prepare(self.source, self.output, VERSION, 'native')
        ordered = (self.output / 'publish-order.txt').read_text().splitlines()
        self.assertEqual(len(publisher.NATIVE), len(ordered))
        self.assertEqual('OrchardCore.cli.' + VERSION + '.nupkg', Path(ordered[-1]).name)

    def test_native_set_requires_every_platform(self):
        self.remove_server()
        next(self.source.glob('*cli.win-arm64.*')).unlink()
        with self.assertRaisesRegex(ValueError, 'Missing required packages'):
            publisher.prepare(self.source, self.output, VERSION, 'native')
        self.assertFalse(self.output.exists())

    def test_native_set_rejects_server_packages(self):
        with self.assertRaisesRegex(ValueError, 'Unexpected package for native publication'):
            publisher.prepare(self.source, self.output, VERSION, 'native')
        self.assertFalse(self.output.exists())

    def test_missing_platform_stops_before_staging(self):
        next(self.source.glob('*cli.win-arm64.*')).unlink()
        with self.assertRaisesRegex(ValueError, 'Missing required packages'):
            publisher.prepare(self.source, self.output, VERSION)
        self.assertFalse(self.output.exists())

    def test_foreign_package_stops_before_staging(self):
        self.package('Unexpected.Package')
        with self.assertRaisesRegex(ValueError, 'Unexpected package ID'):
            publisher.prepare(self.source, self.output, VERSION)
        self.assertFalse(self.output.exists())

    def test_original_theme_ids_and_dependencies_are_preserved(self):
        self.package('OrchardCore.Extra', dependency='TheBlogTheme', dependency_version=VERSION)
        publisher.prepare(self.source, self.output, VERSION)
        self.assertTrue((self.output / f'TheBlogTheme.{VERSION}.nupkg').exists())
        packages = json.loads((self.output / 'packages.json').read_text())['packages']
        self.assertIn('theblogtheme', packages)
        self.assertNotIn('orchardcore.themes.theblogtheme', packages)

    def test_renamed_theme_cannot_replace_original_package(self):
        next(self.source.glob('TheBlogTheme.*')).unlink()
        self.package('OrchardCore.Themes.TheBlogTheme')
        with self.assertRaisesRegex(ValueError, 'Missing required packages: theblogtheme'):
            publisher.prepare(self.source, self.output, VERSION)
        self.assertFalse(self.output.exists())

    def test_inconsistent_theme_dependency_is_rejected(self):
        self.package('OrchardCore.Extra', dependency='TheBlogTheme')
        with self.assertRaisesRegex(ValueError, 'inconsistent version'):
            publisher.prepare(self.source, self.output, VERSION)

    def test_mixed_versions_are_rejected(self):
        self.package('OrchardCore.Extra', version='4.0.0-cli.122')
        with self.assertRaisesRegex(ValueError, 'expected version'):
            publisher.prepare(self.source, self.output, VERSION)

    def test_stale_template_version_is_rejected(self):
        self.package('OrchardCore.projecttemplates', template_version='4.0.0-preview')
        with self.assertRaisesRegex(ValueError, 'template uses a different Orchard version'):
            publisher.prepare(self.source, self.output, VERSION)

    def test_separately_published_translation_dependency_is_allowed_at_pinned_version(self):
        central = Path(__file__).resolve().parents[2] / 'Directory.Packages.props'
        pinned = next(item.attrib['Version'] for item in ET.parse(central).findall('.//{*}PackageVersion')
                      if item.attrib.get('Include') == 'OrchardCore.Translations.All')
        self.package('OrchardCore.Extra', dependency='OrchardCore.Translations.All', dependency_version=pinned)
        publisher.prepare(self.source, self.output, VERSION)

    def test_unexpected_translation_version_is_rejected(self):
        self.package('OrchardCore.Extra', dependency='OrchardCore.Translations.All')
        with self.assertRaisesRegex(ValueError, 'inconsistent version'):
            publisher.prepare(self.source, self.output, VERSION)

    def test_inconsistent_build_dependency_is_rejected(self):
        self.package('OrchardCore.Extra', dependency='OrchardCore.Module.Targets')
        with self.assertRaisesRegex(ValueError, 'inconsistent version'):
            publisher.prepare(self.source, self.output, VERSION)


if __name__ == '__main__':
    unittest.main()
