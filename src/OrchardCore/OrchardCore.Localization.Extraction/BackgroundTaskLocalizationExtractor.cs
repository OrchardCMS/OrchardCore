using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace OrchardCore.Localization.Extraction;

internal sealed class BackgroundTaskLocalizationExtractor
{
    private readonly Compilation _compilation;
    private readonly ExtractionOptions _options;
    private readonly LocalizationCatalog _catalog;
    private readonly CSharpLocalizationExtractor _csharp;
    private readonly INamedTypeSymbol? _backgroundTaskAttribute;

    internal BackgroundTaskLocalizationExtractor(Compilation compilation, ExtractionOptions options, LocalizationCatalog catalog, CSharpLocalizationExtractor csharp)
    {
        _compilation = compilation;
        _options = options;
        _catalog = catalog;
        _csharp = csharp;
        _backgroundTaskAttribute = compilation.GetTypeByMetadataName("OrchardCore.BackgroundTasks.BackgroundTaskAttribute");
    }

    public void Extract(SyntaxTree tree, CancellationToken cancellationToken = default)
    {
        if (_backgroundTaskAttribute is null)
        {
            return;
        }

        var model = _compilation.GetSemanticModel(tree);
        foreach (var syntax in tree.GetRoot(cancellationToken).DescendantNodes().OfType<AttributeSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (model.GetSymbolInfo(syntax, cancellationToken).Symbol is not IMethodSymbol constructor ||
                !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, _backgroundTaskAttribute))
            {
                continue;
            }

            if (syntax.Parent?.Parent is not { } declaration ||
                model.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol owner ||
                _csharp.ShouldSkip(owner))
            {
                continue;
            }

            var context = CSharpLocalizationExtractor.GetResourceName(owner, allowGenericDefinition: true);
            if (context is null)
            {
                continue;
            }

            var argument = syntax.ArgumentList?.Arguments.FirstOrDefault(arg => arg.NameEquals?.Name.Identifier.ValueText == "Title");
            if (argument is null)
            {
                continue;
            }

            var constant = model.GetConstantValue(argument.Expression, cancellationToken);
            if (constant is not { HasValue: true, Value: string title } || string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            var span = argument.GetLocation().GetMappedLineSpan();
            var comment = CSharpLocalizationExtractor.GetComment(argument) ?? CSharpLocalizationExtractor.GetComment(syntax.Parent ?? syntax);
            _catalog.Add(context, title, null, _options.GetSource(span.Path, span.StartLinePosition.Line + 1), comment);
        }
    }
}
