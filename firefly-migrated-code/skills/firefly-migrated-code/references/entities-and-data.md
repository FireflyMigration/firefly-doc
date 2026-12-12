# Entities and Data Access

## When to read this

Read this when you need to understand or modify a class in the `Models` folder, when you are looking at a `new Customers()` / `new Orders()` instance and need to know what it is, when you want to add a column to a migrated table, when you need to run a SQL query the entity API does not express directly, or when something throws `ColumnNotAddedToColumnCollection`. This reference covers the data-side primitives: the `Entity` base class, columns and their types, indexes, primary keys, the connection wiring through `DataSources`, the `DynamicSQLEntity` for hand-written SQL, low-level `IDbCommand` access, iteration helpers like `ForEachRow`, and database-maintenance utilities. It pairs with `uicontroller-data` (which uses entities through `From` and `Relations`) and with `cookbook` (recipes for common queries).

## Magic Data Source -> .NET Entity class

In the original Magic uniPaaS application, every table was a "Data Source" (sometimes called a "Table") with a list of columns, indexes, and storage attributes. Firefly Migration turns each Data Source into one C# class that inherits from `ENV.Data.Entity`. The class lives under `<Project>Base/Models/` (for example, `tmp/Dotnet/NorthwindBase/Models/Customers.cs`). One Magic Data Source = one `.cs` file = one class. The class name is the migrated identifier of the Data Source; the doc comment retains the original Data Source number, e.g. `/// <summary>Customers(E#1)</summary>`.

You read or write database rows by instantiating that class and either handing the instance to a controller (`From = Customers;`) or driving it directly from code (`new BusinessProcess { From = Customers }.ForEachRow(...)`). Every entity instance is a thin handle: it knows its table name, its columns, its indexes, and its data provider. Multiple entity instances of the same class can coexist in one process; each has its own current-row state.

## Anatomy of an Entity class

`tmp/Dotnet/NorthwindBase/Models/Customers.cs` is a representative example:

```csharp
using Firefly.Box;
using ENV.Data;
namespace Northwind.Models
{
    /// <summary>Customers(E#1)</summary>
    public class Customers : Entity
    {
        #region Columns
        [PrimaryKey]
        public readonly Types.CustomerID CustomerID = new Types.CustomerID("CustomerID");
        public readonly TextColumn CompanyName = new TextColumn("CompanyName", "40");
        public readonly TextColumn ContactName = new TextColumn("ContactName", "30");
        // ...
        public readonly TextColumn Fax = new TextColumn("Fax", "24");
        #endregion
        #region Indexes
        /// <summary>PK_Customers (#1)</summary>
        public readonly Index SortByPK_Customers = new Index
            { Caption = "PK_Customers", Name = "PK_Customers", AutoCreate = true, Unique = true };
        public readonly Index SortByCity = new Index
            { Caption = "City", Name = "City", AutoCreate = true };
        // ...
        #endregion
        public Customers() : base("dbo.Customers", "Customers", Shared.DataSources.Northwind)
        {
            Cached = false;
            CustomerID.ClearExpandEvent();
            InitializeIndexes();
        }
        void InitializeIndexes()
        {
            SortByPK_Customers.Add(CustomerID);
            SortByCity.Add(City);
            // ...
        }
    }
}
```

Five things are happening:

1. **`public class Customers : Entity`** — every model class derives from `ENV.Data.Entity`.
2. **Columns region** — every database column is a `readonly` field. The order in the source matches the order the columns had in the Magic Data Source.
3. **Indexes region** — every Magic key becomes a `readonly Index` field. The doc comment carries the original key number.
4. **Constructor base call** — the three arguments are `(physicalName, caption, dataProvider)`. The physical name `"dbo.Customers"` is the actual name on the SQL server (schema-qualified). The caption `"Customers"` is the user-visible / debug name. `Shared.DataSources.Northwind` is the data provider — see "Data sources and connections" below.
5. **`InitializeIndexes()`** — each `Index` declares which columns it sorts by and in what order.

Fields are `readonly` for the same reason controller members are `readonly`: the columns and the indexes belong to this entity for its lifetime, and reassigning them would break the recompute graph and the columns collection.

## Columns and column types

Every column field is one of the column classes from `ENV.Data`:

