# Subforms

## When to read this

Read this when a parent View hosts a child UIController inside a `SubForm` control — that is, when you see a call shaped like `subForm1.SetController(_controller.SomeChildController, _controller.RunSomeChildController);` in a View's constructor, or a `readonly TChildController XController = new TChildController();` field paired with a small `RunX()` method on the parent. Subforms are the migrated equivalent of a Magic uniPaaS subform control: a parent task whose form embeds a second task whose grid/fields refresh as the parent moves rows. Pair this reference with `cached-and-keepviewvisible` (the same parent/child contract, but with a separate top-level child window instead of an embedded one) and with `flowuicontroller` (where embedded children are wired through `Flow.Add<TChild>` instead of a `SubForm` control).

## What a subform is

A subform is a WinForms control of type `ENV.UI.SubForm` (deriving from `Firefly.Box.UI.SubForm`) placed on the parent's View. At runtime it hosts the View of a *child* UIController inside its bounds. The child is a normal UIController with its own `From`, columns, `View` factory, and `Run` method — embedding it in a subform does not change its class. What changes is **how it is started and refreshed**: instead of the parent calling `child.Run(...)` from a button click, the subform control owns the lifecycle, calls a parent-supplied `Run` action when the parent moves rows, and reuses the child instance across calls.

The result on screen: the parent shows a grid of orders, the subform area at the bottom shows the order details for whichever order is currently selected, and selecting another order in the parent grid refreshes the bottom panel automatically.

## Shape of a parent with a subform

The migrated shape is three small additions across three files. From `10-Developer-Guide/79-Subforms/index.md`:

```csdiff
public class ShowOrders : UIControllerBase
{
    public readonly Models.Orders Orders = new Models.Orders();
    public ShowOrders()
    {
        From = Orders;
    }

+   public readonly ShowOrderDetails ShowOrderDetailsController = new ShowOrderDetails();

+   public void RunShowOrderDetails()
+   {
+       ShowOrderDetailsController.Run(Orders.OrderID);
+   }

    public void Run()
    {
        Execute();
    }
    ...
}
```

In the parent's View:

```csdiff
partial class ShowOrdersView : Shared.Theme.Controls.Form
{
    ShowOrders _controller;
    public ShowOrdersView(ShowOrders controller)
    {
        _controller = controller;
        InitializeComponent();

+       subForm1.SetController(_controller.ShowOrderDetailsController,
+            _controller.RunShowOrderDetails);
    }
    ...
}
```

In the child controller:

```csdiff
public class ShowOrderDetails : UIControllerBase
{
    public readonly Models.Order_Details Order_Details = new Models.Order_Details();
    public ShowOrderDetails()
    {
        From = Order_Details;
    }

    public void Run(Number orderId)
    {
+       Where.Clear();
        Where.Add(Order_Details.OrderID.IsEqualTo(orderId));
        Execute();
    }
    ...
}
```

That is the entire pattern. There is no `KeepViewVisibleAfterExit`, no `RegisterCachedController`, no separate top-level window. The subform control handles all of it.

## The three pieces and what they do

**1. The child instance lives on the parent.** `public readonly ShowOrderDetails ShowOrderDetailsController = new ShowOrderDetails();` is a single child instance owned for the parent's lifetime. Every refresh re-uses it — exactly like the cached-controller pattern, but the caching is implicit (the parent holds the field) rather than going through `Cached<>()`. Because the instance is reused, **the same stale-state rules apply**: the child's `Run` must reset filter state on every call (see `Where.Clear()` below).

**2. The parent exposes a parameterless `RunX()` method.** The subform calls back through an `Action` (no parameters, no return value), so the parent wraps the parameterised call:

```csharp
public void RunShowOrderDetails()
{
    ShowOrderDetailsController.Run(Orders.OrderID);
}
```

This method's job is to read the current value of the parent's key column(s) and pass them to the child's `Run`. It runs every time the subform decides the child needs to be (re)started — including when the parent moves rows. Because it reads `Orders.OrderID` at the moment of the call, the child always receives the current parent key.

**3. The View wires the control to the controller.** `subForm1.SetController(_controller.ShowOrderDetailsController, _controller.RunShowOrderDetails);` is the binding step. After `InitializeComponent()` has constructed the WinForms hierarchy, this call tells the subform: "your controller is this child, your run command is this action." The subform from then on owns when to call the action.

## Refresh on parent navigation

The defining feature of a subform: the child re-runs as the parent moves rows. The migrated implementation in `ENV/UI/SubForm.cs` shows how this is wired — `SetController` registers the run callback against several `SubFormActivationTrigger` cases (`Shown`, `Recompute`, `UserActivation`), and each parent row movement raises `Recompute` against the subform, which calls back into `runCommand(trigger)`, which in this code is `_controller.RunShowOrderDetails`. From the runtime:

```csharp
case Firefly.Box.UI.SubFormActivationTrigger.Recompute:
    controller._subformExecMode = 2;
    break;
case Firefly.Box.UI.SubFormActivationTrigger.Shown:
case SubFormActivationTrigger.ShownAndActivated:
    controller._subformExecMode = 1;
    break;
case Firefly.Box.UI.SubFormActivationTrigger.UserActivation:
    controller._subformExecMode = 0;
    break;
```

