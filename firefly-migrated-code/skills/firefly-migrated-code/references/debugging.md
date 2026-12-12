# Debugging

## When to read this

Read this when you are about to attach a debugger to a Firefly-migrated app and you do not know where to put the breakpoint, when an error message box has popped up and you need to make sense of its sections, when an exception comes off the wire and you need to read past Firefly's wrapping to the original cause, or when you suspect a row is being changed/saved/locked from somewhere you cannot find by searching the controller. The migrated runtime sits between your application code and `ENV` / `Firefly.Box`, so a naive "step into" lands you in framework code that is not the bug; a naive "stop on first chance exception" stops on every `FlowAbortException` (which is normal control flow, see `common-pitfalls.md`); and a naive read of the call stack puts the actual line of your code five frames down from the throw. This file collects the specific Visual Studio configuration, the static "wide-net" event hooks the runtime exposes for breakpoints, and the anatomy of a Firefly error message — pair with `common-pitfalls.md` for `FlowAbortException`, `SEHException`, and case sensitivity.

## Visual Studio setup for migrated code

### Strip ENV debug symbols (default, do not change)

By default the migrated solution builds `ENV` **without** debug information. This is intentional. With ENV symbols, stepping through your code constantly takes you into `ENV.Data.DataProvider.SQLDataProviderHelper`, `Firefly.Box.Data.MonitoredDatabaseRunnerClass`, etc., and breakpoints stop on abstract base methods instead of the concrete class. The released configuration of `ENV` improves the experience "99 percent of the time."

For the remaining 1% (you actually need to step into ENV — usually because you suspect a runtime bug rather than an application bug):

1. Open the `ENV` project's Properties.
2. Go to the **Build** tab.
3. Click **Advanced…**.
4. In the **Debug Info:** combo box, change `none` to `full`.
5. Rebuild.

Revert this when done. Most application debugging should never need it.

### Disable the `FlowAbortException` debugger break

`Firefly.Box.Advanced.FlowAbortException` is part of normal flow control (see `common-pitfalls.md`). If first-chance exceptions for this type are enabled, every `Message.ShowError(...)` in the application stops the debugger as if it were a bug. In Visual Studio:

- **Debug → Windows → Exception Settings**.
- Under **Common Language Runtime Exceptions**, find or add `Firefly.Box.Advanced.FlowAbortException`.
- Uncheck it.

Re-enable temporarily only when investigating a swallowed-error issue (a `catch (Exception)` block somewhere that ate the abort).

### Just My Code

Leave **Just My Code** on by default. It is what hides the ENV/`Firefly.Box` frames between your code and the framework so the call stack reads cleanly. Turn it off only when you have explicit reason to look at runtime internals — e.g., when investigating a `DatabaseErrorException` you suspect the runtime is wrapping incorrectly.

## Wide-net breakpoints via static framework events

You frequently need to break "anywhere a save happens" or "anywhere this column changes" without yet knowing which controller is doing it. The runtime exposes a set of static events for exactly this. Subscribe to them in `Program.Init` / `Main` for debug-only sessions. Do not ship subscriptions — they fire for every operation in the application.

| Event | When it fires | Use case |
|---|---|---|
| `ENV.Data.Entity.EntitySavingRow` | before any Update / Insert / Delete on any entity | "Who is writing to this entity?" |
| `ENV.PathDecoder.AfterDecode` | every time a logical-name path is decoded (FileDelete, FileOpen, etc.) | "Who is reading/writing this file?" |
| `ENV.Utilities.Profiler.OnStartContext` | before anything is written to the profiler — including SQL | "Break when this exact SQL runs." (profiler must be on) |
| `ENV.ControllerBase.OnProcessingCommand` | before any command is processed by any controller | "Where does this `Exit`/`OK`/custom command end up being handled?" |
| `ENV.ControllerBase.OnRaise` | every `Raise` of a command (button, code) | "Where is this `Raise(Exit)` coming from?" |
| `ENV.Advanced.HandlerCollectionWrapper.BeforeHandler` | just before a handler runs | Break here, then **F10** to step into the handler |
| `ENV.ControllerBase.BeforeExecute` / `AfterExecute` | controller (program/task) start/end | Filter to a controller type and break |
| `ReportSection.BeforeWrite` / `TextSection.BeforeWrite` / `TextSection.BeforeRead` / `TextTemplate.BeforeWrite` | I/O for printing / merge forms / text sections | "Who writes this report line?" |