| Class | Wraps | Constructor (typical) |
|-------|-------|------------------------|
| `TextColumn` | `Firefly.Box.Text` | `new TextColumn("Name", "length")` |
| `NumberColumn` | `Firefly.Box.Number` | `new NumberColumn("Name", "format")` |
| `BoolColumn` | `Firefly.Box.Bool` | `new BoolColumn("Name", "length")` |
| `DateColumn` | `Firefly.Box.Date` | `new DateColumn("Name")` |
| `TimeColumn` | `Firefly.Box.Time` | `new TimeColumn("Name")` |

The first constructor argument is the physical column name in the database. The second argument is the Magic-style format/picture string (`"40"` = 40 chars, `"N10"` = numeric, 10 digits, `"10.3"` = 10 digits with 3 decimals, `"5"` for a Bool length). Both are preserved verbatim from the Magic source — see the `datatypes` reference for what the picture string actually means at runtime.

Per-column properties are set in the initializer:

```csharp
public readonly NumberColumn EmployeeID =
    new NumberColumn("EmployeeID", "N10") { AllowNull = false, NullDisplayText = "", DbType = "INTEGER" };

public readonly Types.Date OrderDate = new Types.Date("OrderDate")
{
    Format = "##/##/####",
    NullDisplayText = "",
    DefaultValue = new Date(1901, 1, 1),
    Storage = new ENV.Data.Storage.DateTimeDateStorage()
};
```

Common properties seen in migrated code:

- `AllowNull` — whether the column can be null at runtime. Defaults to true.
- `DefaultValue` — initial value for new rows.
- `NullDisplayText` — what shows when the value is null.
- `DbType` — overrides the default mapping when generating DDL or matching an existing schema (`"NVARCHAR(40)"`, `"NCHAR(5)"`, `"INTEGER"`, `"MONEY"`, `"NTEXT"`).
- `DbDefault` — SQL-side default expression embedded in `CREATE TABLE` output.
- `DbReadOnly` — see "Identity and database-generated columns" below.
- `Storage` — see "Storage" below.

### Typed columns

Some columns reference a project-specific type from `Northwind.Types`, e.g. `Types.CustomerID`, `Types.OrderID`, `Types.Date`, `Types.Amount`. These are subclasses of the base column types (`tmp/Dotnet/NorthwindBase/Types/CustomerID.cs`):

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

These derive from a Magic "Model" — a reusable column definition. Anywhere the customer ID is used (entity columns, parameters, local controller columns), the same `Types.CustomerID` class is used so format, length, and the expand-on-zoom behavior stay consistent. When you add a new field of the same kind, prefer the typed class over re-deriving from `TextColumn` / `NumberColumn`.

### Primary key

The primary key is marked with the `[PrimaryKey]` attribute on the column field:

```csharp
[PrimaryKey]
public readonly Types.CustomerID CustomerID = new Types.CustomerID("CustomerID");
```

Composite keys mark every participating column:

```csharp
// tmp/Dotnet/NorthwindBase/Models/Order_Details.cs
[PrimaryKey]
public readonly Types.OrderID OrderID = new Types.OrderID("OrderID");
[PrimaryKey]
public readonly NumberColumn ProductID = new NumberColumn("ProductID", "N10");
```

Primary-key columns are *always* added to the `Columns` collection of any controller using the entity, even if the controller never lists them explicitly.

### Identity and database-generated columns

`[PrimaryKey(Identity = true)]` declares the column as an SQL Server identity (auto-incrementing); the application reads its value back after insert and never writes it:

```csharp
[PrimaryKey(Identity = true)]
public readonly NumberColumn SupplierID = new NumberColumn("SupplierID", "N10");
```

For columns that the database computes but that are not the primary key (computed columns, audit timestamps, expressions), set `DbReadOnly = true`. The runtime then includes the column only in `SELECT`, never in `INSERT` or `UPDATE`:

```csharp
public readonly TextColumn FullName = new TextColumn()
{
    Name = "FirstName || ' ' || LastName",
    DbReadOnly = true
};
```

## Indexes

Magic keys become `readonly Index` fields named `SortBy<KeyName>`:

```csharp
public readonly Index SortByPK_Customers = new Index
    { Caption = "PK_Customers", Name = "PK_Customers", AutoCreate = true, Unique = true };
public readonly Index SortByCompanyName = new Index
    { Caption = "CompanyName", Name = "CompanyName", AutoCreate = true };
```

Properties:

- `Name` — the physical index name on the database.
- `Caption` — the user-visible name (used in selection dialogs, `OrderBy` displays).
- `Unique` — true for primary keys and any other unique index. Used by relation caching (see `uicontroller-data` and `cookbook` for cache rules).
- `AutoCreate` — when `true`, the runtime can include the index in `CREATE INDEX` calls if the table is auto-created.

The `Add` calls inside `InitializeIndexes()` declare the segments and their order:

```csharp
SortByPK_Customers.Add(CustomerID);
SortByCustomerID.Add(CustomerID, OrderDate);   // composite, two segments
```

A controller picks an index either via `OrderBy = entity.SortByX` or implicitly when a relation specifies it.

## The constructor and its arguments

The `Entity` base constructor has two common overloads:

```csharp
public Entity(string entityName, string caption, IEntityDataProvider dataProvider);
public Entity(string entityName, IEntityDataProvider dataProvider);
```

`entityName` is the physical name (`"dbo.Customers"`, `"dbo.[Order Details]"` for names with spaces). `caption` is the friendly name. `dataProvider` is the connection — typically a static property on `Shared.DataSources` (see below).

Inside the constructor, migrated code commonly sets:

- `Cached = false;` — explicitly default; can be `true` for static reference tables. Caching applies to relation lookups (see `uicontroller-data`).
- `CustomerID.ClearExpandEvent();` — when the migrated code does not want the column's typed `Expand` (zoom) behavior to fire from this entity.
- `InitializeIndexes()` — wires up the `Index` segments.

## Data sources and connections

The `DataProvider` argument flows from `Shared.DataSources`. From `tmp/Dotnet/NorthwindBase/Shared/DataSources.cs`:

```csharp
using ENV.Data.DataProvider;
namespace Northwind.Shared
{
    public class DataSources
    {
        public static DynamicSQLSupportingDataProvider Northwind
        {
            get { return ConnectionManager.GetSQLDataProvider("Northwind"); }
        }
    }
}
```

Each property returns a `DynamicSQLSupportingDataProvider` (an SQL connection) by name. The names match entries in the original `[MAGIC_DATABASES]` section of the Magic INI file:

```
Northwind = 21, Northwind, , , (local)\SQLExpress, , , , NoMagicRecordLock, ...
```

Where `21` is the SQL database type code, `Northwind` is the catalog name, and `(local)\SQLExpress` is the server. The .NET application can keep using the INI definitions, but you can also register databases from code:

```csharp
using ENV.Data.DataProvider;
public static void Init(string[] args)
{
    ConnectionManager.Shared.AddMicrosoftSQLDatabase(
        "Northwind",                  // logical name used in DataSources
        "northwind",                  // catalog
        @"(local)\sqlexpress");       // server
}
```

`AddOracleDatabase` and `AddDatabase` exist for other DBMSes. The return type `DynamicSQLSupportingDataProvider` indicates an SQL backend (Memory and Btrieve providers exist but use different return types).

## The `Columns` collection — and `ColumnNotAddedToColumnCollection`

The columns *defined* on the entity class are not the same thing as the columns *added* to the collection of the controller using the entity. The collection determines which columns are loaded from the database and which participate in recompute. A column is added automatically when it is the primary key, when it is bound to a control on the View, or when it is added by `GetMandatoryColumns`. Every other column has to be added explicitly, either via `Columns.Add(...)` in the controller or by calling `AddAllColumns()`.

If a column is read at runtime that was never added to any controller collection, the runtime throws:

> Column EmployeeID(EmployeeID) from Entity Orders(dbo.Orders) was not added to any controller's ColumnCollection. Did you forget Columns.Add?

**Recommendation for new code:** call `AddAllColumns()` rather than listing columns by hand. The overhead is negligible for typical tables. Migrated controllers list columns one-by-one to preserve the original Magic select-list (which controlled which fields were fetched).

### `PopulateColumns` for wide tables

For entities with more than 50 columns, the migration generator overrides `PopulateColumns` and adds the columns explicitly:

```csharp
/// <summary>Manually attaches the columns to the entity. Used in tables with a lot of columns</summary>
protected override void PopulateColumns()
{
    Columns.Add(/* every column listed here */);
}
```

Normally the entity discovers its columns through reflection. For wide entities the reflection cost adds up, so the migration writes the call directly. **If you add a column to such an entity, you must add it to the `Columns.Add(...)` call as well**, or the column will not be recognized at runtime.

