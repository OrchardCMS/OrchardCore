// Publishes the docs of a release as a version of the docs site.
//
// It copies src/docs to src/docs-site/versioned_docs/stable, with the date and the authors of each page, and its menus to
// src/docs-site/_data/sidebars. The version that was the stable one moves to a folder with its number. Run it again for a
// patch of a version, to update its docs. Then build the site: a broken link fails the build.
//
// Usage, from the root of the repository, with only the .NET SDK installed:
//     dotnet run .scripts/docs/new-version.cs -- 4.0 [--from <folder>]
//
// '--from' takes the docs from another checkout, such as the one of a release tag. The workflow
// .github/workflows/create_docs_version_pr.yml runs it that way for every release.

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

if (args is not ([_] or [_, "--from", _]) || !Regex.IsMatch(args[0], @"^\d+\.\d+$"))
{
    Console.Error.WriteLine("Usage: dotnet run .scripts/docs/new-version.cs -- <major.minor> [--from <folder>]");
    return 1;
}

var version = args[0];
var source = Path.GetFullPath(args.Length > 1 ? args[2] : ".");
var docs = Path.Combine(source, "src", "docs");
var menus = Path.Combine(source, "src", "docs-site", "_data", "sidebars");
var site = Path.GetFullPath(Path.Combine("src", "docs-site"));
var versionsFile = Path.Combine(site, "_data", "versions.yml");
var redirectsFile = Path.Combine(site, "_data", "redirects.yml");

if (!Directory.Exists(menus))
{
    Console.Error.WriteLine($"{source} has no src/docs-site/_data/sidebars: its docs were written for another tool, and this script can't publish them.");
    return 1;
}

var versions = File.ReadAllText(versionsFile);
var stable = Regex.Match(versions, @"- name: ""(?<name>[\d.]+)""\s+folder: en/stable\s+status: stable(?:\s+aliases: \[?(?<aliases>[^\]\r\n]*)\]?)?");
var isNew = !versions.Contains($"- name: \"{version}\"");

if (isNew && Version.Parse(version) > Version.Parse(stable.Groups["name"].Value))
{
    // The stable version gets the address of its number, and the new one takes its place.
    var old = stable.Groups["name"].Value;
    var aliases = stable.Groups["aliases"].Value.Split(", ").Where(x => x.Length > 0 && x != $"en/{old}").ToArray();

    Directory.Move(Path.Combine(site, "versioned_docs", "stable"), Path.Combine(site, "versioned_docs", old));

    foreach (var file in Directory.GetFiles(Path.Combine(site, "_data", "sidebars"), $"{old}-*.yml"))
    {
        File.WriteAllText(file, File.ReadAllText(file).Replace("/en/stable/", $"/en/{old}/"));
    }

    versions = versions.Replace(stable.Value,
        $"- name: \"{version}\"\n  folder: en/stable\n  status: stable\n  aliases: en/{version}\n" +
        $"- name: \"{old}\"\n  folder: en/{old}" + (aliases.Length > 0 ? $"\n  aliases: [{string.Join(", ", aliases)}]" : ""));
    File.WriteAllText(versionsFile, versions);

    var redirects = File.ReadAllText(redirectsFile).Replace($"/en/{old}/*: /en/stable/*", $"/en/{version}/*: /en/new/*");
    File.WriteAllText(redirectsFile, redirects.Replace("/en/stable/", $"/en/{old}/").Replace("/en/new/", "/en/stable/"));
}
else if (isNew)
{
    Console.Error.WriteLine($"{version} is older than the stable version, {stable.Groups["name"].Value}, and isn't one of _data/versions.yml.");
    return 1;
}

var folder = Regex.Match(versions, $@"- name: ""{Regex.Escape(version)}""\s+folder: en/(\S+)").Groups[1].Value;
var target = Path.Combine(site, "versioned_docs", folder);

if (Directory.Exists(target))
{
    Directory.Delete(target, recursive: true);
}

var pages = await ReadHistoryAsync(docs);
// The screensaver is only on the latest docs, and llms.txt describes these.
var skipped = new Regex(@"(^|/)(bin|obj|\.vscode|screensaver)/|^llms\.txt$|\.csproj$");

foreach (var file in Directory.EnumerateFiles(docs, "*", SearchOption.AllDirectories))
{
    var name = Path.GetRelativePath(docs, file).Replace('\\', '/');

    if (skipped.IsMatch(name))
    {
        continue;
    }

    var copy = Path.Combine(target, name);
    Directory.CreateDirectory(Path.GetDirectoryName(copy)!);

    if (name.EndsWith("/_folder.yml") || name == "_folder.yml")
    {
        File.WriteAllText(copy, File.ReadAllText(file).ReplaceLineEndings("\n").Replace("sidebar: latest-", $"sidebar: {version}-") + (name == "_folder.yml" ? "sitemap: false\n" : ""));
    }
    else if (name.EndsWith(".md") && pages.TryGetValue(name, out var page))
    {
        // The Git history of the copy is only the copy.
        var details = $"updated: {page.Date}\n" + (page.Authors.Count == 0 ? "" :
            "authors:\n" + string.Concat(page.Authors.OrderByDescending(x => x.Value).Select(x => $"  - \"{x.Key}\"\n")));
        var text = File.ReadAllText(file).ReplaceLineEndings("\n");
        File.WriteAllText(copy, text.StartsWith("---\n") ? $"---\n{details}{text[4..]}" : $"---\n{details}---\n\n{text}");
    }
    else
    {
        File.Copy(file, copy);
    }
}

foreach (var menu in Directory.GetFiles(menus, "latest-*.yml"))
{
    var copy = Path.Combine(site, "_data", "sidebars", Path.GetFileName(menu).Replace("latest-", $"{version}-"));
    File.WriteAllText(copy, File.ReadAllText(menu).Replace("/en/latest/", $"/en/{folder}/"));
}

Console.WriteLine($"Version {version} is in {Path.GetRelativePath(".", target)}. Build the site to check it.");
return 0;

// The date of the last commit of each page, and its authors with their number of commits.
static async Task<Dictionary<string, (string Date, Dictionary<string, int> Authors)>> ReadHistoryAsync(string docs)
{
    var start = new ProcessStartInfo("git", ["log", "--no-merges", "--relative", "--format=@%as|%aN", "--name-only", "--", "*.md"])
    {
        WorkingDirectory = docs,
        RedirectStandardOutput = true,
        StandardOutputEncoding = Encoding.UTF8,
    };

    using var git = Process.Start(start)!;
    var pages = new Dictionary<string, (string Date, Dictionary<string, int> Authors)>();
    var (date, author) = ("", "");

    while (await git.StandardOutput.ReadLineAsync() is { } line)
    {
        if (line.StartsWith('@'))
        {
            (date, author) = (line[1..11], line[12..]);
        }
        else if (line.Length > 0)
        {
            if (!pages.TryGetValue(line, out var page))
            {
                pages[line] = page = (date, []);
            }

            if (!Regex.IsMatch(author, @"\[bot\]|^renovate|^dependabot|^copilot$", RegexOptions.IgnoreCase))
            {
                page.Authors[author] = page.Authors.GetValueOrDefault(author) + 1;
            }
        }
    }

    await git.WaitForExitAsync();

    return git.ExitCode == 0 ? pages : throw new InvalidOperationException("git can't read the history of the docs.");
}
