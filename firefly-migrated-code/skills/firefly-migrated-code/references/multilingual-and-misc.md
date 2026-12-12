# Multilingual and Misc — Cross-cutting Features

## When to read this

Read this when the task touches a cross-cutting concern that doesn't fit a single-feature reference: translating UI strings (`.mls` files, `Languages.Translate`), the `u` member / `UserMethods` class that exposes Magic-style helpers across migrated code, the threading and `Context` model (`AsyncHelperBase`, `RunOnNewThread`, `Context.Current`), calling a remote/Enterprise Server (`.Server` projects, `services.aspx`), choosing between 32-bit and 64-bit builds, scripting against the encrypted users/security store, or generic infrastructure topics like POCO/XML/JSON serialization, file I/O via `ENV.IO`, Windows services, and the lambda/`BindValue` patterns the migrated code uses everywhere. Most items here come up only occasionally, but when they do, getting the model wrong is the difference between a one-line fix and a hard-to-diagnose threading bug, encoding bug, or remoting failure. The unifying theme: every section here describes a runtime mechanism — language dictionary, context object, server proxy, helper-method instance — and the rules for using it correctly from migrated and non-migrated code alike.

## Multilingual / Translations

### The mechanism

The migrated runtime ships a small translation engine — the entire implementation lives in `ENV/Languages.cs` (~150 lines). Every UI control overrides a `Translate(string term)` hook and routes it through `ENV.Languages.Translate(term)`. By default the function looks the term up in a per-context dictionary loaded from a flat `.mls` text file and returns the translation if found, or the original (trimmed) text if not.

A `.mls` file alternates source line / target line:

```csdiff
Hello World
Bonjour le monde
We can do a lot more with the migrated code
Nous pouvons faire beaucoup plus avec le code migré
```

You do **not** need Magic's old `build_mls.exe`. The migrated code reads the original two-line-per-term format directly.

### Configuration via the ini

Languages and the starting language are declared in the application ini (this is read for you by `UserSettings`):

```csdiff
[MAGIC_LANGUAGE]
French = french.mls
German = german.mls

StartingLanguage = French
```

### Configuration from code

You can also wire it up explicitly in `Program.Main` (useful when the language is not driven by the ini, e.g. picked by the logged-in user):

```csdiff
ENV.Languages.LoadFromFile("French", "french.mls");
ENV.Languages.SetSharedLanguage("French");
```

`SetSharedLanguage` sets the language for all contexts. To set it only for the current context (e.g. a single web request) use `ENV.Languages.ContextCurrentLanguage = "French";` — this is per-`Context` and respects multi-threading.

### Hardcoded UI strings (menus, "Modify/View/All", etc.)

Strings hardcoded in the runtime (confirmation prompts, menu items, etc.) come from `ENV.LocalizationInfo`. Switch the whole UI to French, German, Hebrew, Polish, Dutch, Swedish, Japanese, etc. by setting `ENV.LocalizationInfo.Current = new FrenchLocalizationInfo();` early in `Program.Main`. To change date-of-week language and default date format, set `System.Globalization.DateTimeFormatInfo` and `Date.DefaultFormat` accordingly. `UserSettings` already wires this from the ini's `ConstFile` setting.

### Customizing the translation engine

Because `Languages` is small, customize it to your needs rather than working around it:

* **Track missing translations.** Add `System.Diagnostics.Trace.WriteLine(text);` in the fallback branch of `Translate` to log every term that didn't resolve. This is the cheapest way to harvest the list of strings to translate.
* **Load from a database.** Build a process that reads translations from a table and call `ENV.Languages.GetLanguage("French")` — that returns the `Dictionary<string,string>` you can populate directly.
* **Call Google Translate live.** `ENV/Labs/translator.cs` has a `TranslateText` method (needs a Google API key) and a `TranslateCurrent` that translates the control under the cursor — the team uses it for testing non-English apps.

### When something looks wrong

* Strings that include trailing spaces are matched after `TrimEnd(' ')` against the dictionary — but in `Version10Compatible` mode the trailing spaces are restored on the translated value. If translations look "off by spaces", check `ENV.UserSettings.Version10Compatible`.
* The dictionary is keyed by the exact source string. A label literal that the developer changed by even one space will silently stop translating until the `.mls` file is updated.

## The `u` member and the `UserMethods` class

### What `u` actually is

