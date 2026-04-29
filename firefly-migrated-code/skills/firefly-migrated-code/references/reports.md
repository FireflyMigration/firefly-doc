# Reports

## When to read this

Read this when you encounter a class whose name starts with `Print_` (or anything that pairs a controller with a `Printing.*Layout` partial class), when a Magic uniPaaS **report task** was migrated and you need to recognize what it does, or when you need to add page numbers, dates, headers/footers, or grouping behaviour to a migrated report. A report in migrated code is just a `BusinessProcessBase` whose row loop calls `WriteTo` against a layout's named sections — once you know that shape, the rest is layout sections and group events. Pairs with `businessprocess` (every report inherits the same lifecycle and data-view conventions) and with the **cookbook** for printing recipes such as putting the total page count on every page, conditional new-page breaks, and similar tricks.

## What a migrated report is

A report is **a `BusinessProcessBase` plus a layout**. There is no separate `Report` base class. The controller iterates rows like any other BusinessProcess, and on each row it asks the layout to write one or more named sections to a `PrinterWriter` stream. The layout is a `partial class` (designer-generated) that derives from a shared `ReportLayout` base — for Northwind it is `Northwind.Shared.Theme.Printing.ReportLayout`.

That gives a migrated report three moving parts:

1. **The controller** (`Print_Orders.cs`) — a `BusinessProcessBase` with `From`, `Relations`, `OrderBy`, `Columns.Add(...)`, `OnLoad`, `OnLeaveRow`, and group event wiring.
2. **The layout code-behind** (`Printing/Print_OrdersC1.cs`) — usually a tiny `partial class` that just stores the controller reference and calls `InitializeComponent()`.
3. **The layout designer** (`Printing/Print_OrdersC1.Designer.cs`) — generated; defines the named sections (`Body`, `Header`, `Footer`, `Customer`, etc.) and the controls placed on each.

The controller pulls the layout in through a small `Cached<>()` accessor and a `PrinterWriter` stream, then calls `_layout.SectionName.WriteTo(_printer)` at the right moments.

## Controller shape (Northwind-grounded)

The full migrated `Print_Orders` from `tmp/Dotnet/Northwind.Orders/Print_Orders.cs`:

```csharp
using Firefly.Box;
using ENV.Data;
using ENV;
namespace Northwind.Orders
{
    /// <summary>Print - Orders(P#7)</summary>
    /// <remark>Last change before Migration: 10/06/2008 16:03:35</remark>
    public class Print_Orders : BusinessProcessBase
    {
        #region Models
        internal readonly Models.Orders Orders = new Models.Orders { ReadOnly = true };
        internal readonly Models.Customers Customers = new Models.Customers { AllowRowLocking = true, Cached = true };
        #endregion
        #region Streams
        ENV.Printing.PrinterWriter _ioPrint_Order;
        #endregion
        #region Layouts
        Printing.Print_OrdersC1 _layout => Cached<Printing.Print_OrdersC1>();
        #endregion
        public Print_Orders()
        {
            Title = "Print - Orders";
            InitializeDataView();
            InitializeGroups();
        }
        void InitializeDataView()
        {
            From = Orders;

            Relations.Add(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID));

            OrderBy = Orders.SortByCustomerID;
            #region Column Selection
            Columns.Add(Orders.OrderID);
            Columns.Add(Orders.CustomerID);
            // ... more columns ...
            Columns.Add(Orders.ShipCountry);
            #endregion
        }
        protected override void OnLoad()
        {
            RowLocking = LockingStrategy.OnRowLoading;
            TransactionScope = TransactionScopes.Task;
            OnDatabaseErrorRetry = true;
            Activity = Activities.Browse;
            AllowUserAbort = true;

            _ioPrint_Order = new ENV.Printing.PrinterWriter() {
                Name = "Print - Order",
                PageHeader = _layout.Header,
                PrinterName = Shared.Printing.Printers.Printer1.PrinterName,
                PrintPreview = true
            };
            Streams.Add(_ioPrint_Order);
        }
        void InitializeGroups()
        {
            Groups.Add(Orders.CustomerID).Enter += () =>
            {
                _layout.Customer.WriteTo(_ioPrint_Order);
            };
        }
        protected override void OnLeaveRow()
        {
            _layout.Body.WriteTo(_ioPrint_Order);
        }
        #region Expressions
        internal Number Exp_2() => _ioPrint_Order.Page;

        internal Date Exp_3() => Date.Now;
        #endregion
    }
}
```