### Example — break on every Insert across the app

```csdiff
namespace Northwind
{
    public class Program
    {
        [System.STAThread]
        public static void Main(string[] args)
        {
            try
            {
                Init(args);
+               ENV.Data.Entity.EntitySavingRow += (entity, arg) =>
+               {
+                   if (arg.Activity == Activities.Insert)
+                   {
+                       System.Diagnostics.Debug.WriteLine("Insert Into " + entity.EntityName);
+                   }
+               };
                ApplicationCore.Run();
```

### Example — break on a specific decoded path

```csdiff
Init(args);
+ENV.PathDecoder.AfterDecode += (source, result) =>
+{
+    if (result.ToLower().Contains(@"c:\temp"))
+    {
+        System.Diagnostics.Debugger.Break();
+    }
+};
ApplicationCore.Run();
ENV.UserSettings.FinalizeINI();
```

### Example — break on a specific SQL via the profiler

```csdiff
Init(args);
ENV.Utilities.Profiler.OnStartContext += e =>
{
+    if (e.Name.Contains(@"Select ProductID, UnitPrice
+From dbo.Products
+Where ProductID = @0
+
+Parameters:
+@0(Int32) = 11 (B)
+"))
+    {
+        System.Diagnostics.Debugger.Break();
+    }
+};
```

The profiler has to be switched on at runtime for `OnStartContext` to fire. See `performance.md` for how to start the profiler.

## Per-entity breakpoints — column-level and row-level

The above events cast a wide net. When you already know which entity to watch, use the entity / column hooks — they generate less noise.

### Override `OnSavingRow` for a single entity

`OnSavingRow` is called after the controller's own `OnSavingRow` and before the entity is saved to the database. It is a convenient debug hook because the row is fully populated and you can compare original vs current values via `column.OriginalValue` / `column.WasChanged`.

```csdiff
public class Orders : Entity
{
    public Orders() : base("dbo.Orders", "Orders", Northwind.Shared.DataSources.Northwind1)
    {
        Cached = false;
        InitializeIndexes();
    }
+   protected override void OnSavingRow(IEntityOnSavingRowEventArgs e)
+   {
+       if (e.Activity == Activities.Update && this.OrderDate.WasChanged)
+       {
+           System.Diagnostics.Debug.WriteLine(
+               "Order Date was Changed from:" + OrderDate.OriginalValue +
+               " to: " + OrderDate.Value);
+       }
+       base.OnSavingRow(e);
+   }
```

### Hook `ValueChanged` on a specific column

`ValueChanged` fires the moment the column changes in memory — long before any save. Use it to find the code that actually mutates the value, not the code that persists it.

```csdiff
public Orders() : base("dbo.Orders", "Orders", Northwind.Shared.DataSources.Northwind1)
{
    Cached = false;
    InitializeIndexes();
+   OrderDate.ValueChanged += e =>
+   {
+       System.Diagnostics.Debug.WriteLine(
+           "OrderDate was changed from " + e.PreviousValue + " to " + OrderDate.Value);
+   };
}
```

### Catch the row mutation in the controller, not the entity

If you know the controller but not the column, hook `RowChanging` in the controller's constructor. It fires on the first column change in the current row. Useful in large programs where you have lost track of which BindValue / handler last touched the row.

```csdiff
public ShowOrders()
{
    Title = "ShowOrders";
    InitializeDataViewAndUserFlow();
    InitializeHandlers();
+   RowChanging += () =>
+   {
+      MessageBox.Show("Row was changed");
+   };
}
```

