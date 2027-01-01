# Scripting (`OrchardCore.Scripting`)

## Purpose

The scripting module provides an API allowing you to evaluate custom scripts in different languages.

## Usage

### Executing some script

The main interface is [IScriptingManager](https://github.com/OrchardCMS/OrchardCore/blob/main/src/OrchardCore/OrchardCore.Infrastructure.Abstractions/Scripting/IScriptingManager.cs)

To evaluate an expression using a scripting engine, you must know which ones are available in the system.  
For instance, a JavaScript one is available by default and its prefix is `js`.  
To return the current date and time as an object we could do something like this:

```csharp
var scriptingManager = serviceProvider.GetService<IScriptingManager>();

// Find the javascript engine by its prefix
var engine = scriptingManager.GetScriptingEngine("js");

// Find all global methods in the system. Here you could add more methods to the scope as needed
var globalMethods = _scriptingManager.GlobalMethodProviders.SelectMany(x => x.GetMethods());

// Create scope for the engine
var scope = engine.CreateScope(globalMethods, serviceProvider, null, null);

try
{
    // Evaluate the given script. The engine is already the JavaScript one, so the
    // script is passed without the `js:` prefix, which only a directive carries.
    var date = engine.Evaluate(scope, "new Date().toISOString()");
}
finally
{
    // A scope may hold resources the engine wants back. IScriptingScope is a marker interface, so the
    // capability is discovered rather than required.
    (scope as IDisposable)?.Dispose();
}
```

The `js:` prefix is used to describe in which language the code is written. Any module can provide
a new scripting engine by implementing the `IScriptingEngine` interface.

Release the scope when the evaluations that use it are done, and not before. The JavaScript engine reuses
its engines between evaluations and only learns that an evaluation is over when its scope is disposed, so a
scope that is never disposed simply keeps its engine to itself — correct, but it gives up the reuse. Dispose
it in a `finally`, because a script that throws has still left its declarations behind. Using
`IScriptingManager.Evaluate()` instead of talking to an engine directly does all of this for you.

### Customizing the scripting environment

Any module can provide custom methods for scripts independently of the chosen language.  
For instance the `Contents` module provides a `uuid()` helper method that computes a unique content item identifier.

To create a global method, implement the `IGlobalMethodProvider`. Then, add it to the current `IScriptingManager` instance by registering it as a singleton in your Module's `Startup`

```csharp
 services.AddSingleton<IGlobalMethodProvider, MyGlobalMethodProvider>();
```

## File

The File scripting engine provides methods to read file contents.

| Name     | Example                                 | Description                                   |
|----------|-----------------------------------------|-----------------------------------------------|
| `text`   | `file:text('../wwwroot/template.html')` | Returns the content of a text file.           |
| `base64` | `file:base64('../wwwroot/image.jpg')`   | Returns the base64 encoded content of a file. |

## JavaScript `OrchardCore.Scripting.JavaScript`

The JavaScript scripting module implements an `IScriptingEngine` that uses [Jint](https://github.com/sebastienros/jint) to evaluate scripts.

### Configuring the JavaScript engine

The engine is configured through Jint's own options type, which is registered as `IOptions<Jint.Options>`:

```csharp
services.Configure<Jint.Options>(options =>
{
    options.MaxStatements(10_000);
    options.TimeoutInterval(TimeSpan.FromSeconds(5));
});
```

Three things are worth knowing about how that instance is used:

- **One `Jint.Options` instance is shared by every engine of the tenant.** Configure only settings that make sense for the whole tenant, since the same options serve recipe execution, workflow scripts and layer rules alike. Use the constraint helpers shown above (`MaxStatements`, `TimeoutInterval`, `LimitMemory`, `CancellationToken`): each of them registers a *factory*, so every engine gets its own counter and its own deadline and the shared instance stays safe for concurrent requests. Registering a constraint *instance* — `options.Constraint(new MyConstraint())` — shares that instance, and with it its per-execution state, across every concurrently running engine of the tenant. Derive from `Jint.Constraint` and register it with the factory overload, `options.Constraint(() => new MyConstraint())`, instead.
- **A limit spelled as a saturated or absent value registers nothing.** `MaxStatements(int.MaxValue)`, `LimitMemory(long.MaxValue)` and `TimeoutInterval(TimeSpan.MaxValue)` produce exactly the same engine as never calling the method, and additionally remove any limit of that kind set earlier. The same is true of `MaxStatements()` with no argument: its parameter defaults to `0`, and only a positive budget registers a constraint, so that call reads like it turns a statement limit on while leaving the statement count unlimited. Always pass the budget you mean, and omit the call rather than passing a maximum value.
- **Do not register an `IObjectConverter` that handles `Delegate`.** Global methods are `Delegate` values, and converters are consulted before Jint's own delegate wrapping, so such a converter would replace every global method with whatever it returns instead of the function `Engine.SetValue()` would have installed. Every global method is created on demand through that conversion, the ones registered by a provider and the ones passed to `CreateScope()` alike.
- **Do not use `Engine.Advanced.HostDefined` on an engine the scripting engine created.** A global that is created on demand is built long after its engine was, so the services it belongs to have to travel with the engine, and that slot is where they travel. It is reachable, because `JavaScriptScope.Engine` is public. Writing to it replaces the services, and the next global of a registered provider to be created is built from whatever was put there instead. The methods passed to `CreateScope()` do not read the slot; each is declared together with the services of its scope. A scope built around an engine of your own is the exception: it claims the slot only if nothing else has, so an engine you are already using it on keeps what you put there, and the registered globals on that engine fail with a message saying so rather than silently taking your value.

One of these limits is configured by default: an evaluation that runs for more than 30 seconds is stopped, see [Execution timeout](#execution-timeout). There is no default limit on statements or memory.

A workflow script stopped by one of these limits, or cancelled, faults the workflow at the activity that was running it, so the workflow does not carry on as though the script had returned a value. A script that throws an error or returns a value of the wrong type still evaluates to the default value of the expression, and the error is logged.

One protection is on by default, because no budget substitutes for it: `Constraints.StackOverflowGuard`. An unbounded recursion — `function f() { return 1 + f(); }`, but equally a getter, a constructor or a `valueOf` that re-enters itself — overflows the native stack, and a native stack overflow is not an exception. It cannot be caught, it is not logged, and the whole process is killed rather than the one request. A budget does not help, because a budget is only reached by a script that survives long enough to spend it, and the overflow arrives in milliseconds: with `MaxStatements(10_000)` and `TimeoutInterval(TimeSpan.FromSeconds(5))` both set, that script still ends the process. With the guard on, it raises an ordinary `RangeError` that the script itself can catch, only the request that ran it fails, and the engine is still usable. Deep structures a script can build without recursing at all do not end the process either: a property access on a very long prototype chain simply resolves, and one through a very long chain of proxies, or `new` on a function made by a very long `.bind()` chain, either completes normally or, when the stack runs low, raises an error the script can catch. The same holds for a call through a long chain of functions wrapped by a `ShadowRealm`, and an `eval` that keeps evaluating itself (`var s = 'eval(s)'; eval(s)`) raises a `RangeError` like any other unbounded recursion. How deep a structure has to be before the error is raised depends on the size of the stack, so the same script may complete on one server and raise the error on another; on neither does it end the process.

The guard measures the remaining stack at every entry into a script function, which Jint's own benchmarks put at 1.7–2.3% on deeply recursive code and unmeasurable on ordinary calls. An application that has weighed that against its own scripts can turn it off:

```csharp
services.Configure<Jint.Options>(options =>
{
    options.Constraints.StackOverflowGuard = false;
});
```

One constraint *is* registered, and it bounds nothing until asked to. `IScriptingManager.EvaluateAsync()` and `IScriptingEngine.EvaluateAsync()` take a `CancellationToken`, and Jint's own `EvaluateAsync` observes a token only while awaiting promise settlement — the script is interpreted to completion first. Forwarding the token there therefore bounded an evaluation that awaits something and nothing at all for one that does not, which is the case that matters. `AddJavaScriptEngine()` registers a `Jint.Constraints.OperationDeadlineConstraint` factory, and `JavaScriptEngine.EvaluateAsync()` arms that engine's instance with the token for the duration of the call. Three things follow:

- **Cancelling the token stops the script**, not only the promise settlement. It surfaces as `OperationCanceledException` carrying the token — the type the rest of a .NET call stack already filters on — rather than as a scripting error.
- **A token cancelled before the call is observed before the script starts.** One cancelled while the script is running is observed on the engine's amortized constraint cadence, so a runaway script stops within a bounded number of statements rather than at the exact statement cancellation arrived. That cadence is why the interpreter keeps its tight-loop fast path, and it is the same cadence the built-in `CancellationToken()` and `TimeoutInterval()` constraints are checked on.
- **The token adds no time budget.** The constraint is armed with `Timeout.InfiniteTimeSpan`, its cancellation-only shape. How long a script may run is set by the [execution timeout](#execution-timeout), which applies next to the token: whichever comes first stops the script. A disarmed `OperationDeadlineConstraint` — every synchronous evaluation, and every asynchronous one whose token cannot be cancelled — reads two fields and takes no timestamp.

The built-in `CancellationToken()` helper cannot serve this: it takes the token when the options are configured, and one `Jint.Options` instance serves every engine of the tenant for the tenant's lifetime, while the token belongs to a single evaluation.

### Execution timeout

A script runs on the thread of its caller, which for a layer rule is the thread of the request being served. So that a script such as `while (true) {}` doesn't hold that thread for as long as the process lives, an evaluation that runs for more than 30 seconds fails with a `TimeoutException`.

Change the timeout in the `OrchardCore:Scripting:JavaScript` configuration section, for all tenants or for one of them:

```json
{
  "OrchardCore": {
    "Scripting": {
      "JavaScript": {
        "TimeoutInterval": "00:01:00"
      }
    }
  }
}
```

| Setting           | Description                                                                                                               |
|-------------------|---------------------------------------------------------------------------------------------------------------------------|
| `TimeoutInterval` | How long a single evaluation can run before it fails. Defaults to `00:00:30`. `00:00:00` applies no timeout.              |
| `EnginePoolSize`  | How many idle engines the tenant keeps for reuse, see [Sizing the pool](#sizing-the-pool). Defaults to `8`.                |

The same settings can be changed in code:

```csharp
services.Configure<JavaScriptEngineOptions>(options => options.TimeoutInterval = TimeSpan.FromMinutes(1));
```

A `TimeoutInterval()` call in the application's own `Configure<Jint.Options>` replaces this value, and `TimeoutInterval(TimeSpan.MaxValue)` removes the timeout.

What the timeout bounds:

- **One evaluation, not a request or a recipe.** Each evaluation starts with the whole interval. A page with several JavaScript layer rules evaluates them one by one, and a recipe evaluates each of its `[js:...]` values separately, so the total can be longer than the interval.
- **Each part of an asynchronous script.** The interval starts again once the synchronous part of the script is done, so a script that awaits something can run for up to twice the interval. How long it waits for a promise has its own limit, `Constraints.PromiseTimeout`, which is 10 seconds by default.
- **Elapsed time, not work done.** The time spent in the .NET methods a script calls counts, although such a call isn't interrupted. A script close to the limit can pass on an idle server and fail on a busy one. `MaxStatements()` doesn't depend on the load, and can be set next to the timeout.

### Global methods are created on demand

Every global is declared on the engine but is not built until a script reads the name. A recipe expression such as `[js:uuid()]` therefore only pays for `uuid`, not for every registered global, and a workflow expression such as `[js:input('Message')]` pays for `input` rather than for every global a workflow supplies. This is not observable from script — the properties exist, they are non-enumerable, and the value a name resolves to is stable for the whole evaluation — but the `Func<IServiceProvider, Delegate>` you supply is invoked lazily, and not at all when the script does not use the method. Keep it free of side effects that the surrounding code depends on.

That applies both to the globals contributed by registered `IGlobalMethodProvider` implementations and to the methods a caller passes to `IScriptingEngine.CreateScope()` for a single evaluation, such as a recipe's `variables()` or a workflow's `workflow()`. The two differ only in where the declaration is made — the registered ones on the shared engine options, the caller's on the engine itself — which is what keeps a caller-supplied method taking precedence over a registered global of the same name.

### Engines are reused between evaluations

A tenant keeps a small number of idle Jint engines and hands one to each scope instead of building an
engine per evaluated expression. When a scope is disposed, the engine's global bindings are put back exactly
as they were when it was built, and the engine becomes available to the next evaluation of the same tenant.

What the reset undoes, so that no evaluation can observe the one before it:

- the variables, functions and `globalThis` properties the script declared, and any global it overwrote;
- top-level `let`, `const` and `class` declarations, which is what lets the same script run twice on one
  engine;
- the methods that were installed for that scope only, such as a recipe's `variables()` or a workflow's
  `workflow()`;
- the registered globals, which go back to their not-yet-created state, so the next evaluation builds them
  from *its own* service provider — this is what keeps a request's services from reaching the next request;
- the interop wrapper caches, so a property a script set on a wrapped CLR object does not reappear the next
  time that object is wrapped;
- any promise that was still pending, including one waiting on a CLR `Task`. It is dropped rather than
  resumed, so a task that completes after the evaluation ended cannot write into the next one's globals.

The services of the evaluation are detached as well. They travel on the engine, in the
`Engine.Advanced.HostDefined` slot described above, which the reset does not cover, so the slot is cleared
when the engine goes back to the pool, and a registered global read on an engine whose scope has ended
fails instead of being built from a finished request's services.

Execution constraints are unaffected: Jint rewinds a statement counter and a timeout deadline at the start
of every evaluation, on a reused engine exactly as on a new one.

!!! warning
    **The reset is not an isolation boundary.** It reverts the global bindings; it does not revert what a
    script did to the built-in prototypes (`Object.prototype.x = 1`, a frozen intrinsic), to
    `Symbol.for`, or to an object graph reachable from a global it left in place. Engines are only ever
    reused within one tenant, whose scripts are authored by its administrators and already run at a single
    trust level — this is the same trust level as before, not a wider one. Do not use it to run scripts that
    distrust each other.

One thing to watch when writing a caller or a global method: **the value an evaluation returns must not
depend on the engine still being in the state that produced it.** Results are converted to CLR values, which
detaches objects, arrays and dates, but a script that returns a *function* hands back a delegate bound to the
engine. Invoking it after the scope was disposed runs it against whatever that engine has since been reset —
or re-rented — to.

#### Sizing the pool

```csharp
services.Configure<JavaScriptEngineOptions>(options => options.EnginePoolSize = 16);
```

The default is `8`, and `0` turns reuse off and builds a new engine for every evaluation. The value can also be set as `EnginePoolSize` in the `OrchardCore:Scripting:JavaScript` configuration section.

This is **not** a concurrency limit. An evaluation that starts while every pooled engine is in use builds
its own and lets it go afterwards, exactly as every evaluation did before pooling existed, so the value can
never make an evaluation wait or fail. What it bounds is how many engines can hold *retained state*.

A reused engine remembers the last object each member access and each call in the scripts it has run
resolved against, which is part of what makes the next run of the same script fast. So a pooled engine can
hold one such object per site in those scripts — a request's `HttpContext`, a workflow execution context, or
the services of a finished request: a call such as `uuid()` remembers the function it called, and that
function was built from the services of the request that called it. Detaching the services when the engine
is returned stops a new global being built from them; it does not reach into a call that already holds one.

The pool therefore lets go of that remembered state once it is a minute old: when the engine is returned
after that, or, if the engine is sitting unused in the pool by then, from a background check that runs only
while some idle engine still holds such state. A finished request's services, and the scoped services
resolved from them, are reachable from a pooled engine for at most about two minutes. The cost is that the
next run of each script on that engine is as slow as a first run, minus building the engine — at most once
a minute per engine, which is why it is not done every time an engine is returned.

Raise the pool size for a tenant that evaluates scripts on many concurrent requests — JavaScript layer rules
are the usual case, because the rules evaluator holds its scope for the whole request rather than for one
expression. Set it to `0` for a tenant whose global methods project large object graphs into script and must
not have them outlive the request at all.

### Methods

Here is a list of javascript methods provided by Orchard Modules.

#### Generic functions

| Function                                                | Description                                                                                                                     |
|---------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------|
| `log(level: String, text: String, param: Object): void` | Formats and writes a log message at the specified log level.                                                                    |
| `uuid(): String`                                        | Generates a unique identifier for a content item.                                                                               |
| `base64(String): String`                                | Decodes the specified string from Base64 encoding. Use <https://www.base64-image.de/> to convert your files to base64.          |
| `html(String): String`                                  | Decodes the specified string from HTML encoding.                                                                                |
| `gzip(String): String`                                  | Decodes the specified string from gzip/base64 encoding. Use <http://www.txtwizard.net/compression> to gzip your strings.        |
| `protect(purpose: String, value: String): String`       | Protects the specified value using the ASP.NET Core Data Protection API with the given purpose string.                          |
| `encrypt(value: String): String`                        | Encrypts the specified value using the ASP.NET Core Data Protection API. Returns a Base64-encoded ciphertext.                   |
| `decrypt(value: String): String`                        | Decrypts a Base64-encoded string previously encrypted with the `encrypt` function. Returns an empty string if decryption fails. |

!!! warning
    The `protect` function is intended for use during development and testing scenarios only. **Storing secrets in recipe files for production environments is not recommended** and should be avoided. Use a secure secret management solution (e.g., Azure Key Vault, environment variables) for production deployments.

**Example (protect):**

```json
{
  "steps": [
    {
      "name": "settings",
      "Properties": {
        "ApiKey": "[js: protect('MyModule.ApiKey', 'my-secret-value')]"
      }
    }
  ]
}
```

**Example (encrypt / decrypt):**

```javascript
var encryptedValue = encrypt('my-secret-value');
```

To read the value back later using JavaScript:

```javascript
var plainText = decrypt(encryptedValue);
```

#### Content (`OrchardCore.Contents`)

| Function                                                                                                   | Description                                                         |
|------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------|
| `newContentItemAsync(contentTypeName: String): Promise<IContent>`                                          | Creates a new instance of a ContentType (does not persist)          |
| `createContentItemAsync(contentTypeName: String, publish: Boolean, properties: Object): Promise<IContent>` | Creates and persists a new ContentItem. Conditionally publishes it. |
| `updateContentItemAsync(contentItem: IContent, properties: Object): Promise`                               | Updates an existing content item with the properties                |
| `deleteContentItemAsync(contentItem: IContent): Promise`                                                   | Deletes an existing content item                                    |
| `getUrlPrefix(path: String): String`                                                                       | Prefixes the path with the Tenant prefix (if specified)             |

#### Layers (`OrchardCore.Layers`)

| Function                         | Description                                                                                                                          |
|----------------------------------|--------------------------------------------------------------------------------------------------------------------------------------|
| `isHomepage(): Boolean`          | Returns true if the current request Url is the current homepage                                                                      |
| `isAnonymous(): Boolean`         | Returns true if there is no authenticated user on the current request                                                                |
| `isAuthenticated(): Boolean`     | Returns true if there is an authenticated user on the current request                                                                |
| `url(url: String): Boolean`      | Returns true if the current URL matches the provided URL. Add a `*` to the end of the URL parameter to match any URL that starts with the provided value. |
| `culture(name: String): Boolean` | Returns true if the current culture name or the current culture's parent name matches the `name` argument                            |

#### Queries (`OrchardCore.Queries`)

| Function                                                                                               | Description                      |
|--------------------------------------------------------------------------------------------------------|----------------------------------|
| `executeQueryAsync(name: String, parameters: Dictionary<string,object>): Promise<IEnumerable<object>>` | Returns the result of the query. |

#### HTTP (`OrchardCore.Workflows.Http`)

| Function                                                             | Description                                                                                                                                                                 |
|----------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `httpContext(): HttpContext`                                         | Returns the `HttpContext` which encapsulates all HTTP-specific information about an individual HTTP request.                                                                |
| `queryString(name: String): String`                                  | Array`                                                                                                                                                                      | Returns the entire query string (including the leading `?`) when invoked with no arguments, or the value(s) of the parameter name passed in as an argument. |
| `responseWriteAsync(text: String): Promise`                          | Writes the argument string directly to the HTTP response stream.                                                                                                            |
| `absoluteUrl(relativePath: String): String`                          | Returns the absolute URL for the relative path argument.                                                                                                                    |
| `readBodyAsync(): Promise<String>`                                   | Returns the raw HTTP request body.                                                                                                                                          |
| `requestForm(name: String): String`                                  | Array`                                                                                                                                                                      | Returns the value(s) of the form field name passed in as an argument. |
| `deserializeRequestDataAsync(): Promise<Dictionary<string, object>>` | Deserializes the request data as a Dictionary<string, object> for requests that send JSON or form data. Replaces deprecated queryStringAsJson and requestFormAsJson methods |

#### Recipes (`OrchardCore.Recipes`)

| Function                                                   | Description                                                                                                                                                                                                            |
|------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `variables(): string`                                      | Declare variables at the root of a recipe. Ex: `"variables": { "blogContentItemId": "[js:uuid()]" }`  Retrieve a variable value like this: `"ContentItemId": "[js: variables('blogContentItemId')]"`                   |
| `parameters(): string`                                     | Retrieves the parameters specified during the setup. Ex: `"Owner": "[js: parameters('AdminUserId')]"` See the available [Setup Recipe parameters](../Setup/README.md#recipe-parameters)                                |
| `configuration(key: String, defaultValue: String): string` | Retrieves the specified configuration setting by its key, optionally providing a default. Ex: `[js: configuration('Admin:AdminUrlPrefix', 'Admin')]` See [IShellConfiguration](../Configuration/README.md) |

#### Workflows (`OrchardCore.Workflows.Http`)

The following JavaScript functions are available by default to any workflow activity that supports script expressions:

| Function                                                                                          | Description                                                                                                                                                                                                                                                                                      |
|---------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `workflow(): WorkflowExecutionContext`                                                            | Returns the `WorkflowExecutionContext` which provides access to all information related to the current workflow execution context.                                                                                                                                                               |
| `workflowId(): String`                                                                            | Returns the unique workflow ID.                                                                                                                                                                                                                                                                  |
| `input(name: String): Any`                                                                        | Returns the input parameter with the specified name. Input to the workflow is provided when the workflow is executed by the workflow manager.                                                                                                                                                    |
| `output(name: String, value: Any): void`                                                          | Sets an output parameter with the specified name. Workflow output can be collected by the invoker of the workflow.                                                                                                                                                                               |
| `property(name: String): Any`                                                                     | Returns the property value with the specified name. Properties are a dictionary that workflow activities can read and write information from and to.                                                                                                                                             |
| `lastResult(): Any`                                                                               | Returns the value that the previous activity provided, if any.                                                                                                                                                                                                                                   |
| `correlationId(): String`                                                                         | Returns the correlation value of the workflow instance.                                                                                                                                                                                                                                          |
| `setCorrelationId(id:string): void`                                                               | Set the correlation value of the workflow instance.                                                                                                                                                                                                                                              |
| `signalUrl(signal: String): String`                                                               | Returns workflow trigger URL with a protected SAS token into which the specified signal name is encoded. Use this to generate URLs that can be shared with trusted parties to trigger the current workflow if it is blocked on the Signal activity that is configured with the same signal name. |
| `setOutcome(outcome: String): void`                                                               | Adds the provided outcome to the list of outcomes of the current activity                                                                                                                                                                                                                        |
| `createWorkflowToken(workflowTypeId: String, activityId: String, expiresInDays: Integer): String` | Generates a workflow SAS token for the specified workflowTypeid, activityId. You can also set the expiration date in number of days.                                                                                                                                                             |

## Videos

This video handles HTTP requests and calls web APIs from a workflow.

<!-- video:workflows-http -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/iJ1bmOI-bvg" title="HTTP Workflows: Handle Requests and Call Web APIs" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video uses expressions, variables, branches and loops in a workflow.

<!-- video:workflows-expressions-and-loops -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/jcUHIQeiUR0" title="Workflows in Depth: Expressions, Variables, Branches and Loops" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video uses JavaScript in workflows and recipes.

<!-- video:scripting-javascript -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/iQoWH7hFu9Y" title="Scripting: JavaScript in Workflows and Recipes" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