The pieces a report controller almost always has:

- **A `PrinterWriter` field** — `ENV.Printing.PrinterWriter _ioPrint_Order;`. Migrated names for this field follow `_io<Something>` from the Magic IO name; in hand-written examples it is usually called `_printer` or `_Printer`. They are the same thing.
- **A layout accessor** — `Printing.Print_OrdersC1 _layout => Cached<Printing.Print_OrdersC1>();`. The `Cached<>()` call returns the single instance bound to this controller. In hand-written examples it is sometimes a plain field initialised in `OnLoad`:

  ```csharp
  Printing.Print_OrdersC1 _layout;
  protected override void OnLoad()
  {
      _layout = new Printing.Print_OrdersC1(this);
      _Printer = new PrinterWriter { PrintPreview = true };
      Streams.Add(_Printer);
  }
  ```

  Both shapes are valid. Migrated code uses the `Cached<>()` form.
- **`OnLoad` builds the `PrinterWriter`** with the properties the report needs (`PrintPreview`, `PrinterName`, `PageHeader`, `PageFooter`, `Copies`, `FileName`, `PDF`, ...) and adds it to `Streams` so the final page is flushed and resources are released when the controller ends. **Always `Streams.Add(_ioPrint_Order);`** — leaving it out means the last page will not flush.
- **`OnLeaveRow` writes the detail section** — `_layout.Body.WriteTo(_ioPrint_Order);`. If there is per-row logic (computed totals, conditional rows), it lives here. From `Print_Order.cs`:

  ```csharp
  protected override void OnLeaveRow()
  {
      if (Order_Details.Quantity > 0)
      {
          vOrderTotal.Value = vOrderTotal + Order_Details.UnitPrice * Order_Details.Quantity - Order_Details.Discount;
          _layout.Detail.WriteTo(_ioPrint_Order);
      }
  }
  ```

- **Expression methods** — small `internal` (or `public`) methods such as `Exp_2() => _ioPrint_Order.Page;` and `Exp_3() => Date.Now;`. The layout's controls bind to these by name; they are the migrated form of Magic expressions.

The constructor splits initialisation into `InitializeDataView()` and `InitializeGroups()` purely as a code-organisation convention — both run during `new Print_Orders()`. Hand-written reports usually inline both into the constructor.

## Date and Page Number

Date and page number are **plain methods on the controller** that the layout binds to. There is no special "system field" for them.

```csharp
internal Number Exp_2() => _ioPrint_Order.Page;
internal Date   Exp_3() => Date.Now;
```

Hand-written equivalents from the docs use friendlier names:

```csharp
public Number Page() => _Printer.Page;
public Date   CurrentDate() => Date.Now;
```

`PrinterWriter.Page` is a property that returns the current 1-based page index while the report is running. `Date.Now` is the `Firefly.Box.Date` "today" value (see the `datatypes` reference for Date semantics).

To put them on the page, the layout's column wizard binds a label/text-box control to the method. There is **nothing else** in the controller — the property just has to exist and return the right type.

For *total page count on every page* (the "page X of Y" pattern) see the cookbook — that requires running the report twice or using a deferred field, and is treated as a recipe.

## Sections

A layout always has at least one section called `Body`. Sections are added in the layout designer (Add Section button), each gets a name, and that name becomes a property on the layout class — `_layout.Body`, `_layout.Header`, `_layout.Footer`, `_layout.Customer`, `_layout.ShipCityHeader`, etc. The controller writes them with `WriteTo`:

```csharp
_layout.Body.WriteTo(_ioPrint_Order);
```

Two section properties are special and are passed to the `PrinterWriter` rather than written explicitly:

- **`PageHeader`** — printed at the top of every page automatically.
- **`PageFooter`** — printed at the bottom of every page automatically.

```csharp
_Printer = new PrinterWriter
{
    PrintPreview = true,
    PageHeader = _layout.PageHeader,
    PageFooter = _layout.PageFooter
};
```