## The `DebugHelper` class

Migrated solutions ship with a `Shared.DebugHelper` class (in the `Shared` folder, either a separate project or part of `Base`). It is an opt-in wrapper that consolidates the most useful framework events into one place with named methods, so you set breakpoints once and reuse them for every debug session.

Initialize it as the **last line** of `Program.Init`:

```csdiff
public static void Init(string[] args)
{
    System.Windows.Forms.Application.EnableVisualStyles();
    System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
    ENV.UserSettings.Version10Compatible = true;
    Text.StopProcessingFormatOnCharF = true;
    ENV.Data.DateColumn.GlobalDefault = new Date(1901, 1, 1);
    ENV.Commands.SetDefaultKeyboardMapping();
    ENV.Commands.SetVersion10CompatibleKeyMapping();
    ENV.Common.ApplicationTitle = "Northwind";
    ENV.UserSettings.FixedBackColorInNonFlatStyles = true;
    ENV.UserSettings.InitUserSettings("Northwind.ini", args);
+   Shared.DebugHelper.Init();
}
```

Then place breakpoints in the methods of `Shared.DebugHelper`:

| Method | Breaks on |
|---|---|
| `SectionRead()` | reading from an external file (text section / merge form) |
| `SectionWrite()` | writing to a file or printer |
| `ControllerExecute()` | a controller (program or task) starting execution |
| `Raise()` | any event raised by a button or code-level `Raise` |
| `ProcessingCommand()` | a controller about to process a command (call stack shows which controller) |
| `HandlerInvokes()` | just before a handler runs — **F11 twice** lands on the first line of the handler |

### Filter the wide nets by controller type or property

The methods are plain C# — add a guard `if`, place the breakpoint inside, and the debugger only stops when the predicate matches. Two common patterns:

```csdiff
static void ControllerExecute(ControllerBase controller)
{
+   if (controller is BusinessProcessBase)
+   { }   // breakpoint on this brace
}
```

Other useful controller categories: `AbstractUIController` (any UI), `FlowUIControllerBase` / `UIControllerBase` for narrower UI types.

```csdiff
static void ControllerExecute(ControllerBase controller)
{
+   var bp = ControllerBase.GetTask(controller) as Firefly.Box.BusinessProcess;
+   if (bp != null)
+   {
+       if (bp.Relations.Count > 0)
+       { }   // breakpoint here
+   }
}
```

## Anatomy of a Firefly error message

When the runtime catches an exception, it does not show .NET's stock message box. It shows a Firefly dialog with a **Details** button (and **Copy Details** to the clipboard). The details have a fixed structure — sections may or may not appear depending on the type of error. Knowing the section order makes triage 10x faster.

Below is a real error from inserting an explicit value into an identity column on `Products` (Northwind):

### 1. Heading

A single line that names the error. For SQL errors, this is the SQL Server error message verbatim plus the entity affected:

```text
Cannot insert explicit value for identity column in table 'Products' when IDENTITY_INSERT is set to OFF.
Entity: Products (dbo.Products), Northwind.Model.Products
```

The trailing line is added by the runtime (`Entity: <name> (<dbo.table>), <CLR type>`). It tells you the entity instance, the underlying table, and the C# type. Use it to jump straight to the model class.

### 2. SQL

If the failing operation involved a database command, the next section is the literal SQL. The runtime captures it from `IDbCommand.CommandText` and stores it on `e.Data["SQL"]` (see `ENV/Data/DataProvider/SQLClient.cs::ProcessException`). Inner exceptions are walked, so even if the SQL exception was wrapped, the SQL section still appears.

```text
Insert into dbo.Products
  (ProductID, ProductName, SupplierID, CategoryID, QuantityPerUnit, UnitPrice,
   UnitsInStock, UnitsOnOrder, ReorderLevel, Discontinued)
  values (1, ' ', 0, 0, ' ', 0, 0, 0, 0, 0)
```

