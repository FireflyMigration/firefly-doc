# BindValue and the Recompute Mechanism

## When to read this

Read this when a column or control has a value that "just appears" without anyone calling a setter, when a `BindValue` expression fires twice, when it doesn't fire at the moment you expected, or when adding a new derived column to a migrated screen and you're not sure whether to assign in `OnEnterRow` or to bind. `BindValue` is the reactive pattern at the heart of the migrated runtime: it replaces the Magic "init expression" / dataview recompute chain with a C# lambda that the runtime re-evaluates whenever any column the lambda touches changes. This reference covers the mental model, the basic syntax, the difference between binding and assignment, the role of column order in recompute, the `BindValueToColumnChange` escape hatch, and how to debug a binding that misbehaves. It pairs with `uicontroller-data` (where the column collection lives) and `common-pitfalls` (assignment-vs-bind and recompute traps).

## Mental model: a reactive expression, not a one-shot assignment

The single most important fact about `BindValue` is that it does **not** copy a value once. It registers an expression with the runtime. From that moment until the controller exits, every time any column the expression reads changes, the runtime re-evaluates the expression and pushes the new result into the bound column.

Two ways to set the same column have very different runtime behavior:

```csharp
// One-shot assignment: runs exactly when this line executes.
EstimatedArrivalDate.Value = Orders.OrderDate.AddDays(30);

// Reactive bind: registers an expression. Runs now AND every time
// Orders.OrderDate (or anything else inside the lambda) changes.
EstimatedArrivalDate.BindValue(() => Orders.OrderDate.AddDays(30));
```

The exercise in `10-Developer-Guide/40-Local-Columns-and-BindValue` walks this through deliberately. With the assignment version, the user noticed "the `EstimatedArrivalDate` value is updated only after you enter to the row" — that's because the only thing pushing it is the `OnEnterRow` override. After switching to `BindValue`, "the column show the right value in all the rows" without any explicit row-level wiring.

This is the same shape as Magic's init expression / dataview recompute: in Magic, you wrote an expression once on a virtual variable and the runtime took care of when to recompute it. In the migrated code, that responsibility has moved into the `BindValue` lambda.

## Basic syntax

`BindValue` is defined on `TypedColumnBase<T>` — every typed column inherits it. `T` is the column's data type: `Date`, `Number`, `Time`, `Text`, or `Bool`.

There are two overloads you'll see across migrated code, and a third for the "explicit dependency" case (covered later).

### Bind to another column

```csharp
ToDate.BindValue(FromDate);
```

This is the simplest form: whenever `FromDate.Value` changes, `ToDate.Value` is set to it. The parameter type is `TypedColumnBase<Date>`, which means it accepts any `DateColumn`. The same shape works for `NumberColumn`, `TextColumn`, `BoolColumn`, `TimeColumn`.

In the Northwind `Orders` controller, this overload is used heavily to copy the customer's address into the order's "ship-to" columns:

```csharp
// Northwind.Orders/ShowOrders.cs
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
Columns.Add(Orders.ShipAddress).BindValue(Customers.Address);
Columns.Add(Orders.ShipCity).BindValue(Customers.City);
Columns.Add(Orders.ShipCountry).BindValue(Customers.Country);
```

Whenever the customer relation moves to a different row (because the user changed `Orders.CustomerID`), all four `Ship*` columns recompute from the new customer's columns.

### Bind to a method (`Func<T>`)

```csharp
ToDate.BindValue(GetEndOfMonthOfFromDate);

public Date GetEndOfMonthOfFromDate() => FromDate.EndOfMonth;
```

Note the method is passed without parentheses — you're handing the runtime the method itself, not its result. The parameter type is `Func<Date>`, meaning "a method that returns `Date`". The same applies for `Func<Number>`, `Func<Text>`, `Func<Bool>`, `Func<Time>`.

### Bind to a lambda

The dominant form in migrated code. A method created just to pass to `BindValue` adds noise — the migration emits inline lambdas instead:

```csharp
// Single-line lambda: no braces, no return keyword
EstimatedArrivalDate.BindValue(() => Orders.OrderDate.AddDays(30));

// Multi-line lambda: braces + explicit return
DaysBetween.BindValue(() =>
{
    Debug.WriteLine("Evaluating DaysBetween");
    return ToDate - FromDate;
});
```

In the Northwind `Orders` controller, lambdas hold the "default at insert" expressions:

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.RequiredDate).BindValue(() => Date.Now + 2);
Columns.Add(Orders.OrderID).BindValue(() => Orders_.OrderID + 1);
```

`Orders_` is a second `Models.Orders` instance used as a "look up the last order ID" relation. `Orders.OrderID` is bound to "last existing OrderID + 1", which the runtime keeps fresh as `Orders_` finds different rows.

## Local columns and BindValue

`BindValue` is just as common on local columns (columns declared inside the controller, not coming from a database entity) as on entity columns.

Local columns are declared as `readonly` fields:

```csharp
public readonly DateColumn FromDate = new DateColumn("From Date");
public readonly DateColumn ToDate = new DateColumn("To Date");
public readonly NumberColumn DaysBetween = new NumberColumn("Days Between", "5CN");
```

And bound in the constructor:

```csharp
public DemoLocalColumns()
{
    ToDate.BindValue(() => FromDate.EndOfMonth);
    DaysBetween.BindValue(() => ToDate - FromDate);
}
```

A few pieces of vocabulary that come up:

- A local column has a `Value` property. To set it imperatively you write `col.Value = expr`. To read it, the `.Value` is optional in most contexts because the column has implicit conversion to its underlying type — `Number x = DaysBetween;` works the same as `Number x = DaysBetween.Value;`.
- Setters always need the explicit `.Value`: `ToDate.Value = FromDate;` (writing the right side is implicit, the left side is not).
- Local columns participate in recompute exactly like entity columns. The runtime watches them whether they live in the database or not.

## BindValue on entity columns inside `Columns.Add`

The dominant pattern in migrated UIControllers is:

```csharp
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
```

`Columns.Add(...)` returns the column it just added, so `BindValue(...)` is a fluent call on the same column. This is **the** way bindings on entity columns get expressed in the generated code. The position in `Columns.Add` order matters for recompute (see below), so the migration deliberately places these bindings inline with the column collection rather than later.

`BindValue` against a column from a *related* entity (like `Customers.CompanyName` above) means "when the relation lands on a new row, refresh me from that row". This is how Magic's "link" → "field from linked record" pattern is preserved.

## Binding controls (the `86_Binding-Controls` folder, `BoundTo`)

The phrase "binding controls" appears in two adjacent but distinct meanings in the documentation, and the distinction matters when reading code:

1. **`BindValue` on a column** (this reference's main subject) — a runtime expression on data.
2. **`BoundTo` on a UI control** — a designer-set property that ties one Windows Forms control's lifecycle (visibility, position, tab context) to another. There is no `BindValue` involved; `BoundTo` is a control-relationship, not a data-recompute.

`BoundTo` examples from `10-Developer-Guide/86_Binding-Controls`:

- A label inside a group box has its `BoundTo` set to the group box. When the group's `BindVisible` returns false, the label disappears with it. The label has no visibility expression of its own; it inherits.
- A label whose `BoundTo` is set to a `TabControl` with `Context = 0` only displays on the first tab. This is how a single migrated form can have controls "appear on tab 2 only" even when the control is physically positioned outside the tab.

When auditing a screen, treat `BoundTo` and `BindValue` as separate concerns: `BoundTo` is a designer-time link between two visual controls; `BindValue` is a runtime reactive expression on a `TypedColumnBase`.

There is also a related `BindVisible` / `BindBackColor` / etc. pattern in form code — these are event-style bindings handled in the View, not in the controller, where you set `e.Value = <expression>` to make the property reactive. They follow the same recompute model: the lambda inside the handler is re-evaluated whenever its dependencies change. Example from `ShowProductsView`:

```csharp
private void txtUnitsOnOrder_BindBackColor(object sender, ColorBindingEventArgs e)
{
    if (_controller.Products.UnitsOnOrder == 0)
        e.Value = Color.Red;
    if (_controller.Products.UnitsOnOrder > 0 && _controller.Products.UnitsOnOrder <= 10)
        e.Value = Color.Yellow;
    if (_controller.Products.UnitsOnOrder > 10)
        e.Value = Color.Green;
}
```

## Binding control data to a method (the `25-Binding-controls-data-to-method` folder)

There's a closely related pattern that's *not* `BindValue` but is often confused with it. A control on the form (typically a grid column or a text box) can have its `Data` property pointed at a method on the controller, not at a column:

```csharp
// On the controller
internal Text GetDayOfWeek() => u.NDOW(u.DOW(Orders.OrderDate));

