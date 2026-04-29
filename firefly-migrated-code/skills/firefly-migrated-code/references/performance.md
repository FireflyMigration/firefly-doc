# Performance

## When to read this

Read this when a migrated controller or BusinessProcess runs slowly, when the profiler shows surprising row counts, when you are about to write hand-rolled SQL because "this should be a stored procedure," or when you are weighing a `Cached = true` against an outer join, an inner select, an in-memory entity, or a `SQLGroupBy`. The migrated runtime trades raw speed for compatibility with how Magic uniPaaS used to behave (locking by default, full expression re-evaluation on every column change, one-row-at-a-time fetches). Most "this is slow" reports come down to a handful of patterns explained below — and most of them are fixed by changing two or three properties on an entity, not by rewriting in SQL.

Pairs with `entities-and-data.md` (entity properties, relation types) and `businessprocess.md` (the typical iteration shape that this file makes faster).

## How to approach a slow migrated process

Always start with the profiler (`Ctrl+Shift+P` in the running app, or `ENV.Utilities.Profiler.Start()` / `End()` in code). The profiler shows:

- One entry per entity, with the count of queries and total time.
- A `Rows Provider` group with `From` / `AfterRow` / `AfterRow descending` entries — these come from `StartOnRowWhere` and complex `OrderBy` (see *StartOnRowWhere* below).
- `Table Exists` entries, one per controller execution, which come from `AutoCreateTable = true` (see *AutoCreateTable* below).
- `Lock` / `UnLock` entries, one per row, which come from `RowLocking = LockingStrategy.OnRowLoading` (see *Locking* below).

The fix you pick depends entirely on the **variance** of the relation: how many distinct values does it return, and how many of those repeat? Cache helps when many rows reuse the same key; outer-join helps when keys mostly differ; `GetValue` inner-select helps when the relation returns more than one row but you only want the top one. The decision tree is below in *Choosing between Cache, Join, and InnerSelect*.

## The runtime trades correctness-with-Magic for raw speed

Several defaults exist purely to keep migrated apps behaving like Magic. Each costs performance and each can be turned off, deliberately, once you know it is safe:

| Default | What it means | Why it exists | When to remove |
|---|---|---|---|
| `RowLocking = OnRowLoading` | every row read is wrapped in `Lock`/`UnLock` | Magic locked-by-default, and pre-XPA used implicit locking on update | BusinessProcess that does not modify the rows it reads, or any read-only iteration |
| `TransactionScope = Task` | a transaction wraps the whole task | Magic Btrieve had implicit transaction-per-task | Iterating large data sets where atomicity is not required |
| `AutoCreateTable = true` | a `select object_id(...)` runs at first access | Pervasive auto-created missing tables | Any table that you know exists; leave on only for short-lived temp tables |
| `Form` `Cached = false` (UI) | grid scroll re-fetches the parked row from the DB | mimics Magic re-read on park, used by some apps for "refresh on focus" tricks | If you don't rely on that behavior |
| Re-evaluate **all** control expressions on **any** column change | every update on any column re-runs every `BindVisible` / `BindEnabled` / etc. on the form | Magic versions before XPA worked this way | Any form with non-trivial expressions; flip `ReevaluateControlExpressionsOnRelevantValueChangeOnly = true` |

These defaults compound — a 2,000-row BusinessProcess that locks each row, checks table-exists, re-evaluates a dozen `BindVisible` expressions per update can spend 10x its actual work on Magic compatibility. The locking change alone is often a 15x improvement on read-only iterations.

### Removing locking

```csharp
protected override void OnLoad()
{
    // RowLocking = LockingStrategy.OnRowLoading;   // delete this line
    // TransactionScope = TransactionScopes.Task;   // delete this line
    AllowUserAbort = true;
}
```

Reported result: an `Order_Details` iteration 389 ms -> 24 ms, 15x improvement, just from deleting those two lines. The lock was real but pointless — SQL Server held it for under a millisecond because the BusinessProcess never updated anything.

