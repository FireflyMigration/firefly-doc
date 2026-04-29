# FlowUIController

## When to read this

Read this when you encounter a class that inherits from `FlowUIControllerBase` (directly or via an app-level base such as `Northwind.FlowUIControllerBase`), or when you see calls to `Flow.Add(...)`, `Flow.StartBlock(...)`, `Flow.EndBlock()`, `Flow.StartBlockElse(...)`, or `Columns.Add(...)` interleaved with `Flow.*` calls inside a constructor. `FlowUIController` is the migrated equivalent of a Magic uniPaaS Online Task whose Record Main / Task flow drives column-by-column logic and child task/program calls. The flow lives in the **constructor** as a sequence of `Columns.Add` and `Flow.Add` lines, and that order is what runs at runtime — both for tab navigation and for executing the inline logic between columns. Pair this reference with `uicontroller-fundamentals` (for the `From`, `Relations`, `OnLoad`, `View` plumbing common to all controllers) and with `cached-and-keepviewvisible` (for how `Flow.Add<TController>` invokes child controllers and what `Cached<>` means there).

## What FlowUIController is

In a plain `UIControllerBase`, the tab order of fields on the screen is decided by the View — by the order of controls placed on the form. In a `FlowUIControllerBase`, that arrangement is inverted: the **`Columns` collection** in the controller's constructor decides the tab order, and the View's job is just to bind controls to those columns. Reordering the visual fields in the View does not change the navigation order; reordering `Columns.Add(...)` calls does.

This mirrors a Magic uniPaaS Online Task: in Magic, the Task's column list and its Task flow determined the order of work, and form-control positioning was cosmetic. The migrator preserves that contract by inheriting from `FlowUIControllerBase` instead of `UIControllerBase`. The two-line difference is the migration "shape":

```csdiff
+using Firefly.Box.Flow;
namespace Northwind.Exercise
{
+    public class ShowOrderDemoFlowUIController : FlowUIControllerBase
    {

        public readonly Models.Orders Orders = new Models.Orders();
        public ShowOrderDemoFlowUIController()
        {
            From = Orders;
+           Columns.Add(Orders.OrderID);
+           Columns.Add(Orders.CustomerID);
+           Columns.Add(Orders.EmployeeID);
+           Columns.Add(Orders.OrderDate);
+           Columns.Add(Orders.RequiredDate);
        }
   }
}
```

The only structural change relative to a plain UIController is the base class swap and the explicit `Columns.Add(...)` calls. Everything else — `From`, `OnLoad`, `View`, `Run() => Execute()` — is the same.

The runtime base class is `ENV.FlowUIControllerBase`, which itself inherits from `AbstractUIController` (the same hierarchy that `UIControllerBase` lives in). Migrated apps usually expose an intermediate `Northwind.FlowUIControllerBase : ENV.FlowUIControllerBase` so every flow controller in the app gets the same `Application` instance:

```csharp
namespace Northwind
{
    public abstract class FlowUIControllerBase : ENV.FlowUIControllerBase
    {
        public readonly Application Application = Northwind.Application.Instance;
        public FlowUIControllerBase() { setApplication(Application); }
    }
}
```

So when you read a migrated class, the base may be `FlowUIControllerBase` (resolved to `Northwind.FlowUIControllerBase`) rather than `ENV.FlowUIControllerBase` directly. They behave the same for purposes of `Flow` and `Columns`.

## The `Flow` object

`Flow` is a property on `FlowUIControllerBase` of type `FlowUIControllerBase.UserFlow`. It is the C# surface for the migrated Task flow. You call its methods between `Columns.Add(...)` calls in the constructor, and the **textual order of those calls** is the runtime order of the flow. Method-name mapping:

- `Flow.Add(...)` — append a single step to the flow.
- `Flow.StartBlock(...)` / `Flow.EndBlock()` — group a series of `Flow.Add` steps so they share a flow mode, condition, or direction.
- `Flow.StartBlockElse(...)` — open the else branch of a conditional `StartBlock`.
- `Flow.Add<TController>(...)` and `Flow.AddCallByIndex(...)` / `Flow.AddCallByPublicName(...)` — invoke a cached child task/program. (See `cached-and-keepviewvisible`.)