In recent ENV versions the parameters are also emitted as `declare @0 ... = ...` lines, so the SQL is paste-runnable into SQL Server Management Studio without manually rebuilding parameter values. If you do not see those `declare` lines, the application is on an older ENV — see `Running-SQLs-with-parameters-in-Management-Studio.md` for the integration patch (touches `LogDatabaseWrapper.ParameterInfo` and `SQLClient.ProcessException`).

### 3. Callstack (full)

Every frame from the throw down to your code, including ENV and `Firefly.Box`. Useful for runtime-bug investigation, ignorable for application bugs.

```text
at ENV.Data.DataProvider.SQLDataProviderHelper.SQLRowsSource.Insert(...)
   in C:\temp\Dotnet\ENV\Data\DataProvider\SQLClient.cs:line 1549
at ENV.Data.DataProvider.DynamicSQLSupportingDataProvider.ActiveEntityMonitor.Insert(...)
   in C:\temp\Dotnet\ENV\Data\DataProvider\DynamicSQLSupportingDataProvider.cs:line 143
at WizardOfOz.Witch.DataAccess.QueryClass.QuerySource.InnerRow.NewRowStrategy.InsertCommand.Run()
at Firefly.Box.Data.MonitoredDatabaseRunnerClass.RunQuery(...)
```

### 4. Application Callstack

The list of programs / controllers that were called, in order. This is the **logical** stack, not the .NET stack. It mirrors what the user actually navigated through:

```text
Products
Main Program
```

If a user reports "I crashed somewhere in the orders section," this section tells you which `BusinessProcess` chain produced the crash without needing the full call stack.

### 5. Short Callstack

The most important section. The runtime filters out `ENV` and `Firefly.Box` frames and shows only application frames. With debug-mode compilation it also includes the file and line number, so you can jump straight to the offending source line:

```text
at Northwind.DevDemo.ShowProducts.Run() in C:\temp\Dotnet\Northwind\DevDemo\ShowProducts.cs:line 30
at Northwind.UI.ApplicationMdi.showProductsToolStripMenuItem_Click(Object sender, EventArgs e)
  in C:\temp\Dotnet\Northwind\UI\ApplicationMdi.cs:line 363
at Northwind.Application.Execute() in C:\temp\Dotnet\Northwind\Application.cs:line 89
at Northwind.Application.Run() in C:\temp\Dotnet\Northwind\Application.cs:line 60
at Northwind.Program.Main(String[] args) in C:\temp\Dotnet\Northwind\Program.cs:line 41
```

**Always read this section first.** The full call stack often has 30+ frames; the short call stack typically has 3–7 and points at your code.

### 6. Memory section

If `TrackMemory = 1` is set in the `[MAGIC_ENV]` section of the INI, the report ends with memory counters before and after a forced GC, plus machine memory totals. See *Investigating memory leaks* below.

### Log file

Setting `GeneralErrorLog = c:\temp\mgerror.log` in the INI mirrors every error report into a log file. Useful for production where the user dismisses the dialog before describing the problem.

## How Firefly wraps exceptions

`ENV.Data.DataProvider.SQLDataProviderHelper.ProcessException` (in `tmp/Dotnet/ENV/Data/DataProvider/SQLClient.cs`) is the canonical wrapping site. Roughly:

1. If the exception does **not** already have `e.Data["SQL"]`, attach the failing command text + parameters.
2. Ask the per-database client to translate the native exception (e.g., `SqlException`) into a `DatabaseErrorException` with a typed `DatabaseErrorType` (e.g., `DuplicateIndex`, `LockedRow`, `RowDoesNotExist`, `UnknownError`) and a `DatabaseErrorHandlingStrategy` (`Rollback`, `Retry`, `AbortAllTasks`).
3. Carry the `SQL` data over to the wrapper and throw the wrapper.

Implications when you read a stack trace or wrap a `try`/`catch`:

- **Inspect `InnerException`.** The original `SqlException` (with the SQL Server error number and state) is the inner exception of the `DatabaseErrorException`, which may itself be the inner exception of an `InUIException`. Walk the chain. The error report does this for you (see *Heading* + *Short Callstack* above), but a debugger break stops on the outermost wrapper.
- **Look at `e.Data["SQL"]`.** It contains the failing SQL with parameters declared. This is what the *SQL* section of the error report prints.
- **`InUIException`** wraps any unhandled exception that occurred while a UI controller was executing. The error renderer unwraps it before printing the heading.
- **`TargetInvocationException`** — if migrated code reflectively invokes a handler, the runtime may unwrap one layer of `TargetInvocationException` for you. Do the same when reading the stack manually.

The shape `DatabaseErrorException` ⇒ `Inner: SqlException` is by far the most common one you will read. Mentally, when you see `DatabaseErrorException`, ignore it and look at the inner type.

## Common error patterns

### `DatabaseErrorException` with `DatabaseErrorType.LockedRow`

A row another user (or another transaction in the same process) is holding a lock on. Comes from `RowLocking = OnRowLoading`. If the BusinessProcess is read-only, set `RowLocking = LockingStrategy.None` and the exception goes away — see `performance.md`.

### `DatabaseErrorException` with `DatabaseErrorType.DuplicateIndex`

The original SQL Server message (in the inner exception) names the index. Most often this is migrated logic re-inserting a row with the same primary key — check the `OnSavingRow` flow and whether the row was meant to be `Update` instead of `Insert`.

### `Cannot insert explicit value for identity column ... IDENTITY_INSERT is set to OFF`

The model assigned a value to an identity column. In Firefly, this is usually because the migrated controller did not mark the column with `Identity = true` on the C# side, or set the `ProductID = 0` default to `0` instead of allowing the database to fill it. Look at the entity model.

### `FlowAbortException` in the debugger but no message in the UI

Either you turned off the *Disable the debugger break* item above, or a `catch (Exception)` block is swallowing it. See `common-pitfalls.md` → `FlowAbortException`.

### `SEHException` / `Abstract factory failed to load class 'xxx'`

Almost always a `\\server\share` deployment problem or a Smart-Client transmission error, not an application bug. See `common-pitfalls.md` → `SEHException`.

### Exception during a handler that doesn't show a UI message

If `Application.SetUnhandledExceptionMode` swallows exceptions in non-handled paths, or if a custom wrapper catches without re-throwing, you will see `OnSavingRow` finish "successfully" with `Message.ShowError` having displayed. The fix is the same as the swallowed-`FlowAbortException` fix: either let the exception bubble or `catch (FlowAbortException) { throw; }` first. See `common-pitfalls.md`.

## Useful debug techniques

### View memory tables in the watch window

Memory tables are not on disk, so SSMS will not help. While stopped at a breakpoint:

1. Open **Watch** in Visual Studio.
2. Add `Shared.DataSources.Memory` as the expression.
3. Expand the value. The `DataSet` field has a magnifying-glass icon — click it.
4. The `DataSet` viewer opens with the first memory table; pick others from the combo.

### Run a captured SQL in SQL Server Management Studio

When the SQL captured in the *SQL* section of an error report (or the profiler) includes `declare @0 (Int32) = 11` style preambles, copy the whole block (declares + statement) and paste into SSMS. The bound parameters are reproduced verbatim. For older ENV versions, see *Running SQLs with parameters in Management Studio* — the per-parameter `declare`-emitting code that needs to be patched into `LogDatabaseWrapper.ParameterInfo` and `SQLClient.ProcessException`.

### Capture web service traffic with Fiddler

Add to the INI under `[MAGIC_ENV]`:

```ini
HTTPProxyAddress = 127.0.0.1:8888
```

Make Fiddler listen on the same port (Tools → Options → Connections). All `WebClient` / `HttpClient` traffic from the migrated runtime now routes through Fiddler.

### Generate test data inline

