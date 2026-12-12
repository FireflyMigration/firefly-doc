# Cached Controllers and KeepViewVisibleAfterExit

## When to read this

Read this when you encounter `Cached<TController>()`, `RegisterCachedController<TController>(...)`, `RegisterCachedControllerCalledByControlEvent(...)`, or `KeepViewVisibleAfterExit = true` in a migrated controller, or when you see two UIControllers that visually behave like a parent/detail pair (one window stays open while the user navigates rows in another). This is the cluster that powers Magic uniPaaS' classic master-detail style — the way master-detail screens were built in Magic up through the introduction of subforms (around uniPaaS 2006/7) — and the migrator preserves that contract literally. The semantics are subtle: a cached controller is a single long-lived instance whose `Run` method is reinvoked, its view is held visible across calls, and clicking on that "leftover" view re-enters the parent controller through a registered code path. Many real-world bugs — stale `Where` filters, double execution on row entry, controllers that "don't respond when clicked" — originate here.

## The problem this solves

When a UIController calls another UIController to show a related screen (orders -> order details, categories -> products), two questions immediately arise:

1. Should the detail screen close when the user is done with it, or stay on screen so the user can keep referring to it while moving rows in the parent?
2. If the detail screen stays on screen and the user clicks back into it, what code path runs? The parent controller is "above" it on the stack — clicking the detail view needs to re-enter the parent's logic that calls the detail.

The migrated answer is: the detail controller is **cached** (one instance, reused), its view is **kept visible after exit** (`KeepViewVisibleAfterExit = true`), and the parent **registers a code path** (`RegisterCachedController<TDetail>(method)`) that fires when the user clicks the cached view. Together these three pieces reproduce the Magic uniPaaS master-detail experience.

## Cached vs fresh controller lifecycle

A controller created with `new` is a fresh instance. Each click creates a new controller, a new view window, runs `Execute()`, and on exit destroys the instance. If a parent screen calls `new ShowOrderDetails().Run(orderId)` from a button click, every click creates a new detail window — they pile up on the desktop:

```csdiff
private void button1_Click(object sender, ButtonClickEventArgs e)
{
-    new ShowOrderDetails().Run(_controller.Orders.OrderID);
}
```

A controller obtained with `Cached<TController>()` is a single instance owned by the parent's `_cachedControllerManager`. The first call constructs it; subsequent calls return the same object and re-invoke whatever method you call on it (typically `Run`). The view, if kept visible, stays on screen. From `ENV/ControllerBase.cs`:

```csharp
protected internal T Cached<T>() where T : class
{
    return _cachedControllerManager.GetCachedController<T>();
}
```

Because the cached instance's `Where`, columns, and parameters survive between calls, **every subsequent `Run(...)` must reset state that is meant to be call-specific**. That is why migrated `Run` methods on detail controllers almost always start with `Where.Clear()`:

```csdiff
public void Run(Number orderId)
{
+   Where.Clear();
    Where.Add(Order_Details.OrderID.BindEqualTo(orderId));
    Execute();
}
```

If you forget `Where.Clear()` on a cached controller, each call **adds another `Where` clause**, so on the second invocation the controller filters by both the previous and the current `OrderID` (and returns no rows). This is the most common stale-state bug in this layer.

## The Cached pattern: refactor the click

Calls to `Cached<T>()` only resolve correctly when made from inside the parent controller — that is where `_cachedControllerManager` lives. So the canonical refactor when introducing caching is:

1. Move the call out of the View's button click handler into a method on the controller.
2. Have the View's click handler delegate to that method.
3. Inside the method, use `Cached<TDetail>().Run(...)` instead of `new TDetail().Run(...)`.

Northwind exercise, before:

```csharp
// In ShowCategoriesView (the View, code-behind)
private void button1_Click(object sender, ButtonClickEventArgs e)
{
    new ShowProducts().Run(_controller.Categories.CategoryID);
}
```

After (`ShowCategoriesView.button1_Click` plus a new `ShowCategories.CalProducts`):