Once a section is wired as `PageHeader` or `PageFooter`, **do not also call `WriteTo` on it** from a row event — it is already taken care of for every page break.

There is also a per-section `PageHeader` boolean property (set in the layout designer, not on the `PrinterWriter`). When `true`, the print engine searches upwards through the layout's sections at every page break for sections marked `PageHeader = true` and reprints them. This is how a group title that started on page 1 reappears at the top of page 2 — see the Groups section below for the "X continued" pattern that exploits it.

## Groups

A *group* is a collection of consecutive rows that share the same value in a chosen column (the "break" column). Groups raise `Enter` when the value changes (start of group) and `Leave` when the next change is detected (end of group). They are the migrated equivalent of Magic group-level events.

Two prerequisites:

1. **Sort the data on the group column** with `OrderBy` — otherwise "consecutive rows with the same value" is meaningless and the group will fire repeatedly. The `Print_Orders` constructor uses a sort named `Orders.SortByCustomerID` so the customer group fires correctly.
2. **Register the group** with `Groups.Add(column)` (or index it via `Groups[column]`).

Hooking both edges from the migrated `Print_Order.cs`:

```csharp
void InitializeGroups()
{
    Groups.Add(Order_Details.OrderID).Enter += () =>
    {
        vOrderTotal.Value = 0;
        _ioPrint_Order.NewPage();
        _layout.Header.WriteTo(_ioPrint_Order);
    };
    Groups[Order_Details.OrderID].Leave += () =>
    {
        _layout.Footer.WriteTo(_ioPrint_Order);
    };
}
```

The conventional usage:

- **`Enter`** — reset accumulator columns, optionally force a new page (`_ioPrint_Order.NewPage()`), write the group header section.
- **`OnLeaveRow`** — accumulate totals and write the detail section.
- **`Leave`** — write the group footer section (which displays the accumulated totals).

A worked accumulator pattern (from the doc walkthrough):

```csharp
public readonly NumberColumn OrdersPerCity = new NumberColumn("Orders Per City");

public Print_Orders()
{
    Groups[Orders1.ShipCity].Enter += () =>
    {
        _layout.Customer.WriteTo(_ioPrint_Order);
        OrdersPerCity.Value = 0;
    };
    Groups[Orders1.ShipCity].Leave += () =>
    {
        _layout.GroupLeave.WriteTo(_ioPrint_Order);
    };
}
protected override void OnLeaveRow()
{
    OrdersPerCity.Value++;
    _layout.Body.WriteTo(_ioPrint_Order);
}
```

`OrdersPerCity` is a `NumberColumn` rather than a plain `int` so the layout can bind directly to it (see the `bindvalue-and-recompute` reference for why columns are bindable and `int` fields are not).

You can register a group on more than one column. `Groups.Add(a)` then `Groups.Add(b)` makes `b` the inner group; its events fire whenever `a` is constant but `b` changes, and `a` always fires before `b` on entry / after `b` on leave.

## Common report patterns

### Group title repeated on continuation pages

The naive `Groups[...].Enter += () => _layout.ShipCityHeader.WriteTo(...)` writes the title once per group. When a group spills to a second page the title does not reappear. Set the section's `PageHeader` property to `true` in the layout designer and the engine reprints it at every page break inside that group.

### "X" vs "X continued" headers

Two layout sections — one for the first occurrence, one for continuations — solve the case where the first page header should look different from the spill-over header:

- `ShipCityHeader` — `PageHeader = false`. Written explicitly in `Groups[...].Enter`.
- `ShipCityNewPageHeader` (with the word "Continued") — `PageHeader = true`. Never written explicitly. The engine prints it when a body lands on a new page and walks up looking for a `PageHeader = true` section.

### Avoid an orphan group title at the bottom of a page

If `Enter` writes the group title and the body that follows does not fit on the current page, the title is stranded at the bottom of one page and the rows start on the next. Force a page break preemptively when there is not enough room left:

```csharp
Groups[Orders1.ShipCity].Enter += () =>
{
    if (_Printer.HeightUntilEndOfPage < _layout.Body.Height + _layout.GroupLeave.Height)
        _ioPrint_Order.NewPage();
    _layout.Customer.WriteTo(_Printer);
    OrdersPerCity.Value = 0;
};
```

