# Handlers and Commands

## When to read this

Read this when you encounter `Handlers.Add(...)`, `e.Handled = true`, `Raise(...)`, `Invoke(...)`, `CustomCommand`, or `BindEnabled(...)` in migrated code and need to know what they do, why they look the way they do, and how to add or change one safely. This is the .NET landing zone for everything that lived in a Magic Logic Unit's **Event Handlers** table — keyboard shortcuts, internal events like `Exit` or `GoToNextRow`, and user-defined commands. The pattern shows up in nearly every controller, so understanding the handler/command system is essential before changing controller behavior. Pair this with `uicontroller-fundamentals.md` for the controller lifecycle and with `uicontroller-properties-events.md` for how view-side button clicks turn into raised commands.

## What a handler is

A handler is a method that runs in response to **something the user did or the framework decided** — a keystroke, an internal command being dispatched, a custom command being raised. In Magic the equivalent was a row in the Event Handlers table on a Logic Unit: trigger column, condition column, action lines. In migrated code each Magic event handler becomes a call to `Handlers.Add(...)` registered during the controller's construction, plus a method (or anonymous lambda) that gets invoked when the event fires.

The two halves of every handler:

1. **Registration** — `Handlers.Add(trigger, scope?)` returns a handler wrapper. You configure it (scope, BindEnabled, parameters) and subscribe to its `Invokes` event.
2. **Invocation handler** — a method matching the `HandlerInvokeHandler` delegate: returns `void`, takes one `Firefly.Box.Advanced.HandlerInvokeEventArgs e`. The framework calls it when the trigger fires.

The minimal shape, from the F8 example in `Northwind.Orders/ShowOrders.cs`:

```csharp
public ShowOrders()
{
    From = Orders;
    Handlers.Add(System.Windows.Forms.Keys.F8).Invokes += ShowOrders_Invokes;
}

private void ShowOrders_Invokes(Firefly.Box.Advanced.HandlerInvokeEventArgs e)
{
    Message.ShowWarning("Pressed F8");
}
```

`Handlers` is a property on the controller base class — every `UIControllerBase`, `FlowUIControllerBase`, `BusinessProcessBase`, and `ApplicationControllerBase` exposes it. You almost always register handlers in the constructor (or a private `InitializeHandlers()` helper called from the constructor), because they describe **what this controller can respond to** for as long as it is alive.

## Anonymous-method form (the form you will see most)

The migration engine and the Add-Handler snippet emit anonymous-method (lambda) registration, not the named-method form. The two are equivalent — the lambda is just a method without a separate declaration:

```csharp
Handlers.Add(System.Windows.Forms.Keys.F8).Invokes +=
    e => Message.ShowWarning("Pressed F8");
```

For a multi-line body, expand to braces:

```csharp
Handlers.Add(System.Windows.Forms.Keys.F8).Invokes += e =>
{
    Message.ShowWarning("Pressed F8");
    e.Handled = true;
};
```

Why lambdas? Magic Logic Units could have dozens of small event handlers; one named method per handler clutters the class with `ShowOrders_Invokes_1`, `_2`, `_3`. Inline lambdas keep the trigger and the action together and read top-to-bottom in the order Magic listed them.

When you need to refer to the handler later (to call `BindEnabled` or set `Parameters`), capture it in a `var`:

```csharp
var h = Handlers.Add(System.Windows.Forms.Keys.F10);
h.Invokes += e =>
{
    Message.ShowWarning("Pressed F10");
};
h.BindEnabled(() => Orders.ShipVia == 3);
```

## Trigger taxonomy — what you can hand to `Handlers.Add`

`Handlers.Add(...)` is overloaded. The argument decides what fires the handler.

### Keyboard

A `System.Windows.Forms.Keys` value, with optional modifier flags `or`-ed in:

```csharp
Handlers.Add(Keys.F8).Invokes += e => { /* ... */ };
Handlers.Add((Keys.Control | Keys.F10), HandlerScope.CurrentTaskOnly).Invokes += e =>
{
    Invoke(CalcDiscount, 10);
    e.Handled = true;
};
```