In Magic, "user methods" were a known toolbox — `Year`, `IniGet`, `Mid`, `WrtSysLog`, `CtxGetId`, etc. The migration ships them all on a single class: `ENV.UserMethods` (`tmp/Dotnet/ENV/UserMethods.cs` is large — thousands of methods). Every migrated base class — `BusinessProcessBase`, `UIControllerBase`, `FlowUIControllerBase`, `Form`, `TextColumn`, `NumberColumn` — exposes a protected member named `u` typed as `UserMethods`. This is what lets migrated code keep writing `u.Year(Orders.OrderDate)`, `u.IniGet("FLAG")`, `u.Mid(s, 1, 10)`, `u.Translate(...)` exactly the way it did in Magic.

### Why you'll see `u.Foo(...)` everywhere

Two reasons, both intentional:

1. **Productivity for the magician.** When a migrated developer doesn't yet know the .NET equivalent of `Year(date)` or `Mid(s,1,n)`, they can keep writing `u.Year(...)` and the code compiles and behaves like Magic. They can later refactor to `date.Year` or `s.Substring(...)` when they want to.
2. **Subtleties match Magic semantics.** `u.Year(null)` returns `null` rather than throwing. `u.Year(Date.Empty)` handles the Magic "empty date" case. The .NET equivalents don't — calling `.Year` on a null `Date?` will NPE. So even .NET-fluent maintainers should prefer `u.Foo(...)` when interacting with migrated columns and Magic-style values, because `u`'s implementation already absorbs the null/empty edge cases the migrated code expects.

If you want to learn the Magic-to-.NET mapping for a method, Ctrl-click into `u.Year(...)` — `UserMethods.cs` shows the implementation, which is usually short and idiomatic .NET.

### Calling `u` from non-migrated code

When you write a class that doesn't inherit a migrated base (a Windows Service `MyService`, an MVC controller, a POCO helper, a ASP.NET page), the protected `u` member isn't there. Two ways to get it:

```csdiff
// Option 1 — create your own instance.
var u = new ENV.UserMethods();
if (u.IniGet("SomeFlag") == "Y")
    DoSomething();
```

```csdiff
// Option 2 — use the cached singleton.
if (ENV.UserMethods.Instance.IniGet("SomeFlag") == "Y")
    DoSomething();
```

`UserMethods.Instance` is implemented as a `ContextStatic<UserMethods>` — each context has its own cached instance, so it's safe to use from inside parallel web requests or `RunAsync` threads. Behind the scenes:

```csdiff
static readonly ContextStatic<UserMethods> __instance =
    new ContextStatic<UserMethods>(() => new UserMethods());
public static UserMethods Instance
{
    get { __instance.Value.__currentContextDONOTUSEME = null; return __instance.Value; }
}
```

The migrated runtime itself uses this pattern — for example `ENV.Remoting.HttpApplication` reads its arguments via `u.IniGet("WAIT")`, `u.IniGet("SERVICE")`, `u.IniGet("PRGNAME")`, `u.IniGet("ARGUMENTS")`.

### Using `u` inside an entity helper

A real example from the migrated codebase — an `ImportHelperEntity` reaches for `UserMethods.Instance.Mid` because `Mid` isn't a member of `ColumnBase`:

```csdiff
public Text GetTextFromRow(string s)
{
    return ENV.UserMethods.Instance.Mid(s, Left, Width);
}
```

## Multi-threading and Contexts

### The `Firefly.Box.Context` class

Whenever code runs on a non-default thread — because of `AsyncHelperBase`, `Common.RunOnNewThread`, or because IIS dispatched a parallel web request — a `Firefly.Box.Context` is created for that thread. `Firefly.Box.Context.Current` is the current thread's context; `Firefly.Box.Context.ActiveContexts` lists all live ones. When the work finishes, the `Context` is disposed and its assets disposed with it.

### What's per-context (i.e. NOT shared)

This is the bug-hunting list. If a value behaves "different across threads" it is almost always one of these:

1. **Controller stack** — `Firefly.Box.Context.Current.ActiveTasks` is the task stack for *this* context only.
2. **Database connections and transactions** — each context has its own. A transaction opened on Thread 1 is invisible to Thread 2.
3. **The `Application` instance** — setting a value on a column declared on `Application` only affects the current context.
4. **`Application.OnStart`** — fires for *every* new context. If the OnStart sets up expensive state, gate it with a `static bool _alreadyDone;` flag so the heavy work runs once.
5. **Memory tables** — by default, not shared across contexts.
6. **`ParametersInMemory`** (`u.GetParam` / `u.SetParam`) — not shared across contexts. To share, use `u.SharedValSet` / `u.SharedValGet`.
7. **Ini values set with `u.IniSet('xx', false)`** — per-context. (The second argument controls scope.)

