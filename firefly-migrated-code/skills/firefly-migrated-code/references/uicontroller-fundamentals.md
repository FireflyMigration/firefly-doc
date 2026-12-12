# UIController Fundamentals

## When to read this

Read this when you are first opening a Firefly-migrated solution and need to recognize what a `UIController` is, where it lives in the project structure, and how it runs. This is the foundation other UIController references build on (data binding, properties/events, FlowUIController, handlers). If you need to understand how a Magic uniPaaS Online Program maps to a C# class, or which method on a controller you should override to add logic, start here.

## Mental model

A `UIController` in migrated code is **the C# equivalent of a Magic uniPaaS Online program** — that is, a program with a screen that the user interacts with. The Magic Program's *task* settings, *data view* (tables, links, sort, range), *form*, *control logic*, and *handlers* are split across several artifacts on the C# side:

| Magic concept | C# location |
|---|---|
| Online program (with a screen) | `UIController` class (inherits `UIControllerBase`) |
| Batch program / no screen | `BusinessProcess` class (inherits `BusinessProcessBase`) |
| Program with subtasks driving the user flow | `FlowUIController` (inherits `FlowUIControllerBase`) |
| Main Source / Main Table | `From = MyTable;` |
| Linked tables | `Relations.Add(...)` |
| Range | `Where.Add(...)` |
| Sort / Index | `OrderBy = ...` or `OrderBy.Add(...)` |
| Column section (variables visible to UI/flow) | `Columns.Add(...)` |
| Form | A separate `View` class (a WinForms `Form`) created next to the controller |
| Record/Task prefix & suffix, control verification | `OnLoad`, `OnStart`, `OnEnd`, `OnEnterRow`, `OnLeaveRow`, `OnSavingRow`, `OnUnLoad` overrides |
| Event / Action handler | `Handlers.Add(...)` registration |

The controller class is the "code-behind logic" of the program. The `View` class (a WinForms `Form`) is the visual design. They are paired: the controller creates and owns the view via the `View = () => new Views.XxxView(this);` line in `OnLoad`.

## Where UIControllers live in the solution

A migrated solution is split into several projects (described in [Welcome to Visual Studio](../../../10-Developer-Guide/10-Welcome-to-Visual-Studio-and-the-Migrated-Application/index.md)). Typical layout:

- `ENV` project — generic source common to all migrated applications. References `Firefly.Box.dll`. Do not modify.
- `[Solution name]Base` — the migrated tables (`Models` namespace), migrated user-defined types (`Types` namespace), and shared base classes (`UIControllerBase`, `FlowUIControllerBase`, `BusinessProcessBase`, `Application`).
- `[Solution name].[ModuleName]` — domain modules. Each holds the controllers and their `Views` folder. In the Northwind sample: `Northwind.Customers`, `Northwind.Orders`, `Northwind.Products`.
- `[Solution name]Interfaces` — interfaces a controller implements (e.g. `IShowCustomers`) so other modules can call it without referencing the implementing project directly.
- `[Solution name]` (startup project, **bold** in Solution Explorer) — `.ini` config, `Views` folder with the menus, `ApplicationCore`, `ApplicationPrograms` (program list), `ApplicationEntities` (table list), and `Program.cs` (entry point — sets globals, loads ini, runs the application).

Always run `BuildDebug.bat` once before opening the solution; otherwise the column wizard and toolbox setup will not see the migrated controls.

## Inheritance chain

A migrated UIController inherits through two layers:

```csharp
// In <Solution>Base/UIControllerBase.cs (Northwind sample)
namespace Northwind
{
    public abstract class UIControllerBase : ENV.UIControllerBase
    {
        public readonly Application Application = Northwind.Application.Instance;
        public UIControllerBase()
        {
            setApplication(Application);
        }
    }
}
```

The solution-local `UIControllerBase` adds the application-wide `Application` instance. Migrated programs then inherit from this local base, not directly from `ENV.UIControllerBase`. The same pattern exists for `FlowUIControllerBase` and `BusinessProcessBase`.

## Class shape — minimum

The simplest migrated UIController, with a screen but no data, looks like this:

```csharp
using Firefly.Box;
using ENV;
using ENV.Data;

namespace Northwind.Training.SimpleScreen
{
    public class ShowOrders : UIControllerBase
    {
        public ShowOrders()
        {
            // constructor: build the controller (tables, columns, range, sort, relations)
        }

        public void Run()
        {
            Execute();
        }

        protected override void OnLoad()
        {
            View = () => new Views.ShowOrdersView(this);
        }
    }
}
```

`Run()` is the public entry point. It calls the inherited `Execute()` which actually starts the lifecycle. `OnLoad` is overridden to assign the `View` factory.

## Class shape — typical migrated controller

A real migrated controller (Northwind `ShowCustomers`, `Northwind.Customers/ShowCustomers.cs`):