The second example is from `ShowOrders.cs` — `Ctrl+F10` is bound at the inner `Details` controller and fires the `CalcDiscount` custom command with `10` as a parameter. Modifier syntax is `Keys.Control | Keys.F10`, `Keys.Shift | Keys.F8`, `Keys.Alt | Keys.A`, etc.

### Internal commands (`Command.*`)

`Firefly.Box.Advanced.Command` exposes the framework's built-in commands — the same set of "internal events" Magic offered. Common ones you will see:

- `Command.Exit`
- `Command.GoToNextRow`, `Command.GoToPreviousRow`, `Command.GoToFirstRow`, `Command.GoToLastRow`
- `Command.GoToNextControl`, `Command.GoToPreviousControl`, `Command.GoToNextPage`, `Command.GoToPreviousPage`
- `Command.UndoChangesInRow`
- `Command.ReloadData`
- `Command.Print`

Registering against an internal command lets you **augment or override** the framework's default behavior. If your handler sets `e.Handled = true`, the default behavior is suppressed (see "e.Handled" below):

```csharp
Handlers.Add(Command.Exit).Invokes += e =>
{
    e.Handled = !Common.ShowYesNoMessageBox(
        "Exit",
        "Are you sure you want to exit?",
        false);
};
```

When the user is **not** sure, `ShowYesNoMessageBox` returns false, `!false` is true, `e.Handled = true` cancels the exit.

### Custom commands (your own commands)

A `CustomCommand` is a command **you** declare. They serve two purposes in migrated code: they expose a named entry point that buttons or other controllers can `Raise`, and they are the standard workaround for the fact that Magic had no first-class "method" concept — Magic developers used custom commands as makeshift methods, and that pattern survives in the migrated source.

A custom command is a `public readonly` field on the controller, declared next to the columns and models. From `ShowOrders.cs`:

```csharp
#region CustomCommands
internal readonly CustomCommand ExpandCust = new CustomCommand("Expand Cust");
internal readonly CustomCommand Print = new CustomCommand("Print")
{
    Precondition = CustomCommandPrecondition.LeaveRowAndSaveToDatabaseAfterHandlerInvokation
};
#endregion
```

Then a handler registered against the field:

```csharp
Handlers.Add(Print).Invokes += e =>
{
    new Print_Order().Run(Orders.OrderID);
    e.Handled = true;
};
Handlers.Add(ExpandCust).Invokes += e =>
{
    Create<Customers.IShowCustomers>().Run(Orders.CustomerID);
    e.Handled = true;
};
```

### Expression triggers (`Command.Expression`)

The trigger can be an arbitrary expression that the framework re-evaluates after every column change; when the expression flips from false to true the handler fires. This is how Magic's "expression triggers" migrate. From `ShowOrders.cs`:

```csharp
Handlers.Add(Command.Expression(() => Exp_9())).Invokes += e =>
{
    Message.ShowWarning("Warning: Order Exceed 1000$. Talk to your supervisor");
    v_TotalInTheLastWarning.SilentSet(v_Total);
};

Bool Exp_9() => v_Total > 1000 && v_TotalInTheLastWarning != v_Total;
```

The handler fires once each time the expression becomes true; the example uses a "last warned at" column to prevent the message firing again until the total changes.

## CustomCommand settings

`CustomCommand` has more knobs than its single-arg constructor implies. The two most common in migrated code:

### `Shortcut`

Bind a keystroke directly to the command. Pressing the key dispatches the command, which then runs the registered handler — no separate `Handlers.Add(Keys.F7)` needed:

```csharp
public readonly CustomCommand ShowOrderDetailsCommand = new CustomCommand
{
    Shortcut = System.Windows.Forms.Keys.F7,
    Precondition = CustomCommandPrecondition.LeaveRow
};
```

### `Precondition`

What the framework guarantees before the handler runs. Values include:

- `None` — default, run immediately.
- `SaveControlDataToColumn` — flush the focused control's pending text into its column first.
- `LeaveControl` — fire the control's leave logic first.
- `LeaveRow` — save the current row before the handler runs. Critical for master/detail flows where the handler navigates somewhere that depends on the saved row.
- `LeaveRowAndSaveToDatabaseAfterHandlerInvokation` — leave the row, run the handler, then commit. The `Print` command on `ShowOrders` uses this so the printed report sees the just-saved data.