### What IS shared and how to share more

* C# `static` fields are process-wide.
* `Firefly.Box.Context.Current["CustomerName"]` — keyed bag on the context. Reading from a different context's bag is read-only via `ActiveContexts`. Anything stored in the bag that implements `IDisposable` is disposed when the context is disposed.
* `ContextStatic<T>` — like `[ThreadStatic]` but cleaned up correctly when the context dies (where `[ThreadStatic]` would survive thread-pool reuse and leak):

```csdiff
public static ContextStatic<string> CustomerName =
    new ContextStatic<string>(() => "Default Value");

CustomerName.Value = "Important Customer";    // set for current context
var v = CustomerName.Value;                   // get current
foreach (var ctx in Firefly.Box.Context.ActiveContexts)
    Debug.WriteLine(CustomerName.GetValueFromContext(ctx));
```

`UserSettings.Instance` and `Languages._current` are implemented this way — that's how each context can have its own `IniSet` value or current language.

### Running a screen on a new thread (`AsyncHelperBase`)

To open the same screen multiple times in parallel, wrap the controller in an `AsyncHelperBase`:

```csdiff
public class ShowOrdersAsync : AsyncHelperBase
{
    public void Run(Text forCustomer = null)
    {
        RunAsync<ShowOrders>(c => c.Run(forCustomer));
    }
}
```

Then at the call site, swap one for the other:

```csdiff
-new ShowOrders().Run(_controller.Customers.CustomerID);
+new ShowOrdersAsync().Run(_controller.Customers.CustomerID);
```

If you don't want `Application.OnStart` to fire again for the new thread, set the `DisableApplicationStart` flag on the helper.

### Running a long batch on a new thread (`Common.RunOnNewThread`)

For a pure background batch (no UI), use:

```csdiff
+ENV.Common.RunOnNewThread(() =>
+{
    new Demo.DemoLongProcess().Run();
+}, false);   // false = no UI sync
```

Pass `false` as `syncUI` when the work has no UI — it skips the UI-thread attach and runs faster. The method returns a `System.Threading.Thread` so you can poll `IsAlive`, or collect several threads into a `List<Thread>` and wait for them all.

When you start using threads heavily, also enable connection pooling — Windows Forms apps default to off because they normally only use one connection:

```csdiff
ENV.Data.DataProvider.ConnectionManager.UseConnectionPool = true;
```

### UI thread vs logic thread — the cross-thread pitfall

Windows requires UI calls to happen on the thread that created the form. The migrated code routes UI commands to the UI thread and logic commands to the logic thread automatically — but only as long as the work originates from a migrated context. When you wire up a non-migrated control's event (e.g. a stock `WinForms` `button.Click`), the event fires on the UI thread, and if you call into migrated code directly you'll get `Cross-thread operation not valid` or, in newer builds, a `Thread blocked by UI code` exception.

The fix: switch to the logic thread before calling migrated code:

```csdiff
private void button2_Click(object sender, System.EventArgs e)
{
+   RunInLogicContext(() =>
+   {
        new SomeProgram().Run();
+   });
}
```

The complementary direction — when you're on the logic thread and need to update a control — uses `Context.Current.InvokeUICommand(() => ...)`.

### When you spin your own thread

If you start a thread without `RunAsync` / `RunOnNewThread` (e.g. raw `new Thread(...)`, or non-migrated web code calling migrated code), call `Firefly.Box.Context.Current.Dispose()` when done. Otherwise the connections, transactions, and per-context state stay alive until the thread is reused, leaking resources.

### Worth reviewing in `ENV`

If a context-specific bug is hard to reproduce, these helpers are usually involved: `ControllerBase.RaiseOnContext` / `RaiseOnContextPrivate`, and the user-method-level helpers `u.CtxGetId`, `u.CtxSetName`, `u.CtxGetAllNames`, `u.CtxNum`, `u.SetContextFocus`, `u.DoOnContext`, `u.CtxKill`, `u.CtxLstUse`, `u.CtxProg`, `u.CtxClose`, `u.CtxStat`, `u.Prog`.

## Call Remote / Enterprise Server

### The mapping from Magic to .NET

