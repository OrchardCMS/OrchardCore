using System.Net.Mime;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Localization;
using OrchardCore.Workflows.Abstractions.Models;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Http.Models;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Workflows.Http.Activities;

public class HttpRequestTask : TaskActivity<HttpRequestTask>, IActivityOutputs, IActivityProvidedValues, IActivityDescription
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the task sends requests with when <see cref="HttpRequestTaskOptions.AllowedHosts"/>
    /// restricts its hosts. Configure it with <c>services.AddHttpClient(HttpRequestTask.HttpClientName)</c>, such as to add a proxy.
    /// Otherwise, the task uses the default one.
    /// </summary>
    public const string HttpClientName = "OrchardCore.Workflows.HttpRequestTask";

    private static readonly string[] s_separator = ["\r\n", "\n", "\r"];

    private static readonly Dictionary<int, string> s_httpStatusCodeDictionary = new()
    {
        { 100, "Continue" },
        { 101, "Switching Protocols" },
        { 102, "Processing" },
        { 200, "OK" },
        { 201, "Created" },
        { 202, "Accepted" },
        { 203, "Non-authoritative Information" },
        { 204, "No Content" },
        { 205, "Reset Content" },
        { 206, "Partial Content" },
        { 207, "Multi-Status" },
        { 208, "Already Reported" },
        { 226, "IM Used" },
        { 300, "Multiple Choices" },
        { 301, "Moved Permanently" },
        { 302, "Found" },
        { 303, "See Other" },
        { 304, "Not Modified" },
        { 305, "Use Proxy" },
        { 307, "Temporary Redirect" },
        { 308, "Permanent Redirect" },
        { 400, "Bad Request" },
        { 401, "Unauthorized" },
        { 402, "Payment Required" },
        { 403, "Forbidden" },
        { 404, "Not Found" },
        { 405, "Method Not Allowed" },
        { 406, "Not Acceptable" },
        { 407, "Proxy Authentication Required" },
        { 408, "Request Timeout" },
        { 409, "Conflict" },
        { 410, "Gone" },
        { 411, "Length Required" },
        { 412, "Precondition Failed" },
        { 413, "Payload Too Large" },
        { 414, "Request-URI Too Long" },
        { 415, "Unsupported Media Type" },
        { 416, "Requested Range Not Satisfiable" },
        { 417, "Expectation Failed" },
        { 418, "I'm a teapot" },
        { 421, "Misdirected Request" },
        { 422, "Unprocessable Entity" },
        { 423, "Locked" },
        { 424, "Failed Dependency" },
        { 426, "Upgrade Required" },
        { 428, "Precondition Required" },
        { 429, "Too Many Requests" },
        { 431, "Request Header Fields Too Large" },
        { 444, "Connection Closed Without Response" },
        { 451, "Unavailable For Legal Reasons" },
        { 499, "Client Closed Request" },
        { 500, "Internal Server Error" },
        { 501, "Not Implemented" },
        { 502, "Bad Gateway" },
        { 503, "Service Unavailable" },
        { 504, "Gateway Timeout" },
        { 505, "HTTP Version Not Supported" },
        { 506, "Variant Also Negotiates" },
        { 507, "Insufficient Storage" },
        { 508, "Loop Detected" },
        { 510, "Not Extended" },
        { 511, "Network Authentication Required" },
        { 599, "Network Connect Timeout Error" },
    };

    private readonly IWorkflowExpressionEvaluator _expressionEvaluator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UrlEncoder _urlEncoder;
    private readonly HttpRequestTaskOptions _options;

    private readonly IStringLocalizerFactory _localizerFactory;

    protected readonly IStringLocalizer S;

    public HttpRequestTask(
        IWorkflowExpressionEvaluator expressionEvaluator,
        UrlEncoder urlEncoder,
        IHttpClientFactory httpClientFactory,
        IOptions<HttpRequestTaskOptions> options,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<HttpRequestTask> localizer
    )
    {
        _expressionEvaluator = expressionEvaluator;
        _urlEncoder = urlEncoder;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _localizerFactory = localizerFactory;
        S = localizer;
    }

    public static LocalizationSource DisplayName { get; } = LocalizationSource.Create<HttpRequestTask>("HTTP Request Task");

    public static LocalizationSource CategoryName => ActivityCategoryLocalizationSources.Http;

    public override LocalizedString DisplayText => _localizerFactory.Localize(DisplayName);

    public override LocalizedString Category => _localizerFactory.Localize(CategoryName);

    public WorkflowExpression<string> Url
    {
        get => GetProperty(() => new WorkflowExpression<string>());
        set => SetProperty(value);
    }

    public string HttpMethod
    {
        get => GetProperty(() => HttpMethods.Get);
        set => SetProperty(value);
    }

    public WorkflowExpression<string> Headers
    {
        get => GetProperty(() => new WorkflowExpression<string>());
        set => SetProperty(value);
    }

    public WorkflowExpression<string> Body
    {
        get => GetProperty(() => new WorkflowExpression<string>());
        set => SetProperty(value);
    }

    public WorkflowExpression<string> ContentType
    {
        get => GetProperty(() => new WorkflowExpression<string>(MediaTypeNames.Application.Json));
        set => SetProperty(value);
    }

    public string HttpResponseCodes
    {
        get => GetProperty(() => "200");
        set => SetProperty(value);
    }

    public override IEnumerable<Outcome> GetPossibleOutcomes(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        var outcomes = !string.IsNullOrWhiteSpace(HttpResponseCodes)
            ? HttpResponseCodes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x =>
            {
                var status = int.Parse(x.Trim());

                var description = s_httpStatusCodeDictionary.TryGetValue(status, out var text)
                    ? $"{status} {text}"
                    : status.ToString()
                    ;

                return new Outcome(status.ToString(), new LocalizedString(description, description));
            }).ToList()
            : [];
        outcomes.Add(new Outcome("UnhandledHttpStatus", S["Unhandled HTTP status"]));

        return outcomes;
    }

    private static readonly ActivityProvidedValue[] s_providedValues = [ActivityProvidedValue.LastResult("object", LocalizationSource.Create<HttpRequestTask>("The response: its body, headers and status."), WorkflowValueMembers.HttpResponse)];

    public IEnumerable<ActivityProvidedValue> GetProvidedValues()
        => s_providedValues;

    public override async Task<ActivityExecutionResult> ExecuteAsync(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        var headersText = await _expressionEvaluator.EvaluateAsync(Headers, workflowContext, _urlEncoder);
        var headers = ParseHeaders(headersText);

        var httpMethod = HttpMethod;
        var url = await _expressionEvaluator.EvaluateAsync(Url, workflowContext, _urlEncoder);
        var request = new HttpRequestMessage(new HttpMethod(httpMethod), url);
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (HttpMethods.IsPatch(httpMethod) || HttpMethods.IsPost(httpMethod) || HttpMethods.IsPut(httpMethod))
        {
            var body = await _expressionEvaluator.EvaluateAsync(Body, workflowContext, null);
            var contentType = await _expressionEvaluator.EvaluateAsync(ContentType, workflowContext, _urlEncoder);
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }

        var httpClient = _options.AllowedHosts is { Length: > 0 }
            ? _httpClientFactory.CreateClient(HttpClientName)
            : _httpClientFactory.CreateClient();

        var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, workflowContext.CancellationToken);

        var responseCodes = ParseResponseCodes(HttpResponseCodes);

        var outcome = responseCodes.FirstOrDefault(x => x == (int)response.StatusCode);

        var responseBody = await response.Content.ReadAsStringAsync(workflowContext.CancellationToken);

        workflowContext.LastResult = new
        {
            Body = responseBody,
            Headers = response.Headers.ToDictionary(x => x.Key),
            response.StatusCode,
            response.ReasonPhrase,
            response.IsSuccessStatusCode,
        };

        workflowContext.SetActivityOutput(activityContext, "Body", responseBody);
        workflowContext.SetActivityOutput(activityContext, "StatusCode", (int)response.StatusCode);
        workflowContext.SetActivityOutput(activityContext, "Response", workflowContext.LastResult);

        return Outcome(outcome != 0 ? outcome.ToString() : "UnhandledHttpStatus");
    }

    private static IEnumerable<KeyValuePair<string, string>> ParseHeaders(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        return
            from header in text.Split(s_separator, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim())
            let pair = header.Split(':', 2)
            where pair.Length == 2
            select new KeyValuePair<string, string>(pair[0], pair[1]);
    }

    private static IEnumerable<int> ParseResponseCodes(string text)
    {
        return
            from code in text.Split(',', StringSplitOptions.RemoveEmptyEntries)
            select int.Parse(code);
    }

    private static readonly ActivityOutputDescriptor[] s_outputs =
    [
        new ActivityOutputDescriptor { Name = "Body", TypeName = "string", DisplayName = LocalizationSource.Create<HttpRequestTask>("Response body"), Description = LocalizationSource.Create<HttpRequestTask>("The body of the response, as text.") },
        new ActivityOutputDescriptor { Name = "StatusCode", TypeName = "number", DisplayName = LocalizationSource.Create<HttpRequestTask>("Status code"), Description = LocalizationSource.Create<HttpRequestTask>("The HTTP status code of the response, such as 200.") },
        new ActivityOutputDescriptor { Name = "Response", TypeName = "object", DisplayName = LocalizationSource.Create<HttpRequestTask>("Response"), Description = LocalizationSource.Create<HttpRequestTask>("The response: its status code, headers and body.") },
    ];

    public IEnumerable<ActivityOutputDescriptor> GetOutputs()
        => s_outputs;
}
