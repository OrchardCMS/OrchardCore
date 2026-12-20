using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Fluid.Values;

namespace OrchardCore.Localization.Extraction;

public sealed class LiquidLocalizationExtractor
{
    private readonly FluidParser _parser;
    private readonly HashSet<string> _filters;

    public LiquidLocalizationExtractor(FluidParser? parser = null, IEnumerable<string>? localizationFilters = null)
    {
        _parser = parser ?? CreateDefaultParser();
        _filters = new HashSet<string>(localizationFilters ?? ["t"], StringComparer.Ordinal);
    }

    public void Extract(string content, ExtractionFile file, ExtractionOptions options, LocalizationCatalog catalog, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = options.GetSource(file.Path);
        if (!_parser.TryParse(content, out var template, out var error))
        {
            catalog.Diagnostics.Add(new ExtractionDiagnostic("OCLOC007", "Liquid parsing failed. Supply a parser adapter for custom syntax: " + error, source, true));
            return;
        }

        new LocalizationVisitor(options.GetViewContext(file.LogicalPath), source, catalog, _filters, cancellationToken).VisitTemplate(template);
    }

    private static ExtractionLiquidParser CreateDefaultParser()
        => new ExtractionLiquidParser();

    private static ValueTask<Completion> IgnoreTagAsync(IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        _ = output;
        _ = encoder;
        _ = context;
        return ValueTask.FromResult(Completion.Normal);
    }

    private static ValueTask<Completion> IgnoreExpressionTagAsync(Expression expression, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        _ = expression;
        _ = output;
        _ = encoder;
        _ = context;
        return ValueTask.FromResult(Completion.Normal);
    }

    private static ValueTask<Completion> IgnoreParserTagAsync<T>(T arguments, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        _ = arguments;
        _ = output;
        _ = encoder;
        _ = context;
        return ValueTask.FromResult(Completion.Normal);
    }

    private static ValueTask<Completion> IgnoreParserBlockAsync(IReadOnlyList<FilterArgument> arguments, IReadOnlyList<Statement> statements, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        _ = arguments;
        _ = statements;
        _ = output;
        _ = encoder;
        _ = context;
        return ValueTask.FromResult(Completion.Normal);
    }

    private sealed class ExtractionLiquidParser : FluidParser
    {
        public ExtractionLiquidParser()
            : base(new FluidParserOptions { AllowFunctions = true, AllowStringEscapeSequences = true })
        {
            RegisterEmptyTag("render_body", IgnoreTagAsync);
            RegisterEmptyTag("antiforgerytoken", IgnoreTagAsync);
            RegisterExpressionTag("layout", IgnoreExpressionTagAsync);
            RegisterExpressionTag("shape_clear_alternates", IgnoreExpressionTagAsync);
            RegisterExpressionTag("shape_clear_wrappers", IgnoreExpressionTagAsync);
            RegisterExpressionTag("shape_clear_classes", IgnoreExpressionTagAsync);
            RegisterExpressionTag("shape_clear_attributes", IgnoreExpressionTagAsync);

            foreach (var tag in new[]
            {
                "render_section", "page_title", "page_title_add_segment", "httpcontext_add_items",
                "meta", "link", "script", "style", "resources", "helper", "shape", "cache_dependency", "cache_expires_on", "cache_expires_after",
                "cache_expires_sliding",
            })
            {
                RegisterParserTag(tag, ArgumentsList, IgnoreParserTagAsync);
            }

            RegisterParserTag("shape_add_alternates", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_add_wrappers", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_add_classes", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_add_attributes", Primary.And(ArgumentsList), IgnoreParserTagAsync);
            RegisterParserTag("shape_type", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_display_type", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_position", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_add_properties", Primary.And(ArgumentsList), IgnoreParserTagAsync);
            RegisterParserTag("shape_remove_property", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_remove_item", Primary.And(Primary), IgnoreParserTagAsync);
            RegisterParserTag("shape_pager", Primary.And(ArgumentsList), IgnoreParserTagAsync);
            RegisterParserTag("httpcontext_remove_items", Primary, IgnoreParserTagAsync);

            foreach (var tag in new[] { "zone", "form", "cache", "a", "block" })
            {
                RegisterParserBlock(tag, ArgumentsList, IgnoreParserBlockAsync);
            }
        }
    }

    private sealed class LocalizationVisitor : AstVisitor
    {
        // Matches the named argument the 't' filter ignores at runtime.
        private const string NoteArgumentName = "note";

        private readonly string _context;
        private readonly SourceReference _source;
        private readonly LocalizationCatalog _catalog;
        private readonly HashSet<string> _filters;
        private readonly CancellationToken _cancellationToken;

        public LocalizationVisitor(string context, SourceReference source, LocalizationCatalog catalog, HashSet<string> filters, CancellationToken cancellationToken)
        {
            _context = context;
            _source = source;
            _catalog = catalog;
            _filters = filters;
            _cancellationToken = cancellationToken;
        }

        protected override Expression VisitFilterExpression(FilterExpression filterExpression)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (_filters.Contains(filterExpression.Name))
            {
                if (filterExpression.Input is LiteralExpression { Value: StringValue value })
                {
                    var notes = new List<string>();
                    var formatArguments = new List<string?>();
                    foreach (var parameter in filterExpression.Parameters)
                    {
                        if (parameter.Name == NoteArgumentName)
                        {
                            if (parameter.Expression is LiteralExpression { Value: StringValue note })
                            {
                                notes.Add(note.ToStringValue(null));
                            }
                            else
                            {
                                _catalog.Diagnostics.Add(new ExtractionDiagnostic("OCLOC010", "The Liquid translator note is not a literal string.", _source));
                            }
                        }
                        else
                        {
                            formatArguments.Add(parameter.Name);
                        }
                    }

                    _catalog.Add(_context, value.ToStringValue(null), null, _source, formatArguments: formatArguments, notes: notes);
                }
                else
                {
                    _catalog.Diagnostics.Add(new ExtractionDiagnostic("OCLOC001", "The Liquid localization input is dynamic or transformed before the localization filter.", _source));
                }
            }

            return base.VisitFilterExpression(filterExpression);
        }

        protected override Statement VisitParserTagStatement<T>(Fluid.Parser.ParserTagStatement<T> parserTagStatement)
        {
            VisitArguments(parserTagStatement.Value);
            return base.VisitParserTagStatement(parserTagStatement);
        }

        protected override Statement VisitParserBlockStatement<T>(Fluid.Parser.ParserBlockStatement<T> parserBlockStatement)
        {
            VisitArguments(parserBlockStatement.Value);
            return base.VisitParserBlockStatement(parserBlockStatement);
        }

        public override Statement VisitOtherStatement(Statement statement)
        {
            if (statement is TagStatement tag)
            {
                foreach (var child in tag.Statements)
                {
                    Visit(child);
                }

                return statement;
            }

            return base.VisitOtherStatement(statement);
        }

        private void VisitArguments(object? value)
        {
            switch (value)
            {
                case Expression expression:
                    Visit(expression);
                    break;
                case IReadOnlyList<FilterArgument> arguments:
                    foreach (var argument in arguments)
                    {
                        Visit(argument.Expression);
                    }

                    break;
                case ValueTuple<Expression, Expression> pair:
                    Visit(pair.Item1);
                    Visit(pair.Item2);
                    break;
                case ValueTuple<Expression, IReadOnlyList<FilterArgument>> pair:
                    Visit(pair.Item1);
                    VisitArguments(pair.Item2);
                    break;
            }
        }
    }
}
