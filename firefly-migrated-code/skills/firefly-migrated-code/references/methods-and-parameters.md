# Methods and Parameters

## When to read this

Read this when you are looking at a migrated controller's `Run` method and need to understand why the parameter type is `NumberParameter` instead of `Number`, why every parameter also has a matching local column, and what `BindParameter` actually does. This reference covers both idiomatic-C# methods (extracted helpers, expression methods) and the **migrated-style parameters** pattern that mirrors how Magic programs received parameters. It pairs closely with the BusinessProcess reference, which uses these same patterns to return values via "out" parameters.

## Methods — what migrated code calls them

In .NET, a method is a named block of code with an access modifier, a return type, a name, an optional parameter list, and a body. Magic developers can think of methods as the C# replacement for two Magic concepts:

1. **Expressions** in the Magic Expression Repository — these become single-line methods on the controller.
2. **Standalone reusable logic** — anything you would have factored into a separate program just for code reuse, but that doesn't need its own data view, becomes a method.

The migration engine translates expressions to methods automatically. You write new methods by hand whenever a chunk of logic gets too long to read inline.

## Simple method without parameters

The simplest migrated method takes nothing and returns nothing. Useful for grouping a series of validations or actions:

```csharp
protected override void OnSavingRow()
{
    ValidateOrderDate();
}

void ValidateOrderDate()
{
    if (u.Year(Orders.OrderDate) < 1990 || Orders.OrderDate.Year > 2020)
    {
        Message.ShowError("Invalid Year");
    }
}
```

The default access modifier on a method declared in a class is `private`, so omitting the modifier (as above) means `private`. Migrated code does not need `public` on these helpers — only `Run` is normally public, because that is what the caller invokes.

You can extract a method automatically: select the lines, press `Ctrl+.`, and choose **Extract Method**. Visual Studio creates the method, names it (you rename), and replaces the selection with a call.

## Method with a return value

A method that returns a value declares its return type instead of `void`, and ends with a `return` statement:

```csharp
bool ShipperDoesNotExist()
{
    return !Relations[Shippers].RowFound;
}
```

This is the .NET form of a Magic expression that returns Logical (Boolean). You use the method name with parentheses anywhere the value is needed:

```csharp
if (ShipperDoesNotExist())
    Message.ShowError("Please enter a valid shipper");
```

### Expression-bodied (one-line) form

C# 6 introduced a shorter form for single-statement methods using `=>` (the "lambda arrow"). It drops the curly braces and the `return` keyword. The migration engine emits this form for migrated expressions, so most expressions in migrated code look like this:

```csharp
bool ShipperDoesNotExist() => !Relations[Shippers].RowFound;
```

The two forms behave identically. Use whichever is easier to read.

## Migrated expressions become methods

In Magic, expressions lived in the Expression Repository and were referenced by number. The migration engine emits them as private/internal methods named `Exp_<n>`, where `<n>` is the original expression number. Real example from the Northwind `ShowOrders` controller (`tmp/Dotnet/Northwind.Orders/ShowOrders.cs`):

```csharp
#region Expressions
Bool Exp_9() => v_Total > 1000 && v_TotalInTheLastWarning != v_Total;
#endregion
```

`Exp_9` is the migrated-from-Magic expression that triggers a warning when the order total exceeds 1000 and changed since the last warning. It is consumed in the same file via:

```csharp
Handlers.Add(Command.Expression(() => Exp_9())).Invokes += e => { ... };
```

Once you understand what an `Exp_<n>` does, **rename it to a meaningful name**. Use Visual Studio's **Rename** refactoring (`Ctrl+R, R`). It updates every call site in one step. Do not run a project-wide rename pass; rename them as you encounter them in real work.

## Regions group related methods

Migrated code uses `#region` / `#endregion` to group methods by purpose. The IDE collapses them into a single line with the region name, with the body shown on hover. Common regions you will see in migrated controllers:

- `#region Models` — table fields
- `#region Columns` — local columns
- `#region Parameters` — incoming parameter columns (see below)
- `#region CustomCommands` — `CustomCommand` fields
- `#region Expressions` — migrated expression methods (`Exp_<n>`)
- `#region Streams` / `#region Layouts` — print streams and report layouts (BusinessProcess)