## Storage

A `Storage` is a column-level strategy that defines how the in-memory value maps to the on-disk representation. Common storages:

- `DateTimeDateStorage` — store a `Firefly.Box.Date` as a SQL `datetime`.
- `StringDateStorage` — store the same `Date` as `'YYYYMMDD'` text.
- `StringBoolStorage` — store a `Bool` as `'T'` / `'F'` text.

Set in the column initializer:

```csharp
public readonly Types.Date OrderDate = new Types.Date("OrderDate")
{
    Storage = new ENV.Data.Storage.DateTimeDateStorage()
};
```

Custom storages implement `IColumnStorageStrategy<T>` with `LoadFrom(IValueLoader)` and `SaveTo(T value, IValueSaver saver)`. A worked example for an encrypted text column lives at `20-Getting-Familiar-with-Migrated-Code/50-DataAccess/40-Storage-Explained/03-Creating-our-own-Encrypted-Storage/index.md`.

## Reading data — entity-driven queries

Once you have an `Entity` instance you can drive queries through `BusinessProcess` or use the convenience methods on the entity itself.

### `ForEachRow`

`ForEachRow` iterates rows and runs a callback. It accepts an optional filter and an optional sort:

```csharp
var p = new Models.Products();
p.ForEachRow(() =>
{
    p.UnitPrice.Value *= 2;
});
```

Inside the callback, the entity's columns hold the current row's values; assigning to them and letting the iteration move on writes the change back. Overloads:

```csharp
entity.ForEachRow(Action what);
entity.ForEachRow(FilterBase where, Action what);
entity.ForEachRow(FilterBase where, Sort orderBy, Action what);
```

### `Insert`

```csharp
var p = new Models.Products();
p.Insert(() =>
{
    p.ProductID.Value   = 1;
    p.ProductName.Value = "Default Product";
});
```

### Filters with `Where`

The filter argument to `ForEachRow`, `CountRows`, `Delete`, etc. is a `FilterBase`. Build them through column extension methods:

```csharp
var c = new Models.Customers();
c.ForEachRow(c.City.IsEqualTo("London"), () => Debug.WriteLine(c.CompanyName.Value));

// Composed
var orders = new Models.Orders();
orders.ForEachRow(
    orders.ShipCity.IsEqualTo("London").Or(orders.ShipCity.IsEqualTo("Madrid")),
    () => { /* ... */ });
```

Filter forms include `IsEqualTo`, `IsGreaterThan`, `Contains`, `In`, `Or`, raw-SQL `Where.Add("{0} = {1}", col, value)`, and in-memory lambdas `() => orders.ShipCity == "London"`. See `cookbook.md` for the full menu.

`ENV.Utilities.FilterHelper.ToSQLWhere(filter, false, entity)` converts a `FilterBase` to its SQL string representation — useful when building a clause that has to be embedded inside a custom subquery:

```csharp
static FilterBase IsNotInSelect(ColumnBase col, ColumnBase colInOtherTable, FilterBase filter)
{
    var where = new FilterCollection();
    var stringFilter = ENV.Utilities.FilterHelper.ToSQLWhere(filter, false, colInOtherTable.Entity);
    where.Add("{0} not in (select " + colInOtherTable.Name +
              " from " + colInOtherTable.Entity.EntityName +
              " where " + stringFilter + ")", col);
    return where;
}
```

## `DynamicSQLEntity` — running hand-written SQL

When the entity API does not express what you need (aggregates, vendor-specific SQL, stored procedures), use `ENV.Data.DynamicSQLEntity`. It looks like an entity from the controller's point of view but the row source is a SQL string you supply:

```csharp
public class DemoCustomSQL : UIControllerBase
{
    public readonly NumberColumn OrderId   = new NumberColumn("OrderId",   "6");
    public readonly TextColumn   ShipName  = new TextColumn  ("ShipName",  "50");
    public readonly TextColumn   ShipCity  = new TextColumn  ("ShipCity",  "50");

    DynamicSQLEntity dynamicSql;
    public DemoCustomSQL()
    {
        dynamicSql = new DynamicSQLEntity(Shared.DataSources.Northwind, @"
select orderid, shipName, shipcity
  from Orders");
        From = dynamicSql;
        dynamicSql.Columns.Add(OrderId, ShipName, ShipCity);
    }
}
```