```csharp
public class ShowCustomers : UIControllerBase, IShowCustomers
{
    #region Models
    internal readonly Models.Customers Customers = new Models.Customers { AllowRowLocking = true };
    #endregion
    #region Parameters
    readonly Types.CustomerID pi_CustomerID = new Types.CustomerID("pi.Customer ID");
    #endregion

    public ShowCustomers()
    {
        Title = "Show Customers";
        InitializeDataView();
    }

    void InitializeDataView()
    {
        From = Customers;
        OrderBy = Customers.SortByPK_Customers;
        Columns.Add(pi_CustomerID);
        Columns.Add(Customers.CustomerID);
        Columns.Add(Customers.CompanyName);
        // ...
        MarkParameterColumns(pi_CustomerID);
    }

    public void Run(TextParameter ppi_CustomerID = null)
    {
        BindParameter(pi_CustomerID, ppi_CustomerID);
        Execute();
    }

    protected override void OnLoad()
    {
        RowLocking = LockingStrategy.OnRowSaving;
        TransactionScope = TransactionScopes.SaveToDatabase;
        BindAllowInsert(() => Customers.City != "Madrid");
        SwitchToInsertWhenNoRows = true;
        AllowExportData = true;
        AllowSelect = true;
        View = () => new Views.ShowCustomersView(this);
    }

    protected override void OnSavingRow()
    {
        if (u.KBGet(1) == Command.Select)
            pi_CustomerID.Value = Customers.CustomerID;
    }
}
```

Recurring shape:
- `#region Models` — table fields (`Models.X`). `internal readonly` if used by the View, `readonly` if private.
- `#region Parameters` / `#region Columns` — parameter and virtual columns the program holds.
- `#region CustomCommands` — `CustomCommand` instances for handlers (see uicontroller-properties-events).
- Constructor: sets `Title`, calls `InitializeDataView()` and (if needed) `InitializeHandlers()`.
- `InitializeDataView()` configures `From`, `OrderBy`, `Where`, `Relations`, and `Columns.Add(...)` calls — this is the *Data View* and *Column Section* from Magic, expressed as code that runs once.
- `Run(...)` — public entry. Receives parameters, binds them with `BindParameter`, then `Execute()`.
- `OnLoad`, `OnSavingRow`, etc. — lifecycle overrides.

The `IShowCustomers` interface (in `<Solution>Interfaces`) declares the `Run` signature, allowing other modules to call this program without a project reference.

## The View

When you add a UIController via the Visual Studio template, **two classes** are generated: the controller (logic) and a sibling View (a WinForms `Form` subclass) under the `Views` folder. The view's namespace ends in `.Views`. It receives the controller as a constructor parameter and stores it. Designer-generated code lives in a `*.Designer.cs` partial. The grid, controls, and column wizard work against the controller fields — which is why those fields must be `public` or `internal` and why you must build the project before opening the designer.

In the controller, the view is wired via:

```csharp
protected override void OnLoad()
{
    View = () => new Views.ShowOrdersView(this);
}
```

The lambda is a factory — the framework calls it when it needs to construct the view. `this` (the controller) is passed in.

## Lifecycle

Two things happen when a caller writes `new ShowOrders().Run();`:

1. **Construction** — `new ShowOrders()` runs the **constructor**. The constructor builds the controller's static configuration: `From`, `Relations`, `Where`, `OrderBy`, `Columns`, `Title`, custom commands, handlers list. This is the place to *describe* the program; it is not yet running. The `Constructor` is roughly the moment a Magic task is opened in Studio — definitions are loaded but nothing is executing.
2. **Run** — `.Run()` calls the inherited `Execute()`. Execute starts the lifecycle. From this point, the framework drives the controller through these callbacks (in order):

| Method (override) | Magic equivalent | When it runs |
|---|---|---|
| `OnLoad` | (settings applied at task start) | Once, before the data is fetched. Set view, locking strategy, transaction scope, allow-update/insert/delete, etc. — anything that belongs to *this run* of the program. |
| `OnStart` | Task Prefix | Once, after `OnLoad`, before the first row is fetched. |
| `OnEnterRow` | Record Prefix | Each time the cursor enters a row. |
| `OnLeaveRow` | Record Suffix | Each time the cursor leaves a row. |
| `OnSavingRow` | Record Suffix (only for changed rows) | Only when the row is dirty and is about to be saved to the database. Where input validation and post-row computation typically go. |
| `OnEnd` | Task Suffix | Once, when the controller is finishing — after the last `OnLeaveRow`. |
| `OnUnLoad` | (final teardown) | Last. The controller is being disposed. |

`OnEnterRow` / `OnLeaveRow` fire as the user navigates the grid. Editing a value and moving off the row produces the sequence `OnLeaveRow` -> `OnSavingRow` -> `OnEnterRow` (next row). Closing the controller produces `OnLeaveRow` -> `OnEnd` -> `OnUnLoad`, then control returns from `Execute()`.