Regions are organisational only — they have no runtime effect.

## Method parameters — the basics

A method can take parameters, declared in the parentheses after the method name. Each parameter has a type and a name:

```csharp
public void Run(Number OrderId)
{
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
    Execute();
}
```

This is a minimal `Run` method on a `UIController`: it takes one parameter named `OrderId` of type `Number`, uses it in a `Where`, and calls `Execute()`.

When you run a controller from the **Controllers (Programs)** developer tool (`Shift+F3`) and the controller's `Run` method declares parameters, the dev tool prompts you for values before launching.

## Sending a parameter from one controller to another

To call a controller from a button click handler, instantiate it with `new` and call `.Run(...)`, passing the values:

```csharp
private void btnDetails_Click(object sender, ButtonClickEventArgs e)
{
    new ShowOrderDetails().Run(_controller.Orders.OrderID);
}
```

The view holds a `_controller` field that points back to the controller that owns the view, which is how it reaches the current `OrderID`.

## Parameter passing semantics — the three flavours

This is the part Magic developers most need to internalise. In migrated C# code, the **type you declare** for a parameter encodes whether it is in, in/out, or "either" (the migrated-style flavour).

### 1. "Value" parameter — `Number`, `Date`, `Bool`, `Text`, `string`

A parameter declared with a value type (`Number`, `Date`, `Bool`, `Time`, `Text`, `string`) is **input only**. The callee can read it and even reassign the local variable, but the change does not flow back to the caller. This is the natural C# meaning of a parameter that isn't `ref` or `out`.

```csharp
public void Run(Number OrderId)
{
    // OrderId is a snapshot. Mutating it has no effect on the caller.
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
    Execute();
}
```

### 2. "Column" parameter — `NumberColumn`, `DateColumn`, `TextColumn`, etc.

A parameter declared with a column type is an **in/out reference** to the caller's column. The callee can read it and write to it (`column.Value = ...`), and the caller will see the change. Column types are reference types, so what gets passed is a reference to the same column object.

```csharp
void MethodB(NumberColumn column)
{
    Debug.WriteLine(column);
    column.Value = 42;     // writes back to the caller's column
}
```

A "Column" parameter **cannot** be called with a value — `MethodB(myValue)` is a compile error. This is intentional and a feature: the type system enforces that you cannot accidentally pass a value where a "writable" reference was expected.

### 3. "Migrated-style" parameter — `NumberParameter`, `BoolParameter`, `DateParameter`, `TextParameter`

