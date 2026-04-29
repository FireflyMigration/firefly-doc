# Common Pitfalls

## When to read this

Read this when something in a Firefly-migrated app behaves "wrong" in a way that does not match a normal C# bug — a filter that returns no rows even though the SQL clearly matches, a debugger that keeps stopping on a `FlowAbortException` you did not write, an `SEHException` from a network share, a `Message.ShowError` that mysteriously skips lines that should run after it, a parallel/async program that crashes when touching `Application` state, or a Magic operation you cannot find in code because it was migrated under an unfamiliar name. The pitfalls collected here come up repeatedly in support, are caused by Magic-specific semantics being preserved on top of C#, and are not always intuitive from the C# side. Pair this with `flowuicontroller`, `handlers-and-commands`, and `entities-and-data` for the underlying model.

## Case sensitivity in text comparison (Magic semantics in C#)

This is the single most reported "the data is there but the app does not see it" pitfall.

### What happens

A range filter on a text column (e.g., `Orders.ShipCity = "LONDON"`) returns zero rows even though the database is case-insensitive and running the same SQL by hand returns dozens of rows. The migrated app actually sends a permissive SQL, gets the rows back, then **re-validates them on the client** with case-sensitive comparison and discards anything that does not match exactly. This is by design: the original Magic application compared text case-sensitively, and migration must preserve behavior. The fix is to opt out of the re-validation, not to change the SQL.

### Three places you can fix it

**Per controller** — switch the range to a SQL Where clause; the rows are then filtered server-side and the client does not re-check:

```csdiff
void InitializeDataView()
{
    From = Orders;
    Where.Add("{0} = '{1}'", Orders.ShipCity, "LONDON");
}
```

**Per column** — mark the column `DbCaseInsensitive` on the model. The application stops doing client-side case-sensitive validation for that column:

```csdiff
public readonly TextColumn ShipCity = new TextColumn("ShipCity", "20")
{ AllowNull = false, DbCaseInsensitive = true };
```

**Globally** — call `ENV.Common.SetAsCaseInsensitive()` early in `Program.Main` (it returns an `IDisposable` that you usually keep alive for the life of the process):

```csdiff
static void Main()
{
    ENV.Common.SetAsCaseInsensitive();
    new Application().Run();
}
```

### Reading guidance

When you see `TextColumn` definitions in `Models/*.cs` without `DbCaseInsensitive = true`, the column is case-sensitive at runtime. When you see a controller that sets `Where.Add(...)` instead of `Range.Add(...)`/`NonDbWhere.Add(...)` for a simple equality filter, the author likely worked around case sensitivity. Both are normal in migrated code — they are not refactor candidates.

## `FlowAbortException`

`Firefly.Box.Advanced.FlowAbortException` is **part of normal control flow**, not an error. Treating it as a bug is itself the bug.

### When it is raised

The runtime raises a `FlowAbortException` whenever a Magic-style verify or input validation fails. The two main entry points are:

- `ENV.Message.ShowError("...")` and `ENV.Message.ShowErrorInStatusBar("...")` — show the message, then throw `FlowAbortException` to unwind back to the input stage.
- An explicit `throw new Firefly.Box.Advanced.FlowAbortException();` after some custom UI (e.g., a `MessageBox.Show`).

It also fires internally when the user cancels a confirm-update prompt, when `Exit(...)` evaluates true and the controller wants to bail out of `OnSavingRow`, and from `Verify` operations that were migrated as such.

### What it does

The exception unwinds the current flow (column-level, row-level, or task-level depending on where it was raised), discards pending commands on the context, and returns focus to the offending control. It does **not** propagate up as an unhandled exception in normal use — the framework catches it at the boundary, suppresses it, and resumes user input. You can see this in `AbstractUIController.MySavingRow`, where it is caught, recorded as `LastFlowAbortException`, and re-thrown into the flow handler to abort cleanly.

### How to use it

```csdiff
protected override void OnSavingRow()
{
    if (Orders.OrderDate.Year < 1990)
    {
        Message.ShowError("Invalid Year");   // shows + throws
    }
}
```