The migrated code you read does not need to handle these trigger codes directly — the subform is wired so that `RunX()` runs at the right times automatically. You will see the result, not the trigger plumbing: as the user navigates rows in the parent grid, the bottom panel content changes, because `RunShowOrderDetails()` ran with the new `Orders.OrderID`.

This replaces the pattern from `cached-and-keepviewvisible` where you had to explicitly call `Cached<TChild>().Run(parentKey, true)` in `OnEnterRow`. With a subform, that wiring is implicit. **You should not also call the child manually from `OnEnterRow` when it is hosted in a subform** — doing so causes a double execution.

## The Where.Clear() rule

The child instance is reused, so its `Where` collection survives between calls. Every `Run` adds to it. If the parent shows order 10248 then moves to 10249, without `Where.Clear()` the child's filter becomes `OrderID = 10248 AND OrderID = 10249` — a contradiction that returns no rows. The transcript of the source video literally walks through this bug:

> "we can see here that the value of the where is order is 10248 10249 10248 every time we called it the New Order ID was added to the where collection so now we have a complex where that just doesn't mean anything so just like before we'll say here where do clear to clear the where every time we run this controller because when we're using a subform we're actually reusing this controller"

The fix is the one-liner at the top of the child's `Run`:

```csdiff
public void Run(Number orderId)
{
+   Where.Clear();
    Where.Add(Order_Details.OrderID.IsEqualTo(orderId));
    Execute();
}
```

This is the same `Where.Clear()` rule that applies to any cached controller. Subforms are caching, so the rule applies. Symptom of forgetting it: the subform shows data for the first parent row only, then goes empty for every subsequent row.

## A nested example with a parameter column

Subforms are also used inside the body of a controller's flow when the child needs a typed parameter rather than a derived key. The Northwind exercise (`Exercise-Subform-results.md`) hosts an `EmployeeCars` child inside `ShowEmployees`:

```csharp
public class ShowEmployees : UIControllerBase
{
    public readonly Models.Employees Employees = new Models.Employees();
    public readonly ShowEmployeeCars ShowEmployeeCars = new ShowEmployeeCars();

    public ShowEmployees()
    {
        From = Employees;
    }

    public void RunShowEmployeesCars()
    {
        ShowEmployeeCars.Run(Employees.EmployeeID);
    }
    ...
}
```

The View:

```csharp
public ShowEmployeesView(ShowEmployees controller)
{
    _controller = controller;
    InitializeComponent();
    subForm1.SetController(_controller.ShowEmployeeCars, _controller.RunShowEmployeesCars);
}
```

The child:

```csharp
public class ShowEmployeeCars : UIControllerBase
{
    public readonly Northwind.Models.EmployeeCars EmployeeCars = new Northwind.Models.EmployeeCars();
    public ShowEmployeeCars()
    {
        From = EmployeeCars;
    }
    public void Run(Number EmployeeID)
    {
        Where.Clear();
        Where.Add(EmployeeCars.EmployeeID.BindEqualTo(EmployeeID));
        Execute();
    }
    ...
}
```

Two things to notice:

- The same three-piece shape: child instance on the parent, parameterless `RunX` on the parent, `subForm1.SetController(...)` in the View.
- `BindEqualTo` instead of `IsEqualTo`. With `BindEqualTo`, the where condition is **rebound** every time it is evaluated, picking up the current `EmployeeID`. With `IsEqualTo`, the value is captured once at the time of the call. Either works for a subform refresh because `RunX` re-runs entirely on each parent row change, but `BindEqualTo` is the more defensive choice — it survives even if the framework reuses the same `Where` clause without re-entering `Run`.

## SubFormControl is just a WinForms control

The `SubForm` you see in the View is a normal WinForms control placed on the form via the Visual Studio designer. The Northwind `SubForm` thin wrapper used by the migrated app is trivial — it sets up a default anchor:

```csharp
namespace Northwind.Shared.Theme.Controls
{
    partial class SubForm
    {
        void InitializeComponent()
        {
            AdvancedAnchor = new Firefly.Box.UI.AdvancedAnchor(0,0,0,0);
        }
    }
}
```

Practical implications:

- **Drag-from-toolbox.** Adding a subform to a parent View is a designer action: drop the SubForm control, resize the parent's grid to make room, set the SubForm's position. The video transcript of the introductory subform tutorial walks through this verbatim ("we'll go to the show order screen and resize the grid over here to be smaller and we'll grab the subform from our toolbox and place it on our screen").
- **Docking.** A common follow-up is to set the **inner control's** `Dock = DockStyle.Fill` so the child grid fills the area allocated to the subform. Without this you get scrollbars when the child's natural size is smaller than the subform's bounds. The dedicated docking video (`oOXFsofLkao`) is exclusively about this fix: "I can select the grid and tell the grid to dock and in dock I can say dock fill which means fill the areas that you have allocated."
- **Default name.** The designer typically names the first subform control `subForm1`; that is the name you see in `subForm1.SetController(...)` calls throughout migrated code.