You can prove this lifecycle with `System.Diagnostics.Debug.WriteLine` in each override and watch the **Output** window (`Debug -> Windows -> Output`) while you operate the screen.

## How the framework instantiates and runs a controller

A controller is invoked from a menu callback, from `Program.cs`, or from another controller. The standard call is:

```csharp
private void ApplicationMdi_Load(object sender, EventArgs e)
{
    new Training.SimpleScreen.ShowOrders().Run();
}
```

Three things to notice:

1. `new ...()` — runs the constructor; controller is now built but inert.
2. `.Run()` — runs the user-defined entry method, which calls `Execute()`. `Execute()` is the framework method that drives the lifecycle.
3. `Run()` returns when `Execute()` returns, i.e. when the user has closed the screen and `OnUnLoad` has fired. Code after `Run()` is post-controller logic.

When a controller wants to call another controller in a *different* module, it goes through the interface and `Create<>` so it doesn't need a hard project reference (see `ShowOrders` invoking `IShowCustomers`):

```csharp
Create<Customers.IShowCustomers>().Run(Orders.CustomerID);
```

The factory resolves the interface to the concrete class registered in the `Application`.

## Magic -> C# correspondence callouts

- **Online program** = `UIController` class. **Batch program** = `BusinessProcess`. **Subtasks driving flow** = nested classes inside a `FlowUIController`.
- **Main Source / Main Table**: `From = Orders;` in the constructor. The model field (`public readonly Models.Orders Orders = new Models.Orders();`) is the migrated table reference.
- **Range** (Magic): `Where.Add(...)`. Multiple `Where.Add` calls are AND'd. Use `.Or(...)` inside a single condition for OR. Examples:
  ```csharp
  Where.Add(Orders.ShipCity.IsEqualTo("London"));
  Where.Add(Orders.ShipName.IsDifferentFrom(""));
  Where.Add(Orders.ShipCity.IsEqualTo("London").Or(
      Orders.ShipCity.IsEqualTo("Madrid")));
  ```
- **Sort / Index**: either `OrderBy.Add(column[, SortDirection.Descending])` or use a migrated index `OrderBy = Orders.SortByPK_Orders;`. Index names are prefixed `SortBy`. To reverse a relation's sort: `Relations[Shippers].OrderBy.Reversed = true;`.
- **Link**: `Relations.Add(target, RelationType.Find, target.Key.IsEqualTo(parent.Fk));`. `RelationType.Find` is the default and may be omitted. Check whether a row was found with `Relations[target].RowFound`.
- **Column Section / virtual columns / parameters**: `Columns.Add(...)`. Parameter columns flow in via `BindParameter` in `Run`. Order matters because the View references columns by position too.
- **Control verification / Record-Suffix validation**: `OnSavingRow` override. Show errors with `ENV.Message.ShowError("...")`, which both displays the message and throws a `Firefly.Box.Advanced.FlowAbortException` so the row is not saved. There is also `Message.ShowWarning`, `ShowErrorInStatusBar`, `ShowWarningInStatusBar`.
- **Built-in Magic functions**: available via the `u` member (an `ENV.UserMethods` instance reachable from any base class). Example: `u.Year(Orders.OrderDate)`, `u.KBGet(1)`, `u.Level(1)`. `u`'s source code is shipped — you can step into it to see how Magic builtins are implemented.

## Reading order of a migrated controller

When inspecting a migrated UIController for the first time:

1. Class declaration line — find the base class. `UIControllerBase` = online with a screen; `FlowUIControllerBase` = drives subtasks; `BusinessProcessBase` = no screen.
2. The `#region Models` block — these are the tables the program touches.
3. Constructor and any `Initialize*()` it calls — this is the data view (Magic's *Data view tab*) and the static handler list.
4. `Run` — what parameters does the program take?
5. `OnLoad` — runtime settings: locking, transaction scope, view assignment, `Allow*` flags, `Activity`.
6. The other lifecycle overrides (`OnStart`, `OnEnterRow`, `OnLeaveRow`, `OnSavingRow`, `OnEnd`) — per-row and per-task logic. Magic's record/task prefix/suffix lives here.
7. `InitializeHandlers()` if present — keyboard and custom-command handlers.

Once you can map those seven points to the original Magic Online program, you have oriented. Other references (uicontroller-data, uicontroller-properties-events, flowuicontroller, handlers) drill into each piece.

## Debugging a live controller

Use the Watch window during a debugging session to inspect a running controller's state. Useful expressions:

- `From` — current main entity
- `Where` — active filter conditions
- `OrderBy` — active sort
- `Relations` — relations and their `RowFound`/current row state
- `Columns` — virtual columns and their values
- `AllowUpdate`, `AllowInsert`, `AllowDelete` — runtime permissions

Uncheck **Show External Code** in the Call Stack window to hide framework frames and reduce "Symbol file not loaded" noise while stepping.