Use `Message.ShowError` whenever possible — it does the message and the throw in one line. Use a raw `throw new FlowAbortException()` only when you have already shown the UI yourself (e.g., a custom dialog) and just want the abort effect:

```csdiff
protected override void OnSavingRow()
{
    if (Orders.OrderDate.Year < 1990)
    {
        System.Windows.Forms.MessageBox.Show("Invalid Year");
        throw new Firefly.Box.Advanced.FlowAbortException();
    }
}
```

You can also drive flow-level validations from the constructor of a `FlowUIController` — `Flow.Add(() => Message.ShowError("..."), () => condition)` — which raises `FlowAbortException` only when the predicate is true and prevents the user from leaving the column. See `flowuicontroller`.

### Common bugs from suppressing it

The two anti-patterns to watch for:

```csharp
// Anti-pattern 1: swallow everything
try
{
    DoStuff();
}
catch (Exception)
{
    // ignored
}

// Anti-pattern 2: swallow with side effects
try
{
    DoStuff();
}
catch (Exception ex)
{
    Log.Write(ex);
    // intentionally not rethrown
}
```

Both swallow `FlowAbortException`. The visible symptom is that **`Message.ShowError` "doesn't stop" anymore** — the error message is shown, but execution continues past the `ShowError` call as if nothing happened, the row gets saved, and `OnSavingRow` finishes successfully. The fix is to either let the exception bubble up, or to explicitly let `FlowAbortException` through:

```csdiff
try
{
    DoStuff();
}
+catch (Firefly.Box.Advanced.FlowAbortException) { throw; }
catch (Exception ex)
{
    Log.Write(ex);
}
```

### Stopping the debugger from breaking on it

In Visual Studio, Debug → Windows → Exception Settings, find/add `Firefly.Box.Advanced.FlowAbortException` under Common Language Runtime Exceptions and uncheck it. Otherwise, every error message in the app stops the debugger as if it were a real bug. The team checkbox is meant to stay unchecked except when you are specifically diagnosing a thrown-but-silent error.

## `SEHException`

`System.Runtime.InteropServices.SEHException` (and the related `System.TypeLoadException: Abstract factory failed to load class 'xxx' in assembly 'xxx'`) is a Windows / .NET issue, not a Firefly-application bug. It has very specific symptoms.

### Symptoms

- The application is **launched from a network location or mapped drive** (UNC path, mounted SMB share, or a server folder accessed via Remote Desktop).
- It crashes intermittently during execution.
- The Windows Event Viewer entry shows `Exception Info: System.Runtime.InteropServices.SEHException` or the abstract-factory `TypeLoadException`.
- Local copies of the same binaries do not crash.

### Cause

A documented Microsoft issue on Windows Server 2008 / 2012 affecting .NET assemblies loaded over the network when other RDP sessions log off. It is not specific to migrated apps — it just shows up there because the same binaries are deployed to a shared drive for many users.

### Fixes (in order of preference)

1. Run the application **from the user's local disk**, not the share. Simplest and avoids the issue entirely.
2. Use `mklink` to create a symbolic link so the local folder transparently points to the network folder. The app *runs* locally but you keep a single deployment location:

   ```csdiff
   mklink /D c:\northwind-linked \\trainingpc\c\Northwind\Dotnet
   ```

   A typical launcher batch file:

   ```csdiff
   If not exist c:\northwind-linked mklink /D C:\northwind-linked \\trainingpc\c\Northwind\Dotnet
   c:
   cd c:\northwind-linked
   start northwind.exe /ini=northwind.ini
   ```

3. Use Firefly's **AppRunner** utility, which copies the binaries to the local machine on launch and runs them from there. Customers who also want auto-update on top of fixing the SEH crash usually use AppRunner.

If you see `SEHException` in a context that is not network-launched, it is **not this issue** — investigate normally.

## Context-related crashes (multi-threading)

`Firefly.Box.Context` is a per-thread container that holds the controller stack, database connections, transactions, the `Application` instance, parameters-in-memory, and ini overrides. Anything that touches Magic-style globals goes through it. Two thread-related pitfalls dominate.