## SetController overloads

`ENV.UI.SubForm` exposes several `SetController` overloads. The two you will actually see in migrated code:

```csharp
public void SetController(object controller, System.Action runCommand);
public void SetController(object controller, Action<Runnable> run);
```

The first (`Action`) is the canonical migrated form: `subForm1.SetController(_controller.SomeChild, _controller.RunSomeChild);`. The second is used when the child controller needs arguments passed via `ProgramCollection.RunTask` rather than a direct method — rare in modern migrations.

Internally there is also an `internal` overload that takes a typed `ENV.AbstractUIController` and an `Action<SubFormActivationTrigger>`, but you should not call that directly — it is what the public overloads delegate to once they have unwrapped the `controller` argument.

## Subforms and FlowUIController

When the parent is a `FlowUIControllerBase`, the same subform control still works — `SetController` accepts any `AbstractUIController`-derived class — but production migrated code more often uses `Flow.Add<TChild>` to embed the child in the tab order and binds the child's view in a different way (see `flowuicontroller`). The two patterns coexist:

- A `SubForm` control plus `SetController` is the **explicit-binding** path: child instance on the parent, parameterless `RunX`, View call. Works in any UIController.
- `Flow.Add<TChild>(c => c.Run(...), FlowMode.Tab, ...)` is the **flow-step** path used inside `FlowUIController`, which both registers the child for caching and adds it to the parent's tab order. The child's view shows up in the parent's bounds when the user tabs into it.

In `Northwind.Orders.ShowOrders` (the production reference), the inner `Details` class is wired as a flow step with `KeepViewVisibleAfterExit = true`, not as a `SubForm` control — that is the same parent/embedded-child relationship under a different mechanism. Either pattern is valid; which one is in use is determined by what the migrator emitted, and you should not mix them on the same child.

## Common patterns and gotchas

- **Forgetting `Where.Clear()`.** The single most common bug. Symptom: subform shows data only for the first parent row. The child instance is reused; every call adds to the existing `Where`. Fix: first line of the child's `Run`.
- **Calling the child from `OnEnterRow` in addition to the subform.** The subform already refreshes the child on parent navigation. Adding a manual `OnEnterRow` call causes the child to run twice per row. Symptom: visible flicker, doubled side effects, sometimes performance problems. Fix: remove the `OnEnterRow` call; the subform handles it.
- **Newing up the child from a button click.** A button on the parent that calls `new ShowOrderDetails().Run(...)` opens a fresh top-level window — bypassing the embedded subform entirely. Either delete the button (the subform replaces it) or have the button call the same `RunX` method the subform uses, so both paths share a single child instance.
- **Subform set up before `InitializeComponent()`.** `subForm1` does not exist until `InitializeComponent()` has run. `SetController` must be called *after* it. The migrated shape places the call right after `InitializeComponent()` in the View constructor.
- **Wrong run-method signature.** `SetController(object, Action)` takes a parameterless `Action`. If you wire it to a method that expects parameters, the compiler will complain. The whole point of the wrapper `RunX()` method on the parent is to bridge between the parameterless `Action` the subform expects and the parameterised `Run` the child exposes.
- **Scrollbars in the embedded child.** The child's grid does not automatically fill the subform's bounds. Set the inner control's `Dock = Fill` (or resize the SubForm to match). This is a pure designer-side fix; it does not touch the controller code.
- **Subform pointing at a controller that has already run.** Calling `Run` on a controller that is already executing is a runtime error. The subform handles this for you — `runCommand` is invoked at the right lifecycle moments — but if you also call the child explicitly (e.g. from a parent button) while the subform is alive, you can hit it. Route all invocations through the subform-owned `RunX`.
- **Sharing the child instance across two subforms.** The instance is owned by the parent as a `readonly` field, and the subform stores a reference to it. Pointing two `SubForm` controls at the same child instance leads to undefined refresh ordering. Use two child instances (and two `RunX` methods) if you need two embedded views.

## Sequence the migrator preserves

A typical migrated subform parent has, in order:

1. Parent constructor: `From = ParentEntity;` plus a `public readonly TChild XController = new TChild();` field.
2. Parent: a parameterless `void RunX()` that calls `XController.Run(parentKey)`.
3. Parent View constructor, after `InitializeComponent()`: `subForm1.SetController(_controller.XController, _controller.RunX);`.
4. Child `Run(...)`: `Where.Clear(); Where.Add(...); Execute();`.
5. Child `OnLoad`: nothing subform-specific (no `KeepViewVisibleAfterExit`, no `Exit` rule on `u.Level`).

If any of these is missing:

| Missing piece | Symptom |
|---|---|
| `Where.Clear()` in child `Run` | Subform empty after first parent row. |
| `SetController` in View | Subform area is blank; child never starts. |
| `RunX` parameterless wrapper | Compile error, or wrong overload picked. |
| `readonly` field on parent | Instance recreated on each call; loses state intentionally kept (sort, exit rules); also defeats reuse the subform expects. |
| `Dock = Fill` on inner control | Scrollbars in the embedded area, child appears clipped. |