`_Printer.HeightUntilEndOfPage`, `_layout.<section>.Height`, and `_ioPrint_Order.NewPage()` are the three primitives needed for this kind of pagination control.

### Conditional row writing

Skip rows that should not be on the report by guarding the `WriteTo`:

```csharp
protected override void OnLeaveRow()
{
    if (Order_Details.Quantity > 0)
    {
        vOrderTotal.Value = vOrderTotal + Order_Details.UnitPrice * Order_Details.Quantity - Order_Details.Discount;
        _layout.Detail.WriteTo(_ioPrint_Order);
    }
}
```

### Forcing one record per page

`_ioPrint_Order.NewPage()` at the top of `Groups[...].Enter` makes each group start on its own page (e.g. one printed order per page in `Print_Order`).

### Print preview vs printer vs PDF

`PrinterWriter` is the single switch:

- `PrintPreview = true` — show the preview window instead of sending to a printer.
- `PrinterName = "..."` — name of the target printer (Northwind reads this from `Shared.Printing.Printers.Printer1.PrinterName`).
- `FileName = "..."` together with `PDF = true` — write a PDF instead of printing.
- `Copies = n` — number of copies.

You can change these properties at runtime in `OnLoad` based on parameters — there is nothing report-specific about that, it is just `BusinessProcess` parameters writing into the `PrinterWriter` constructor.

## Calling a report

A report is a `BusinessProcessBase`, so it is invoked the same way: instantiate, call `Run(...)`. From the menu generation seen in the docs:

```csharp
new Northwind.Exercises.ProductsReport().Run();
```

If the report has parameters, `Run` accepts them and binds them via `BindParameter` exactly like a parameterised BusinessProcess — `Print_Order` does this for `pi_OrderID`:

```csharp
public void Run(NumberParameter ppi_OrderID)
{
    BindParameter(pi_OrderID, ppi_OrderID);
    Execute();
}
```

See the `methods-and-parameters` reference for the in/out parameter conventions.

## Gotchas

- **Forgetting `Streams.Add(_printer);`** — the controller will run, the preview window may even appear, but the last page will not flush. Always add the `PrinterWriter` to `Streams` in `OnLoad`.
- **Writing a `PageHeader` section explicitly** — if `PageHeader = _layout.PageHeader` is set on the `PrinterWriter`, do **not** also call `_layout.PageHeader.WriteTo(...)` from `OnEnterRow` / `Enter` / etc. The header will appear twice on the first page.
- **Group fires on every row** — almost always means the data is not sorted by the group column. Add the right `OrderBy` (or a generated `SortBy<Column>`).
- **Title at the bottom, body on next page** — solved by checking `_Printer.HeightUntilEndOfPage` against the next-block height in `Groups[...].Enter` (see "Avoid an orphan group title" above).
- **Unmatched group header on continuation pages** — set the section's `PageHeader` property to `true` on the layout, or use the two-section "X / X continued" pattern.
- **`Page` is reset by `NewPage()`? No** — `_Printer.Page` is the running page count of the whole report. It does not reset per group. Use a controller-level `NumberColumn` if you need a per-group page counter.
- **Accumulator that is `int` instead of `NumberColumn`** — a plain `int` field cannot be bound by the layout. Migrated reports that need totals on the printout always use `NumberColumn` / `TextColumn` / `DateColumn` so the layout's column wizard can target them.
- **`Cached<Printing.X>()` vs `new Printing.X(this)`** — the migrated form `_layout => Cached<Printing.Print_OrdersC1>();` reuses one instance per controller; the hand-written form `_layout = new Printing.Print_OrdersC1(this);` in `OnLoad` does the same thing once. They are interchangeable for read-only layouts.
- **Layout name suffix `C1`** — `Printing.Print_OrdersC1` (the `C1` suffix) is a migrator naming convention for "this is the migrated form-class that pairs with the controller". Hand-written reports usually drop it (`ProductsReportLayout`).
- **`Title` property on the controller** — sets the print job name shown to the OS print spooler / preview window. It is **not** the title printed on the page; that is a label in the layout. Do not confuse the two.