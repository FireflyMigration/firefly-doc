# BusinessProcess

## When to read this

Read this when you encounter a class that inherits from `BusinessProcessBase` instead of `UIControllerBase`, when a Magic Logic Program (a Batch task / no-UI program) was migrated and you need to recognize what it does, or when you need to write or call a non-UI iterator that walks rows, accumulates statistics, or aggregates data. Pairs with `methods-and-parameters` (the `Number` vs `NumberColumn` parameter convention used here for in vs out parameters), `cached-and-keepviewvisible` (the `Cached<>()` pattern that keeps a single instance alive across many calls), and `solution-structure` (the abstract-factory / `Create<>()` pattern when calling across project scopes).

## What a BusinessProcess is

A `BusinessProcess` is the migrated equivalent of a Magic uniPaaS **Logic Program** — a program with no screen. It iterates rows of a table the same way a UIController does (same lifecycle, same `From`, `Where`, `Relations`, `OrderBy`, same `OnLoad` / `OnStart` / `OnEnterRow` / `OnLeaveRow` / `OnSavingRow` / `OnEnd` / `OnUnLoad` overrides), but it has no `View` and no `OnLoad` that wires one up. You use it to:

- Sum / count / aggregate rows of a table and return the totals to the caller.
- Validate, transform, or batch-update rows (then `Activity = Activities.Modify` lets `OnSavingRow` fire and the changed rows are written back).
- Run a fixed piece of business logic from several places — exactly like a callable subroutine.

A BusinessProcess is structurally a `UIController` minus the form. Most of what you know about a UIController applies. The differences are in how you invoke it (no menu entry, no `View`) and how it returns data to the caller (`NumberColumn` / `TextColumn` / `DateColumn` "out" parameters).

## Class skeleton

The minimum BusinessProcess, generated when you add a new item from the **BusinessProcess** template:

```csharp
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using ENV;
using ENV.Data;
using System.Diagnostics;

namespace Northwind.Training.SimpleScreen
{
    public class GetOrderStatistics : BusinessProcessBase
    {
        readonly Models.Order_Details Order_Details = new Models.Order_Details();

        public GetOrderStatistics()
        {
            From = Order_Details;
        }

        public void Run()
        {
            Execute();
        }
    }
}
```

Notes on the shape:

- Inherits from the solution-local `BusinessProcessBase` (which itself inherits from `ENV.BusinessProcessBase` and adds the application-wide `Application` instance — same layering as `UIControllerBase`).
- The table member is **not** `public` here. A BusinessProcess's tables are typically only used from inside the class, so the `public` modifier on the entity is removed. (A UIController's main table stays `public` because the View binds to it.)
- The constructor sets `From` and adds `Relations` / `OrderBy` exactly as in a UIController.
- The `Run` method is the public entry point. The base's `Execute()` walks the rows.

In a real migrated BusinessProcess, generated entries also include `Title`, `Columns.Add(...)` for the data view, `MarkParameterColumns(...)`, and `OnLoad` settings such as `Activity`, `RowLocking`, `TransactionScope`, `OnDatabaseErrorRetry`, and `AllowUserAbort`. From `tmp/Dotnet/Northwind.Orders/Print_Order.cs`:

```csharp
public class Print_Order : BusinessProcessBase
{
    internal readonly Models.Order_Details Order_Details = new Models.Order_Details { ReadOnly = true };
    internal readonly Models.Orders Orders = new Models.Orders { ReadOnly = true, Cached = true };
    internal readonly Models.Products Products = new Models.Products { ReadOnly = true, Cached = true };

    readonly Types.OrderID pi_OrderID = new Types.OrderID("pi.Order ID");
    internal readonly Types.Amount vOrderTotal = new Types.Amount("vOrderTotal");

    public Print_Order()
    {
        Title = "Print - Order";
        InitializeDataView();
        InitializeGroups();
    }

    public void Run(NumberParameter ppi_OrderID)
    {
        BindParameter(pi_OrderID, ppi_OrderID);
        Execute();
    }

    protected override void OnLoad()
    {
        RowLocking = LockingStrategy.OnRowLoading;
        TransactionScope = TransactionScopes.Task;
        OnDatabaseErrorRetry = true;
        Activity = Activities.Browse;
        AllowUserAbort = true;
        // ... wire up the report writer
    }
}
```