// In the form designer, the control's Data property is set to GetDayOfWeek
```

For this to work the method must be `internal` or `public` (so the View class can see it) and must return one of the migrated data types: `Date`, `Time`, `Number`, `Text`, or `Bool`. Other return types do not appear in the designer's data selector.

The control still recomputes when the method's inputs change — "if I'll change 9 to 10, it will automatically change to Tuesday" — because the runtime's binding fabric watches the migrated columns the method reads.

The choice between "bind a control to a method" vs "bind a column with `BindValue` and put the column on the form" is mostly stylistic. In migrated code you'll see both. The column-based form is more common in newly migrated screens; the method-based form is common when the value is for display only and never needs to be persisted.

## Recompute order rules

The runtime decides *what to recompute when* based on the order columns were added to `Columns`, plus an internal dependency analysis of each `BindValue` lambda. Two rules to internalize:

1. **Position in `Columns.Add` matters.** The runtime walks the column list in order. When a column changes, every later column whose `BindValue` reads it is queued for recompute. Earlier columns are not.
2. **Dependencies are inferred from the lambda body.** The runtime introspects which columns the lambda actually reads and only re-fires when one of those changes. A lambda that reads three columns is dependent on all three.

The second rule is why this works correctly:

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);
```

`OrderDate`'s lambda doesn't read any column — it reads `Date.Now` which is not a tracked column — so once it runs at insert time it stays put unless something explicitly changes it. `ShipName`'s lambda reads `Customers.CompanyName`, so it re-fires whenever the `Customers` relation finds a different row.

The first rule is why this often-seen layout works:

```csharp
Columns.Add(Orders.CustomerID);             // user types here
Columns.Add(Customers.CustomerID);          // relation column (later)
Columns.Add(Customers.CompanyName);         // relation column (later)
Columns.Add(Orders.ShipName).BindValue(Customers.CompanyName);  // even later
```

`Orders.CustomerID` changes → the relation moves → `Customers.CompanyName` updates → `Orders.ShipName` updates. Each "→" is the runtime walking forward through columns added after the trigger.

If you reorder these and put `Orders.ShipName` *before* the `Customers` relation columns, the recompute can break — the runtime won't queue an update on a column added earlier than the changed one.

## `BindValueToColumnChange` — the explicit-dependency overload

`BindValueToColumnChange` is a third overload that exists for the case where positional ordering can't express what you need. It takes the lambda **plus** an explicit list of columns to watch:

```csharp
ToDate.BindValueToColumnChange(() => SomeExpression(), FromDate /*, more columns */);
```

> "A normal `BindValue` will determine the recompute path on its own based on the position of the columns. With `BindValueToColumnChange`, using the second parameter of the method, you can control which columns will affect the recompute path **regardless of their position**."
> — `30-Maintaining-the-Migrated-Application/BindValueToColumnChange.md`

This is a feature beyond what Magic offered. Reach for it when:

- The column you want as a trigger is positioned *earlier* in `Columns.Add` than the bound column, but the lambda reads it indirectly (through a method, through a different entity, etc.) and the runtime's dependency inference doesn't pick it up.
- You want a recompute to fire only on a specific column's change, not on every column the lambda happens to read.
- You need to depend on something the analyzer can't see — for example, a column from a controller you've reached through `Cached<T>()` or a parent reference.