In Magic, an Enterprise Server meant a broker plus engines on the application server, called via `CallRemote` or `mgrqcmdl.exe`. The migration replaces that with **IIS** as the application server. Solutions that had server logic get an extra `.Server` project (e.g. `Northwind.Server`) containing a `Services.aspx` that handles dispatch. That project is mapped to a virtual directory on IIS. Browsing to `Services.aspx` shows a small monitor page.

For each Magic Service, the migration generates a class under `...Shared.Remoting`. The class reads the server URL from `UserSettings.GetApplicationServerUrl(serviceName)`, which in turn looks at the ini. Two ini configurations:

1. **Single server** — `TemporaryRemoteUrl = http://server/App.Server/services.aspx`.
2. **Multiple servers** — an `[ApplicationServers]` section with `ServiceName = url` entries, where `ServiceName` matches the `Service` name set on the class under the `Remoting` namespace.

### Calling the server

```csdiff
new Shared.Remoting.DefaultService().Run("PrintService", "SomeArgument", "Another Argument");
```

The first argument is the controller's `PublicName` (set in `ApplicationPrograms`); the rest are the controller's own arguments.

### Calling via HTTP directly (handy for cron, integration, smoke tests)

```
http://localhost/Northwind.Server/services.aspx?prgname=PrintOrders&Arguments=someargument,anotherargument
```

`ENV.Remoting.HttpApplication` parses the query string by reading `u.IniGet("WAIT")`, `u.IniGet("SERVICE")`, `u.IniGet("URL")`, `u.IniGet("PRGNAME")`, and `u.IniGet("ARGUMENTS")`. `WAIT=N` makes the HTTP call return immediately without waiting for completion. The arguments string is comma-separated by default (or pipe-separated in `Version10Compatible` mode — see `UserMethods.FilesSeparator`).

### Calling via the command line