In Magic, when you declared a program parameter, callers could pass either a column (and changes flowed back) or a value (and they didn't). C# does not natively allow the same parameter slot to accept both, but migrated programs were written assuming Magic's behaviour, so the migration engine introduced **`<Type>Parameter`** types: `NumberParameter`, `BoolParameter`, `DateParameter`, `TextParameter`, `TimeParameter`.

A `NumberParameter` parameter accepts both:

```csharp
public void Run()
{
    Number myValue = 5;
    NumberColumn myColumn = new NumberColumn();
    myColumn.Value = 7;

    MethodA(myValue);     // value -> Number  : OK (in)
    MethodA(myColumn);    // column -> Number : OK (implicit .Value, in)

    // MethodB(myValue);  // compile error — can't pass value into a NumberColumn parameter
    MethodB(myColumn);    // column -> NumberColumn : OK (in/out)

    MethodC(myValue);     // value -> NumberParameter  : OK, behaves as in
    MethodC(myColumn);    // column -> NumberParameter : OK, behaves as in/out
}

void MethodA(Number value)              { Debug.WriteLine(value); }
void MethodB(NumberColumn column)       { Debug.WriteLine(column); }
void MethodC(NumberParameter parameter) { Debug.WriteLine(parameter); }
```

When `MethodC` receives a value, it behaves as an "in" parameter; when it receives a column, it behaves as an "in/out" parameter.

| Parameter type   | Caller can pass `Number` value | Caller can pass `NumberColumn` | Changes flow back |
|------------------|--------------------------------|--------------------------------|-------------------|
| `Number`         | yes                            | yes (implicit `.Value`)        | no                |
| `NumberColumn`   | no (compile error)             | yes                            | yes               |
| `NumberParameter`| yes (in)                       | yes (in/out)                   | only when column passed |

The same pattern applies to every type: `Bool` / `BoolColumn` / `BoolParameter`, `Date` / `DateColumn` / `DateParameter`, etc.

## The migrated-style parameter pattern in BusinessProcess and UIController

When you see `<Type>Parameter` in a migrated `Run` signature, the surrounding code follows a specific recipe:

1. The class declares a **local column** of the matching type to hold the parameter's working value.
2. The `Run` method declares the parameter as `<Type>Parameter`.
3. The first lines of `Run` call `BindParameter(localColumn, parameter)` to wire them together.

`BindParameter` is what makes the migrated-style work: it copies the caller's value into the local column **before** `OnLoad` runs, and copies the local column's value back to the caller's column **after** `Execute()` returns (only meaningful when the caller passed a column).

Real example from `tmp/Dotnet/Northwind.Orders/Print_Order.cs`:

```csharp
public class Print_Order : BusinessProcessBase
{
    #region Parameters
    readonly Types.OrderID pi_OrderID = new Types.OrderID("pi.Order ID");
    #endregion

    public Print_Order()
    {
        InitializeDataView();
    }

    void InitializeDataView()
    {
        From = Order_Details;
        Where.Add(CndRange(() => pi_OrderID != 0, Order_Details.OrderID.IsEqualTo(pi_OrderID)));
        ...
        Columns.Add(pi_OrderID);
        MarkParameterColumns(pi_OrderID);
    }

    public void Run(NumberParameter ppi_OrderID)
    {
        BindParameter(pi_OrderID, ppi_OrderID);
        Execute();
    }
}
```

What to notice:

- `pi_OrderID` is a **local column** (the migration engine prefixes parameter columns with `pi_` for "parameter in"). It's declared in the `#region Parameters` block.
- The `Where` is set in the constructor against `pi_OrderID`, *not* in `Run`. This works because `BindParameter` populates the local column before the data is fetched.
- `MarkParameterColumns(pi_OrderID)` tells the framework which columns originated as parameters (used for display and tooling).
- The `Run` parameter `ppi_OrderID` (the second `p` is for the wrapping parameter) is `NumberParameter`, so callers can pass either a `Number` or a `NumberColumn`.

### Why a local column instead of just using the parameter directly?

In Magic, every program parameter was *also* a local column you could reference anywhere in the program — including the data view's range. The migrated code preserves this by using a real local column for the working value, and `BindParameter` to keep it in sync with the caller's column. This is the only way to make `Where.Add(...)` references resolve correctly during data-view setup, because the `Where` runs before `Run`.

### Optional parameter with default `= null`

`Run` parameters often have `= null` as a default — for example in `tmp/Dotnet/Northwind.Customers/ShowCustomers.cs`:

```csharp
public void Run(TextParameter ppi_CustomerID = null)
{
    BindParameter(pi_CustomerID, ppi_CustomerID);
    Execute();
}
```

This makes the parameter optional. When omitted by the caller, `BindParameter` is given `null` and treats the local column as having its default (empty/zero) value.

## Returning values via "out" parameters

Migrated programs commonly need to **return** computed values to the caller. They do this by accepting a `<Type>Parameter` (or `<Type>Column`) and writing the result into the local column during `Execute()`. When the caller passed a column, the value flows back automatically thanks to `BindParameter`.

The exercise result in `10-Developer-Guide/55-Migrated-Style-Parameters/.../01_Exercise-Migrated-Style-Parameters-results.md` shows three parameters in one `Run` — input, in/out, and a manually-handled return:

```csharp
public class CalcTotalOrdersPerCustomer : BusinessProcessBase
{
    public readonly Models.Orders Orders = new Models.Orders();
    public readonly TextColumn   CustomerID     = new TextColumn();
    public readonly NumberColumn NumberOfOrders = new NumberColumn();
    public readonly NumberColumn TotalFreight   = new NumberColumn();

    public CalcTotalOrdersPerCustomer()
    {
        From = Orders;
        Where.Add(Orders.CustomerID.IsEqualTo(CustomerID));
        OrderBy.Add(Orders.CustomerID);
    }

    public void Run(TextParameter   pCustomerID,
                    NumberColumn    pNumberOfOrders,
                    NumberParameter pTotalFreight)
    {
        BindParameter(CustomerID,   pCustomerID);
        BindParameter(TotalFreight, pTotalFreight);
        Execute();
        pNumberOfOrders.Value = NumberOfOrders;
    }

    protected override void OnLeaveRow()
    {
        NumberOfOrders.Value++;
        TotalFreight.Value += Orders.Freight;
    }
}
```

Three different conventions in one method:

- **`pCustomerID`** is a `TextParameter` — accepts a value (the lookup customer) or a column. `BindParameter` binds it to the local column, and the `Where` in the constructor uses the local column.
- **`pNumberOfOrders`** is a `NumberColumn` — must be a column (cannot be a value). The handler manually assigns `pNumberOfOrders.Value = NumberOfOrders` after `Execute()`. Because it's a column type, callers cannot send a value by mistake.
- **`pTotalFreight`** is a `NumberParameter` — accepts either, with `BindParameter` doing the two-way wiring.

The caller in `ShowCustomersView` invokes it like this:

```csharp
new CalcTotalOrdersPerCustomer().Run(
    _controller.Customers.CustomerID,
    _controller.NumberOfOrders,           // column -> NumberColumn        : in/out (required)
    _controller.TotalFreight);            // column -> NumberParameter     : in/out
```

If you change the second argument to `_controller.NumberOfOrders.Value` (a value), the compiler rejects it because `NumberOfOrders` is declared as `NumberColumn`. If you change the third to `_controller.TotalFreight.Value`, the code compiles but `TotalFreight` no longer flows back — a silent bug.

## Inner classes used as parameter blocks

In Magic, programs had subtasks; in migrated code, those subtasks become **inner classes** — a class declared inside another class. An inner class can see all members of its enclosing (parent) class, including private fields, which is what makes it the right .NET equivalent for a Magic subtask.

The migration engine emits inner classes that take the parent controller as a constructor parameter and store it in a `_parent` field. Real example from `tmp/Dotnet/Northwind.Orders/ShowOrders.cs`:

```csharp
public class ShowOrders : FlowUIControllerBase, IShowOrders
{
    internal readonly Models.Orders Orders = new Models.Orders { AllowRowLocking = true };
    internal readonly Types.Amount v_Total = new Types.Amount("v.Total");

    protected override void OnEnterRow()
    {
        Cached<Totals>().Run();
        ...
    }

    class Totals : BusinessProcessBase
    {
        readonly Models.Order_Details Order_Details = new Models.Order_Details { AllowRowLocking = true };
        ShowOrders _parent;

        public Totals(ShowOrders parent)
        {
            _parent = parent;
            From = Order_Details;
            Where.Add(Order_Details.OrderID.IsEqualTo(_parent.Orders.OrderID));
            OrderBy = Order_Details.SortByPK_Order_Details;
        }

        public void Run() { Execute(); }

        protected override void OnStart()
        {
            _parent.v_Total.Value = 0;
        }

        protected override void OnLeaveRow()
        {
            _parent.v_Total.Value =
                _parent.v_Total + Order_Details.UnitPrice * Order_Details.Quantity - Order_Details.Discount;
        }
    }
}
```

What this gives you:

- The inner class's `Run` takes **no** parameters, even though it needs the current `Orders.OrderID` and writes back into `v_Total`. The constructor's `_parent` reference replaces the entire parameter list.
- The `Where` references `_parent.Orders.OrderID` — every member of the parent is in scope.
- The result is written by direct assignment to `_parent.v_Total.Value`. No `BindParameter`, no out-parameter — the parent's column is just a field the inner class can touch.

### Calling an inner class — `new` vs `Cached<>()`

Two ways to invoke an inner class:

```csharp
// Fresh instance every time (constructor runs every call)
new Totals(this).Run();

// Reuses one instance for the lifetime of the parent
Cached<Totals>().Run();
```

`Cached<T>()` looks up an existing inner-class instance keyed on the parent and returns it; if none exists it constructs one with `this` as the parent and remembers it. Because the parent reference is implicit, you do not pass `this`. Migrated code uses `Cached<>` whenever the inner class is invoked repeatedly (e.g. `OnEnterRow`) — it avoids re-running the constructor on every row.

## Common gotchas

### "Why is my parameter named `pi_<X>` and the method parameter `ppi_<X>`?"

Migration convention. The local column is `pi_<MagicName>` ("parameter in"). The method parameter that wraps it adds a `p` prefix (so `ppi_<MagicName>`). When you create your own controllers, drop the prefix — it exists purely to disambiguate the migrated naming. Using plain names (e.g. `OrderId`) is fine in new code.

### "Should my new method use `Number` or `NumberParameter`?"

For **new** code that is purely C#-on-C# (no Magic semantics needed), prefer the strict types: `Number` for in, `NumberColumn` for in/out. The compiler will catch mistakes. Use `<Type>Parameter` only when:

- You are mirroring a migrated program's existing signature, or
- You genuinely need to accept either a value or a column from many call sites that mix the two.

Strict typing reads better, fails at compile time instead of producing silent in-vs-out surprises, and avoids the magic of `BindParameter`.

### "Where should `Where.Add(...)` live — constructor or `Run`?"

If the filter uses a **local column** (including a parameter local column populated via `BindParameter`), put `Where.Add(...)` in the constructor. The `BindParameter` call in `Run` will populate the column before `OnLoad` and the data fetch.

If the filter uses a **plain method parameter** (e.g. `Number OrderId`), the value isn't accessible from the constructor, so put the `Where.Add(...)` in the `Run` method:

```csharp
public void Run(Number OrderId)
{
    Where.Add(Order_Details.OrderID.IsEqualTo(OrderId));
    Execute();
}
```

The migrated style (parameter as local column + `BindParameter`) keeps the data-view setup in the constructor, which is normally where you want it.

### "Why use `BindEqualTo` instead of `IsEqualTo`?"

In Magic, callers couldn't dynamically set a "Default Value" property to a parameter — instead they used an Init expression. Migrated code emits this as `BindValue(() => OrderId)`. Combined with the typical filter `Where.Add(col.IsEqualTo(parameter))`, this is so common the migration engine collapses both into a single `BindEqualTo`:

```csharp
public void Run(Number OrderId)
{
    Where.Add(Order_Details.OrderID.BindEqualTo(OrderId));
    Execute();
}
```

`BindEqualTo` is a shortcut for `BindValue(() => x)` followed by `IsEqualTo(x)`. Treat it as the migrated idiom. Equivalent BindEqualTo usages can also appear against local columns inside the `From` block, e.g. in `tmp/Dotnet/Northwind.Orders/ShowOrders.cs`:

```csharp
Where.Add(Order_Details.OrderID.BindEqualTo(_parent.Orders.OrderID));
```

### "Inner class or separate controller?"

Both work. Migrated code uses inner classes because Magic subtasks were ubiquitous, but new .NET code tends to favour separate controllers when:

- The logic is reusable from more than one place.
- The logic does not need access to private state of the parent.
- You want the class to be unit-testable in isolation.

Use inner classes when the logic genuinely belongs to one parent and benefits from access to its private state (e.g. computing aggregates over the current row's children).

### "What if the caller passes a value to a `<Type>Parameter` that the controller writes to?"

The write happens in the local column. The caller never sees it, because they passed an immutable value. This is silent: the code compiles, runs, and produces no error — but the result is lost. Whenever a `Run` is supposed to return a value through a parameter, **the caller must pass a column, not a value**. The exercise discussed above demonstrates this: changing the second `Run` argument from `_controller.NumberOfOrders` (column) to `_controller.NumberOfOrders.Value` (value) is rejected by the compiler because the parameter is `NumberColumn`. Changing the third argument the same way (parameter is `NumberParameter`) silently breaks the return. Prefer `<Type>Column` over `<Type>Parameter` when you need the round-trip — the compiler will then enforce it.