Three things to notice:

1. The columns of a `DynamicSQLEntity` are declared on the controller (or anywhere convenient) as plain `NumberColumn` / `TextColumn` instances — not on a model class.
2. They are bound to the SQL output by **position** through `dynamicSql.Columns.Add(...)`. Order must match the SELECT list.
3. `From = dynamicSql;` plugs the dynamic entity into the controller exactly like a normal entity would be.

### Parameters

A magic-style positional parameter (`:1`, `:2`, ...) is bound through `AddParameter` with a lambda that returns the current value:

```csharp
dynamicSql = new DynamicSQLEntity(Shared.DataSources.Northwind, @"
select orderid, shipName, shipcity
  from Orders
 Where ShipCity = ':1'
   and orderid = :2");

dynamicSql.Columns.Add(OrderId, ShipName, ShipCity);
dynamicSql.AddParameter(() => "London"); //:1
dynamicSql.AddParameter(() => 10532);    //:2
```

The lambda is re-evaluated every time the SQL runs, so `() => SomeColumn.Value` works. The runtime substitutes the value into the string at execution time — **anything you put into the string goes to the database verbatim**, so do not interpolate untrusted user input. The result set lands in an in-memory table; loading a million rows means a million rows in memory. Migrated `DynamicSQLEntity` controllers are conventionally read-only — `Activity = ActivityType.Browse` and `AllowUpdate = false`.

### Stored procedures via `DynamicSQLEntity`

```csharp
var e = new DynamicSQLEntity(Shared.DataSources.Northwind, "exec sqlStoredProcedureDemo");
var orderId    = new NumberColumn();
var customerId = new TextColumn();
e.Columns.Add(orderId, customerId);
var bp = new BusinessProcess { From = e };
bp.ForEachRow(() => { Debug.WriteLine(orderId + ", " + customerId); });
```

## Direct database access — `IDbCommand`

For procedures with `OUT` parameters, bulk DDL, or anything beyond a SELECT, drop down to ADO.NET. The `DataProvider` exposes `CreateCommand()`, which returns an `IDbCommand`:

```csharp
using (var command = Shared.DataSources.Northwind.CreateCommand())
{
    command.CommandText = "select * from customers where city = @city";
    var p = command.CreateParameter();
    p.ParameterName = "@city";
    p.Value         = "Berlin";
    command.Parameters.Add(p);

    using (var reader = command.ExecuteReader())
    {
        while (reader.Read())
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                Debug.Write(reader[i]);
                Debug.Write(", ");
            }
            Debug.WriteLine("");
        }
    }
}
```

The connection used by `CreateCommand` is the same one the entities use, so the command participates in any open transaction.

### Stored procedure with an output parameter

```csharp
var input = new NumberColumn();
input.Value = 4;
using (var c = Shared.DataSources.Northwind.CreateCommand())
{
    c.CommandText = "Test";
    c.CommandType = System.Data.CommandType.StoredProcedure;

    var ret = c.CreateParameter();
    c.Parameters.Add(ret);
    ret.ParameterName = "@ret";
    ret.Direction     = System.Data.ParameterDirection.InputOutput;
    ret.DbType        = System.Data.DbType.Int32;
    // u.ToObject converts Firefly types (Number, Text, Date, ...) to plain CLR/DB types.
    ret.Value = u.ToObject(input);

    c.ExecuteNonQuery();
    // ret.Value now holds the OUT value.
}
```

`u.ToObject(...)` (where `u` is an `ENV.UserMethods` instance) is the bridge from migrated types like `Number` and `Text` to CLR primitives that ADO.NET parameters expect.

## Maintaining the database schema

### `AutoCreate`

If `AutoCreate = true` is set on an entity (and on its indexes), the runtime checks for the table before each access and creates it if missing. This was the Magic default. The check has a per-access cost, so for new code prefer explicit creation.

### `CreateTable`

```csharp
Shared.DataSources.Northwind.CreateTable(new Models.Orders());

// Or guarded:
var o = new Models.Orders();
if (!o.Exists())
    Shared.DataSources.Northwind.CreateTable(o);
```

### `EntityScriptGenerator`