The point of showing this: a real migrated BusinessProcess sets `Activity` (Browse / Modify / Delete / Insert) in `OnLoad`, declares parameters with `Types.*` parameter columns, and binds them with `BindParameter` inside `Run`. Hand-written ones written during training (the Northwind exercises) skip those because they don't need them.

## Lifecycle

The lifecycle of a BusinessProcess mirrors a UIController:

1. Constructor — runs once when the instance is created. Set `From`, `Relations`, `OrderBy` here.
2. `OnLoad` — runs once before the data view is opened. Set `Activity`, locking, transaction scope, streams.
3. `OnStart` — runs once after `OnLoad`, before the first row is fetched.
4. For each row in the iteration:
   - `OnEnterRow`
   - `OnLeaveRow` (if no error caused the row to be skipped)
   - `OnSavingRow` (only when `Activity` allows changes and the row was actually modified — does **not** run during a pure browse)
5. `OnEnd` — runs once after the last row.
6. `OnUnLoad` — runs once at teardown.

A trace pattern from the training:

```csharp
public GetOrderStatistics()
{
    Debug.WriteLine("Constructor");
    From = Order_Details;
}
public void Run()
{
    Debug.WriteLine("Before the Execute");
    Execute();
    Debug.WriteLine("After the Execute");
}
protected override void OnLoad()      { Debug.WriteLine("\tOnLoad"); }
protected override void OnStart()     { Debug.WriteLine("\t\tOnStart"); }
protected override void OnEnterRow()  { Debug.WriteLine("\t\t\tOnEnterRow"); }
protected override void OnLeaveRow()  { Debug.WriteLine("\t\t\tOnLeaveRow"); }
protected override void OnSavingRow() { Debug.WriteLine("\t\t\tOnSavingRow"); }
protected override void OnEnd()       { Debug.WriteLine("\t\tOnEnd"); }
protected override void OnUnLoad()    { Debug.WriteLine("\tOnUnLoad"); }
```

Run that against a BusinessProcess and you'll see Constructor → Before Execute → OnLoad → OnStart → (OnEnterRow → OnLeaveRow)\* → OnEnd → OnUnLoad → After Execute.

## Filtering rows from the `Run` method

A BusinessProcess almost always takes parameters and uses them to constrain `Where`. Standard pattern:

```csharp
public class GetOrderStatistics : BusinessProcessBase
{
    readonly Models.Order_Details Order_Details = new Models.Order_Details();

    public GetOrderStatistics()
    {
        From = Order_Details;
    }

    public void Run(Number OrderId)
    {
        Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
        Execute();
    }
}
```

Why `Number` (a value type) for the input: incoming-only parameters are passed by value, so anything the BusinessProcess does to that local copy stays local. `Run(Number OrderId)` cannot accidentally bleed back into the caller — see the next section for the contrast with `NumberColumn`.

## Out-parameters: `NumberColumn` (and friends)

A `BusinessProcess` doesn't need to return anything via `return` because it usually has more than one result. Instead, the caller passes in a **column** (`NumberColumn`, `TextColumn`, `DateColumn`, …) and the BusinessProcess writes into its `.Value`. Because columns are reference types and the BusinessProcess is writing to the actual column object the caller handed in, the caller sees the updated value.

```csharp
public void Run(Number OrderId,
                NumberColumn Count,
                NumberColumn Quantity,
                NumberColumn totalAmount)
{
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
    Execute();
    Count.Value       = _count;
    Quantity.Value    = _quantity;
    totalAmount.Value = _totalAmount;
}

Number _count = 0;
Number _quantity = 0;
Number _totalAmount = 0;

protected override void OnLeaveRow()
{
    _count++;
    _quantity    += Order_Details.Quantity;
    _totalAmount += Order_Details.Quantity * Order_Details.UnitPrice;
}
```

Convention to recognize:

- `Number OrderId` — **in** parameter. Value type. Caller's variable is unaffected.
- `NumberColumn Count` — **in/out** parameter. The BusinessProcess assigns to `Count.Value` and the caller sees it.
- The internal accumulators are private fields named with a leading underscore (`_count`, `_quantity`, `_totalAmount`). That's the project's standard naming for private members.

