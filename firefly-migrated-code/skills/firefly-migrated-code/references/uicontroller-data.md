# UIController Data View

## When to read this

Read this when a controller appears to "lose" a column at runtime, when a `BindValue` expression isn't recomputing, when a related table's row isn't refreshing as the user moves between rows, or when you're trying to map a Magic data view ("View") to the C# the migration produced. This reference covers the data side of a UIController: the `Columns` collection, the `From` data source, `Relations`, `Where` and `OrderBy`, local columns, and the recompute mechanics that depend on the **order** in which columns were added. It pairs with `uicontroller-fundamentals` (lifecycle and class shape) and `entities-and-data` (the Entity classes themselves).

## The shape of a data view

In a migrated controller, the data view is configured almost entirely from the constructor — typically inside a private `InitializeDataView()` (or `InitializeDataViewAndUserFlow()`) helper called from the constructor. Four things get wired up, always in roughly this order:

1. `From = <entity>` — the main data source.
2. `Relations.Add(...)` — every joined entity.
3. `Where.Add(...)` and `OrderBy = ...` — filter and sort.
4. `Columns.Add(...)` — the column collection, in the order the runtime should treat them.

Example from `Northwind.Customers/ShowCustomers.cs`:

```csharp
void InitializeDataView()
{
    From = Customers;
    OrderBy = Customers.SortByPK_Customers;
    #region Column Selection
    // parameter for selection task
    Columns.Add(pi_CustomerID);

    Columns.Add(Customers.CustomerID);
    Columns.Add(Customers.CompanyName);
    Columns.Add(Customers.Address);
    Columns.Add(Customers.City);
    Columns.Add(Customers.Phone);
    MarkParameterColumns(pi_CustomerID);
    #endregion
}
```

The members declared on the class (`Customers`, `pi_CustomerID`, etc.) are the entity instances and local columns; the constructor wires them into the data view.

## `From` — the main data source

`From` takes an `Entity` instance and tells the controller which table is the iterating cursor. Every controller that touches data sets `From` exactly once. Examples from generated code:

```csharp
From = Orders;          // ShowOrders.cs
From = Order_Details;   // Print_Order.cs / Totals
From = Products;        // ShowProducts.cs
```

The `From` entity drives:

- The row the runtime is "on" (`OnEnterRow` / `OnLeaveRow` are about its rows).
- The default sort key when `OrderBy` is unset.
- The first column added implicitly when the column collection is otherwise empty (see Column Collection below).

Entity instances are declared as `readonly` fields so the reference can't be reassigned; per-instance options are set via initializer:

```csharp
internal readonly Models.Orders Orders = new Models.Orders { AllowRowLocking = true };
readonly Models.Customers Customers = new Models.Customers { ReadOnly = true, Cached = true };
readonly Models.Orders Orders_ = new Models.Orders { AllowRowLocking = true, Cached = true };
```

Note `Orders_` — when the same entity needs to participate twice (here, once as the main `From`, once via a relation to look up the previous order), the second instance gets a trailing underscore.

## The `Columns` collection

The columns collection has **two roles**:

1. **Determine which columns are loaded from the database.** Only columns added to the collection (or referenced by a control on the View, or marked `[PrimaryKey]` on the entity) are included in the SELECT.
2. **Control the recompute mechanism.** `BindValue` expressions and `Relations` re-evaluate based on changes to columns added *before* them in the collection. See "Recompute" below.

### What gets added automatically

- **Default fill rule.** If you call `Columns.Add` zero times, every column on every entity used by the controller is added automatically. *Local* columns are not.
- **Primary key columns** are always added, even if you never list them.
- **Bound view columns.** Any column wired as the `Data` of a control on the View is added automatically — clear the `Data` property in the form designer and the column drops out of the collection.

### Adding columns explicitly

Single column per call, one per line, is the migrated style:

```csharp
Columns.Add(Orders.OrderID);
Columns.Add(Orders.CustomerID);
Columns.Add(Orders.OrderDate);
```

Comma-separated overload is also legal and seen in some hand-written code:

```csharp
Columns.Add(Orders.OrderID, Orders.CustomerID, Orders.OrderDate);
```

### Local columns

A local column is a column declared on the controller, not on an entity — Magic's "virtual" variable. Declared as `readonly` field, instantiated with no DB name (or a label-only name), and added to `Columns` like any other:

```csharp
public readonly NumberColumn TotalValueInStock = new NumberColumn();
public readonly DateColumn EndOfMonth = new DateColumn("EndOfMonth");
```

```csharp
Columns.Add(TotalValueInStock).BindValue(() => Products.UnitPrice * Products.UnitsInStock);
```

Local columns are **not** picked up by the default fill rule and **not** added by `AddAllColumns()` — you must add them explicitly if you want them to participate.

In the migrated output, the `Columns.Add(...)` and `BindValue(...)` calls are **chained on a single line**:

```csharp
Columns.Add(Order_Details.UnitPrice).BindValue(Products.UnitPrice);
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.RequiredDate).BindValue(() => Date.Now + 2);
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
```