Right-click any entity in the in-app entity list → **Generate random data** → pick rules per column (random number in range, names, addresses, value-from-list, dates between two values). Settings persist per user. To reference existing rows of another entity, generate that entity first, export its IDs to Excel, then in the dependent entity choose **values from list** and paste with **F6**. Source for this tool lives in `ENV.Utilities` if you want to extend it.

## Investigating memory leaks

A "memory leak" in a migrated app is almost always a controller that does not get released. Reproducing it is the hard part — solving it once reproduced is usually a few minutes.

### Step 1 — confirm a leak (not just GC behavior)

A single rise after running a screen and not seeing memory drop on close is **not a leak**. .NET garbage collection is non-deterministic; controllers can stay in memory because:

- A `Cached<>` reference is keeping them alive (intentional).
- The runtime keeps the last running controller in memory for follow-up calls.
- The GC has not run yet.

A real leak shows a **monotonic** rise across **many** repetitions of the same operation, eventually leading to large growth (hundreds of MB).

### Step 2 — turn on `TrackMemory`

In the INI: `TrackMemory = 1`. Now any error report — and the developer-tools "current call stack" view — includes:

- Memory usage before and after a forced GC (`.Net Memory`, `WorkingSet`, `PeakWorkingSet`, `PrivateMemorySize`, `VirtualMemorySize`, `Handles`).
- A list of currently-live controllers with their instance counts.

Have the user (or yourself) reproduce the steps that cause growth. Open the developer-tools call stack. The list of live controllers with counts > 1 is the candidate set.

```text
Memory Usage:
  Before GC Collect:
.Net Memory: 5
WorkingSet: 43
PeakWorkingSet: 44
PrivateMemorySize: 31
VirtualMemorySize: 277
Handles: 309
  After GC Collect:
.Net Memory: 1
...
```

### Step 3 — narrow the reproduction

Pick the controller with the highest count. Restart the app. Run only the path that touches it. Each repetition should add one instance. If it does, you have a 3-line bug report: "open X, exit, repeat 10 times — `ShowOrderTotals` count goes from 1 to 10."

The `TrackMemory` flag effectively replaces the older Visual Studio Diagnostic Tools / .NET Memory Profiler / NMP Core / DMP file techniques for the common cases. Reach for those only when `TrackMemory` does not point at a specific controller — typically when the leaked object is something other than a `Controller` (e.g., an event handler chain, a static collection of strings).

### Step 4 — fix

The fix is almost always one of:

- A `static` collection somewhere that the controller's constructor (or an event handler in it) appends to.
- An event subscription that is never unsubscribed (`SomeStatic.Event += ...` in a constructor with no matching `-=`).
- A `Cached<>` declared at higher scope than intended.

Remove the static reference / unsubscribe / move the cache to a tighter scope, retest with the same reproduction. If the count stops rising, you are done.

### Older / specialized memory techniques

Reach for these when `TrackMemory` is insufficient:

- **Memory monitor** (in `ENV.Utilities`) — adds a chart of `.Net Memory`, `WorkingSet`, `PrivateMemorySize`, `Handles` to the developer-tools menu. Useful for live monitoring while exercising the app, before any error has been thrown.
- **Visual Studio Diagnostic Tools** (Enterprise SKU) — `Tools → Options → Debugging → General → Enable Diagnostic Tools while debugging`. Take snapshots, then compare to see the delta in object counts. Filter by `Northwind` (or your namespace) to see only application objects.
- **DMP file from Task Manager** — right-click the process → **Create dump file**. Open the `.dmp` in Visual Studio (`File → Open → File`) and choose **Debug Managed Memory**. Works even if the customer site has no Visual Studio.
- **NMP Core** (`.NET Memory Profiler` standalone, ~6 MB) — attach to the running PID, take snapshots, save the session, ship the file back. No Visual Studio needed at the customer site.

All four are last-resort tools; `TrackMemory` finds the leak in 80%+ of cases.