The same shape works for `TextColumn`, `DateColumn`, `BoolColumn`, and any other column type — pass the column, write to `.Value`.

## Calling a BusinessProcess from a UIController (or another BusinessProcess)

Two ways. Pick based on whether the call happens once per program run or once per row.

### Once per program run — `new`

```csharp
new GetOrderStatistics().Run(Orders.OrderID, Items, TotalQuantity, TotalAmount);
```

Each call constructs a fresh `GetOrderStatistics`, runs it, and throws it away. Fine for a single call from `OnStart` or a button handler.

### Once per row — `Cached<T>()`

When you need the result for **every** row in the calling controller, putting `new GetOrderStatistics()` inside `OnEnterRow` constructs a new instance per row — wasteful, especially for migrated code with many such calls. Use the `Cached<>()` helper:

```csharp
public class ShowOrders : UIControllerBase
{
    public readonly Models.Orders Orders = new Models.Orders();
    public readonly NumberColumn Items         = new NumberColumn("Items","2");
    public readonly NumberColumn TotalQuantity = new NumberColumn("Total Quantity","4");
    public readonly NumberColumn TotalAmount   = new NumberColumn("Total Amount","5C");

    public ShowOrders() { From = Orders; }

    protected override void OnEnterRow()
    {
        Cached<GetOrderStatistics>().Run(Orders.OrderID, Items, TotalQuantity, TotalAmount);
    }
}
```

`Cached<T>()` constructs the instance the first time it is called, then returns the same instance on every subsequent call. The constructor runs once; the `Run` method runs per row. See `cached-and-keepviewvisible` for tuning details.

### Gotcha when caching: re-initialize state in `Run`

A cached instance keeps its state between calls. The two pieces of state you almost always need to reset at the top of `Run` are:

1. The `Where` collection — `Where.Add(...)` accumulates conditions, so on the second call the filter is `OrderID = first AND OrderID = second`, which matches nothing.
2. Any private accumulator fields — the field initializers (`Number _count = 0;`) only run when the constructor runs, so they're stale on the second call.

Fixed shape:

```csharp
public void Run(Number OrderId,
                NumberColumn Count,
                NumberColumn Quantity,
                NumberColumn totalAmount)
{
    Where.Clear();                                          // reset filter
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));

    _count = 0; _quantity = 0; _totalAmount = 0;            // reset accumulators
    Execute();

    Count.Value       = _count;
    Quantity.Value    = _quantity;
    totalAmount.Value = _totalAmount;
}
```

If you spot a cached BusinessProcess whose results "accumulate" or whose filter "shrinks to nothing on the second call," check for missing `Where.Clear()` and missing accumulator resets.

## Optional out-parameters

When some callers want all the totals and others only want one, mark the out columns optional with `= null` defaults and null-check before assigning:

```csharp
public void Run(Number OrderId,
                NumberColumn Count       = null,
                NumberColumn Quantity    = null,
                NumberColumn totalAmount = null)
{
    Where.Clear();
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
    _count = 0; _quantity = 0; _totalAmount = 0;
    Execute();

    if (Count != null)       Count.Value       = _count;
    if (Quantity != null)    Quantity.Value    = _quantity;
    if (totalAmount != null) totalAmount.Value = _totalAmount;
}
```

Callers can now do `new GetOrderStatistics().Run(2);` (only the order id) or skip a middle parameter by passing `null`: `Run(2, null, totalQ, null);`. Optional parameters appear with square brackets in IntelliSense.

When migrated code marks parameters optional, it's typically because Firefly Migration analysed the original Magic call sites and saw that some of them didn't pass that argument. A handwritten BusinessProcess can use the same trick.

## Sum / count / aggregate cookbook

The recurring pattern in migrated logic programs is "for each row in some filtered table, accumulate something, then hand the totals back to the caller." A complete worked example, end to end:

```csharp
public class CalcOrderTotalForShipper : BusinessProcessBase
{
    public readonly Models.Orders Orders = new Models.Orders();

    Number _numberOfOrders = 0;
    Number _totalValue = 0;

    public CalcOrderTotalForShipper()
    {
        From = Orders;
    }

    public void Run(Number pShipperID,
                    NumberColumn pTotalOrders       = null,
                    NumberColumn pTotalFreightValue = null)
    {
        Where.Clear();
        _numberOfOrders = 0;
        _totalValue = 0;

        Where.Add(Orders.ShipVia.IsEqualTo(pShipperID));
        Execute();

        if (pTotalOrders != null)       pTotalOrders.Value       = _numberOfOrders;
        if (pTotalFreightValue != null) pTotalFreightValue.Value = _totalValue;
    }

    protected override void OnLeaveRow()
    {
        _numberOfOrders++;
        _totalValue += Orders.Freight;
    }
}
```

Caller (a UIController showing one row per shipper):

```csharp
public class ShowShippers : UIControllerBase
{
    public readonly Models.Shippers Shippers = new Models.Shippers();
    public readonly NumberColumn TotalOrders        = new NumberColumn("Total Orders","6");
    public readonly NumberColumn TotalFreightValue  = new NumberColumn("Total Freight Value","6.2C");

    public ShowShippers() { From = Shippers; }

    protected override void OnEnterRow()
    {
        Cached<CalcOrderTotalForShipper>().Run(
            Shippers.ShipperID, TotalOrders, TotalFreightValue);
    }

    protected override void OnLoad()
    {
        View = () => new Views.ShowShippersView(this);
    }
}
```

Recognize this triangle in migrated code:

- A `BusinessProcessBase` whose main table is the **detail** side and whose `OnLeaveRow` accumulates into private `Number` fields.
- Parameters: one or more value-type **filters** (`Number`, `Text`), then one or more `*Column` **outputs** (often optional).
- A caller `UIController` whose own main table is the **master** side, with local columns (`new NumberColumn(...)`) for the totals, and a single `Cached<...>().Run(...)` call from `OnEnterRow`.

When you need to add a new total to the master grid, the change pattern is: add a private accumulator field, increment it in `OnLeaveRow`, add a `NumberColumn` parameter to `Run`, write `_field` into it after `Execute()`, then add a matching local column in the caller and pass it.

## Running and debugging a BusinessProcess directly

While developing, you don't have to wire a BusinessProcess to a caller to test it. The runtime **Controllers** developer tool (`Shift+F3`) lists every controller in the running application; pick a BusinessProcess, fill in the `Run` parameters, and the tool will invoke it. Set a breakpoint on `Execute()` (`F9`) and step (`F10`) — the **Watch** window can show `Counter`, the `Where` collection, your `_*` accumulators, etc. The `Output` window receives `Debug.WriteLine` traces. This is the standard inner loop while writing a new BusinessProcess.

## Calling across project scopes

A migrated solution is split into module projects (`Northwind.Customers`, `Northwind.Orders`, `Northwind.Products`) over a shared base project (`NorthwindBase`). Each module references `NorthwindBase` only — they do **not** reference each other, because if `Customers` referenced `Orders` and `Orders` referenced `Customers` you'd have a circular reference and nothing would build. See `solution-structure` for the full reference graph.

Consequence: from inside `Northwind.Customers`, the type `Northwind.Orders.CustomerOrders` is invisible. You can't write `new Northwind.Orders.CustomerOrders()` — the compiler will say *the type or namespace `Orders` does not exist in the namespace `Northwind`*.

The fix is the **abstract factory** pattern. It works the same for a BusinessProcess as it does for a UIController.

### Step 1 — declare an interface in the shared base / interfaces project

The interface lives in `NorthwindBase` (or a dedicated `NorthwindInterfaces` project), in the **same namespace** as the implementing class, and is named with an `I` prefix:

```csharp
using Firefly.Box;

namespace Northwind.Orders
{
    public interface ICustomerOrders
    {
        void Run(Text customerid);
    }
}
```

The interface declares the `Run` signature and nothing else. Keep it minimal — anyone who depends on this interface has to keep building when `CustomerOrders` grows.

### Step 2 — make the implementing class declare the interface

```csharp
namespace Northwind.Orders
{
    public class CustomerOrders : UIControllerBase, ICustomerOrders
    {
        // ... unchanged, but the Run signature must match the interface
        public void Run(Text customerId)
        {
            Where.Add(Orders.CustomerID.IsEqualTo(customerId));
            Execute();
        }
    }
}
```