`BindValue` accepts either a `Func<T>` (lambda) or a column reference (live binding to that column's value).

### `AddAllColumns`

`AddAllColumns()` adds every column from `From` and from every relation entity that hasn't already been added. It does **not** add local columns. Useful when you want explicit control over the *first few* columns (typically because they need to drive recompute) and don't care about the rest:

```csharp
Columns.Add(Orders.OrderID);
Columns.Add(Orders.CustomerID);
Columns.Add(Customers.CustomerID);
Columns.Add(Orders.OrderDate);
AddAllColumns();
```

The relation form scopes the operation to one related entity:

```csharp
Relations[Customers].AddAllColumns();
```

### Parameter columns

Parameter columns are local columns whose `Value` is supplied by the caller via `BindParameter`. The pattern is:

```csharp
readonly Types.CustomerID pi_CustomerID = new Types.CustomerID("pi.Customer ID");
// ...
Columns.Add(pi_CustomerID);
// later
MarkParameterColumns(pi_CustomerID);
```

`MarkParameterColumns` flags the listed columns so they survive across the parameter-binding lifecycle. The `pi_` prefix and the `"pi.<name>"` caption are conventions emitted by the migrator.

## `Relations` — joining other entities

`Relations.Add(<entity>, <condition>, [<index>])` tells the controller "for the current row of `From`, look up a row in `<entity>` matching `<condition>`." Each related entity needs its own field on the controller so other code can refer to its columns.

Two-argument form (Magic "Link Query" semantics — read-only join):

```csharp
public readonly Models.Customers Customers = new Models.Customers();
// ...
Relations.Add(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID));
```

Three-argument form with an explicit index for the lookup:

```csharp
Relations.Add(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID),
              Customers.SortByPK_Customers);
```

Relation type — for hand-written code matching Magic's "Link Find" semantics — passes a `RelationType`:

```csharp
Relations.Add(Categories, RelationType.Find,
              Categories.CategoryID.IsEqualTo(Products.CategoryID));
```

A relation without a join condition uses the related entity's index alone (Magic "Link Outer" / cursor-style):

```csharp
Relations.Add(Orders_, Orders_.SortByPK_Orders);
Relations[Orders_].OrderBy.Reversed = true;
```

`Relations[<entity>]` is the indexer used for everything post-construction: `RowFound`, `OrderBy`, `AddAllColumns`, `__RecomputePath`. Example, validating that the joined row exists:

```csharp
private bool ValidateCaregoryID()
{
    return !Relations[Categories].RowFound;
}
```

## `Where` — the filter

`Where.Add(<bool expression>)` appends a predicate to the WHERE clause of `From`. Multiple `Where.Add` calls AND together. Examples from `ShowProducts`:

```csharp
Where.Add(Products.CategoryID.IsEqualTo(2)
    .Or(Products.CategoryID.IsEqualTo(4)
    .Or(Products.CategoryID.IsEqualTo(6))));
Where.Add(Products.UnitPrice.IsGreaterThan(25));
```

A common pattern is conditionally-applied filters from parameters using `CndRange`:

```csharp
Where.Add(CndRange(() => pi_OrderID != 0,
                   Order_Details.OrderID.IsEqualTo(pi_OrderID)));
```

When the controller is a sub-task driven by its parent, parameter filters use `BindEqualTo` so the predicate re-evaluates against the parent's current row:

```csharp
Where.Add(Order_Details.OrderID.BindEqualTo(_parent.Orders.OrderID));
```

## `OrderBy` — the sort

`OrderBy` takes an `Index` declared on the entity (entities expose `SortByPK_<name>`, `SortByProductName`, etc.). One assignment per controller:

```csharp
OrderBy = Orders.SortByPK_Orders;
OrderBy = Order_Details.SortByOrderID;
OrderBy = Products.SortByProductName;
```

To reverse the sort on a relation:

```csharp
Relations[Orders_].OrderBy.Reversed = true;
```

## Recompute — the order rule

**The single rule that explains most data-view bugs in migrated code:**

> A `BindValue` or a `Relation` only recomputes when a column that was added to `Columns` **before it** changes.

Any column added *after* the bind/relation is invisible to the recompute graph for that bind/relation. It will still display correctly when the row first loads (because everything fires once on row entry), but live edits won't propagate.

### `BindValue` example

`EndOfMonth` is a local column whose value is the end of `Orders.OrderDate`'s month. Two arrangements:

```csharp
// CORRECT — OrderDate added first; editing OrderDate updates EndOfMonth live.
Columns.Add(Orders.OrderDate);
Columns.Add(EndOfMonth).BindValue(() => Orders.OrderDate.EndOfMonth);
```

```csharp
// WRONG — EndOfMonth added first; OrderDate is not in EndOfMonth's recompute path.
Columns.Add(EndOfMonth).BindValue(() => Orders.OrderDate.EndOfMonth);
Columns.Add(Orders.OrderDate);
// EndOfMonth evaluates once on row entry and never refreshes when OrderDate changes.
```

### Relation example

> A relation only recomputes based on columns added before *the first column from that relation* appears in the collection.

```csharp
// CORRECT — Orders.CustomerID is before any Customers column; editing it refires the join.
Columns.Add(Orders.CustomerID);
Columns.Add(Customers.CustomerID);
```

```csharp
// WRONG — Customers.CustomerID added first; relation freezes on row entry.
Columns.Add(Customers.CustomerID);
Columns.Add(Orders.CustomerID);
```

### Debugging the recompute graph

Two debugger-only fields make the implicit graph visible:

- `<column>.__RecomputePath` — list of columns whose changes will retrigger this column.
- `Relations[<entity>].__RecomputePath` — same, for a relation.

Both surface in the Visual Studio Watch window. To find a specific column inside a long collection, right-click its value and choose **Make Object ID** — the watch window tags it with `{$1}` so you can spot it in `Columns`.

In Visual Studio, `Alt + Up Arrow` / `Alt + Down Arrow` reorders a line — the standard maneuver when fixing a recompute order bug.

## Common idioms

### Self-join via a second instance with trailing underscore

```csharp
internal readonly Models.Orders Orders = new Models.Orders { AllowRowLocking = true };
readonly Models.Orders Orders_ = new Models.Orders { AllowRowLocking = true, Cached = true };
// ...
Relations.Add(Orders_, Orders_.SortByPK_Orders);
Relations[Orders_].OrderBy.Reversed = true;
// last order number lookup
Columns.Add(Orders_.OrderID).Caption = "lnkLastOrderID";
Columns.Add(Orders.OrderID).BindValue(() => Orders_.OrderID + 1);
```

### Default values via `BindValue` on a real column

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.RequiredDate).BindValue(() => Date.Now + 2);
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
Columns.Add(Orders.ShipAddress).BindValue(Customers.Address);
Columns.Add(Orders.ShipCity).BindValue(Customers.City);
```

`BindValue` on a real (entity) column acts as a default expression — applied on insert, recomputed when its inputs change while the column hasn't been hand-edited. Compare with a local column where `BindValue` is the *only* source of value.

### Relation-driven cached lookup

```csharp
readonly Models.Customers Customers = new Models.Customers { ReadOnly = true, Cached = true };
// ...
Relations.Add(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID),
              Customers.SortByPK_Customers);