There is no `Flow.Remove` or runtime mutation API in the migrated code: the flow is built once, in the constructor, and is fixed for the lifetime of the controller.

## `Columns.Add` and the tab order

Tab order in a `FlowUIController` is the order of `Columns.Add(...)` calls. If a View places `OrderID` visually before `CustomerID` but the constructor adds `Orders.CustomerID` first, the user tabs through `CustomerID` first. To "fix the tab order," you reorder the `Columns.Add` lines in the constructor — not the controls in the View.

`Columns.Add(...)` returns the column it added, so migrated code chains binding setup off it:

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.OrderID).BindValue(() => Orders_.OrderID + 1);
Columns.Add(Order_Details.OrderID).Caption = "lnkLastOrderID";
```

The same column may appear in `Columns` more than once if the migrated Magic task referenced it more than once in its column list — each `Columns.Add` is a discrete flow position, not a deduplicated registration.

Columns also include "virtual" columns — locally declared `Types.Amount` / `NumberColumn` / etc. fields — that exist only inside the controller and do not come from a `From` model. In `Northwind.Orders.ShowOrders`, `v_Total` and `v_TotalInTheLastWarning` are added to the columns list alongside model columns, exactly as Magic's "virtual variables" would have been.

## `Flow.Add` semantics

`Flow.Add(action)` accepts an `Action` (a `void` method with no parameters). The most common form passed by migrated code is a lambda:

```csdiff
    Columns.Add(Orders.OrderID);
    Columns.Add(Orders.CustomerID);
+   Flow.Add(() => Message.ShowWarning("Hello"));
    Columns.Add(Orders.EmployeeID);
    Columns.Add(Orders.OrderDate);
    Columns.Add(Orders.RequiredDate);
```

The lambda runs **whenever execution crosses that point in the flow** — that is, whenever the user moves between the column above the `Flow.Add` line and the column below it, in either direction. Crossing happens on tab forward, on shift-tab backward, on clicking past it, and also when the row is being saved (a changed row is replayed through the flow before save). You do not need to be parked on a specific neighboring column for it to fire; jumping over it via mouse click still triggers it as the controller walks the flow to reach the click target.

This is why the placement of `Flow.Add` between specific `Columns.Add` calls matters: it is anchored to that gap.

### Conditions

The second positional parameter is a condition (`Func<bool>`):

```csdiff
    Flow.Add(() => Message.ShowWarning("Customer ID has A in it")
+        ,() => Orders.CustomerID.Value.Contains("A"));
```

The condition is evaluated each time the flow reaches that step; only when it returns `true` does the action run. A common pattern for validation is to combine `ShowError` (which throws `FlowAbortException` to block forward progress and the row save) with a condition:

```csdiff
+   Flow.Add(() => Message.ShowError("Customer ID has A in it")
        ,() => Orders.CustomerID.Value.Contains("A"));
```

Or the Northwind pattern from `ShowOrders`:

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Flow.Add(() => Message.ShowError("Please enter a valid Required Date"), () => Orders.OrderDate <= new Date(1990, 1, 1));
```

`Message.ShowError` aborts the flow, so the user cannot leave the column or save the row until the data is fixed. `Message.ShowWarning` does not abort.

### Direction

The flow can run forward or backward. Pass a `Direction` (from `Firefly.Box.Flow`) to scope a step:

```csdiff
    Flow.Add(() => Message.ShowError("Hello")
+        , Direction.Forward);
```

`Direction.Forward` runs only on tab-forward, `Direction.Backward` only on shift-tab backward, `Direction.Any` (the default) on both.

### FlowMode

`FlowMode` controls **which kind of navigation** triggers the step:

- `FlowMode.Tab` — only when the user tabs through this gap.
- `FlowMode.Skip` — only when the user skips this gap (clicks past it; leaving a changed row is also considered a skip).
- `FlowMode.TabSkip` — both (the default).
- `FlowMode.ExpandBefore` — see below.
- `FlowMode.ExpandAfter` — see below.

```csdiff
    Flow.Add(() => Message.ShowError("Hello")
+        , FlowMode.Tab);
```

### ExpandBefore / ExpandAfter

`ExpandBefore` and `ExpandAfter` bind a flow step to the **Expand event** of a neighboring column rather than to ordinary tab/skip navigation. They are extremely common in code migrated from older Magic versions (v9, v8, v7), so expect to see them in any non-trivial migrated controller.