### Anti-pattern: sharing `Application` state across threads

A migrated app's `Application` class holds shared/global columns (parameters, user, branch, language…). Each Context has **its own `Application` instance** — set a column on Thread A and Thread B does not see it. Code that assumes "I just set `Application.CurrentBranch` and now any other thread can read it" silently fails on the worker thread.

```csdiff
// On the calling thread:
Application.CurrentBranch.Value = "NORTH";
// In a parallel program (its own Context, its own Application instance):
//   Application.CurrentBranch.Value reads as "" — not "NORTH"
```

To genuinely share, either:

- Use a `static` field on a regular class (the `static` lives in the AppDomain, not the context):

  ```csdiff
  class MyClass { public static string CustomerName = "Important Customer"; }
  ```

- Use `ContextStatic<T>` if you want per-context isolation but type-safe access:

  ```csdiff
  public static ContextStatic<string> CustomerName =
      new ContextStatic<string>(() => "Default Value");
  CustomerName.Value = "Important Customer";
  ```

- For values that must be shared across contexts but originated as `getparam`/`setparam`, use `SharedValSet` / `SharedValGet`. Plain `getparam`/`setparam` (i.e., `Application.ParametersInMemory`) is per-context.

### Anti-pattern: forgetting to dispose the context on a hand-rolled thread

When a non-migrated piece of code (a manually-spawned `Thread`, a Web API endpoint that calls migrated code without going through `AsyncHelperBase`) calls into a controller, a `Context` is created on that thread. If you never dispose it, you leak a database connection and any context-scoped disposable. The rule is simple:

```csdiff
new Thread(() =>
{
    try
    {
        new SomeBatchController().Run();
    }
    finally
    {
        Firefly.Box.Context.Current.Dispose();
    }
}).Start();
```

`AsyncHelperBase` and the standard ASP.NET hosting do this for you. Hand-rolled threads do not.

### Anti-pattern: assuming `Application.OnStart` runs once per process

`Application.OnStart` runs **once per Context** — i.e., once per parallel/async run, once per web request that creates a new context. If you put expensive one-time setup there (loading caches, reading config files), it re-runs for every parallel program. Either move it to truly static initialization, or pass `DisableApplicationStart = true` on `AsyncHelperBase` when calling parallel programs that should not bootstrap the application.

### Memory tables and ini values are per-context

By default, in-memory tables created in a parallel program are not visible to its caller. `u.IniSet("xx", false)` is also per-context. Passing the persistent flag (`true`) makes the change file-backed and visible everywhere, but that means it survives shutdown — usually not what you want.

## Magic ↔ C# pattern translation gotchas

These are the recurring quirks customers stumble on when reading the migrated code for the first time. They are *not* "bugs in the migration" — they are the migrator faithfully preserving Magic semantics in code that does not look like idiomatic C#.

### `SilentSet` is not a normal setter

`column.SilentSet(value)` looks like a setter but does not mark the row as changed. In a Magic Online task, a plain `Update` operation in `RecordPrefix`, `RecordMain`, or a handler did not by itself cause `RecordSuffix` to fire — only updates from elsewhere (calls, parameters, varset, force-update) did. The migrator translates the inert kind to `SilentSet` and the active kind to a normal `Value =` assignment.

```csdiff
// from Northwind ShowOrders.cs OnEnterRow
v_TotalInTheLastWarning.SilentSet(v_Total);
```

If a `SilentSet` is the only change to a row, nothing is saved. If another regular update happens in the same row, **both** changes are saved together. Replacing `SilentSet` with `.Value =` will cause spurious row-suffix runs and is a common source of "why does the controller suddenly recompute everything" bugs.

### Parameter types are not column types

A program that takes a Magic argument does not get a `NumberColumn` parameter; it gets a `NumberParameter`:

```csdiff
public void Run(NumberParameter ppi_OrderID = null)
{
    BindParameter(pi_OrderID, ppi_OrderID);
    Execute();
}
```

The reason is that Magic accepts both columns and *expressions* as arguments. `NumberParameter` accepts both; `NumberColumn` does not. Do not "simplify" parameter types to columns — you will break callers that pass expressions.