```csdiff
// View
private void button1_Click(object sender, ButtonClickEventArgs e)
{
-   new ShowProducts().Run(_controller.Categories.CategoryID);
+   _controller.CalProducts();
}

// Controller
+internal void CalProducts()
+{
+    Cached<ShowProducts>().Run(Categories.CategoryID);
+}
```

`Cached<ShowProducts>()` would not compile (or would throw) inside the View — caching is a controller-side concept. The View must always go through the controller.

## KeepViewVisibleAfterExit semantics

`KeepViewVisibleAfterExit` is a property on the child controller (set in its `OnLoad` method) that tells Firefly: when this controller's `Execute()` completes, do **not** close the WinForms view. Leave the form on screen. The instance is "exited" from a task-flow point of view — control returns to whoever called `Run` — but the window is still drawn:

```csdiff
public class ShowProducts : UIControllerBase
{
    ...
    protected override void OnLoad()
    {
+       KeepViewVisibleAfterExit = true;
        View = () => new Views.ShowProductsView(this);
    }
}
```

Three things to understand about this property:

1. **It belongs to the child, not the parent.** The child decides whether its own view persists.
2. **The view is closed implicitly when the parent closes.** A view kept visible after exit is still parented (logically) to the controller that started it. When the top-level parent controller ends, all of its kept-visible children are torn down. You do not need to manually close them.
3. **The instance lives only if it is also `Cached`.** If you `new` a child controller with `KeepViewVisibleAfterExit = true`, you get one orphaned visible window with no controller to re-enter. The next `new` creates another. This is the bug the very first Northwind keep-view-visible exercise demonstrates: the user clicks the button repeatedly, and instead of one persistent detail window they get many. The fix is to combine `KeepViewVisibleAfterExit` (on the child) with `Cached<>()` (in the parent) — the two work as a pair.

There is also a runtime-bound form, `BindKeepViewVisibleAfterExit(Func<bool>)`, used when whether to keep the view visible depends on state computed at runtime.

## RegisterCachedController API

Setting `KeepViewVisibleAfterExit = true` on the child and calling it via `Cached<>()` from the parent gives you a window that stays on screen — but **clicking on it does nothing**. The user clicks the leftover detail view, expecting to re-enter it, and the application appears frozen. This is because the parent controller has no idea that this child view, which is technically already exited, is one it cares about; nothing wires the click back to the parent's logic.

`RegisterCachedController<TChild>(method)` is the wiring. Called from the parent's constructor, it tells the parent: "if the user clicks the cached view of `TChild`, run `method` (which is the same method that calls `Cached<TChild>().Run(...)`)." From `ENV/AbstractUIController.cs`:

```csharp
protected void RegisterCachedController<controllerClass>(System.Action<controllerClass> runTheController)
    where controllerClass : class
{
    var c = (CachedTask<controllerClass>)_cachedControllerManager.GetTheCachedController<controllerClass>();
    var h = Handlers.Add(new CustomCommand());
    h.RegisterCalledTask(c);
    h.Invokes += e => ((Action)(() => runTheController(c.Instance)))();
}
protected void RegisterCachedController<controllerClass>(System.Action runTheController)
   where controllerClass : class
{
    RegisterCachedController<controllerClass>(x => runTheController());
}
```

Internally it adds a custom-command handler that fires the supplied delegate, and registers the cached child task as the called task for that handler. There are two overloads — one that takes the cached instance as a parameter, and one (the most common in migrated code) that takes a parameterless `Action`.

The Northwind shape:

```csdiff
public class ShowOrders : UIControllerBase
{
    public readonly Models.Orders Orders = new Models.Orders();
    public ShowOrders()
    {
        From = Orders;

+       RegisterCachedController<ShowOrderDetails>(RunOrderDetails);
    }
    ...
    internal void RunOrderDetails()
    {
        Cached<ShowOrderDetails>().Run(Orders.OrderID);
    }
}
```

Three rules of thumb:

- **Register in the constructor.** `OnLoad` is too late for some scenarios; the constructor is where every Northwind example puts it.
- **The registered method must be the same method that does `Cached<TChild>().Run(...)`.** Both the button click *and* the click-on-detail-view fire it, so it must be safe to call repeatedly.
- **Without `RegisterCachedController`, clicking the leftover view is a silent no-op.** That is the symptom: the child stays visible, but clicking it does nothing, and the parent appears unresponsive.

## Refreshing the child as the parent moves rows: OnEnterRow

A kept-visible detail view should normally update as the user navigates rows in the parent grid. The pattern is to call `Cached<TChild>().Run(currentKey)` from `OnEnterRow`:

```csdiff
+protected override void OnEnterRow()
+{
+   Cached<ShowOrderDetails>().Run(Orders.OrderID, true);
+}

internal void RunOrderDetails()
{
-   Cached<ShowOrderDetails>().Run(Orders.OrderID);
+   Cached<ShowOrderDetails>().Run(Orders.OrderID, false);
}
```

The naive version of this re-enters the child and **parks the cursor in the child's grid every time the parent moves a row**. The fix is to give the child controller an exit rule that fires immediately when it was started from `OnEnterRow`, but *not* when it was started from a button click. The exercise does this with an extra parameter:

```csdiff
-public void Run(Number orderId)
+public void Run(Number orderId, bool exitImmediately)
{
+    Exit(ExitTiming.BeforeRow, () => exitImmediately);
    Where.Clear();
    Where.Add(Order_Details.OrderID.BindEqualTo(orderId));
    Execute();
}
```

`OnEnterRow` passes `true` (refresh and immediately exit, leaving the user where they were); the button click passes `false` (refresh and let the user interact with the detail). The view's `KeepViewVisibleAfterExit` ensures the window remains drawn either way.

## The migrated alternative: u.Level

A lot of migrated code does not have the `exitImmediately` parameter at all. Instead the exit condition is set inside the child's `OnLoad` and reads the **state of the parent controller** via `u.Level(1)`:

```csdiff
public void Run(Number orderId)
{
    Where.Clear();
    Where.Add(Order_Details.OrderID.BindEqualTo(orderId));
    Execute();
}

protected override void OnLoad()
{
+   Exit(ExitTiming.BeforeRow, () => u.Level(1) == "RP");
    KeepViewVisibleAfterExit = true;
    View = () => new Views.ShowOrderDetailsView(this);
}
```

`u.Level(N)` returns a short code naming the lifecycle stage of the controller `N` levels up the call stack. `u.Level(1)` is the immediate parent. The Magic uniPaaS-derived codes you will see:

| Level code | Meaning |
|---|---|
| `RP` | Record Prefix (parent is in `OnEnterRow`) |
| `RM` | Record Main (parent is parked on a row, idle) |
| `RS` | Record Suffix (parent is in `OnLeaveRow` / saving) |
| `HU` | Handler User (parent is running a user-defined handler) |

So `Exit(ExitTiming.BeforeRow, () => u.Level(1) == "RP")` means: "exit immediately before parking on a row, but only if the parent is in its OnEnterRow phase" — i.e. the same effect as the `exitImmediately` parameter, derived implicitly from who called us. When the parent is in Record Main (idle on a row, user clicked the button), `u.Level(1)` returns `"RM"` and the child does not auto-exit.

You can read `u.Level`'s implementation by F12-stepping through `User.Level` -> `LevelProvider`. Newer code usually prefers an explicit parameter (it is more readable and easier to refactor); migrated code uses `u.Level` because it was idiomatic in Magic and avoids changing call signatures.

## Interaction with FlowUIController

`Flow.Add` in a `FlowUIController` registers a step in the user's tab order — between two `Columns.Add` calls — that, among other things, can call into a child controller. There are two shapes you will see for invoking a cached controller from a flow.

The verbose (two-line) form: register the cached controller separately, then add a flow step that calls into it:

```csharp
RegisterCachedController<ShowOrderDetails>(RunOrderDetails);
...
Flow.Add(() => Cached<ShowOrderDetails>().Run(Orders.OrderID));
```