- `FlowMode.ExpandAfter` binds the step to the column **immediately above** the `Flow.Add` line in the constructor — the column the user must be parked on. When that column is parked and the user raises Expand (F5, double-click, or a `Zoom` button on the form), the step runs and then control moves to the next column.
- `FlowMode.ExpandBefore` binds the step to the column **immediately below** the `Flow.Add` line. When that column is parked and the user raises Expand, the step runs and control returns to where it was.

```csdiff
    Columns.Add(Orders.OrderID);
    Columns.Add(Orders.CustomerID);
    Flow.Add(() => Message.ShowError("Hello")
+        , FlowMode.ExpandBefore);
    Columns.Add(Orders.EmployeeID);
    Columns.Add(Orders.OrderDate);
    Columns.Add(Orders.RequiredDate);
```

In that snippet the F5/zoom on `EmployeeID` runs the message. This is how migrated code wires up:

- "Code columns" with a selection helper (e.g. F5 on a `CustomerID` field opens a Customers picker).
- Buttons on the form whose `Click` raises the Expand event of the underlying column — the actual logic lives in a `Flow.Add(..., FlowMode.ExpandBefore)` next to that column.
- TabControls — switching tab raises Expand on the bound column and the corresponding `ExpandBefore`/`ExpandAfter` flow step runs.

`ShowOrders` uses `ExpandBefore` to launch a child program from `CustomerID`:

```csharp
Flow.Add<Customers.IShowCustomers>(c => c.Run(Orders.CustomerID), FlowMode.ExpandBefore);
Columns.Add(Orders.CustomerID);
```

Pressing F5 on `CustomerID` calls the cached `IShowCustomers` controller's `Run`, passing the current `Orders.CustomerID`.

## `Flow.StartBlock` semantics

A block groups several `Flow.Add` calls so they share one set of modifiers. Migrated code uses blocks for two reasons:

1. **Multiple sequential actions bound to one Expand event.** A single `Flow.Add(..., FlowMode.ExpandBefore)` binds to a column. If you need two or more actions to all fire on that one Expand, you cannot just write two `Flow.Add(..., FlowMode.ExpandBefore)` lines back-to-back — only the one immediately adjacent to the column binds. This is why you see blocks instead.
2. **Conditional groups (with else)** — Magic flows often had if/else around groups of operations; `StartBlock(condition)` + `StartBlockElse()` + `EndBlock()` is the migrator's translation.

### Block modes

`StartBlock` overloads accept `FlowMode`, `Direction`, `Func<bool>` condition — alone or in combinations — and `EndBlock()` closes the block:

```csdiff
    Columns.Add(Orders.OrderID);
    Columns.Add(Orders.CustomerID);
+   Flow.StartBlock(FlowMode.ExpandBefore);
+   {
        Flow.Add(() => Message.ShowWarning("Hello"));
        Flow.Add(() => Message.ShowWarning("World"));
+   }
+   Flow.EndBlock();
    Columns.Add(Orders.EmployeeID);
    Columns.Add(Orders.OrderDate);
    Columns.Add(Orders.RequiredDate);
```

The curly braces are pure C# scope — they have no runtime meaning to the flow — but migrated code uses them as visual indentation around the block contents. Both inner `Flow.Add` calls now run together when `EmployeeID` raises Expand.

### Conditional blocks with else

`StartBlock(condition)` runs the inner steps only when the condition is true. `StartBlockElse()` opens the else branch:

```csharp
Flow.StartBlock(() => Products.UnitsInStock > 0 && Products.UnitsOnOrder > 0);
{
    Flow.Add(() => MessageBox.Show("Right now at the " + GetPartOfDay()));
    Flow.Add(() => MessageBox.Show("you have total value of " + GetTotalUnits()));
}
Flow.StartBlockElse();
{
    Flow.Add(() => MessageBox.Show("There is an error in calculation"));
}
Flow.EndBlock();
```

`StartBlockElse` does not take its own condition in this form — it inherits the negation of the parent block's condition. There is also a `StartBlockElse(Func<bool> condition)` overload for else-if chains.

## Child controller composition: hosting Tasks inside the flow

