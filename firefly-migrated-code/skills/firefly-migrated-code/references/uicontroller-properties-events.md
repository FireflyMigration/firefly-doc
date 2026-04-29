# UIController Properties and Events

## When to read this

Read this when you need to understand how a migrated screen is wired together: how a control's `Text`, `BackColor`, `Visible`, etc. are set (statically vs by an expression), how button clicks and other UI events end up calling controller methods, and which file you should be editing for a given change. This is the canonical reference for the **View side** of a `UIController` — the partial `Form` class, its `.Designer.cs` companion, and its hand-written code-behind. Pair this with `bindvalue-and-recompute.md` for the deeper story on data binding and recompute, and `handlers-and-commands.md` for `Handlers.Add(...)` on the controller side.

## The two sides — controller and view

Every migrated `UIController` with a screen has two coupled classes:

- **Controller** (e.g. `ShowOrders`) — the C# class inheriting `UIControllerBase`. Holds tables, columns, ranges, expressions, command handlers. This is the business logic of the program.
- **View** (e.g. `ShowOrdersView`) — a WinForms `Form` subclass in the controller's `Views` namespace. Holds visual layout and presentation logic.

The controller wires the view in `OnLoad` (from `Northwind.Orders/ShowOrders.cs`):

```csharp
protected override void OnLoad()
{
    RowLocking = LockingStrategy.OnRowSaving;
    TransactionScope = TransactionScopes.SaveToDatabase;
    View = () => new Views.ShowOrdersView(this);
}
```

`View` is a `Func<Form>` factory. The view's constructor accepts the controller and stashes it so view code can reach controller state:

```csharp
// Northwind.Orders/Views/ShowOrdersView.cs
partial class ShowOrdersView : Shared.Theme.Controls.CompatibleForm
{
    ShowOrders _controller;
    internal ShowOrdersView(ShowOrders controller)
    {
        _controller = controller;
        InitializeComponent();
    }
    // ... user-written event handlers go here
}
```

Whenever the view needs business state — a column value, a custom command, a method on the controller — it goes through `_controller`.

## The View is split across three files

In Solution Explorer the view appears as a single node, but expanding it reveals three siblings, all generated next to the `.cs` file:

| File | Role | You edit it? |
|---|---|---|
| `XxxView.cs` | **Code-behind**. Constructor, hand-written event handler methods, presentation logic. | Yes |
| `XxxView.Designer.cs` | **Designer-generated**. Field declarations for every control, `InitializeComponent()` with all property assignments and event subscriptions, `Dispose`. | Almost never by hand — Visual Studio rewrites it whenever you touch the designer |
| `XxxView.resx` | Resources (icons, localized strings). Maintained by Visual Studio. | No |

The two `.cs` files form a **`partial class`**: the same class declared in both files. The `Designer.cs` file holds the layout; the code-behind holds the logic.

`XxxView.Designer.cs` from `Northwind.Orders` shows the structure:

```csharp
partial class ShowOrdersView
{
    System.ComponentModel.IContainer components;
    Shared.Theme.Colors.DefaultHelpWindow clrDefaultHelpWindow;
    Shared.Theme.Controls.CompatibleLabel lblOrder;
    Shared.Theme.Controls.CompatibleTextBox txtOrders_OrderID;
    // ... all controls declared as private fields

    void InitializeComponent()
    {
        // every control instantiated and configured
        this.txtOrders_OrderID = new Northwind.Shared.Theme.Controls.CompatibleTextBox();
        // ...
    }
}
```

Rule of thumb: you read `.Designer.cs` to see how a control is configured, but you change properties through the designer (the visual editor) so Visual Studio keeps the file consistent. The exception is when you need to find a setting whose UI is hard to discover — `.Designer.cs` is the source of truth.

## Static control properties

Static (compile-time) properties are emitted into `.Designer.cs` as plain assignments. Sample from `ShowOrdersView.Designer.cs`:

```csharp
this.txtOrders_OrderID.Alignment = System.Drawing.ContentAlignment.MiddleRight;
this.txtOrders_OrderID.AllowFocus = false;
this.txtOrders_OrderID.Location = new System.Drawing.Point(88, 8);
this.txtOrders_OrderID.Name = "txtOrders_OrderID";
this.txtOrders_OrderID.Size = new System.Drawing.Size(70, 20);
this.txtOrders_OrderID.Tag = "OrderID";
this.txtOrders_OrderID.Data = this._controller.Orders.OrderID;
```

Common static properties you will see and edit through the designer:

- **Identity**: `Name` (the field name in `.Designer.cs`), `Tag` (Magic-style identifier kept for compatibility).
- **Layout**: `Location`, `Size`, `BoundTo` (parent group/grid), `Style` (`Flat`, `Standard`, etc.), `TabIndex`.
- **Appearance**: `BackColor`, `ForeColor`, `Border`, `BorderColor`, `Font`, `ColorScheme`, `FontScheme`.
- **Behavior**: `AllowFocus`, `Visible`, `Enabled`, `ReadOnly`, `RaiseClickBeforeFocusChange` (for buttons).
- **Data**: `Data = this._controller.Orders.OrderID;` — binds the control's value to a controller column. This is the link that drives the recompute pipeline (see `bindvalue-and-recompute.md`).
- **Text**: `Text` (button caption, label), `Format` (button display string), `Rtf` (rich-text label).