Columns.Add(Orders.CustomerID);
Columns.Add(Customers.CustomerID);
Columns.Add(Customers.CompanyName);
Columns.Add(Customers.Address);
```

`ReadOnly` and `Cached` are entity-level options (not column-level); set them at the field initializer. `Cached` keeps the related-row read in memory across rows where the join key repeats.

### `SetDataViewVarsColumns` for batch processes

In `BusinessProcessBase` controllers that print/export, columns explicitly handed to the formatting layer are listed via `SetDataViewVarsColumns`:

```csharp
SetDataViewVarsColumns(Order_Details.OrderID, Order_Details.ProductID,
                       Order_Details.UnitPrice, Order_Details.Quantity,
                       Order_Details.Discount);
```

## Gotchas

### Local column on a control that "isn't there"

Local columns are not added by the default fill rule. If a local column is wired as the `Data` of a control on the View, it gets added that way; if it isn't, and you forgot to call `Columns.Add` on it, you get the runtime error:

> *Not added to the columns collection or task was not executed* (`ColumnNotAddedToColumnCollection`).

### Order matters even between two real columns

The recompute rule applies to entity columns too, not just locals. If `Orders.ShipName` has `BindValue(Customers.CompanyName)` but `Customers.CompanyName` is added after `Orders.ShipName` in the collection, editing the customer won't propagate to ship name.

### Clearing a control's `Data` removes the column from the collection

The form designer's automatic addition is silent. Clearing a textbox's `Data` property may drop a column out of the SELECT — fine if you intended to, surprising if you didn't. `[PrimaryKey]` columns survive this because the runtime forces them in.

### `AddAllColumns` skips locals

If you migrate from "select all real columns plus my computed total" to a different layout, calling `AddAllColumns()` won't pick up the local total — you still need an explicit `Columns.Add(Total).BindValue(...)`.

### Relation reordering moves the *first* column

To change a relation's recompute behaviour by reordering, move *the first column from that relation* — moving a later column from the same relation has no effect on the relation's `__RecomputePath`, only on individual `BindValue`s that reference it.

### Two instances of the same entity is not a name conflict

`Models.Orders Orders` and `Models.Orders Orders_` are independent fields — each has its own row-position, its own column values. The migrator picks the trailing-underscore name; don't rename them, downstream code expects the exact identifier.

### `From` without `OrderBy`

If `OrderBy` is not assigned, the controller iterates `From` in the entity's default index order, which is `[PrimaryKey]` if defined and otherwise undefined (driver-dependent). Always assign `OrderBy` explicitly in real controllers.

### Entity-level vs column-level options

`ReadOnly`, `Cached`, `AllowRowLocking` are set on the **entity instance** (the field initializer). `AllowNull`, `Storage`, `StorageType`, `Caption`, `Format`, `Name` are set on the **column** (the column's field initializer or in the entity constructor). Mixing them up is a compile error, but the suggestions IntelliSense shows can be misleading because both objects expose long property lists.