The compiler now enforces that `CustomerOrders.Run` matches `ICustomerOrders.Run`. If you change one, you must change the other.

### Step 3 — call it from the other module with `Create<T>()`

From `Northwind.Customers`, instead of `new`, use `Create<T>()`:

```csharp
private void button1_Click(object sender, ButtonClickEventArgs e)
{
    Create<Orders.ICustomerOrders>().Run(_controller.Customers1.CustomerID);
}
```

`Create<T>()` calls `AbstractFactory.Create` under the hood. It looks up an implementation of `ICustomerOrders` (by convention, a class with the same name minus the `I`, in a DLL discoverable at runtime) and returns it. The syntax intentionally mirrors `Cached<T>()` to make it easy to remember.

If the discovery convention doesn't match what you need, you can register a mapping with `AbstractFactory.Map(...)` at startup.

### When to use which

- Within the same project, or when you reference the target project, just use `new` (or `Cached<>()` for per-row callers). It's cheaper and IntelliSense works.
- Across module projects that don't reference each other, use `Create<>()` and an interface in the base project. This is the only way to avoid circular references in a multi-module migrated solution.

## Creating a BusinessProcess that can be called across projects

The recipe is identical to the UIController case above; nothing is BusinessProcess-specific:

1. In `NorthwindBase` (or `NorthwindInterfaces`), under a folder matching the source module, add a new **Interface** item. Name it `I<ClassName>`. Make it `public`. Add `using Firefly.Box;` so `Number` / `Text` / `NumberColumn` / etc. resolve.
2. Copy the `Run` signature(s) of the BusinessProcess into the interface. Build the base/interfaces project.
3. In the implementing class, declare the interface alongside `BusinessProcessBase`:

   ```csharp
   public class CalcSomething : BusinessProcessBase, ICalcSomething { ... }
   ```

4. From the calling module, use `Create<Module.ICalcSomething>().Run(...)` instead of `new ...().Run(...)`.

The BusinessProcess can still be `Cached`-instantiated when the caller is in the **same** module, and called via `Create<>()` when the caller is in a different module — the two patterns coexist.

## Common gotchas

- **Forgetting `Where.Clear()` in a cached BusinessProcess.** First call works, second call returns nothing (or wrong rows) because filters from previous calls still apply. Symptom: results "shrink" with each call.
- **Forgetting to reset accumulator fields in `Run`.** Field initializers (`Number _count = 0;`) only execute once, in the constructor. With a cached instance the totals keep growing. Symptom: numbers monotonically increase across rows of the calling grid.
- **Returning data via `Number` instead of `NumberColumn`.** `Number` is a value type — anything the BusinessProcess writes to it is invisible to the caller. If you see a BusinessProcess that "should" return a value and clearly doesn't, check whether the parameter is `Number` (in-only) or `*Column` (in/out).
- **Calling `new MyBusinessProcess().Run(...)` from `OnEnterRow`.** Functionally correct but constructs and tears down an instance per row. Switch to `Cached<MyBusinessProcess>().Run(...)`. Note that this is one of the things Firefly Migration tunes specifically when migrating; new code is less prone to this.
- **`new Module.MyBusinessProcess()` from a different module project.** The compiler will reject the type. Add an interface in the base project and switch to `Create<Module.IMyBusinessProcess>().Run(...)`.
- **Circular project reference.** If you "fix" the cross-project call by adding a project reference both directions, the build breaks. The interface-and-`Create<>()` pattern exists precisely to avoid this.
- **Optional parameters and `null`.** If a parameter is declared `NumberColumn x = null`, every assignment to `x.Value` inside `Run` must be guarded with `if (x != null)`. Skip the guard and any caller that passes `null` will hit a `NullReferenceException`.
- **`OnSavingRow` not firing.** Expected when `Activity` is `Browse` (the default for read-only iteration). If a BusinessProcess is supposed to update rows and isn't, check that `OnLoad` sets `Activity = Activities.Modify` and that the row was actually changed.
- **Removing `public` from the entity.** A BusinessProcess's main table is typically declared without `public` — that's intentional, because nothing outside the class looks at it (no View binds to it). If you copy a UIController skeleton into a BusinessProcess, drop the `public` modifier.