The combined form, using the typed `Flow.Add<TController>` overload — this is what the Northwind production code does, e.g. `Northwind.Orders.ShowOrders`:

```csharp
Flow.Add<Details>(c => c.Run(), FlowMode.Tab, Direction.Forward);
```

`Flow.Add<TController>(Action<TController> body, ...)` does both jobs at once: it registers the controller in the parent's cache *and* adds the flow step. The lambda parameter `c` is the cached instance — calling `c.Run()` is equivalent to `Cached<TController>().Run()`. So the typed form replaces the explicit `RegisterCachedController` plus a `Cached<TController>().Run(...)` step with a single line. Tab navigation lands the user inside the child; clicking the child's leftover view also lands there, because the registration is implicit.

In `Northwind.Orders.ShowOrders`, the inner `Details` class (a `UIControllerBase` nested inside the parent `FlowUIController`) sets `KeepViewVisibleAfterExit = true` in its `OnLoad`, and the parent uses `Flow.Add<Details>(c => c.Run(), FlowMode.Tab, ...)` — that is the migrated end state of the entire pattern in production code.

`OnEnterRow` in that same parent calls `Cached<Details>().Run()` and `Cached<Totals>().Run()` directly to refresh the dependent views as the user moves rows. (`Totals` here is a `BusinessProcessBase` — the same caching mechanism applies to non-UI children, but `KeepViewVisibleAfterExit` does not, since they have no view.)

## Click-on-cached-form scenarios

When the user clicks on a kept-visible cached view, what runs depends on what was registered:

| Registration | Click behavior |
|---|---|
| `KeepViewVisibleAfterExit = true` only (no `RegisterCachedController`) | Click does nothing. View is "dead." |
| `RegisterCachedController<TChild>(method)` | Click runs `method` in the parent — same code path as clicking the original button. |
| `Flow.Add<TChild>(c => c.Run(), ...)` | Click runs the registered flow body. Functionally identical to `RegisterCachedController` for the click case. |
| `RegisterCachedControllerCalledByControlEvent(controlTag, ...)` | Click behaves as if the user had tabbed into the named control on the parent and triggered its leave event. Used to wire detail clicks into a specific point in the parent's tab/leave flow. |

## RegisterCachedControllerCalledByControlEvent

This is a more specialized variant used in older migrated code. Instead of "click on the child runs my method," it says: "click on the child should behave as if you had been on the named control on the parent and were now leaving it." This is used to thread a child-window click into a specific position in the parent's tab order — for example, to make clicking the child equivalent to leaving the `customerID` column, so the column's leave event fires.

```csharp
RegisterCachedControllerCalledByControlEvent<ShowOrderDetails>("customerIDControl");
```

The `triggeringControlTag` argument matches the View control's `Tag` property (the equivalent of Magic's "control name"). There are overloads taking a `Func<bool>` enabling condition and overloads that look up the cached controller by public name or program index for legacy programs. From `ENV/AbstractUIController.cs`:

```csharp
protected internal void RegisterCachedControllerCalledByControlEvent<controllerClass>(string triggeringControlTag,
     CachedTask<controllerClass> cachedTaskBase, Func<bool> condition) where controllerClass : class
{
    var h = Handlers.Add(Command.GoToNextControl, triggeringControlTag);
    h.RegisterCalledTask(cachedTaskBase, condition);
    ...
}
```

The handler is hooked to `Command.GoToNextControl` for the named tag — so the click is literally translated into "go to the next control after this tag," which fires that control's leave event before the cached child runs. New code should not use this; treat it as a legacy translation marker.

## RegisterCached and KeepViewVisible in the context of handlers

The `RegisterCachedController` API can also redirect clicks on the cached view to a custom **handler** (a hotkey or custom command) instead of the parent's normal call method. For example, if the parent has an F8 handler that opens the order details, you can register the cached `ShowOrderDetails` against that handler so that clicking the leftover detail view runs the F8 handler's code path:

```csharp
var h = Handlers.Add(Keys.F8);
h.RegisterCachedController(c);   // c being the CachedTask
h.Invokes += e => { /* F8 handler code */ };
```

If both a plain `RegisterCachedController(method)` *and* a handler-side `RegisterCachedController` are wired for the same child, there is a race — only one wins, and which one is not deterministic between releases. In migrated code, generally one or the other is used, never both. If you see both wired up, treat it as a bug to investigate.

## Common gotchas

- **Stale `Where`.** A cached controller's `Where` is not reset between calls. Always start `Run` with `Where.Clear()` on a cached child. Symptom: second invocation returns no rows.
- **Stale parameters/columns.** Same issue applies to any other state set by `Run` — sort order, range bounds, `Exit` rules. If a cached `Run` is supposed to recompute them, it must explicitly reset.
- **Click-with-no-handler.** `KeepViewVisibleAfterExit = true` without `RegisterCachedController` (or `Flow.Add<T>` in flow controllers) leaves a clickable but unresponsive window. Always pair the two.
- **Calling `Cached<>` from the View.** The View has no `_cachedControllerManager`. Caching is controller-side. Refactor the click into a controller method.
- **`new`-ing a `KeepViewVisibleAfterExit` child.** Each click creates a new persistent window. Always go through `Cached<>()`.
- **`OnEnterRow` parking the cursor in the child.** Without an `Exit(ExitTiming.BeforeRow, ...)` rule, calling the child from `OnEnterRow` parks the user inside the child every row move. Either pass an `exitImmediately` parameter or use `u.Level(1) == "RP"`.
- **Registering in `OnLoad` instead of the constructor.** Migrated code registers in the constructor; `OnLoad` runs later in the lifecycle and may miss the first registration window. Stick with the constructor.
- **`RegisterCachedControllerCalledByControlEvent` is legacy.** Recognize it, but do not write new code with it. New code uses `Flow.Add<T>` (in `FlowUIController`) or `RegisterCachedController` (in plain `UIController`).
- **Embedding the child in the parent's form.** Setting the child's `ChildWindow = true`, `TitleBar = false`, `Border = None` in the View and positioning it inside the parent's bounds turns the kept-visible child into something that looks like an embedded subform. The runtime-side method `YouAreADetailTask` (`AbstractUIController.cs`) does this implicitly when a child is hosted inside a parent control: it sets `KeepViewVisibleAfterExit = true`, `TitleBar = false`, `Border = None`, `ChildWindow = true`, and reparents the view bounds. If you see those four properties together on a controller's view, recognize the pattern.

## Sequence the migrator preserves

A typical migrated master-detail in the wild has all of the following, often in this order:

1. Parent controller constructor: `RegisterCachedController<TChild>(MethodName)` (or `Flow.Add<TChild>` in a `FlowUIController`).
2. Parent controller method `MethodName`: `Cached<TChild>().Run(parentKey [, exitImmediately])`.
3. Parent controller `OnEnterRow`: `Cached<TChild>().Run(parentKey, true)` — refresh as rows change.
4. Child controller `Run(...)`: `Where.Clear(); Where.Add(...); Execute();` — reset filter, then run.
5. Child controller `OnLoad`: `KeepViewVisibleAfterExit = true;` and (in older migrations) `Exit(ExitTiming.BeforeRow, () => u.Level(1) == "RP");`.
6. Parent View: button click handler delegates to `_controller.MethodName()`.

If any of these is missing, the symptoms are predictable:

| Missing piece | Symptom |
|---|---|
| `Cached<>()` (using `new` instead) | Multiple windows pile up on each click. |
| `KeepViewVisibleAfterExit` | Detail window closes immediately when the user exits it. |
| `RegisterCachedController` | Detail stays visible but clicking it does nothing. |
| `Where.Clear()` | Second invocation returns no rows (or stale rows). |
| `Exit(...)` rule for `OnEnterRow` path | Cursor jumps into the child every time the user moves a row in the parent. |
