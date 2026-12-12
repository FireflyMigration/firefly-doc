# Selection Lists and List Controls

## When to read this

Read this when you need to understand how a migrated screen offers the user a fixed set of choices, picks a value from a related table, or "zooms" from one screen to a child picker that returns a value. The migrated runtime collapses several Magic concepts — option columns, link with "select" mode, Zoom, and the F5 selection list — into two distinct (but adjacent) C# patterns: **list controls** (`ComboBox`, `ListBox`, `RadioButton`, `TabControl`) bound to either static value strings or to a database table via `ListSource`/`ValueColumn`/`DisplayColumn`, and **selection-list controllers** (a regular `UIControllerBase` with `AllowSelect = true` plus an `OnSavingRow` that copies the selected key back into a parameter passed by the caller). Pair this with `uicontroller-fundamentals` for the controller plumbing it builds on, and `bindvalue-and-recompute` if you need a list's filter (`ListWhere`) to react to other columns.

## The two distinct concepts

The thing to internalize before reading code: a **list control** is a UI widget that shows multiple values inline on the form — the user picks one without leaving the screen. A **selection list** is an entire child controller that opens, lets the user navigate rows, and returns one row's key into a column on the calling screen.

| | List control (ComboBox / ListBox / RadioButton / TabControl) | Selection list controller |
|---|---|---|
| Where it lives | A control on the View | A separate `UIController` (e.g. `SelectShipper`) |
| User experience | Drop-down or radio set on the current form | A new form opens, user navigates rows, presses Enter / Select |
| Wiring | `ListSource = entity; ValueColumn = ...; DisplayColumn = ...` | `AllowSelect = true; OnSavingRow { _param.Value = current; }` |
| Triggered by | The control is on the form | The `Expand` event of a column or control (F5 / double-click / Zoom button) |
| Source data | Either static `Values`/`DisplayValues` strings, or an entity | Always an entity (the controller's `From`) |

These overlap in one practical case: a `ComboBox` whose `ListSource` is a small lookup table is "good enough" most of the time. A selection list controller is what you reach for when the user needs to search, sort, filter, or see additional columns before committing to a choice.

## List controls: static `Values` and `DisplayValues`

The simplest list control is a `ComboBox` bound to a column, with a hard-coded set of options. Two properties, both strings of comma-separated values, drive what the user sees:

- `Values` — the values written into the bound column when the user makes a selection.
- `DisplayValues` — what the user sees in the drop-down. Position-matched to `Values`.

Set in the form designer:

```csharp
// (designer)
comboBox1.Values = "1,2,3";
comboBox1.DisplayValues = "Noam,Yoni,Eran";
```

When the user picks "Yoni" the bound column receives `2`. If `DisplayValues` is unset, the user sees the raw `Values`.

If `Values` itself is unset, the runtime falls back to the bound column's `InputRange`:

```csharp
public readonly NumberColumn OurDataInCombo = new NumberColumn
{
    InputRange = "4,5,6"
};
```

A `ComboBox` bound to `OurDataInCombo` with no `Values` set will offer 4, 5, 6. Anything explicitly set on the control's `Values` overrides the column's `InputRange`.

## List controls: dynamic `Values` via `BindValues` / `BindDisplayValues`

When the option set itself needs to react to other columns, the static string properties are replaced by handlers on the View:

```csharp
private void comboBox1_BindValues(object sender, StringBindingEventArgs e)
{
    e.Value = _controller.Values;
}

private void comboBox1_BindDisplayValues(object sender, StringBindingEventArgs e)
{
    e.Value = _controller.DisplayValues;
}
```

`_controller.Values` and `_controller.DisplayValues` here are local `TextColumn`s on the controller. As the user (or other code) changes them, the combo's options recompute. This is the same reactive model `BindValue` uses for column data — see `bindvalue-and-recompute` for the mental model. The handler shape is `StringBindingEventArgs`, with `e.Value` as the target.

## List controls: binding to a database table (`ListSource`)

For most production combo boxes, the option set comes from a database entity. Three properties are required (a fourth, `ListWhere`, is common):

- `ListSource` — the entity whose rows become combo options.
- `ValueColumn` — the column from that entity that goes into the bound column when the user selects a row.
- `DisplayColumn` — the column the user sees in the drop-down.

The wiring lives in the **code-behind of the View**, either in the constructor or in a `BindListSource` event handler. From `Northwind.Orders/Views/ShowOrdersView.cs`:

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

And from `Northwind.Orders/Views/ShowOrdersDetails.cs`:

```csharp
void cboOrder_Details_ProductID_BindListSource(object sender, System.EventArgs e)
{
    var Products_ = new Models.Products();
    cboOrder_Details_ProductID.ListSource = Products_;
    cboOrder_Details_ProductID.ValueColumn = Products_.ProductID;
    cboOrder_Details_ProductID.DisplayColumn = Products_.ProductName;
    cboOrder_Details_ProductID.ListOrderBy = Products_.SortByProductName;
}
```

A few things to notice about both examples:

- The entity is created locally inside the handler (`var Products_ = new Models.Products();`). It is **not** the controller's main entity — the combo iterates this private instance independently of the row the controller is parked on.
- `ListSource` is the entity object itself, not a column.
- `ValueColumn` and `DisplayColumn` come from that same entity. The ID goes into the bound column on selection; the display column is what the user sees.
- `ListOrderBy` accepts a sort defined on the entity (`SortByCompanyName`, `SortByProductName` are generated from the index list of the entity).

### The constructor-init alternative

Instead of `BindListSource`, the same three lines can sit in the View constructor:

```csharp
public ControlsDemoView(ControlsDemo controller)
{
    _controller = controller;
    InitializeComponent();

    cmbCustomer.ListSource = _controller.Customers;
    cmbCustomer.ValueColumn = _controller.Customers.CustomerID;
    cmbCustomer.DisplayColumn = _controller.Customers.CompanyName;

    cmbEmployee.ListSource = _controller.Employees;
    cmbEmployee.ValueColumn = _controller.Employees.EmployeeID;
    cmbEmployee.DisplayColumn = _controller.Employees.LastName;

    cmbShipper.ListSource = _controller.Shippers;
    cmbShipper.ValueColumn = _controller.Shippers.ShipperID;
    cmbShipper.DisplayColumn = _controller.Shippers.CompanyName;
}
```

This form reuses entities already declared on the controller (`_controller.Customers` etc.) instead of allocating new instances per combo. Use it when the lookup entity is a stable, app-wide list and you want one cache. Use the `BindListSource` form when the list options need to refresh every time the combo is opened.

## `ListWhere` and `ListOrderBy`

Two further properties shape what the user sees in the drop-down:

```csharp
cmbCustomer.ListSource = _controller.Customers;
cmbCustomer.ValueColumn = _controller.Customers.CustomerID;
cmbCustomer.DisplayColumn = _controller.Customers.CompanyName;
cmbCustomer.ListWhere.Add(_controller.Customers.Country.IsEqualTo("UK"));
```

- `ListWhere` is a filter collection (same shape as a controller's `Where`). Add filter expressions to it — the combo will only show rows matching all of them.
- `ListOrderBy` accepts either a single sort (`= p.SortByProductName`) or sort fragments (`ListOrderBy.Add(p.ProductName)`).

A common pattern in `BindListSource`:

```csharp
private void myCombo_BindListSource(object sender, EventArgs e)
{
    var p = new Models.Products();
    myCombo.ListSource = p;
    myCombo.ValueColumn = p.ProductID;
    myCombo.DisplayColumn = p.ProductName;
    myCombo.ListWhere.Add(p.CategoryID.IsEqualTo(1));
    myCombo.ListOrderBy = p.SortByProductName;
}
```

## TabControl, ListBox, RadioButton — same `Expand` shape

`TabControl`, `ListBox`, and `RadioButton` are list controls in the migrated runtime sense — they all expose `Expand` events through the same `ENV.Utilities.ControlHelper` plumbing the `ComboBox` uses. From `ENV/UI/TabControl.cs`:

```csharp
public new event System.Action Expand
{
    add { _helper.Expand += value; }
    remove { _helper.Expand -= value; }
}
```

This means a `TabControl` can have an `Expand` event handler attached, and the same `Zoom` UX (F5 / double-click / status-bar Zoom indicator) applies. In practice, `TabControl`'s data wiring is positional — its bound column drives which tab is active rather than which row is showing — but the `_Expand` hook is available on all four control types when you need a selection-list behind the control.

## Selection list pattern: the callee shape

A selection-list controller is a regular `UIControllerBase` with five distinguishing characteristics. Read `Northwind.Customers/ShowCustomers.cs` end-to-end as a real example:

```csharp
public class ShowCustomers : UIControllerBase, IShowCustomers
{
    internal readonly Models.Customers Customers = new Models.Customers { AllowRowLocking = true };
    readonly Types.CustomerID pi_CustomerID = new Types.CustomerID("pi.Customer ID");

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
        Columns.Add(Customers.Address);
        Columns.Add(Customers.City);
        Columns.Add(Customers.Phone);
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

The five marks of a selection list:

1. **`AllowSelect = true`** in `OnLoad`. This tells the runtime "this controller can be used as a picker" — Enter, double-click, and the Select command will trigger `OnSavingRow` and exit instead of the usual save/exit flow.
2. **A parameter column on the controller** (`pi_CustomerID` here, of the migrated `Types.CustomerID` text-column type) plus `MarkParameterColumns(...)`. This is the slot the caller fills with the current value; on exit, the controller writes the chosen key into it.
3. **A `Run(TextParameter ppi_CustomerID = null)` method** that calls `BindParameter(...)` to wire the incoming caller's column to the local parameter column. See `methods-and-parameters` for the `BindParameter` mechanics.
4. **An `OnSavingRow` override** that copies the current row's key into the parameter:
   ```csharp
   if (u.KBGet(1) == Command.Select)
       pi_CustomerID.Value = Customers.CustomerID;
   ```
   The `u.KBGet(1) == Command.Select` guard is the migrated way of asking "did the user actually pick this row, or are we exiting for some other reason?" — `OnSavingRow` is also called when the user just navigates away. Without the guard you'd overwrite the caller's value on every row exit.
5. **Browse-mode plumbing** (`AllowDelete/Insert/Update = false` and `Activity = Activities.Browse`) so the selection list can't accidentally edit the lookup table. `ShowCustomers` above leaves `AllowSelect = true` on a regular update-mode controller — that's a "either browse or pick" controller. A pure selection-list controller hardens it:
   ```csharp
   protected override void OnLoad()
   {
       Activity = Activities.Browse;
       AllowDelete = false;
       AllowInsert = false;
       AllowUpdate = false;
       AllowSelect = true;
       View = () => new Views.SelectShippersView(this);
   }
   ```
   Or, equivalently, use `AllowActivitySwitch = false` to lock the user into the initial Browse activity instead of disabling the three CRUD flags individually.

## Selection list pattern: returning the value (alternative shape)

`ShowCustomers` above uses the `BindParameter` route, which is the migration's preferred shape because it integrates with the broader parameter system. There's a simpler hand-rolled shape that appears in tutorials and in some code:

```csharp
public class SelectCustomers : UIControllerBase
{
    public readonly Models.Customers Customers = new Models.Customers();
    internal TextColumn _CustomerID = new TextColumn();   // class-level holder

    public SelectCustomers()
    {
        From = Customers;
    }

    public void Run(TextColumn customerId)
    {
        _CustomerID = customerId;                          // hold the reference
        StartOnRowWhere.Add(Customers.CustomerID.IsEqualTo(_CustomerID));
        Execute();
    }

    protected override void OnLoad()
    {
        Activity = Activities.Browse;
        AllowDelete = false;
        AllowInsert = false;
        AllowUpdate = false;
        AllowSelect = true;
        View = () => new Views.SelectCustomersView(this);
    }

    protected override void OnSavingRow()
    {
        _CustomerID.Value = Customers.CustomerID;
    }
}
```

The mechanic is the same — a class-level `_CustomerID` field holds a reference to the **caller's column** so that on exit, writing `_CustomerID.Value = Customers.CustomerID` updates the caller's column too. Two things often confuse people reading this for the first time:

- **`_CustomerID = customerId` is a reference assignment, not a value copy.** After this line, `_CustomerID` and `customerId` are the same column object. Setting `.Value` on either sets it on both.
- **`_CustomerID` must be declared at class level**, not inside `Run`. Otherwise `OnSavingRow` (which runs later, in a different scope) can't see it.

## `StartOnRowWhere` — parking on the current value

Both shapes use `StartOnRowWhere` to make sure the picker opens parked on the row whose key matches the value the caller already had:

```csharp
public void Run(NumberColumn shipperID)
{
    _shipperID = shipperID;
    StartOnRowWhere.Add(Shippers.ShipperID.IsEqualTo(shipperID));
    Execute();
}
```

`StartOnRowWhere` accepts the same filter expressions as `Where`, but it's evaluated only once at startup to position the cursor — it doesn't restrict what the user can navigate to. If no row matches, the controller falls back to the first row (or fails, depending on `StartFromFirstRowIfStartOnRowWhereFails`).

## Calling a selection list: the `Expand` event on a control

Triggering the picker happens through the `Expand` event of a control on the calling form. F5, double-click, the Zoom indicator in the status bar, and the `ShowExpandButton` arrow all funnel into this single event. From the example in the docs:

```csharp
// In the View's code-behind
private void txtShipVia_Expand()
{
    new SelectShippers().Run(_controller.Orders.ShipVia);
}
```

The signature is parameterless and returns void. Inside, you instantiate the picker and call its `Run`, passing the column the picker should update. As soon as `Expand` is wired, the user sees a "Zoom" indication on the status bar when parked on this control.

`ShowExpandButton = true` adds a small drop-down arrow next to the control as a visual hint:

```csharp
this.textBox3.ShowExpandButton = true;   // designer-generated
```

This is purely a UX affordance — it does not add behavior. The behavior is the `Expand` handler.

## Calling a selection list: the `Expand` event on a column type

There is a more general place to register the picker: the column type's constructor. From `NorthwindBase/Types/CustomerID.cs`:

```csharp
public class CustomerID : TextColumn
{
    public CustomerID(string name = "Customer ID", string format = "5", string caption = null)
        : base(name, format, caption)
    {
        Expand += () => Create<Customers.IShowCustomers>().Run(this);
    }
}
```

And `Types/ProdID.cs`:

```csharp
public class ProdID : NumberColumn
{
    public ProdID(string name = "Prod ID", string format = "10", string caption = null)
        : base(name, format, caption)
    {
        Expand += () => Create<Products.IShowProducts>().Run(this);
    }
}
```

This says "**every time** a column of this type appears in any controller, the user can Zoom from it to the corresponding picker." `Create<IShowCustomers>()` resolves the picker through the abstract factory (so `Northwind.Customers/ShowCustomers.cs` doesn't have to be referenced directly — the interface in `NorthwindInterfaces` is what's needed at compile time). `this` is the column itself, which becomes the `TextParameter` the picker updates.

The two interfaces look like:

```csharp
// NorthwindInterfaces/Customers/IShowCustomers.cs
public interface IShowCustomers
{
    void Run(TextParameter ppi_CustomerID = null);
}
```

This is why `ShowCustomers` is both a regular browse screen *and* the selection-list target — by setting `AllowSelect = true`, a single controller serves both roles. When called from a menu, the user browses and edits; when called from another column's `Expand`, the user picks and the value is returned.

A practical consequence: when reading migrated code, if you want to know "what does Zoom do on this column?", look first at the column's type definition (in the `Types/` folder of the project's base library), not at the form's code-behind.

## `ENV.Utilities.SelectionList.Show` — the generic helper

Building a dedicated controller for every lookup gets tedious. `ENV.Utilities.SelectionList.Show` is a generic, ad-hoc selection-list dialog that constructs a browse-mode UI on the fly. From the source in `tmp/Dotnet/ENV/Utilities/SelectionList.cs`:

```csharp
public static void Show<T>(
    TypedColumnBase<T> dataColumn,
    ENV.Data.Entity e,
    TypedColumnBase<T> valueColumn,
    params ColumnBase[] descriptionColumns)
{
    new SelectionListClass<T>(e, valueColumn, descriptionColumns).Run(dataColumn);
}
```

Four parameters:

1. `dataColumn` — the column on the calling form to update (the same role as the parameter to a selection-list controller).
2. `e` — the entity to browse.
3. `valueColumn` — the column on `e` whose value goes back into `dataColumn` on selection.
4. `descriptionColumns` — zero or more additional columns to show in the picker grid (`params`, so just list them).

Usage in an `_Expand` handler:

```csharp
private void txtShipVia_Expand()
{
    var Shippers = new Models.Shippers();
    ENV.Utilities.SelectionList.Show(
        _controller.Orders.ShipVia,
        Shippers,
        Shippers.ShipperID,
        Shippers.CompanyName);
}
```

That's it — no separate controller, no view, no XML, no designer. The helper builds a centred form with a grid containing `valueColumn` and any `descriptionColumns`, plus a "Choose" button. Internally it creates a `UIControllerBase` with `AllowSelect = true`, `Activity = Activities.Browse`, all CRUD disabled, and the same `OnSavingRow` shape as a hand-rolled picker:

```csharp
protected override void OnSavingRow()
{
    if (u.KBGet(1) == Firefly.Box.Command.Select)
        _dataColumn.Value = _valueColumn.Value;
}
```

`StartOnRowWhere` is also handled automatically — it parks on the row matching the current value of `dataColumn`.

There are two more overloads for the cases where you need them:

```csharp
// With a custom sort
public static void Show<T>(
    TypedColumnBase<T> dataColumn,
    ENV.Data.Entity e,
    TypedColumnBase<T> valueColumn,
    Sort orderBy,
    params ColumnBase[] descriptionColumns);

// With a static filter
public static void Show<T>(
    TypedColumnBase<T> dataColumn,
    ENV.Data.Entity e,
    TypedColumnBase<T> valueColumn,
    FilterBase staticFilter,
    params ColumnBase[] descriptionColumns);
```

Use `SelectionList.Show` for any lookup where you don't need:

- Custom event handling (`OnEnterRow`, etc.)
- Multi-line expand logic
- Editable/insertable lookups
- Customised view (multiple grids, branding, embedded business process, etc.)

For everything else — i.e. the screens you actually want users to spend time in — write a real selection-list controller.

## Common patterns and gotchas

- **`u.KBGet(1) == Command.Select` is the "did they actually pick" guard.** Without it, `OnSavingRow` will overwrite the caller's value every time the user navigates away from a row. This is the single most common bug in hand-written selection lists.
- **Class-level vs `Run`-level holder.** The parameter column variable must be a field on the controller, not a local in `Run`. `OnSavingRow` runs later and in a different scope; a local would be out of reach. The migration tooling sometimes generates `_FieldName` fields with leading underscores by convention (`_CustomerID`, `_shipperID`) — this is a style cue, not a requirement.
- **`Run(NumberColumn shipperID)` is reference passing, not value passing.** Inside `Run`, `_shipperID = shipperID` makes both names point at the same column object. Setting `.Value` on either updates the caller's column. Don't try to "copy out and back" — the runtime relies on the reference.
- **`AllowSelect = true` is what makes Enter/double-click "pick".** Without it, Enter just commits the row and `OnSavingRow` runs in normal save mode — `Command.Select` will never be `KBGet(1)`. If a selection list "doesn't return", check that `AllowSelect = true` is in `OnLoad`.
- **The Browse activity defends against accidental edits.** A migrated selection-list controller without `Activity = Activities.Browse` and `AllowDelete/Insert/Update = false` is a footgun — the user can press Insert and edit your lookup table, then "select" their accidental changes back into the caller. Either set the four flags, or use `AllowActivitySwitch = false` to lock the initial Browse mode.
- **`StartOnRowWhere` for park, `Where` for filter.** `StartOnRowWhere` is one-shot positioning; `Where` is a permanent filter that hides rows. Mixing them up means either the picker opens on the wrong row or the user can't see the row they need.
- **`ListSource` and a selection-list controller solve different problems.** A `ComboBox` with `ListSource = entity` is always inline; the user can't filter or sort beyond what `ListWhere`/`ListOrderBy` set up at design time. A selection-list controller opens a full screen with the runtime's incremental search, sort-by-column, and filter UI. If users complain that "the combo is too small" or "I can't search", that's the signal to switch from a `ComboBox.ListSource` to an `Expand`-triggered selection list.
- **`new Models.Customers()` inside `BindListSource` is intentional.** That entity is for the combo's data only; it iterates independently of the controller's main entity. Reusing the controller's entity in a `BindListSource` will cause the combo's iteration to fight with the screen's row position.
- **`Expand` on a column type is global.** Setting `Expand += ...` in a column type's constructor (e.g. `Types/CustomerID.cs`) makes Zoom available wherever that type appears across the whole app. This is usually what you want — it's why migrated apps have consistent "F5 always works on a Customer ID" behaviour. But it also means changing the picker behind a type changes it everywhere; check usages before refactoring.
- **`ShowExpandButton` is decorative.** It only changes the visual hint. It does not register a handler. If you set it on a control with no `Expand` wiring, the arrow will appear but pressing it does nothing.
- **`ListWhere` and `ListOrderBy` participate in the recompute fabric.** If you write `combo.ListWhere.Add(p.CategoryID.IsEqualTo(_controller.SelectedCategory))`, the option set will refresh whenever `_controller.SelectedCategory` changes — same model as `BindValue` (see `bindvalue-and-recompute`).
- **`Values` overrides `InputRange`; `DisplayValues` is parallel to whichever wins.** A combo with both `InputRange = "1,2,3"` on the column and `Values = "7,8,9"` on the control will show 7, 8, 9. The `DisplayValues` strings line up by index against the winning value list, not against any other slot.