### Disabling AutoCreateTable

```csharp
readonly Models.Shippers Shippers = new Models.Shippers { AutoCreateTable = false };
```

Or set globally on the entity model class. Recommendation: off for everything that exists; on only for short-lived temp tables.

### ReevaluateControlExpressionsOnRelevantValueChangeOnly

A property of the `Form` (the UIController's view), set in the designer or on the view in code. With the default, every assignment to any column on the controller re-runs every `BindVisible` / `BindEnabled` / etc. on every control. Reported result: a 4,314-call `BindVisible` reduced to a handful by setting this property to `true`, 10x process improvement.

Caveat: expressions depending on something **other** than a column (`Time`, `GetParam`) will not auto-re-evaluate. They re-fire only when a column they reference changes; expressions with no column dependencies run once.

## Choosing between Cache, Join, and InnerSelect

This is the single most important decision in tuning a migrated controller. The rule is about the **variance** of the relation's results, not the size of the table:

```
Many calls to the SAME row?          Cached = true
Many calls, mostly DIFFERENT rows?   RelationType.OuterJoin
Relation returns MORE THAN ONE row?  InnerSelectHelper.TurnToGetValue
                                      (or InsertIfNotFound + InMemory)
```

### Cached: many requests, few distinct keys

Use when the relation is a many-to-one lookup (returns at most one row, by a unique key) **and** the same row is fetched repeatedly. Classic case: a `BusinessProcess` running over `Order_Details` that fetches `Products` by `ProductID` — 2,156 rows in `Order_Details` reference only 77 distinct products, so caching turned 2,100 product queries into 77.

```csharp
readonly Models.Products Products = new Models.Products
{
    AllowRowLocking = true,
    Cached = true
};
```

Three flags govern caching depth:

- `Cached = true` — caches results of unique queries that returned a row.
- `CacheEmptyResults = true` — also caches "no row found." Without this, every miss goes to the DB. Important when the lookup key is sometimes invalid or zero.
- `CacheNonUniqueResults = true` — also caches results of relations that return more than one row (where you typically take the top one). Off by default.

A common helper added to the base `Entity` class in `ENV`:

```csharp
public bool CacheAll
{
    set
    {
        Cached = value;
        CacheEmptyResults = value;
        CacheNonUniqueResults = value;
    }
}
```

Then `CacheAll = true` on the entity instance flips all three at once.

### OuterJoin: many requests, mostly different keys

Use when the relation is many-to-one but the keys vary widely (caching would just bloat memory). Classic case: an `Order_Details` iteration that does a relation to `Orders` by `OrderID` — every detail row has a different order, so caching is useless but the per-row roundtrip is expensive.

```csharp
// Before: 2,156 Find queries to Orders
Relations.Add(Orders, Orders.OrderID.IsEqualTo(Order_Details.OrderID), Orders.SortByPK_Orders);

// After: 0 queries — Orders is folded into the main SELECT as a LEFT OUTER JOIN
Relations.Add(Orders, RelationType.OuterJoin,
    Orders.OrderID.IsEqualTo(Order_Details.OrderID), Orders.SortByPK_Orders);
```

`RelationType.Join` (inner join) is faster on the database than `OuterJoin`, but it changes behavior: rows where the relation finds nothing **are dropped** from the result. Migrated code from `RelationType.Find` corresponds semantically to `OuterJoin`. Use `Join` only when you wrote the controller from scratch and you know both sides always exist.

**Do not blindly turn every relation into a join.** Joins are great for one-to-one or many-to-one with high variance. They are catastrophic when:

- The relation is **many-to-many** or **one-to-many** — the join multiplies your row count. A relation to `ExchangeRates` filtered by date returns several rows; joining produces a Cartesian explosion.
- The **target table has very few values**, e.g., three shippers — you would join a 250,000-row order-details table to a three-row shippers table; cache wins easily.
- You have **5+ joined tables** stacked — even on inner joins, optimizers start to struggle.

Rule of thumb from the "When to use Joins" video: if `Customers` has thousands of distinct values referenced by `Orders`, use `OuterJoin` for `Customers`. If `Shippers` has 3 distinct values, use `Cached = true` on `Shippers`.

### Btrieve / Pervasive compatibility for OuterJoin

`OuterJoin` does not exist in Pervasive. If your code must keep running against both, gate the relation type:

```csharp
public class SQLHelper
{
    public static RelationType OuterJoin() =>
        ENV.Data.DataProvider.BtrieveMigration.UseBtrieve
            ? RelationType.Find
            : RelationType.OuterJoin;
}

// usage
Relations.Add(Orders, SQLHelper.OuterJoin(),
    Orders.OrderID.IsEqualTo(Order_Details.OrderID), Orders.SortByPK_Orders);
```

The same `if (ENV.Data.DataProvider.BtrieveMigration.UseBtrieve) { ... } else { ... }` pattern wraps any SQL-only optimization (inner-select, raw SQL execute) so that one source tree serves both runtimes.

### InnerSelectHelper: relation returns more than one row

Cache and Join both fail for relations like "the latest exchange rate for this currency, on or before the order date." Cache misses because every order date produces a different result; Join multiplies row counts because several rates match. `ENV.Data.InnerSelectHelper` folds a `select top 1 ...` subquery into the main `SELECT`.

```csharp
// Step 1: replace usage of ExchangeRates.Rate with a local column
readonly NumberColumn Rate = new NumberColumn("Rate", "2.4");

Columns.Add(Rate);
Rate.BindValue(ExchangeRates.Rate);   // (kept only for the Btrieve branch)

// Step 2: drop the relation, build an inner-select instead
var h = new InnerSelectHelper(this);
ExchangeRates.SortByDate.Reversed = true;
h.TurnToGetValue(this.Rate, ExchangeRates.Rate,
    ExchangeRates.Currency.IsEqualTo("USD")
        .And(ExchangeRates.EffectiveDate.IsLessOrEqualTo(Orders.OrderDate)),
    ExchangeRates.SortByDate);

// Step 3: use the local column in expressions
RowTotal.Value = Order_Details.UnitPrice * Order_Details.Quantity * this.Rate;
```

The generated SQL fragment:

```sql
SELECT A.OrderID, A.ProductID, A.UnitPrice, A.Quantity,
  ISNULL((SELECT TOP 1 Rate FROM ExchangeRate
          WHERE Currency = 'USD' AND EffectiveDate <= B.OrderDate
          ORDER BY Currency DESC, EffectiveDate DESC), 0)
  , B.OrderID, B.OrderDate
FROM dbo.[Order Details] A
  LEFT OUTER JOIN dbo.Orders B ON B.OrderID = A.OrderID
ORDER BY A.OrderID, A.ProductID
```

The `Reversed = true` is critical — `TurnToGetValue` translates the `OrderBy` into the inner-select's `ORDER BY` (descending in this case so `TOP 1` returns the latest).

### Multiple columns from the same inner-select

For multiple columns, use `GetValueHelper` to share the filter and order-by:

```csharp
var r = h.GetValueHelper(
    ExchangeRates.Currency.IsEqualTo("USD")
        .And(ExchangeRates.EffectiveDate.IsLessOrEqualTo(Orders.OrderDate)),
    ExchangeRates.SortByDate);
r.TurnToGetValue(this.Rate,          ExchangeRates.Rate);
r.TurnToGetValue(this.EffectiveDate, ExchangeRates.EffectiveDate);
```

Two inner-selects to the same table with the same predicate sound wasteful, but the cost is unmeasurable compared to a real relation roundtrip per row. Optimize further only if the profiler proves they are the bottleneck.

### `TurnToExist`, `TurnToSum`, `ChildRows`

`InnerSelectHelper` has more verbs:

```csharp
// "does any child row exist?" — emits a column with a CASE EXISTS subquery
h.TurnToExist(V_HasOrderDetails, Order_Details,
    Order_Details.OrderID.IsEqualTo(Orders.OrderID));

// SUM of a child column for each parent row
h.TurnToSum(TotalQuantity, Order_Details.Quantity,
    Order_Details.OrderID.IsEqualTo(Orders.OrderID));

// All child rows aggregated as a delimited string,
// parsed back at runtime — kills N+1 in print/export loops
var orderDetailsColumn = h.ChildRows(
    OrderDetails.OrderID.IsEqualTo(Orders.OrderID),
    OrderDetails.ProductID, OrderDetails.Quantity, OrderDetails.UnitPrice);

ForEachRow(() =>
{
    fw.WriteLine("Order: " + Orders.OrderID);
    orderDetailsColumn.ForEachRow(() =>
    {
        fw.WriteLine($"{OrderDetails.ProductID},{OrderDetails.Quantity},{OrderDetails.UnitPrice}");
    });
});
```

`ChildRows` emits `STRING_AGG` (SQL Server) of the child rows with `{|}` and `{||}` separators, parsed back at runtime. Converts the textbook N+1 print-orders-and-their-lines problem (1 + N queries) into one query. Implementation in `tmp/Dotnet/ENV/Data/InnerSelectHelper.cs`.

## Ending the BindValue chain N+1

A subtler N+1 hides behind `BindValue` when both columns belong to entities that could be folded into the same SELECT:

```csharp
Columns.Add(ExchangeRates.Rate);
Rate.BindValue(ExchangeRates.Rate);   // local column copy
```

If `ExchangeRates` is fetched via a `Find` relation, every row triggers a query to `ExchangeRates`, and `BindValue` just copies the value afterwards. The cost is the relation, not the local column. **A local column with a `BindValue` to a real column is a refactoring marker** — it often signals the real column is being fetched relationally and the local copy was the migrated code's way to retain it. Replace the relation with cache / outer-join / `TurnToGetValue` and the local column becomes the destination of the new strategy.

## InsertIfNotFound: the trap, and the in-memory fix

`RelationType.InsertIfNotFound` runs a `SELECT` per parent row, an `INSERT` if not found, and an `UPDATE` per change. Migrated code uses it for accumulator tables (`CategorySales`, `ProductSalesInfo`). With 2,156 rows feeding 24 accumulator rows, you can easily make 4,000+ DB calls — most of the runtime spent locking and updating the accumulator.

You cannot replace it with a join (you are *updating*) or a cache (updates must persist). The fix: use an in-memory copy of the target entity, bulk-insert at the end:

```csharp
// In Models/Orders.cs - dual-mode constructor
public Orders(bool inMemory)
    : base("dbo.Orders", "Orders",
           SqlHelper.GetMemoryOrReal(inMemory, Shared.DataSources.Northwind))
{ ... }
public Orders() : this(false) { }

// In the controller
readonly Models.Orders Orders = new Models.Orders(true);   // in-memory

public void Run(TextParameter country)
{
    BindParameter(_pCountry, country);

    var real = new Models.Orders();
    var where = real.ShipCountry.IsEqualTo(country.Value);
    SqlHelper.CopyData(real, Orders, where);   // load into memory
    real.Delete(where);                         // wipe DB rows in range

    Execute();                                  // controller runs against memory

    SqlHelper.CopyData(Orders, real);           // bulk insert back
    Orders.Truncate();                          // free memory
}
```

When source is `MemoryDatabase`, target is `DynamicSQLSupportingDataProvider`, and no filter is given, `SqlHelper.CopyData` falls through to `System.Data.SqlClient.SqlBulkCopy` — sending all rows in a single network call instead of one INSERT per row. Reported speedup: 90%+ on insert-heavy workloads.

## InMemory: the cache you actually wanted

Relation cache lives for one execution of one controller. The older cross-call trick is `Cached<>()` + `KeepCacheAliveAfterExit = true` + parent `Entities.Add(...)` — works but fiddly (see `cached-and-keepviewvisible.md`).

For small reference tables (shippers, currencies) you genuinely want loaded once:

```csharp
readonly Models.Shippers Shippers = new Models.Shippers
{
    InMemory = InMemoryScope.Shared
};
```

`InMemoryScope` values:
- `None` (default)
- `Shared` — load once per process, reuse forever
- `Context` — per request / per thread (use this in web services and parallel code)

Setting it on the entity definition class makes it apply application-wide. To refresh:

```csharp
new Models.Shippers { InMemory = InMemoryScope.Shared }.ClearInMemoryData();
```

Trade-off: stale data. Use only for tables that change rarely or never within a process lifetime.

## SQLGroupBy: aggregation in one query

When a controller exists *only* to sum/count rows from a child table into a parent table — typical of accumulator reports migrated from Magic — the entire controller can collapse into a `SELECT ... GROUP BY`. `ENV.Data.SQLGroupBy` does this without writing SQL strings:

```csharp
NumberColumn SumQuantity = new NumberColumn();
NumberColumn sumAmount   = new NumberColumn();

void InitializeDataView()
{
    var gb = new ENV.Data.SQLGroupBy(Order_Details);
    From = gb.Entity;

    gb.AddJoin(Orders,    Orders.OrderID.IsEqualTo(Order_Details.OrderID));
    gb.AddJoin(Customers, Customers.CustomerID.IsEqualTo(Orders.CustomerID));

    gb.AddColumn(Order_Details.ProductID);
    gb.AddSumColumn(SumQuantity, Order_Details.Quantity);
    gb.AddAggregateColumn(sumAmount,
        "sum({0} * {1})", Order_Details.Quantity, Order_Details.UnitPrice);

    Relations.Add(ProductSalesInfo1, RelationType.InsertIfNotFound,
        ProductSalesInfo1.ProdID.BindEqualTo(Order_Details.ProductID),
        ProductSalesInfo1.SortByProdID);

    gb.Where.Add(CndRange(() => _parent.Country != "",
        Customers.Country.IsEqualTo(_parent.Country)));

    Columns.Add(Order_Details.ProductID);
    Columns.Add(SumQuantity, sumAmount);
    Columns.Add(ProductSalesInfo1.ProdID);
    Columns.Add(ProductSalesInfo1.Quantity);
    Columns.Add(ProductSalesInfo1.Amount);
}

protected override void OnLeaveRow()
{
    ProductSalesInfo1.Quantity.Value += SumQuantity;
    ProductSalesInfo1.Amount.Value   += sumAmount;
}
```

Reported: 60 s over 250,000 rows -> 0.5 s. `SQLGroupBy` (`tmp/Dotnet/ENV/Data/SQLGroupBy.cs`) constructs a `DynamicSQLEntity` internally, exposed as `gb.Entity`.

## Reducing the inner-controller tree

Magic apps often nest `Customers -> Orders -> Order_Details` as three controllers, each with a `From` and an `OnLeaveRow` that calls the next. Faithful to the original, but it forces the database into one query per parent row at every level. Merging:

1. **Make the form the deepest entity** (`Order_Details`), add `Relations.Add(Orders, RelationType.Join, ...)` and `Relations.Add(Customers, RelationType.Join, ...)` going up. Many-to-one all the way up.
2. **Move column adds, where clauses, `OnLeaveRow` body** from children up into the merged controller. `Models` declarations move with them; `_parent` references collapse by a level.
3. **Delete the now-empty child controllers.**

If the merged result only needs aggregates, replace the joins with `SQLGroupBy`. If the only consumer of the accumulator was a `Display` controller that read it back, point `Display` at `gb.Entity` directly and delete the accumulator entirely. End-to-end on a `ProductSalesInfo` report: 1 min -> 15 s (joins) -> 0.5 s (group by).

## Hand-rolled SQL with EasySql

The last step on the optimization ladder is to write SQL directly. Migrated code does this through `DynamicSQLEntity`, taking a SQL string. The string is fragile: no IntelliSense, no rename-refactor, no "find all references on a column" — and is wide-open to injection if anything is interpolated into it.

`EasySql` (in `FireflyMigration/EasySql`, dropped into `ENV/Utilities/EasySql.cs`) is a fluent C# builder that produces the SQL string for you:

```csharp
using static ENV.Utilities.EasySql;
using ENV.Utilities.EasySqlExtentions;

var c = new Models.Customers();
var sqlEntity = new DynamicSQLEntity(Shared.DataSources.Northwind,
    Select(c.CustomerID, c.CompanyName)
    .From(c)
    .Where(c.City.IsEqualTo("London")));
```

Benefits over a string literal: IntelliSense for column names, rename-refactor reaches the SQL, "find all references" on a column finds these queries, C# compile-time errors instead of runtime SQL syntax errors, the same filter syntax (`IsEqualTo`, `IsBetween`, `And`, `Or`) you already use in `Where.Add`, and easier dialect switching (Oracle <-> SQL Server).

Common shapes:

```csharp
// Where + InnerJoin + GroupBy
var c = new Models.Customers();
var o = new Models.Orders();
Select(c.City, Count())
    .From(c)
    .InnerJoin(o, o.CustomerID.IsEqualTo(c.CustomerID))
    .Where(c.Country.IsEqualTo("USA"))
    .GroupBy(c.City);

// Distinct
var c = new Models.Customers();
Select(Distinct(c.Country)).From(c);
```

`From` is optional when the entities are unambiguous from the columns referenced.

### TestSql — running EasySql interactively

Append `.TestOn(Shared.DataSources.Northwind)` to any EasySql query and the runtime opens a browser tab with the generated SQL and result set:

```csharp
Select(Distinct(c.Country)).From(c)
    .TestOn(Shared.DataSources.Northwind);
```

Useful while iterating on a query before pasting it into a `DynamicSQLEntity`.

### Adding custom SQL functions

`SqlPart` splices an arbitrary expression into the column list:

```csharp
Select(c.ProductID, c.ProductName,
    new ENV.Utilities.SqlPart(c.UnitPrice, " * 1.1"))
.From(c);
```

Wrap recurring patterns:

```csharp
public static class MySqlFunctions
{
    public static SqlPart AddTax(NumberColumn column) =>
        new SqlPart(column, " * 1.1");
}
// usage
Select(c.ProductID, c.ProductName, AddTax(c.UnitPrice)).From(c);
```

`Count`, `Average`, `IsIn`, etc. are implemented this way inside `EasySql.cs` — read it as the canonical reference for the pattern.

### When to write raw SQL anyway

After joins, group-by, inner-select, and in-memory there are still cases where a hand-rolled `INSERT ... SELECT` wins big — usually accumulator rebuilds. The "Using basic and not so basic SQL" series ends with one statement replacing 80 lines of controller code:

```csharp
Shared.DataSources.Northwind1.Execute(@"
    INSERT INTO CategorySales (Year, CategoryID, Jan, Feb, ..., Dec)
    SELECT year, CategoryID,
      SUM(CASE WHEN month = 1  THEN rowTotal ELSE 0 END) Jan,
      SUM(CASE WHEN month = 2  THEN rowTotal ELSE 0 END) Feb,
      -- ...
      SUM(CASE WHEN month = 12 THEN rowTotal ELSE 0 END) Dec
    FROM (
      SELECT od.OrderID, p.CategoryID,
             YEAR(o.OrderDate) year, MONTH(o.OrderDate) month,
             ROUND(od.UnitPrice * od.Quantity *
               ISNULL((SELECT TOP 1 rate FROM ExchangeRate er
                       WHERE er.Currency = 'USD'
                         AND er.EffectiveDate <= o.OrderDate
                       ORDER BY er.EffectiveDate DESC), 1), 2) rowTotal
      FROM [Order Details] od
        LEFT OUTER JOIN Products p ON p.ProductID = od.ProductID
        LEFT OUTER JOIN Orders   o ON o.OrderID   = od.OrderID
    ) rawData
    GROUP BY year, CategoryID
    ORDER BY year, CategoryID");
```

Result: 2.2 s -> 0.196 s, ~80 fewer lines. Wrap the call in `if (BtrieveMigration.UseBtrieve)` else-branches if Pervasive must still work.

### Entity backed by a SELECT statement

An entity's "table name" can be a parenthesized SELECT statement. The entity then behaves as a read-only view, still filterable, joinable, etc. through the normal entity API:

```csharp
public CategorySales()
    : base("(SELECT year, CategoryID, ... FROM ... GROUP BY year, CategoryID) data",
           "CategorySales", Shared.DataSources.Northwind)
{
    AutoCreateTable = false;   // critical — runtime would otherwise try to CREATE TABLE
}
```

Updates, deletes, locks will fail (it is a virtual view), but reads work.

## Profiling: the toolbox

### `StartContext` for non-DB code

The profiler's default granularity is per-method; if your `OnLeaveRow` has 9 lines and one is slow, the default view cannot tell you which. Wrap suspicious blocks:

```csharp
protected override void OnLeaveRow()
{
    using (ENV.Utilities.Profiler.StartContext("Update Line Total"))
    {
        v_TotalPrice.Value = OrderDetails.UnitPrice * OrderDetails.Quantity;
    }
    using (ENV.Utilities.Profiler.StartContext("Update Parent Total"))
    {
        _parent.TotalAmount.Value = v_TotalPrice + _parent.TotalAmount;
        _parent.TotalItems.Value  += OrderDetails.Quantity;
    }
}
```

The tree gains a node per `using` block. This is how you find that `_parent.TotalAmount.Value = ...` is "really" calling `BindVisible` 4,000 times because of the Magic re-evaluation default.

### Reading the SQL the runtime produced

Dev/staging only:

```csharp
Shared.DataSources.Northwind.DBDebug = true;     // writes SQL to Output window
Shared.DataSources.Northwind.DBNoParam = true;   // substitutes params into the text
```

Indispensable when you do not trust the profiler's summary; the resulting SQL is copy-pasteable into SSMS.

### Right-click → Copy Path

In the profiler tree, right-click any node and pick *Copy path*. Paste into Visual Studio's *Go to All* (`Ctrl+,` / `Ctrl+T`) to jump straight to the line of code that produced that profiler entry.

## StartOnRowWhere and `From / AfterRow / AfterRow descending`

`StartOnRowWhere` decides which row a UIController parks on at startup. The runtime issues **one query per ORDER BY column, in each direction**, to find the row plus the rows immediately before and after it (so paging up/down works). With a 4-column `OrderBy` and a `StartOnRowWhere` of `Between(0, 9999)`, that is up to 9 SELECTs **before the user has moved**.

If the profiler shows a `Rows Provider` group with `From`, `AfterRow`, `AfterRow descending` entries, that came from `StartOnRowWhere`. Remove the static one and use `DynamicFilter` to add conditions only when they apply:

```csharp
using Firefly.Box.Data.Advanced;

void InitializeDataView()
{
    From = Order_Details;

    StartOnRowWhere.Add(new DynamicFilter(fc =>
    {
        if (pOrderID != 0)
            fc.Add(Order_Details.OrderID.IsEqualTo(pOrderID));
        if (ProdID != 0)
            fc.Add(Order_Details.ProductID.IsEqualTo(ProdID));
    }));

    OrderBy.Add(Order_Details.OrderID);
}
```

The older `CndRange` / `CndRangeBetween` form still works but `DynamicFilter` reads more naturally and is less error-prone for multi-condition cases.

## UIController main-table cache (`Form Cached`)

Distinct from relation cache. When `Cached = true` on the form entity (the entity passed to `From` of a UIController), the grid fetches **40 rows per roundtrip** instead of one at a time, and scrolling within the cached window does not re-fetch.

When `Cached = false`, every park re-issues the SELECT for that row. Some legacy apps **count on this** — real-world Magic code uses an inner controller to update the parked row, then simulates an arrow-key keystroke knowing the next park will reload from the DB. If you see "child controller updates parent's parked row" plus `Cached = false` on the form, the flag is load-bearing — do not flip it.

Default: keep `Cached = true` on forms, turn off only for legacy refresh-on-park behavior.

## SQL Server first-row optimization gotcha

A UIController issues SELECTs with hints asking SQL Server to return the first few rows quickly (the user usually wants only what fits on screen). For some complex predicates or views this confuses the optimizer — code is slow but the same SQL runs instantly in SSMS.

For entities deriving from `SQLEntity`:

```csharp
From = Orders;
Orders.Cursor.DisableFirstRowOptimization = true;
```

Try this when "the SQL is fast in SSMS but slow in the app." Reported: a 5-second screen reduced to instant. Related: `Cursor.UseStaticCursorAsFallbackCursor` helps with complex grouped views. No general rule — treat both as targeted, case-by-case fixes.

## Bulk delete

Iterating to delete is slow — each row is a SELECT, a Lock, an after-row, a DELETE. Use `Entity.Delete(filter)`:

```csharp
var od = new Models.Order_Details();
od.Delete(od.OrderID.IsGreaterOrEqualTo(20000));
```

Emits one `DELETE FROM [Order Details] WHERE OrderID >= 20000`. Reported: a 3 s, 12,936-row delete loop reduced to 30 ms.

Same pattern: `Insert`, `InsertIfNotFound`, `Update`, `Min`, `Max`, `Count` — all static-style methods on `Entity` that take a filter. Prefer them for bulk effects or aggregates.

## Common gotchas, summarized

- **Locking inherited from Magic** — most BusinessProcess-from-Btrieve do not need it. Default on, fix is two lines.
- **`AutoCreateTable = true` adds a `Table Exists` query per controller execution** — turn off for known tables.
- **`ReevaluateControlExpressionsOnRelevantValueChangeOnly` defaults off** to mimic Magic — turn it on for forms with non-trivial expressions, but expressions on `Time`/`GetParam`/no-column will then never re-fire.
- **Joining everything is wrong** — joins multiply when the relation is one-to-many; on tiny lookup tables they are wasteful where cache is free.
- **Inner joins drop rows where the relation finds nothing** — migrated `Find` is `OuterJoin` semantically, not `Join`.
- **`Cached = true` does not cache empty or non-unique results by default** — set the flags or use a `CacheAll` helper.
- **Cache scope is one execution of one controller** — for cross-call caching use `KeepCacheAliveAfterExit` + parent `Entities.Add`, or `InMemory = Shared`.
- **Btrieve has no `OuterJoin` and no inner-select-helper** — wrap SQL-only paths in `if (BtrieveMigration.UseBtrieve)` else-branches; centralize via `SQLHelper`.
- **A local column with `BindValue(realColumn)` plus a `Find` relation = often an N+1.** Replace the relation; the local column becomes the destination.
- **`StartOnRowWhere` between 0 and a large number** generates one query per `OrderBy` column in each direction. Use `DynamicFilter`.
- **`DBDebug`/`DBNoParam` are dev-only** — never ship them on.
- **`OrderBy.Reversed = true` before `TurnToGetValue`** is required to get `TOP 1` of the latest, not the earliest. Easy to forget.
- **Bulk delete via `Entity.Delete(filter)`** beats iteration by orders of magnitude.

## Cross-references

- `entities-and-data.md` — the entity properties (`Cached`, `CacheEmptyResults`, `InMemory`, `AutoCreateTable`, `AllowRowLocking`) configured here in detail.
- `businessprocess.md` — the iteration shape (`From`, `Relations`, `OnLeaveRow`) that most of these tunings apply to.
- `cached-and-keepviewvisible.md` — the cross-call cache scope mechanism (`Cached<>()` + `KeepCacheAliveAfterExit` + parent `Entities.Add`).
- `bindvalue-and-recompute.md` — `BindValue` semantics and the form-level `ReevaluateControlExpressionsOnRelevantValueChangeOnly` flag.