```csharp
EntityScriptGenerator.AddColumn(new Models.Orders().Freight);    // ALTER TABLE add column
EntityScriptGenerator.AddColumnIfNotFound(new Models.Orders().Freight);
EntityScriptGenerator.AddIndex(/* ... */);
EntityScriptGenerator.AddIndexIfNotFound(/* ... */);
EntityScriptGenerator.VerifyEntityStructure(new Models.Orders()); // create or align table + columns + indexes
```

### Iterating every entity in the application

```csharp
foreach (var item in Application.Instance.AllEntities._entities)
{
    ENV.Data.Entity e = null;
    try { e = System.Activator.CreateInstance(item.Value) as ENV.Data.Entity; } catch { }
    if (e != null && e.DataProvider is DynamicSQLSupportingDataProvider)
        EntityScriptGenerator.VerifyEntityStructure(e);
}
```

### Versioned upgrades — `DatabaseUpgradeBase`

```csharp
class DatabaseUpgrade : DatabaseUpgradeBase
{
    public DatabaseUpgrade() : base(DataSources.Northwind) { }
    protected override void BuildSteps()
    {
        Step(1, () => DataSources.Northwind.CreateTable(new Models.Products()));
        Step(2, () =>
        {
            var p = new Models.Products();
            p.Insert(() => { p.ProductID.Value = 1; p.ProductName.Value = "Default Product"; });
        });
        Step(3, () =>
        {
            var p = new Models.Products();
            p.ForEachRow(() => p.UnitPrice.Value *= 2);
        });
    }
}

new DatabaseUpgrade().Run();
```

`DatabaseUpgrade` keeps a row in the database with the last successful step number and runs only the new steps on the next call. Each step needs a unique consecutive number; failing steps throw and are retried on the next run.

## `EntityName` and `ShouldDetermineNameAccordingToCallStack`

The entity's `EntityName` property normally returns the physical name passed to the base constructor, but a program can reassign it at runtime to point at a different table. By default Magic and the migrated code propagate the *outermost* `EntityName` set on a given class through the call stack — if a parent task already opened `Products`, a child task that sets `EntityName = "ProductsInStock"` is *ignored* and continues to read from `Products`. This default lives on every entity as `ShouldDetermineNameAccordingToCallStack = true`.

Set the property to `false` on the specific instance to honor the new name:

```csharp
var p = new Models.Products { ShouldDetermineNameAccordingToCallStack = false };
p.EntityName = "ProductsInStock";
```

To change the default for the whole application, override the property in the `ENV.Data.Entity` base class (caveat: this affects existing migrated logic that depended on the inherited table name).

## Common gotchas

- **Schema mismatch on first run.** A column declared on the entity but missing from the database produces an "Invalid Column Name" error. This is exactly why migrated code does *not* call `AddAllColumns` automatically — original applications sometimes had entity columns that did not correspond to physical columns. Either remove the column from the entity, add it to the database (`EntityScriptGenerator.AddColumnIfNotFound`), or stop adding it to the controller.
- **Forgetting `Columns.Add` for a new column on a wide entity.** If `PopulateColumns` is overridden, your column will silently be ignored unless you also list it inside that override.
- **DateTime cannot be null in .NET.** SQL `datetime` columns that allow null map awkwardly to a CLR `DateTime`. Use a `DateColumn` (or `DateTimeColumn` for combined date+time) with the right `Storage` rather than a raw `DateTime`. See `20-Getting-Familiar-with-Migrated-Code/50-DataAccess/60-Using-DateTime-columns-with-Null/index.md`.
- **`DynamicSQLEntity` parameter binding is string substitution.** Do not feed user input directly into the SQL string; build it with `AddParameter` lambdas (`:1`, `:2`, ...) only — and remember the values are still inlined into the statement, not sent as bound DB parameters. For real bound parameters use `IDbCommand` / `CreateCommand`.
- **`DynamicSQLEntity` is in-memory.** The full result set is materialized into a memory table. Mark such controllers `ReadOnly` and avoid using them for very large queries.
- **Entity name with spaces or schema qualifier.** Use brackets: `"dbo.[Order Details]"` (see `Order_Details.cs`).
- **`Cached = true` on the entity vs on the controller field.** Both work. On the entity it applies wherever the entity is used. On the controller field it applies to that one usage. Caching applies to **relation lookups** (and respects unique-index rules); see `uicontroller-data` for the full caching contract.
- **Identity columns must not be assigned in the application.** Mark them `[PrimaryKey(Identity = true)]`. The runtime then excludes them from inserts and reads back the database-generated value.