A textbox bound to a column is the most common case. The field is `Data` (the column reference) and `Tag` (the column's short name from Magic). Do not edit the `Data` line by hand in `.Designer.cs` — drag the column from the data sources tool window or pick it in the Properties pane.

### Static vs expression-bound

The Properties window in Visual Studio has two tabs that matter here:

- **Properties tab** — sets a static value, written into `.Designer.cs`.
- **Events tab** — events live here, including the `Bind...` events that turn a property into an expression.

If a property has a corresponding `Bind<Property>` event (`BindBackColor`, `BindForeColor`, `BindVisible`, `BindEnabled`, `BindReadOnly`, `BindFont`, `BindText`, `BindListSource`, ...), you can either set it statically or bind it to a method that recomputes its value.

## Expression-bound properties — the `Bind*` pattern

To make a property dynamic — for example a row whose foreground color depends on the order's day of week — go to the **Events** tab in Properties, find `BindForeColor`, type a method name, and press Enter. Visual Studio:

1. Generates a method stub in the **code-behind** (`XxxView.cs`).
2. Wires it up in `.Designer.cs` with `+= new Firefly.Box.UI.Advanced.BindingEventHandler<...>(...)`.

The method receives a strongly-typed `BindingEventArgs<T>` whose `Value` you set:

```csharp
// In XxxView.cs (code-behind)
private void IDontLikeMondays(object sender, ColorBindingEventArgs e)
{
    if (_controller.Orders.OrderDate.DayOfWeek == DayOfWeek.Monday)
        e.Value = Color.Red;
    else
        e.Value = Color.Green;
}
```

The matching wire-up in `.Designer.cs`:

```csharp
this.txtLetter.BindReadOnly += new Firefly.Box.UI.Advanced.BindingEventHandler<
    Firefly.Box.UI.Advanced.BooleanBindingEventArgs>(this.txtLetter_BindReadOnly);
```

(from `ENV/UI/V8CompatibleSort.View.designer.cs`).

The matching handler:

```csharp
private void txtLetter_BindReadOnly(object sender, BooleanBindingEventArgs e)
{
    e.Value = _controller._sc.Order == 0;
}
```

### Reading the event-args type

The `BindingEventArgs` carries the property type:

| Bind event | EventArgs |
|---|---|
| `BindBackColor`, `BindForeColor` | `ColorBindingEventArgs` (`e.Value` is `Color`) |
| `BindVisible`, `BindEnabled`, `BindReadOnly` | `BooleanBindingEventArgs` (`e.Value` is `bool`) |
| `BindText`, `BindFormat` | `StringBindingEventArgs` (`e.Value` is `string`) |
| `BindFont` | `FontBindingEventArgs` |
| `BindListSource` | `System.EventArgs` (you set `ListSource`/`ValueColumn`/`DisplayColumn` on the control inside the handler) |

A real `BindListSource` from `ShowOrdersView.cs`:

```csharp
void cboOrders_CustomerID_BindListSource(object sender, System.EventArgs e)
{
    var Customers_ = new Models.Customers();
    cboOrders_CustomerID.ListSource = Customers_;
    cboOrders_CustomerID.ValueColumn = Customers_.CustomerID;
    cboOrders_CustomerID.DisplayColumn = Customers_.CompanyName;
    cboOrders_CustomerID.ListOrderBy = Customers_.SortByCompanyName;
}
```

### Sender is (usually) noise

The first parameter is the control that fired the event. In practice you almost never use it — there is one method per control, and you reach the data through `_controller.<table>.<column>`. The transcript is explicit: "one is a sender which is the control for which it was evaluated, useless don't use it." Reach for `_controller` instead.

### Reusing one method on multiple controls

In the designer you can `Ctrl`-click several controls and then pick the same handler in their `BindForeColor` row. All of them get bound to the same method — a clean way to apply one "row coloring" rule to every textbox in a grid row.

### When the binding fires

Bind handlers fire whenever the underlying state changes — typically on row change, on column recompute, or after a handler that touched the bound expression. They do **not** fire continuously; the framework decides when to re-evaluate. See `bindvalue-and-recompute.md` for the full story on what counts as a change and how `Recompute()` interacts.

## Action events — `Click`, focus, validation, item-changed

Plain (non-`Bind`) events follow the same designer dance: pick the event in the Events tab, double-click (or type a name) and Visual Studio generates a handler stub plus the `+=` registration.

The most common are:

- **`Click`** — buttons. Args: `ButtonClickEventArgs`. The pattern in migrated code is to delegate to a controller command:
  ```csharp
  void btn_Click(object sender, ButtonClickEventArgs e)
  {
      e.Raise(_controller.ExpandCust);
  }
  void btnPrint_Click(object sender, ButtonClickEventArgs e)
  {
      e.Raise(_controller.Print);
  }
  ```
  (from `ShowOrdersView.cs`). `e.Raise(command)` raises a `CustomCommand` which the controller's `Handlers.Add(command).Invokes += ...` block on the controller side picks up. See `handlers-and-commands.md`.

  An ad-hoc `Click` that does work in-place is also legal:
  ```csharp
  private void button1_Click(object sender, ButtonClickEventArgs e)
  {
      MessageBox.Show("Order ID: " + _controller.Orders.OrderID);
  }
  ```

- **`GotFocus` / `LostFocus`** — control got/lost the keyboard focus. Use sparingly; most "leave field" logic in Magic is better expressed as a `Recompute` or a column expression.

- **`InputValidation`** — fires when a control loses focus after the user changed its value. The classic pattern is a mandatory check inside a Control Model (see below).

- **`ItemChanged`** — fires when the value the control is bound to changes. Useful on combo boxes and check boxes to react to user choice without going through the controller.

### `RaiseClickBeforeFocusChange`

You will see this on most buttons in the designer:

```csharp
this.btn.RaiseClickBeforeFocusChange = true;
```

It mirrors Magic's "Force True" on a Push event — the click fires even if focus has not been validated yet. Touch only if you know what you are doing.

### Why some events live on the controller and not the view

Anything that depends on `Form/Task` lifecycle (record entry, leave, save, validate, time event) belongs on the controller (`OnEnterRow`, `OnLeaveRow`, `OnSavingRow`, etc.). Anything tied to a specific control widget (a button click, a binding for a textbox color) belongs on the view. The dividing line is usually: *can a developer point to one specific control as the source?* If yes → view. If no → controller.

## Lifecycle and firing order — the short version

This is not exhaustive (the data side is in `bindvalue-and-recompute.md`), but enough to navigate code:

1. Controller `OnLoad` runs once. The `View = () => new XxxView(this);` factory is recorded but not yet invoked.
2. The form is shown. The view's constructor runs: `_controller = controller; InitializeComponent();`. `InitializeComponent` builds every control, applies static properties, and subscribes `Bind*`/`Click`/etc. handlers.
3. `OnEnterRow` on the controller — first row's data is loaded.
4. `Bind*` handlers fire to compute presentation values for the freshly entered row.
5. User interacts. Control events fire (`Click`, `ItemChanged`, `InputValidation`, focus). Bind handlers re-fire when their inputs change.
6. On row change: `OnLeaveRow` / `OnEnterRow` and the bind handlers re-fire for the new row.
7. On close: controller `OnUnLoad`.

When a click handler does `e.Raise(_controller.SomeCommand)`, the bound `Handlers.Add(SomeCommand).Invokes += ...` on the controller runs in that command's context — typically with row-locking and transaction semantics defined by the command's `Precondition` (see `Print` in `ShowOrders.cs`: `CustomCommandPrecondition.LeaveRowAndSaveToDatabaseAfterHandlerInvokation`).

## Control Models — reusable styled controls

Magic's GUI display models are migrated as **partial subclasses of a Firefly control**, living in `<Solution>Base/Views/Controls`. A migrated control model is just a small WinForms control that pre-sets properties and (optionally) handles events.

`Northwind.Views.Controls.Close` (from `NorthwindBase/Views/Controls/Close.cs`):

```csharp
public partial class Close : Shared.Theme.Controls.Button
{
    public Close()
    {
        InitializeComponent();
    }
    void this_Click(object sender, Firefly.Box.UI.Advanced.ButtonClickEventArgs e)
    {
        e.Raise(Command.CloseForm);
    }
}
```

Its `.Designer.cs` is the wiring:

```csharp
partial class Close
{
    void InitializeComponent()
    {
        this.ClickEventRegistrationErasesPreviouslyRegisteredClickHandlers = true;
        this.Format = "Close";
        this.Click += new Firefly.Box.UI.Advanced.ButtonClickEventHandler(this.this_Click);
    }
}
```

Pattern points:

- A control model **inherits from a `Shared.Theme.Controls.*` type** — `Button`, `TextBox`, `ComboBox`, `CompatibleGrid`, etc. The base class chosen at the top is the model's "fundamental type."
- The `[System.ComponentModel.Description("...")]` attribute carries the original Magic name into the toolbox.
- Property defaults go in `.Designer.cs`'s `InitializeComponent()`. To change them you open the model in the designer and use Properties; do not edit `.Designer.cs` by hand.
- Event handlers like `this_Click` raise a built-in or custom `Command`. The convention is to name the handler `this_<Event>`.
- Set `ClickEventRegistrationErasesPreviouslyRegisteredClickHandlers = true` on a control-model `Button` to make the model's click definitive (the default for migrated `Close`/`OK`).

Two small siblings in `NorthwindBase/Views/Controls`:

```csharp
public partial class OK : Shared.Theme.Controls.Button
{
    public OK() { InitializeComponent(); }
    void this_Click(object sender, ButtonClickEventArgs e) { e.Raise(Command.Select); }
}

public partial class V9CompatibleDefaultTable : Shared.Theme.Controls.CompatibleGrid
{
    public V9CompatibleDefaultTable() { InitializeComponent(); }
}
```

The grid model's `InitializeComponent` is purely property defaults:

```csharp
void InitializeComponent()
{
    this.ActiveRowStyle = Firefly.Box.UI.GridActiveRowStyle.Border;
    this.AllowUserToReorderColumns = false;
    this.Border = Firefly.Box.UI.ControlBorderStyle.Thin;
    this.ColumnSeparators = true;
    this.DrawPartialRow = false;
    this.HorizontalScrollbar = false;
    this.RowSeparators = true;
    this.UseVisualStyles = false;
    this.WidthByColumns = true;
}
```

### Using a control model in a view

The model is not in the toolbox by default. To use one:

1. Open the target view's designer.
2. Right-click the toolbox, **Add Tab**, name it (`MyControls` is conventional).
3. Right-click on empty form area (not on a control), **Add controls to toolbox**.
4. Browse to the `bin` folder and pick `<Solution>Base.dll`.
5. Expand the namespace (e.g. `Northwind.Views.Controls`), tick the controls, **Add to toolbox**.
6. Drag onto the form like any other control.

The result in `.Designer.cs` is a normal field of the model's type:

```csharp
Northwind.Views.Controls.Close btn_;
// ...
this.btn_ = new Northwind.Views.Controls.Close();
this.btn_.Location = new System.Drawing.Point(410, 380);
this.btn_.Name = "btn_";
this.btn_.RaiseClickBeforeFocusChange = true;
this.btn_.Size = new System.Drawing.Size(69, 23);
```

(from `ShowOrdersView.Designer.cs`).

### Creating a new control model

In `<Solution>Base/Views/Controls`:

1. **Add → New Item → BaseControl** template. Name it (e.g. `MandatoryTextBox`).
2. The class opens in designer. Press F7 to see the code. Change the base class from the template default (`TextBox`) to whatever fundamental control you need (`Button`, `ComboBox`, ...).
3. In the designer, set defaults via the Properties pane.
4. In the Events tab, wire whatever events the model should own — for example `InputValidation` on a `MandatoryTextBox` to enforce a non-empty value.
5. Build the `Base` project, then the startup project. The new control becomes available in **Add controls to toolbox**.

### Changing a control's model after the fact

Right-click a control on the form, **Change Control Type**. The dialog lists compatible models. Tick **Show All Types** to switch the fundamental type entirely (e.g. textbox to combo). The video for this is short — the dialog does the rewrite of `.Designer.cs` for you.

## Common patterns and gotchas

- **Use `_controller` for state, not the `sender` argument.** The `sender` parameter on every event is the control. You almost never want it. The right access is `_controller.Orders.OrderID` (column), `_controller.SomeCommand` (custom command), `_controller.SomeMethod()` (logic).
- **Don't write logic in `.Designer.cs`.** Visual Studio rewrites that file whenever the designer is opened. Put your event handler bodies in `XxxView.cs` (the code-behind partial). Put your business logic on the controller, not the view.
- **One handler can serve many controls.** Select multiple controls in the designer and assign the same `BindForeColor` (or any event) — useful for whole-row coloring.
- **`Data = this._controller.<table>.<column>` is the data binding.** The `BindValue` / recompute story builds on this; do not confuse it with `BindText` (which sets a textual property by expression).
- **Buttons that fire commands use `e.Raise(_controller.<Command>)`.** Don't call `_controller.<HandlerMethod>()` directly — you would skip the command's preconditions (row save, transaction, leave row).
- **A control model is a normal partial class.** You can read what it does just by opening its `.cs` and `.Designer.cs` — there is no magic beyond the `[Description]` attribute and the toolbox registration trick.
- **`InitializeComponent()` is the wire-up.** When you wonder "why does this textbox change color on Mondays" — search `XxxView.Designer.cs` for the field name, find its `BindForeColor +=` line, follow the method name into `XxxView.cs`.
- **`partial class` across `.cs` and `.Designer.cs`** lets fields declared in one file be used from the other. The code-behind sees `txtOrders_OrderID` even though that field is declared in `.Designer.cs`.
- **`RaiseClickBeforeFocusChange = true` is the migrated default for buttons** (you will see it on every migrated button). Do not strip it without a reason.
- **The `Tag` on a control matches the Magic field name.** Useful when grepping a `.Designer.cs` for "where did `OrderID` end up on this form."

## Quick navigation cheatsheet

| You're looking for | Where to look |
|---|---|
| What controls are on the form, and their layout/static props | `XxxView.Designer.cs` → field declarations + `InitializeComponent()` |
| The `Bind*` / `Click` / `InputValidation` handler bodies | `XxxView.cs` (code-behind) |
| Which controller method a button raises | `XxxView.cs` → the button's `_Click` handler → `e.Raise(_controller.X)` |
| Which `Handlers.Add(X)` handles that command | The controller `.cs` → `Handlers.Add(X).Invokes += ...` |
| The list of properties available on a migrated control | The base class (e.g. `Shared.Theme.Controls.TextBox`) and its parents in the `Firefly.Box.UI` hierarchy |
| A reusable styled control (control model) | `<Solution>Base/Views/Controls/*.cs` |
| The Magic-side name of a control | The control's `Tag` value, or its field name (`txtOrders_OrderID` ⇢ `OrderID`) |