A `FlowUIController` orchestrates child Tasks/Programs through `Flow.Add<TController>` overloads. These look the same as plain `Flow.Add` in the constructor but accept a generic type parameter naming the child controller and an `Action<TController>` that calls the child's entry point:

```csharp
Flow.Add<Customers.IShowCustomers>(c => c.Run(Orders.CustomerID), FlowMode.ExpandBefore);
// ...
Flow.Add<Details>(c => c.Run(), FlowMode.Tab, Direction.Forward);
```

Two separate things are happening here:

- The child controller (`Customers.IShowCustomers`, `Details`) is **looked up via the cached controller manager** rather than `new`'d each time. The first call instantiates it; subsequent calls reuse the same instance for the lifetime of the parent controller. This is identical behavior to `Cached<TController>()` used elsewhere in `ShowOrders` (`Cached<Totals>().Run()` in `OnEnterRow`). See `cached-and-keepviewvisible` for the lifecycle rules — particularly that a child controller's view is created once and `KeepViewVisibleAfterExit` keeps it visible across re-runs.
- The `Action<TController>` you supply is what the parent runs **at this flow position** — typically `c.Run(...)` with arguments derived from the parent's columns. The child's own task flow (its own `Columns` and `Flow` if it is itself a `FlowUIController`, or its main loop if it is a `BusinessProcessBase`) executes in full before the parent's flow continues.

`AddCallByIndex` and `AddCallByPublicName` overloads exist for cases where the migrator could not bind to a static type — e.g., calls into another application or dynamic program-by-index dispatch from a Magic table.

The composition shape mirrors a Magic Online Task that contained Call Online / Call Batch operations between its column moves: the parent task drives, and at specific points in its flow it hands control to a child task.

### Where child controllers fit relative to the parent

Three locations in a migrated `FlowUIController` invoke children, and they are not interchangeable:

- `OnEnterRow` / `OnLeaveRow` / `OnLoad` overrides — typically run cached children for record-scoped side effects: `Cached<Totals>().Run();`.
- `Flow.Add<TController>(...)` in the constructor — runs children as part of the column flow itself, with a `FlowMode`, `Direction`, and condition.
- `Handlers.Add(...)` for custom commands (e.g., `Print`, `ExpandCust`) — runs children when a command is invoked from the UI.

When reading migrated code, expect the heavy orchestration to live in the constructor's `Flow` block and the `OnEnterRow`/`OnLeaveRow` overrides; `Handlers.Add` is for user-initiated actions.

## Gotchas

### Flow code at the wrong scope runs at construction time

`Columns.Add(...)` and `Flow.Add(...)` calls run when the constructor runs — but the `Action` passed to `Flow.Add` is a delayed lambda, so its body runs later (when the flow crosses that point). It is easy to write code that looks similar but is not delayed:

```csharp
Columns.Add(Products.ProductID);
MessageBox.Show("This runs immediately, not at flow time"); // bug
Columns.Add(Products.ProductName);
```

That `MessageBox.Show` runs once, when the controller is being built, not when the user tabs from `ProductID` to `ProductName`. To run it at flow time, wrap in `Flow.Add`:

```csharp
Columns.Add(Products.ProductID);
Flow.Add(() => MessageBox.Show("Category name is " + Categories.CategoryName));
Columns.Add(Products.ProductName);
```

This is the most common subtle bug introduced when modifying a migrated FlowUIController.

### Forgetting `EndBlock`

Every `Flow.StartBlock` must be paired with a `Flow.EndBlock`. There is no compile-time pairing check — the curly braces are decorative C# scope, not block markers. If `EndBlock` is missing, every subsequent `Columns.Add` and `Flow.Add` is treated as part of the block, which silently corrupts the runtime flow: extra columns get the block's flow mode/condition, the block never closes, and the flow becomes effectively unusable (often manifesting as "the flow runs nothing" or "the wrong things fire on Expand"). When reviewing migrated code, scan for paired `StartBlock`/`EndBlock` and treat unmatched pairs as a high-priority defect.

### Two adjacent `ExpandBefore` lines silently lose one