`cmdl.exe` (the migration's replacement for `mgrqcmdl.exe`) takes the same parameters. Useful for scripting and scheduled tasks. See the linked `running-cmdl.exe` doc.

### Exposing migrated logic as a web service

Because the migrated controllers are plain C# classes, you can expose them through any modern endpoint:

* **ASMX web service** in the `.Server` project: add a `.asmx`, reference the project that holds the controller, and write a thin web method:
  ```csdiff
  [WebMethod]
  public int CountOrdersByCity(string cityName)
  {
      return new CountOrdersByCity().Run(cityName);  // existing migrated program
  }
  ```
* **REST** via `ENV Web` (the migrated REST API server).
* **WCF** with `Add Service Reference` — Visual Studio generates a strongly-typed client class (`OrderServiceClient`) and POCOs (`OrderService.OrderPoco`) you can call from any .NET app.

Always sanitize input from external callers before passing it to migrated code that hits the database.

## 64-bit vs 32-bit

### Default and rationale

The migration produces a **32-bit** (x86) application by default, because Magic itself was 32-bit and most apps depend on at least one 32-bit external dll (Office COM objects, `CallDll`/`UDF` targets like `get.dll` and `hotfudge.dll`, the Btrieve gateway dll, etc.). All Firefly-provided code is "Any CPU" and 64-bit-clean — but a process can't mix bitnesses, so the entry exe is forced to 32-bit to be compatible with these external dependencies.

### When you actually need 64-bit

Only if your process is going to use more than ~2 GB of RAM. Most desktop apps don't — Visual Studio 2019 is 32-bit, most installed Office is 32-bit, and 64-bit Windows runs 32-bit applications natively. If you're not bumping into the address space limit, **stay on 32-bit** and avoid the migration headache.

### How to switch

1. Open the entry project (the `.exe` project) properties.
2. Build tab → uncheck **Prefer 32-bit**.
3. Rebuild and test thoroughly — every external dll, COM object, and database gateway must be available in 64-bit too. If even one of them is 32-bit-only, the process fails at load time.

## Working with Users data

The migrated user/role/security data lives in an **encrypted security file** (usually in the working directory). Code lives under `ENV.Security`; the entry point is `UserManager`.

To read or modify users from code, use `UserManager.ChangeUserFile` to get a `storage` handle, build the entity off `storage.GetDb()`, and return `false` to discard or `true` to save. Example — exporting all usernames to a text file:

```csdiff
public static void MyExport()
{
    using (var sw = new StreamWriter(@"c:\temp\users.txt"))
    {
        ChangeUserFile(storage =>
        {
            var users = new Entities.Users(storage.GetDb());
            var bp = new BusinessProcess { From = users };
            bp.ForEachRow(() =>
            {
                sw.WriteLine(users.UserName);
            });
            return false;   // false = don't save changes
        });
    }
}
```

Same pattern for `Groups` and `Roles` entities — pass `storage.GetDb()` to their constructors. **Always pass the right db** — building a `Users` entity off the application's normal data provider will not see the security file.

## File I/O — `ENV.IO` and the `using` pattern

The migrated runtime ships `ENV.IO.FileWriter` and `ENV.IO.FileReader` for line-oriented file work. Inside a `BusinessProcessBase`, register the stream with `Streams.Add(_writer)` so the runtime closes it for you on `OnUnLoad`:

```csdiff
public class ExportOrders : BusinessProcessBase
{
    public Models.Orders Orders = new Models.Orders();
    ENV.IO.FileWriter _writer;
    public ExportOrders() { From = Orders; }

    protected override void OnLoad()
    {
        _writer = new ENV.IO.FileWriter(@"c:\temp\Orders.csv");
        Streams.Add(_writer);
    }
    protected override void OnLeaveRow()
    {
        _writer.WriteLine("{0},{1},{2}", Orders.OrderID, Orders.OrderDate, Orders.ShipCity);
    }
    protected override void OnUnLoad()
    {
        Windows.OSCommand(@"c:\temp\Orders.csv");   // open in default app
    }
    public void Run() { Execute(); }
}
```

For CSV with proper quoting/escaping, use `ENV.IO.SeperatedBuilder` (write) and `ENV.IO.SeperatedReader` (read). Both support indexing by column letter (`row["A"]`, `row["AB"]`) like spreadsheet columns.

For ad-hoc one-shot writes outside a controller, use plain `using (var sw = new StreamWriter(...)) { ... }`.

## POCOs, XML, JSON

POCOs (Plain Old C# Objects) are the lingua franca for serialization. The pattern: build a small class with public fields, populate it from migrated entities with `ForEachRow`, then serialize with `XmlSerializer` or `Newtonsoft.Json`.

```csdiff
public class OrderPoco
{
    public int OrderID;
    public string CustomerID;
    public int Shipper;
    public List<OrderDetailsPoco> Details = new List<OrderDetailsPoco>();
}
```

Build from the database:

```csdiff
OrderPoco GetOrderPoco(int orderId)
{
    var o = new OrderPoco();
    var Orders = new Models.Orders();
    Orders.ForEachRow(Orders.OrderID.IsEqualTo(orderId), () =>
    {
        o.OrderID = Orders.OrderID;
        o.CustomerID = Orders.CustomerID.TrimEnd();
        o.Shipper = Orders.ShipVia;
    });
    var Order_Details = new Models.Order_Details();
    Order_Details.ForEachRow(Order_Details.OrderID.IsEqualTo(orderId), () =>
    {
        o.Details.Add(new OrderDetailsPoco {
            ProductID = Order_Details.ProductID,
            Quantity = Order_Details.Quantity,
            UnitPrice = Order_Details.UnitPrice
        });
    });
    return o;
}
```

Update the database from the POCO with `InsertIfNotFound` plus a delete-and-reinsert for the detail rows. A reusable XML helper (use it instead of inlining `XmlSerializer` everywhere):

```csdiff
public class XMLHelper
{
    public static T ReadXml<T>(string fileName) {
        using (var sw = new StreamReader(ENV.PathDecoder.DecodePath(fileName)))
            return (T)new XmlSerializer(typeof(T)).Deserialize(sw);
    }
    public static void SaveXml<T>(T o, string fileName) {
        using (var sw = new StreamWriter(ENV.PathDecoder.DecodePath(fileName)))
            new XmlSerializer(typeof(T)).Serialize(sw, o);
    }
    public static T ReadXmlString<T>(string xml) { ... }
    public static string SaveXmlString<T>(T o) { ... }
}
```

For JSON, install `Newtonsoft.Json` via NuGet and use `JsonConvert.SerializeObject(o)` / `JsonConvert.DeserializeObject<OrderPoco>(s)`. To generate POCO classes from existing XML, copy the XML and use Visual Studio's **Edit → Paste Special → Paste XML As Classes**.

## Windows services — the short way

To run migrated code as a Windows service, the migration's `Common.RunOnNewThread` plus a stock `ServiceBase` is enough — no separate service project required:

```csdiff
class MyService : System.ServiceProcess.ServiceBase
{
    System.Threading.Thread theThread;
    protected override void OnStart(string[] args)
    {
        theThread = ENV.Common.RunOnNewThread(() => { Application.Run(); }, false);
    }
    protected override void OnStop()
    {
        theThread.Abort();   // or set a flag the controller checks
    }
}
```

Then in `Program.Main`, branch on `Environment.UserInteractive`:

```csdiff
if (!System.Environment.UserInteractive)
{
    System.ServiceProcess.ServiceBase.Run(new MyService());
    return;
}
Application.Run();
```

Register with `sc.exe create "Northwind Service" binpath="c:\Northwind\Northwind.exe"`.

## `BindValue`, lambdas, generics — the migrated idiom

Most of the migrated code uses C# lambdas as a stand-in for Magic's expression-language wiring. The two patterns to recognize:

```csdiff
// Bind a column to another column — keeps it in sync automatically.
TwoDate.BindValue(FromDate);

// Bind to an arbitrary expression — re-evaluated whenever its inputs change.
DaysBetween.BindValue(() => TwoDate - FromDate);
```

`BindValue` accepts either a `TypedColumn<T>` (sync to another column) or a `Func<T>` (re-evaluate on change). The runtime watches the columns referenced inside the lambda and recomputes when any of them changes — so the lambda may run multiple times per user action. Don't put side effects (database writes, file I/O) inside a `BindValue` expression.

## Nulls

The runtime's number/date/text columns can hold `null` (no value, distinct from `0` or `""`). C# value types — `int`, `bool`, `DateTime` — cannot hold `null` because they're structs; the migrated `Number`, `Date`, `Text` types are different from these. The classic "Object reference not set to an instance of an object" exception means a member you used was never assigned. When porting code from migrated columns to plain C# variables, watch for this asymmetry: `u.Year(orders.OrderDate)` is null-safe, `orders.OrderDate.Year` is not.

## In/out parameters and migrated-style parameters

Three flavors of parameter passing matter:

* **`Number value`** — value type. Caller's variable is unaffected by changes inside the method.
* **`NumberColumn column`** — reference to a column object. `column.Value++` inside the method mutates the caller's column.
* **`NumberParameter parameter`** — migrated-style. If the caller passed a value, changes are local; if they passed a column, changes propagate back. This is the closest analogue to Magic's by-reference parameter semantics.

Use the migrated-style parameter when porting Magic logic that expects "either value or by-reference depending on what the caller hands me". Use plain `NumberColumn` when the API is .NET-native and you want the contract to be unambiguous.

## Misc — handy runtime hooks

* `ENV.PathDecoder.DecodePath(path)` — expands `%TEMP%`, `%PUBLIC%`, etc. and any custom path tokens. Always use it before opening a file by a configured path.
* `Windows.OSCommand(path)` — shell-execute a path with the OS default handler (open a CSV in Excel, a PDF in the viewer).
* `ENV.UserSettings.Version10Compatible` — feature flag that toggles Magic-v10-compatible behavior in many places (trim semantics, separator character, etc.). When something behaves "the way it did in old Magic" check this flag.
* `ENV.UserMethods.FilesSeparator` — `,` by default, `|` in `Version10Compatible`.
* `ENV.ErrorLog.WriteToLogFile(e, "TOTAL CRASH")` — the migrated runtime's standard error logger, used in `Program.Main`'s top-level catch.
* `ENV.Common.ShowExceptionDialog(e)` — the standard exception dialog for unexpected exceptions in the entry point.

## Further learning — reading list

The "Further Learning" section of the docs spans many topics surfaced here only briefly. Worth reading in depth when the relevant work comes up:

* Nulls and the `Object reference not set` exception — the most common confusion for magicians moving to C#.
* Writing/reading files — from `StreamWriter` and `using` statements through `ENV.IO.FileWriter`/`FileReader` and the business-process file-output pattern.
* Formatting — column format string vs control format vs `ToString(format)`; the `N5.2C` numeric format, `###-####-####` text mask, `DD/MM/YYYY` date/time formats, and the `~` trim modifier.
* POCOs, XML, WebServices — building POCOs, master/detail POCOs, generic XML helper, generating classes from XML or XSD, consuming and creating web services, JSON via Newtonsoft.
* Windows services — short and long routes, calling migrated code from a service.
* In/Out parameters and migrated-style parameters.
* Lambdas, generics, delegates, `BindValue` evaluation timing — the conceptual backbone for understanding how the migrated runtime wires expressions to columns.