If the natural `BindValue(...)` works (most cases), use it. `BindValueToColumnChange` is the override switch.

## Debugging a BindValue that fires twice or doesn't fire when expected

When `BindValue` misbehaves, the symptoms cluster:

**The lambda fires twice in a row.** Almost always one of:

- Two different things are changing on the same user action (e.g., the user edited `FromDate`, which triggered an `OnLeaveColumn` that *also* set `FromDate.Value` — the lambda sees two changes).
- A column the lambda reads has its own `BindValue` that fires before yours, then your lambda fires, then the upstream column's lambda settles, firing yours again.
- The same column appears in `Columns.Add` more than once (rare, but the migration sometimes generates duplicates that need cleaning up).

To diagnose, drop a `Debug.WriteLine` into the lambda (the multi-line form is required, you'll need braces and `return`):

```csharp
DaysBetween.BindValue(() =>
{
    Debug.WriteLine($"Evaluating DaysBetween: ToDate={ToDate}, FromDate={FromDate}");
    return ToDate - FromDate;
});
```

The Output window then shows you exactly which inputs were present at each evaluation, which usually reveals the cycle.

**The lambda doesn't fire when you expected.** Common causes:

- The triggering column is added to `Columns` *after* the bound column. Move it earlier or switch to `BindValueToColumnChange`.
- The triggering column was set with `SilentSet` instead of `Value =`. `SilentSet` is the "do not raise change notifications" setter (see `Order_Details.Discount.SilentSet(...)` in `Northwind.Orders/ShowOrders.cs`), and it deliberately skips the recompute path.
- The lambda reads something the runtime doesn't track — for example, a plain C# field, `Date.Now`, or a static. The lambda will run at registration but not on changes to those values.
- The column isn't in `Columns` at all. A `readonly` local column declared on the class but never `Columns.Add`'d will still respond to imperative `Value =` writes, but won't participate in the recompute fabric.

**The lambda fires with stale data.** Usually means the lambda is reading a column whose update happens later in the same recompute cycle. In migrated code, the fix is almost always to reorder `Columns.Add` so the source column comes first, or to use `BindValueToColumnChange` to force the dependency.

## Common gotchas

- **`BindValue` registers; it does not copy.** Calling it once is permanent for the controller's lifetime. Don't put `BindValue` calls inside `OnEnterRow` or any per-row event — they pile up and the lambda will fire many times.
- **Constructor is the right home.** All `BindValue` calls in well-formed migrated code happen in the constructor (or the `InitializeDataView`/`InitializeDataViewAndUserFlow` helper called from it).
- **`.Value` is asymmetric.** Setters need it (`col.Value = ...`); readers don't. `BindValue(OtherColumn)` reads the right side implicitly.
- **`BindValue` on an entity column overrides the database default.** Once a column has a `BindValue`, the runtime's new-row default is whatever the lambda returns, not the database default.
- **`SilentSet` bypasses recompute on purpose.** When you see `col.SilentSet(value)`, it's the migrated equivalent of "set without firing the chain". This is sometimes correct (e.g., capturing a snapshot) and sometimes a bug-in-disguise. Audit context before changing.
- **Don't mix imperative assignment with a `BindValue` on the same column** unless you understand the order. The lambda will overwrite your assignment as soon as any of its inputs change.
- **`BoundTo` is not `BindValue`.** They live in different files (`BoundTo` is in the View's designer; `BindValue` is in the controller) and they solve different problems. Read the file path before assuming which kind of binding you're looking at.
- **Recompute order depends on `Columns.Add` order.** If a binding silently stops working after a refactor, look at column reordering first.
- **The lambda body is C#, not Magic.** Anything you write inside a `BindValue` lambda is plain C# that runs on the UI thread. Avoid blocking calls, file I/O, or network calls — they will hang the form because they run on every dependency change.