### `MarkParameterColumns` is dead weight, but leave it

`MarkParameterColumns()` only affects how `VarName(...)` formats the column name (`Parameter` vs `Virtual`). It is purely backward compatible. New code does not need it; old code can keep it. Removing it from a migrated controller can change strings that appear in messages or logs that the customer relies on.

### `Where.Add` vs `db.*` user methods

In a `Where.Add(...)` expression — i.e., something that turns into SQL — Magic `InStr` is **not** `u.InStr`. It is `db.InStr`. The difference:

- `u.*` runs in C# memory after rows come back.
- `db.*` is translated to SQL and runs on the server.

```csdiff
void InitializeDataView()
{
    From = Orders;
    Where.Add("{0} > 0", db.InStr(Orders.CustomerID, "a"));
}
```

If you find a `Where.Add` that calls `u.InStr` instead of `db.InStr`, that is a bug in human-written code, not a migrated artifact.

### `Relations.Add` link types do not map 1:1 in name

| Magic Name | C# Name           |
|------------|-------------------|
| Query      | `RelationType.Find` |
| Write      | `RelationType.InsertIfNotFound` |
| Create     | `RelationType.Insert` |
| InnerJoin  | `RelationType.Join` |
| L.O.Join   | `RelationType.OuterJoin` |

Reading `Relations.Add(Customers, RelationType.Find, ...)` as "this is a Magic Write" is the easy mistake.

### `Exit(...)` overloads and `BindExitAsSoonAsPossible`

The Magic Task property "Evaluate Condition for End Task" has three timings — `BeforeRow`, `AfterRow`, `AsSoonAsPossible` — and only the last one binds the expression for re-evaluation. The migrator emits:

```csdiff
protected override void OnLoad()
{
    Exit(ExitTiming.BeforeRow, () => Orders.ShipCity == "London");
    // or:
    BindExitAsSoonAsPossible(() => Orders.ShipCity == "London", Orders.ShipCity);
}
```

The trailing arguments to `BindExitAsSoonAsPossible` are the **columns to watch** — change one and the predicate is re-evaluated. Forgetting to add a column to that list means the exit predicate stops responding to changes in that column. There is no compile-time check.

### `OnDatabaseErrorRetry = false` means "Abort"

Magic's "Error behavior strategy = Abort" became `OnDatabaseErrorRetry = false`; "Recover" is `true`. The defaults are reversed from what you might expect (default is `false` = Abort), so toggling this without checking the original Magic setting can change application behavior.

### Database error handlers live in `InitializeHandlers`

If a Magic task had an "Error event" handler (e.g., `Locked Row`, `Duplicate Index`, `Record has been updated`), it migrated to a `Handlers.AddDatabaseErrorHandler(...)` call inside `InitializeHandlers`:

```csdiff
void InitializeHandlers()
{
    Handlers.AddDatabaseErrorHandler(
        DatabaseErrorType.RowWasChangedSinceLoaded,
        HandlerScope.CurrentContext).Invokes += e =>
    {
        e.HandlingStrategy = DatabaseErrorHandlingStrategy.Ignore;
        Common.ShowDatabaseErrorMessage = false;
        e.Handled = true;
    };
}
```

A handler that you "don't see" in the controller body may live here. The mapping of error types and strategies is enumerated in `Firefly.Box.Data.DataProvider.DatabaseErrorType` and `DatabaseErrorHandlingStrategy`.

### `Title` is the original Magic task name

`Title = "ShowOrders"` in the constructor preserves the original task name. The class name is the C# identifier, but Magic functions like `Prog()` and references in error logs still use `Title`. Renaming `Title` can break log parsers and `Prog()`-based dynamic calls.

### Parallel programs are a separate `*Async` class

A Magic task with `Parallel = Yes` migrates to **two** classes — the controller itself, and a sibling `<Name>Async : AsyncHelperBase` that calls it on a worker thread:

```csdiff
public class MyProgramAsync : AsyncHelperBase
{
    public string Run()
    {
        return RunAsync<MyProgram>(c => c.Run());
    }
}
```