Writing two `Flow.Add(..., FlowMode.ExpandBefore)` lines back-to-back does **not** make both run on the next column's Expand. Only the one physically adjacent to the column binds; the earlier one has no column to bind to and is dropped. The migrator avoids this by emitting `Flow.StartBlock(FlowMode.ExpandBefore) { Flow.Add(...); Flow.Add(...); } Flow.EndBlock();`. If you find yourself wanting to add a second ExpandBefore step, convert the existing one to a block and add inside.

### Tab order changes belong in the controller, not the View

If a user reports the wrong tab order in a migrated FlowUIController screen, the fix is in the constructor's `Columns.Add` sequence, not in the WinForms designer. Reordering controls in the View has no effect; reordering the `Columns.Add` calls is the only way.

### `using Firefly.Box.Flow` is required for `FlowMode`, `Direction`, and `Add` overloads

Migrated files need `using Firefly.Box.Flow;` at the top to see `FlowMode`, `Direction`, and the cached-task `Add` overloads. The exercise diffs make this explicit (`+using Firefly.Box.Flow;`). If you see compile errors after editing a flow controller, this `using` is the first thing to check.

### `Run() => Execute()`, not `Run() => new Form().Show()`

Even though `FlowUIController` hosts a View, you do not call into the View directly. `Run()` calls `Execute()` (inherited from `AbstractUIController`), and the controller infrastructure handles view creation through the `View = () => new Views.XxxView(this);` factory in `OnLoad`. Treat the View as plumbing the flow drives, not as a thing the flow returns from.

## Quick reference: shape of a migrated FlowUIController

A typical migrated `FlowUIController` constructor looks like this — reading top to bottom is reading the flow:

```csharp
public ShowOrders()
{
    Title = "Show Orders";
    InitializeDataViewAndUserFlow();
    InitializeHandlers();
}
void InitializeDataViewAndUserFlow()
{
    From = Orders;
    Relations.Add(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID), Customers.SortByPK_Customers);
    Relations.Add(Orders_, Orders_.SortByPK_Orders);
    Relations[Orders_].OrderBy.Reversed = true;
    OrderBy = Orders.SortByPK_Orders;

    Flow.Add<Customers.IShowCustomers>(c => c.Run(Orders.CustomerID), FlowMode.ExpandBefore);
    Columns.Add(Orders.CustomerID);

    Columns.Add(Customers.CustomerID);
    Columns.Add(Customers.CompanyName);
    Columns.Add(Customers.Address);
    Columns.Add(Customers.City);
    Columns.Add(Customers.Country);

    Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
    Flow.Add(() => Message.ShowError("Please enter a valid Required Date"),
             () => Orders.OrderDate <= new Date(1990, 1, 1));
    Columns.Add(Orders.RequiredDate).BindValue(() => Date.Now + 2);
    Flow.Add(() => Message.ShowError("Please enter a valid Required Date"),
             () => Orders.RequiredDate <= new Date(1990, 1, 1));
    Columns.Add(Orders.ShippedDate);

    Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
    Columns.Add(Orders.ShipAddress).BindValue(Customers.Address);
    Columns.Add(Orders.ShipCity).BindValue(Customers.City);
    Columns.Add(Orders.ShipCountry).BindValue(Customers.Country);

    Columns.Add(v_Total);
    Columns.Add(v_TotalInTheLastWarning);

    Columns.Add(Orders_.OrderID).Caption = "lnkLastOrderID";
    Columns.Add(Orders.OrderID).BindValue(() => Orders_.OrderID + 1);

    Flow.Add<Details>(c => c.Run(), FlowMode.Tab, Direction.Forward);
}
```

The pattern repeats:

1. Set `From`, `Relations`, `OrderBy`, etc. (the data view).
2. Walk the columns in their tab order, using `Flow.Add` to inject validation, messages, child-controller calls, and `Flow.StartBlock`/`EndBlock` for grouped logic.
3. Override `OnLoad` for `View`, `RowLocking`, `TransactionScope`, etc.
4. Override `OnEnterRow`, `OnLeaveRow`, `OnSavingRow` for record-scoped side effects (often via `Cached<TController>()`).
5. `InitializeHandlers()` for custom commands and shortcut keys.

When you need to change behavior, decide which of these layers it belongs in: a column-position trigger is `Flow.Add`; a record-scoped trigger is `OnEnterRow` / `OnLeaveRow`; a user-invoked action is `Handlers.Add`.