Without a precondition, handlers run "in place" — pressing F7 while the user has unsaved typing in a textbox runs the handler with that typing still pending.

## Handler scope — who hears the event

The `HandlerScope` parameter on `Handlers.Add(trigger, scope)` controls how far up and down the controller stack the event propagates.

- **`HandlerScope.CurrentContext` (default)** — this controller and any descendant controller called from it. F8 registered on `ShowOrders` will also fire when `ShowOrderDetails` is on top of the stack.
- **`HandlerScope.CurrentTaskOnly`** — only when this controller is the active one. F9 with this scope on `ShowOrders` does not fire when the user has drilled into `ShowOrderDetails`.
- **`HandlerScope.UnhandledCustomCommandInModule`** — used by application-level controllers to catch commands no descendant has handled. You will see this on `ApplicationControllerBase` for global F1 help and developer-tools shortcuts.

Migrated code very often passes `CurrentTaskOnly` because Magic event handlers were task-local by default. The Add-Handler snippet (`hand` `Tab` `Tab` in Visual Studio) defaults to `CurrentTaskOnly` to encourage the safer choice. The migration engine picks the scope based on the original Magic event scope.

You can also assign `Scope` on the wrapper after the fact:

```csharp
var h = Handlers.Add(DebugLocationShortcut);
h.Invokes += e => ErrorLog.ShowCurrentLocation();
h.Scope = HandlerScope.CurrentContext;
```

## Event bubbling and `e.Handled`

When a trigger fires, the framework looks for a handler starting at the active controller and walking **up** the call stack toward the root. Each matching handler runs in turn unless one stops the bubble. To stop the bubble, set `e.Handled = true`:

```csharp
Handlers.Add(System.Windows.Forms.Keys.F8).Invokes += e =>
{
    e.Handled = true;
    Message.ShowWarning("I'm F8 in the Show Order Details Controller");
};
```

Without `e.Handled = true`, the parent's F8 handler (if any) runs immediately afterwards. The same handle/no-handle convention controls **whether the framework's default behavior** runs for internal commands: an `Exit` handler that does not set `e.Handled = true` lets the application exit normally; setting it to true cancels.

The pattern is symmetric:

| `e.Handled` | For keyboard | For internal command | For custom command |
|---|---|---|---|
| `false` (default) | Bubble up to parent handlers | Default framework behavior runs | No effect — there is no default |
| `true` | Stop bubbling | Suppress framework default | Marks the dispatch as fully handled |

For custom commands the convention is "set `e.Handled = true` if you actually did the work" — code that walks the unhandled-custom-command scope relies on this signal.

## `BindEnabled` — conditional handlers

Often a handler should only fire when some data condition holds. Wrap the registration in a `var` and call `BindEnabled` with a predicate:

```csharp
var h = Handlers.Add(System.Windows.Forms.Keys.F10);
h.Invokes += e => Message.ShowWarning("Pressed F10");
h.BindEnabled(() => Orders.ShipVia == 3);
```

`BindEnabled` works the same way `BindValue` does on a column (see `bindvalue-and-recompute.md`): the predicate is re-evaluated whenever any column it reads changes. When the predicate returns false, the handler is not even considered — the bubble continues upward as if it did not exist. Pressing F10 when `ShipVia != 3` here lets the platform's default F10 (open menu) run.

`BindEnabled` is the migrated form of Magic's "Condition" column on a Logic Unit. One-to-one mapping.

## Parameters — passing data into a handler

Custom commands can carry parameters. You register a handler-side parameter column and the caller passes a value when raising or invoking. From `ShowOrders.Details`:

```csharp
readonly NumberColumn pi_HandlerParmPerecent =
    new NumberColumn("pi.HandlerParmPerecent", "1");

internal readonly CustomCommand CalcDiscount = new CustomCommand("Calc Discount");

void InitializeHandlers()
{
    Handlers.Add((Keys.Control|Keys.F10), HandlerScope.CurrentTaskOnly).Invokes += e =>
    {
        Invoke(CalcDiscount, 10);
        e.Handled = true;
    };

    var h = Handlers.Add(CalcDiscount, HandlerScope.CurrentTaskOnly);
    h.Parameters.Add(pi_HandlerParmPerecent);
    h.Invokes += e =>
    {
        LockCurrentRowIfItWasChanged();
        Order_Details.Discount.SilentSet(
            Order_Details.UnitPrice * Order_Details.Quantity * pi_HandlerParmPerecent / 100);
        e.Handled = true;
    };
}
```

`h.Parameters.Add(pi_HandlerParmPerecent)` declares a positional parameter slot. The keyboard handler dispatches `CalcDiscount` with the literal `10`; the framework copies `10` into `pi_HandlerParmPerecent` before calling the handler body, which reads it as a regular column.

The pattern is exactly Magic's handler parameters. Magic developers should think of `pi_HandlerParmPerecent` as the migrated equivalent of `pi.HandlerParmPerecent` in the Logic Unit — same name, same role. The `pi_` prefix is Magic convention for "parameter, input".

## Dispatching a command — `Raise` vs `Invoke`

Three ways to fire a handler from code:

### `Raise(command)` — schedule for later

`Raise` queues the command and returns immediately. It runs **next time the message pump is idle**. Use it when you want to finish what you are currently doing first — for example, log a message and then exit:

```csharp
Handlers.Add(Keys.F10).Invokes += e =>
{
    Message.ShowWarning("Pressed F10");
    Raise(Command.Exit);  // shows the warning, then exits on next idle
};
```

`Raise` accepts internal commands, custom commands, and keyboard triggers.

### `Invoke(command, ...args)` — run synchronously now

`Invoke` calls the handler immediately and waits for it to finish. The current code blocks until the invoked handler returns:

```csharp
protected override void OnStart()
{
    Invoke(MySpecialCommand);  // runs the MySpecialCommand handler now;
                               // the grid does not show data until that handler returns
}
```

`Invoke` only works for **custom commands and keyboard triggers** — internal commands like `Command.Exit` are framework-driven and cannot be Invoked. Magic developers wrote a lot of "method-like" code as `Invoke(MyCommand)` because Magic had no methods; you will see this pattern in any non-trivial migrated controller.

### Choosing between them

| Use `Raise` when | Use `Invoke` when |
|---|---|
| You want current code to keep running first | You need the result/effect to happen before the next line |
| Triggering an `Exit`, navigation, or other command that should follow current logic | Calling a custom command as a "method" |
| Calling from a button (`e.Raise(Command.Exit)`) | Forcing a recompute/setup synchronously |

### Raising from the view side

View code (button click handlers in `XxxView.cs`) raises through the `ButtonClickEventArgs`:

```csharp
private void button2_Click(object sender, ButtonClickEventArgs e)
{
    e.Raise(Command.GoToNextRow);
}

private void button3_Click(object sender, ButtonClickEventArgs e)
{
    e.Raise(Command.GoToPreviousRow);
}

private void button4_Click(object sender, ButtonClickEventArgs e)
{
    e.Raise(_controller.MySpecialCommand);
}
```

`e.Raise(...)` on a `ButtonClickEventArgs` is the view-side equivalent of the controller's `Raise(...)`. You will see this constantly: a button on the form raises a command, the controller's handler runs, the work happens. This indirection is partly historical (Magic could only call commands from buttons, not methods) and partly useful (the same command can be raised from a button, a keyboard shortcut, and another handler).

You can also raise a keystroke from a button:

```csharp
private void button3_Click(object sender, ButtonClickEventArgs e)
{
    e.Raise(Keys.F8);
}
```

This is rare but valid — anything you can handle, you can raise.

## The `hand` snippet

Visual Studio ships a snippet, `hand` then `Tab` `Tab`, that expands to a properly-scoped handler skeleton with a placeholder for the trigger and an `e.Handled = true` reminder. Use it when adding handlers by hand — it picks `CurrentTaskOnly` by default, which is the safe choice and matches what the migration engine emits for most Magic event handlers.

## Common patterns in migrated code

### Handlers grouped in `InitializeHandlers()`

The migration engine and the convention encouraged by the docs put all handler registrations in a private method called from the constructor:

```csharp
public ShowOrders()
{
    Title = "Show Orders";
    InitializeDataViewAndUserFlow();
    InitializeHandlers();
}

void InitializeHandlers()
{
    Handlers.Add(Command.Expression(() => Exp_9())).Invokes += e => /* ... */;
    Handlers.Add(Print).Invokes += e => /* ... */;
    Handlers.Add(ExpandCust).Invokes += e => /* ... */;
}
```

Look for `InitializeHandlers` first when you want to know what events a controller responds to.

### Handler regions

Migrated handlers often have `#region`/`#endregion` wrapping each lambda body. The migration engine emits these so you can collapse handlers in Visual Studio and skim the list. They have no semantic effect.

### Custom command as a method substitute

Magic had no methods, so a recurring pattern is "a custom command whose only job is to do the work, invoked from many places":

```csharp
public readonly CustomCommand RecalcTotals = new CustomCommand("RecalcTotals");

void InitializeHandlers()
{
    Handlers.Add(RecalcTotals).Invokes += e =>
    {
        // ... do the recalculation
        e.Handled = true;
    };
}

protected override void OnSavingRow()
{
    Invoke(RecalcTotals);  // call the "method"
}
```

If you are writing **new** code (not migrated), prefer a real C# method — `void RecalcTotals() { ... }` and call it directly. The custom-command form is preserved in migrated code only because it mirrors the original Magic structure. See `methods-and-parameters.md` for the modern-method approach.

### Override the default exit

The most common `Command.Exit` handler is a "are you sure?" prompt. If your application has one in `ApplicationControllerBase`, every controller below it inherits the prompt automatically because `CurrentContext` is the default scope.

## Gotchas

- **Don't forget `e.Handled = true` on custom-command handlers**. Without it, the command propagates up as "unhandled" and may hit a generic catch-all higher in the tree. The migration engine sets it; if you add a handler by hand, set it.
- **Default scope is `CurrentContext`, not `CurrentTaskOnly`**. The plain one-arg overload `Handlers.Add(Keys.F9)` registers for this controller **and all descendants**, which is rarely what migrated Magic logic intended. If you are translating a Magic event by hand, use `CurrentTaskOnly` unless you are sure.
- **`Invoke` does not work for internal commands**. `Invoke(Command.Exit)` is invalid — use `Raise(Command.Exit)`. The compiler does not stop you; it fails at runtime.
- **`Raise` is asynchronous within the message loop**. Code after `Raise(Command.Exit)` keeps running until the next idle pump. Do not rely on the application being gone on the very next line.
- **`BindEnabled` predicates run often**. Anything in the predicate is recomputed whenever a referenced column changes. Keep them cheap — no database calls, no allocations.
- **A handler registered in the constructor stays for the controller's lifetime**. There is no `Handlers.Remove`. To make a handler conditional, use `BindEnabled` with a predicate that returns false in the off-state.
- **Modifier keys use `|`, not `+`**. `Keys.Control | Keys.F10`, not `Keys.Control + Keys.F10`. The OR is a bitwise flag combine; `+` would be arithmetic and produce the wrong key code.
- **`Handlers` only exists on framework base classes**. If you find yourself wanting to register a handler in a plain helper class, you cannot — move the code into the controller, or expose a method on the controller and call it from the helper.

## Where to look

- The handler/command APIs live in `Firefly.Box.Advanced` — `Command`, `CustomCommand`, `CustomCommandPrecondition`, `HandlerScope`, `HandlerInvokeEventArgs`.
- Real-world examples in this codebase: `Northwind.Orders/ShowOrders.cs` (multiple custom commands, expression trigger, Ctrl+modifier shortcuts, parameter-passing custom command in the inner `Details` class), `ApplicationControllerBase.cs` (application-wide handlers with `UnhandledCustomCommandInModule` scope, debug-tool shortcuts, exit confirmation).
- For the view side of `Raise` (button clicks raising commands), see `uicontroller-properties-events.md`.
- For the lifecycle of when handlers can fire (`OnLoad`, `OnStart`, `OnEnterRow`, etc.), see `uicontroller-fundamentals.md`.