Callers always go through the `Async` class. If you see `new MyProgramAsync().Run()`, that is a parallel call. If a worker is misbehaving, the bug is usually in the inner controller's use of `Application` state (see Context section above), not in the `Async` wrapper.

### Reports / printer output — `ENV.Printing`

A Magic Form Output operation becomes `_layout.<formName>.WriteTo(_ioPrint)`. The printer stream is allocated in `OnLoad` and registered on `Streams`:

```csdiff
protected override void OnLoad()
{
    _ioPrint = new ENV.Printing.PrinterWriter
    { Name = "Print - Orders", PrinterName = Shared.Printing.Printers.Printer1.PrinterName };
    Streams.Add(_ioPrint);
}
protected override void OnLeaveRow()
{
    _layout.Print_Orders.WriteTo(_ioPrint);
}
```

For new code that just writes text, prefer plain `System.IO.File`; the report machinery is for backward-compatible Magic-style reports.

## Running `CMDL.exe` and calling a program by public name

These are two different mechanisms that both bypass static method calls. Each has a use case and a foot-gun.

### `CMDL.exe`

The migration creates a per-application command-line executable, e.g., `Northwind.cmdl.exe`, sitting next to the server bin folder. It posts a request to the server's `services.aspx` endpoint to run a public program by name.

Command-line form:

```csdiff
Northwind.cmdl.exe ^
  /URL=http://localhost/Northwind.server/services.aspx ^
  /PRGNAME=AutoBatch ^
  /ARGUMENTS=-N12\,-AHello\,-LT
```

Argument prefixes: `-N` numeric, `-A` alpha, `-L` boolean (logical). Commas inside `/ARGUMENTS` must be escaped with `\,` — this is the most common typo and it silently splits the argument list.

INI-driven form (same `cmdl.exe`, parameters in the matching `.ini`):

```csdiff
[MAGIC_ENV]
URL = http://Northwind/Northwind.Server/Services.aspx
PRGNAME = AutoBatch
ARGUMENTS = -N12,-AHello,-LT
```

You can also hit the server endpoint directly:

```
http://Northwind/Northwind.Server/Services.aspx?PRGNAME=AutoBatch&ARGUMENTS=-N12,-AHello,-LT
```

This is the path Windows Scheduler integrations take.

### Running a program by public name (in-process)

```csdiff
Application.AllPrograms.RunByPublicName("ShowCustomerDetails", Orders.CustomerID);
```

Same idea, but in-process — no HTTP. From a different application's `.ecf`:

```csdiff
Application.RunControllerFromAnUnreferencedApplication(
    @"c:\NorthwindUnipaas\Northwind.ecf",
    "ShowCustomerDetails",
    Orders.CustomerID);
```

For the cross-application form to work, `magic.ini` must map the ecf to the assembly:

```csdiff
[MapMff2Dll]
Northwind = Northwind.exe
```

### Pitfalls of dynamic call

1. **No type checking** — passing a number where the program expects text compiles fine and fails at runtime.
2. **"Find Usages" misses dynamic calls** — refactoring the called program can silently break callers.
3. **Renaming the public name silently breaks every call site** — the compiler cannot help.
4. **Security**: if the public name comes from user input, the user can call any public program. Sanitize, or better, use a `switch` statement and call directly:

   ```csdiff
   switch (action)
   {
       case "showCustomer": new ShowCustomerDetails().Run(id); break;
       case "showOrder":    new ShowOrderDetails().Run(id); break;
       default: throw new InvalidOperationException("Unknown action: " + action);
   }
   ```

For circular-reference avoidance — the historical reason to call by name in Magic — use the AbstractFactory / interface pattern that the migrator already wires up (see `methods-and-parameters` for `IShowCustomers`-style interfaces). A direct call to `Create<ICustomers.IShowCustomers>().Run(...)` keeps compile-time safety.

## Going to an expression from the designer

When reading or modifying migrated code, the View designer hides where the code actually lives. Use these navigation tricks instead of grepping by hand:

- **In the View designer**, right-click any control → **Copy Data Path**. Then `Ctrl+T` (or `Ctrl+,`) in Visual Studio → paste → Enter. You jump straight to the column, expression, or controller method that backs that control.
- **In the Data Selector / Data View tree**, right-click any column or expression → **Copy Path** → `Ctrl+T` → paste. Same effect.
- **For a controller call**, right-click the controller node in the Data Selector → **Copy Path** → `Ctrl+T` → paste. Lands on the called controller class.

The path is the unique identifier the migrator stamps on every generated member, so it works for fields, expressions like `Exp_2()`, generated regions, and child controllers. This is much faster — and more reliable — than searching by name, because expression member names are auto-generated (`Exp_3`, `Exp_9`, …) and will collide.

## Recommendations: what to avoid, what to prefer

These are habits that compound over time. None are migration bugs — they are choices a developer makes in the migrated code.

### Prefer `Message.ShowError` over `MessageBox.Show + throw FlowAbortException`

Same effect in one line, hooks into the application's logging and localization, and stays consistent with what `ENV.Message` does for warnings, status-bar messages, and append-to-log:

```csdiff
- System.Windows.Forms.MessageBox.Show("Invalid Year");
- throw new Firefly.Box.Advanced.FlowAbortException();
+ Message.ShowError("Invalid Year");
```

### Never `catch (Exception)` without re-throwing `FlowAbortException`

See the FlowAbortException section above. The cost of getting this wrong is silent — the error message displays but the failed row gets saved anyway. Reviewers should treat any new `catch (Exception)` in migrated code as a flag.

### Avoid call-by-name when a direct call is possible

Use `RunByPublicName` only when the program identity is genuinely runtime-decided (e.g., user-configured workflows). For everything else, instantiate the controller directly. You get type checking, refactor-safe rename, find-usages, and you avoid the security exposure of "user input → public name".

### Avoid replacing `SilentSet` with `Value =`

If the migrated code uses `SilentSet`, that was the Magic semantics. Switching to a normal setter triggers row suffixes that did not run before, often cascading into transaction churn or unexpected validation. Prefer to keep `SilentSet` unless you have specifically decided you want the row marked dirty.

### Avoid `MarkParameterColumns` removal in migrated code

It only affects `VarName` formatting. Removing it can change strings that flow into log files, error messages, or `Prog()` lookups. Add it to new code only if you specifically want the "Parameter" prefix.

### Avoid mixing `u.*` and `db.*` in the same expression context

`u.InStr` runs after rows are returned; `db.InStr` runs on the server inside `Where.Add`. Picking the wrong one either silently disables a filter or pulls the entire table to the client. Read carefully when copy-pasting between handlers and `InitializeDataView`.

### Avoid hand-spawning threads without disposing the context

Use `AsyncHelperBase` (the parallel-program pattern) when you can. If you must use a raw `Thread` or `Task`, wrap the body in `try { ... } finally { Firefly.Box.Context.Current.Dispose(); }`. Without this, you leak a database connection per worker.

### Avoid running the app from a network share

`SEHException` is a deployment problem, not a code problem. `mklink` or AppRunner is cheaper than chasing intermittent crashes in production. New customers often deploy to `\\server\apps\northwind` and only learn this after the first user reports a crash.

### Prefer `BindOrderBy(() => …)` for UIControllers

For batch (`BusinessProcess`), a simple `OrderBy = …` in `OnLoad` is fine — the value is needed once. For a `UIController` whose order can change at runtime (e.g., on `ReloadData`), use `BindOrderBy(() => …)` so the expression re-evaluates. A static assignment to `OrderBy` in a UIController constructor is a common cause of "the sort doesn't update".

### Disable the `FlowAbortException` debugger break

In Visual Studio's Exception Settings, uncheck `Firefly.Box.Advanced.FlowAbortException`. Otherwise every error message in the app stops the debugger as if it were a real bug. Re-enable it temporarily when chasing a swallowed-error issue.

### Keep `Title` aligned with the original Magic task name

Renaming the C# class is fine; renaming `Title` is risky. `Prog()`, dynamic public-name lookups, and any text the original developer logged or messaged on the user's behalf may rely on it. Prefer adding a comment over changing the title string.
