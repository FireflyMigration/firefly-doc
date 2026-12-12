# Refactoring and Maintenance

## When to read this

Read this when you want to clean up migrated C# — when patterns from Magic uniPaaS feel verbose or repetitive and you want to know which ones are safe to rewrite in idiomatic .NET, which to leave alone, and what shape the rewrite should take. This reference covers the most common patterns you will hit while maintaining a Firefly-migrated solution: oversized inner classes that should be one-line `Entity` calls, parameter machinery (`NumberParameter`, `BindParameter`, `MarkParameterColumns`) that can collapse to a normal method signature, `CustomCommand`/`Handler` indirection that exists only because Magic had no plain method call, expressions that belong on a `Type` or `Entity` instead of a controller, and `_parent._parent._parent...` chains that signal a missing local. It also covers the maintenance surface you do not write but must operate: the `VersionUpdate` utility for stamping `AssemblyInfo.cs`, the `AppRunner` middleman that lets you replace a deployed exe while users are running it, adding a new project to the migrated solution, and a specific recompute fix you may need to backport. Pair it with `entities-and-data.md`, `methods-and-parameters.md`, `handlers-and-commands.md`, and `solution-structure.md` — each refactor here moves code into one of those areas.

## The most important guardrail: re-migration safety

Before a single refactor, internalize this: **the Witch migration engine can be re-run.** Customers who keep their Magic source as the system of record will re-migrate when Magic developers fix bugs there, and the next migration will overwrite the migrated code in place. Anything you change inside files the migrator owns will be lost.

Two practical rules follow:

1. **Refactor outward, not inward.** Move code *out* of migrated controllers into `Entity` classes, `Type` classes, `ENV`, or new helper projects. The migrated controller becomes a thinner shell that calls into your code. When the controller is regenerated, your code is untouched and the new shell can call it the same way.
2. **Keep ENV changes isolated.** When you must extend `ENV` (the per-application framework project), put the additions in a new folder named `my code/` and use `partial class` to extend migrated classes rather than editing them. The transcript for the validation series puts it bluntly: "make sure to think about how little change you can make in the ENV itself and how much you can put your change in your own folders. So later when you get a new version of ENV, it's going to be easy for you to implement."

If you cannot avoid editing migrated code, commit before and after, keep the diff tiny, and document it in a place the next migration round can find. Several articles in this cluster ship deliberate one-line edits to `Firefly.Box.dll` source or to the `SQLClient.cs` engine — those are upgrade-bridges, not refactors. Treat them the same way.

## H3-level map of the patterns

The "common migrated code patterns" series is organized around a shipper-maintenance and order-totals walkthrough. The patterns customers see most often, in roughly the order you should attack them:

1. Rename `Exp_4`, `Exp_5`, ... to names that say what the expression does.
2. Replace 30–44-line inner classes that just do `Delete`/`Insert`/`Update`/iterate with `Entity.Delete`, `Entity.Insert`, `Entity.Update`, `Entity.ForEachRow`, `Entity.Sum`, `Entity.GetValue`, `Entity.Contains`.
3. Replace `NumberParameter` + `BindParameter` + `MarkParameterColumns` ceremony with a normal `Number` (or other type) method parameter, and replace `CndRange` with a plain `if`.
4. Replace `CustomCommand` + `Handlers.Add(cmd).Invokes += ...` plumbing with a normal public method on the controller, called directly from the view's button click.
5. Replace `NotifyRowWasFoundTo(varColumn)` with `Relations[entity].RowFound` or `entity.Contains(...)`, and put the latter on a `Type` as `bool Exists()`.
6. Move expressions and validation off controllers and onto `Type`, `Entity`, or `ENV` — see "Refactoring recipes" below.
7. Replace `u.Str`/`u.DStr`/`u.Trim` chains with `ToString()` and C# 6 interpolated strings, with `~` as the trim format character.
8. Replace inner-controller-class plumbing for "is this row found / total quantity" with SQL inner-select columns when performance matters.

Sections below give the recipe for each.

## Common patterns and how to improve them

### Pattern 1 — `MarkParameterColumns` / `NumberParameter` / `BindParameter` / `CndRange`

**What you see (from `Northwind.Orders/Print_Order.cs`):**

```csharp
#region Parameters
readonly Types.OrderID pi_OrderID = new Types.OrderID { Caption = "pi.Order ID" };
#endregion

void InitializeDataView()
{
    From = Order_Details;
    Where.Add(CndRange(() => pi_OrderID != 0, Order_Details.OrderID.IsEqualTo(pi_OrderID)));
    OrderBy = Order_Details.SortByOrderID;
    Columns.Add(pi_OrderID);
    // ...
    Columns.Add(vOrderTotal);
    MarkParameterColumns(pi_OrderID);
}

public void Run(NumberParameter ppi_OrderID)
{
    BindParameter(pi_OrderID, ppi_OrderID);
    Execute();
}
```

**Why it looks like that.** Magic uniPaaS only had two ways to pass values to a task: a parameter (`NumberParameter`) bound to a virtual column (`pi_OrderID`) by `BindParameter`, and a parameter range. `MarkParameterColumns` exists only to make the virtual-column name be prefixed with `parameter` instead of `virtual` — useless in new code. `CndRange` was Magic's way of expressing "only filter when the parameter is non-zero".

**The refactor.** Drop the parameter column, move the `Where` to `Run`, take the value as a normal `Number`, and use a plain `if`:

```csharp
public void Run(Number ppi_OrderID)
{
    if (ppi_OrderID != 0)
        Where.Add(Order_Details.OrderID.IsEqualTo(ppi_OrderID));
    Execute();
}
```

You can sweep `MarkParameterColumns` from the entire solution with a regex Find-and-Replace on `^[ \t]*MarkParameterColumns\(.*` — the call has no behavior new code needs.

### Pattern 2 — Inner classes that wrap one CRUD operation

**What you see.** A `MaintainShippers` controller with three inner classes — `InsertShippers`, `UpdateShippers`, `DeleteShippers` — each ~30 lines, each declared as a `BusinessProcessBase` with its own `OnLoad`, `RowLocking`, `TransactionScope`, etc. The migrator generated them because in Magic the only way to insert/update/delete was a Subtask.

**The refactor.** Replace each inner class with two or three lines that use `Entity` methods. From the `IlTo-rQH4us` / `usn69wc8AhQ` walkthrough:

```csharp
// Replaces ~30-line DeleteShippers inner class:
var Shippers = new Models.Shippers();
Shippers.Delete(Shippers.ShipperID.IsEqualTo(ShipperID));

// Replaces ~30-line InsertShippers inner class:
var Shippers = new Models.Shippers();
Shippers.Insert(() =>
{
    Shippers.ShipperID.Value   = ShipperID;
    Shippers.CompanyName.Value = v_Name;
    Shippers.Phone.Value       = v_Phone;
});

// Replaces ~30-line UpdateShippers inner class:
var Shippers = new Models.Shippers();
Shippers.Update(Shippers.ShipperID.IsEqualTo(ShipperID), () =>
{
    Shippers.CompanyName.Value = v_Name;
    Shippers.Phone.Value       = v_Phone;
});
```

Underneath, `Entity.Delete` issues a single `DELETE` statement instead of selecting and deleting row-by-row, so the rewrite is also faster.

The `Entity` class has more than CRUD: `InsertIfNotFound`, `Contains`, `ForEachRow`, `CountRows`, `Sum`, `Max`, `Min`, `GetValue`, `Drop`, `Truncate`. Each replaces a Magic-style inner controller. Examples:

```csharp
public bool ShouldReorderStock()
{
    var products = new Models.Products();
    return products.Contains(products.UnitsInStock.IsLessOrEqualTo(products.ReorderLevel));
}

public void UpdatePricesBy10Percent()
{
    var products = new Models.Products();
    products.ForEachRow(() => products.UnitPrice.Value *= 1.1);
}

public long CountBeveragesProducts()
{
    var products = new Models.Products();
    return products.CountRows(products.CategoryID.IsEqualTo(1));
}
```

### Pattern 3 — `CustomCommand` + `Handlers.Add` for buttons

**What you see.**

```csharp
#region CustomCommands
internal readonly CustomCommand Print = new CustomCommand("Print");
#endregion

void InitializeHandlers()
{
    Handlers.Add(Print).Invokes += e =>
    {
        new Print_Order().Run(Orders.OrderID);
        e.Handled = true;
    };
}
```

…and on the view side:

```csharp
void btnPrint_Click(object sender, ButtonClickEventArgs e)
{
    e.Raise(_controller.Print);
}
```

**Why.** Magic could only call code from a button via a User Action (custom command). The migrator preserves that round-trip even when you do not need it.

**The refactor.** Make the controller method public. Call it directly:

```csharp
public void PrintTheOrders()
{
    new Print_Order().Run(Orders.OrderID);
}
```

```csharp
void btnPrint_Click(object sender, ButtonClickEventArgs e)
{
    _controller.PrintTheOrders();
}
```

Custom commands are still useful for things they were built for — keyboard shortcuts, multiple invocation points across views, `BindEnabled` expressions. For a single button calling a single method, drop the indirection.

### Pattern 4 — `NotifyRowWasFoundTo`

**What you see.** A relation declared just to discover whether a related row exists, with a virtual `Bool` column updated by `NotifyRowWasFoundTo`:

```csharp
Bool V_HasOrderDetails = new Bool();
// ...
Relations.Add(Order_Details, Order_Details.OrderID.IsEqualTo(Orders.OrderID),
              Order_Details.SortByPK_Order_Details);
Relations[Order_Details].NotifyRowWasFoundTo(V_HasOrderDetails);
```

**The refactor — option A (keep the relation):** ask the relation directly.

```csharp
if (Relations[Order_Details].RowFound) { /* ... */ }
```

The local `Bool`, its column registration, and `NotifyRowWasFoundTo` all go away.

**The refactor — option B (no relation needed):** `Entity.Contains`:

```csharp
if (new Models.Order_Details().Contains(o => o.OrderID.IsEqualTo(Orders.OrderID))) { /* ... */ }
```

**The refactor — option C (idiomatic):** put the existence check on the `Type` so every place that holds a `ShipperID` can ask `shipperId.Exists()`. From the `gf-lhlKxIuI` walkthrough:

```csharp
public class ShipperID : NumberColumn
{
    public ShipperID() : base("ShipperID", "5") { }

    Models.Shippers _s;
    public bool Exists()
    {
        if (_s == null) _s = new Models.Shippers();
        return _s.Contains(_s.ShipperID.IsEqualTo(this));
    }
}
```

### Pattern 5 — `u.Str`, `u.DStr`, `u.Trim` chains

Magic forced complicated string formatting; migrated code reflects that:

```csharp
Message.ShowWarning(
    "Name:" + u.Trim(FirstName) + " " + u.Trim(LastName) +
    " Born On " + u.DStr(BirthDate, "DD/MM/YYYY") +
    " Age "    + u.Trim(u.Str(Age, "3")));
```

The endpoint is C# 6 interpolated strings with format support, including the trim format character `~`:

```csharp
Message.ShowWarning(
    $"Name:{FirstName:~} {LastName:~} Born On {BirthDate} Age {Age:~}");
```

The `:~` syntax depends on the runtime supporting it. If your migration is older than December 2018, the `Add-Support-for-CSharp-6-String-Manipulation-Format-to-Older-Code.md` and `Add-Support-for-Telde-Format-Char-to-Trim.md` articles ship the exact source-code edits to `Firefly.Box.Advanced.DataTypeBase`, `Firefly.Box.Data.Advanced.ColumnBase`, `WizardOfOz.Witch.Types.TextFormat`, and `WizardOfOz.Witch.Types.NumericFormatClass` to add support. These are surgical additions (each ~5 lines) — keep them in a clearly named commit so you can re-apply if `Firefly.Box.dll` source is regenerated.

If you want repeated formatting in one place, override `ToString()` on the `Type`:

```csharp
public class Quantity : NumberColumn
{
    public Quantity() : base("Quantity", "10.5") { }
    public override string ToString() => this.ToString(this % 1 == 0 ? "10" : "10.5").Trim();
}
```

Then `"Qty: " + v_Qty` produces the formatted, trimmed text everywhere.

### Pattern 6 — 44-line `Totals` inner class

Migrated code calculates an order total with a `BusinessProcessBase` inner class iterating `Order_Details`. The full inner class (~44 lines) collapses to four lines using `BusinessProcess` directly:

```csharp
var od = new Models.Order_Details();
v_Total.Value = 0;
new BusinessProcess { From = od }
    .ForEachRow(od.OrderID.IsEqualTo(Orders.OrderID),
                () => v_Total.Value += od.UnitPrice * od.Quantity);
```

When the same total is needed in many controllers, move it onto the `OrderID` type so any `OrderID` instance can ask for its own total. From the `HEmtWVTmmGw` walkthrough:

```csharp
public class OrderID : NumberColumn
{
    public OrderID() : base("OrderID", "5") { }

    public Number GetTotal()
    {
        var total = new Number();
        var od = new Models.Order_Details();
        new BusinessProcess { From = od }
            .ForEachRow(od.OrderID.IsEqualTo(this),
                        () => total += od.UnitPrice * od.Quantity);
        return total;
    }
}
```

The original 44-line inner class becomes one line at the call site: `Orders.OrderID.GetTotal()`. See `businessprocess.md` for the lifecycle and event mapping.

### Pattern 7 — Inner Selects for "is this related row there?" / aggregates

When you have an outer browse with thousands of rows and a relation used only for a single derived value, the migrator's per-row relation generates one query per row (the famous `1 + N` problem; in the inner-select walkthrough the report issued ~1,660 queries). You can flatten it to one `SELECT` by changing the local virtual column's `Name` to a SQL fragment:

```csharp
Orders.Columns.Add(V_HasOrderDetails);
V_HasOrderDetails.Name = @"isnull((
    Select max(1)
    From dbo.[Order Details]
    Where OrderID = Orders.OrderID
), 0)";
```

The original `Relations.Add(Order_Details, ...)` and `NotifyRowWasFoundTo` go away. Same shape works for sums:

```csharp
TotalQuantity.Name = @"isnull((
    Select sum(Quantity)
    From dbo.[Order Details]
    Where OrderID = Orders.OrderID
), 0)";
```

Lift the column to the `Entity` itself when it's reusable, and **set `DbReadOnly = true`** so it's only in `SELECT` statements, not `INSERT`/`UPDATE`:

```csharp
public readonly NumberColumn TotalQuantity = new NumberColumn(@"isnull((
    Select sum(Quantity)
    From dbo.[Order Details]
    Where OrderID = Orders.OrderID
), 0)", "5C", "Total Quantity") { DbReadOnly = true };
```

Two extra rules when joins enter the picture:

- Prefix the SQL fragment with `=` to stop the SQL client from prepending the alias `A.` to the column name.
- Reference the parent table's alias (`A.OrderID`) instead of the original table name; with a join the engine renames `Orders` to `A`.

If your `SQLClient.cs` is older than April 2017, the `06-Removing hard coded names from the inner select sql.md` and `05-Inner Selects and Joins.md` articles include the exact ~10-line edits that teach the SQL client about the `=` prefix.

To avoid hard-coded names, build the SQL with C# 6 interpolation against entity metadata:

```csharp
var od = new Models.Order_Details();
V_HasOrderDetails.Name = $@"=isnull((
    Select max(1)
    From {od.EntityName}
    Where {od.OrderID.Name} = A.{Orders.OrderID.Name}
), 0)";
```

## Refactoring recipes (small, mechanical, low-risk)

Each recipe is small enough to commit on its own. Keep PRs small; the migrated code's regions and naming make many tools' "rename" easy if you do them one at a time.

### Recipe — Rename `Exp_4`, `Exp_5`, ... to meaningful names

`F2` (or `Ctrl+R, Ctrl+R`) on the method name. The migrated code splits expressions across the controller and the view's code-behind; Visual Studio rename will update both. Pick names that say what the expression decides — `IsInsertEnabled`, `IsUpdateOrDeleteEnabled`, `GetOrderColor`. This is the lowest-risk refactor in the cluster; do it whenever you touch a controller you do not already understand. Do *not* try to rename every expression in the codebase as a sweep.

### Recipe — Move an expression from a controller to a Type

Migrated code defines `internal Text Exp_4()` on the controller for things like "the day name of a date". The same code lives identically in three or four other controllers. Move it onto the `Type`:

```csharp
// Types/Date.cs
public class Date : DateColumn
{
    public Date() : base("Date") { DefaultValue = Firefly.Box.Date.Empty; }
    public Text GetDayOfWeek() => u.NDOW(u.DOW(this));
}
```

In the controller designer, the column will now show `+` next to it offering `GetDayOfWeek` directly. Delete the per-controller `Exp_*` methods.

### Recipe — Move a relation Where clause onto the Entity

The relation filter often contains two or three conditions repeated across controllers:

```csharp
Relations.Add(Company_Accounts,
    Company_Accounts.MasterId.IsEqualTo(MasterfileID).And(
    Company_Accounts.AccountId.IsEqualTo(AccountID)),
    Company_Accounts.SortByCompany_Accounts_By_Master_Acct);
```

Refactor in three steps: extract the filter to a private method in the controller, parameterize it, then move the method onto the `Entity` and make it public. End state:

```csharp
public class Company_Accounts : Entity
{
    public FilterBase CompanyFilter(Types.MasterfileId i_MasterfileID,
                                    Types.AccountId   i_AccountID)
        => this.MasterId.IsEqualTo(i_MasterfileID)
             .And(this.AccountId.IsEqualTo(i_AccountID));

    public Relation CompanyRelation(Types.MasterfileId i_MasterfileID,
                                    Types.AccountId   i_AccountID)
        => new Relation(this,
                        CompanyFilter(i_MasterfileID, i_AccountID),
                        SortByCompany_Accounts_By_Master_Acct);
}

// caller:
Relations.Add(Company_Accounts.CompanyRelation(i_MasterfileID, i_AccountID));
```

### Recipe — Get-the-description on a Type with `GetValue`

Use the `getv` snippet, or write it manually:

```csharp
public class CustomerID : TextColumn
{
    public CustomerID() : base("Customer ID", "5")
    {
        Expand += () => new ShowCustomers().Run(this);
    }

    Models.Customers _lookupEntity;
    public Text GetName()
    {
        if (_lookupEntity == null) _lookupEntity = new Models.Customers();
        return _lookupEntity.GetValue(_lookupEntity.CompanyName,
                                      _lookupEntity.CustomerID.IsEqualTo(this));
    }
}
```

Now any controller showing a `CustomerID` can drop its `Customers` model declaration, the `Relations.Add(Customers, ...)`, the `Columns.Add(Customers.CompanyName)` — usually 3–5 lines per controller — and just bind to `Orders.CustomerID.GetName()` in the designer.

When you need more than one column from the related table, move to a private nested DTO so a single round-trip fetches both:

```csharp
class ProductInfo { public Text Name; public Number Price; }

ProductInfo _info;
ProductInfo GetInfo()
{
    if (_info != null) return _info;
    if (products == null) products = new Models.Products();
    var r = products.GetValue(() => new ProductInfo {
                Name  = products.ProductName,
                Price = products.UnitPrice
            },
            products.ProductID.IsEqualTo(this));
    return _info = r ?? new ProductInfo { Name = "", Price = 0 };
}
public Text   GetProductName()  => GetInfo().Name;
public Number GetProductPrice() => GetInfo().Price;
```

If your `ENV.Data.Entity` is older than version 21719 it does not yet have the lambda-form `GetValue`. The `14-Types-I-want-more-out-of-it/index.md` article includes the full ~70-line `GetValue<T>` implementation to paste into your `ENV.Data.Entity` class.

### Recipe — Move validation onto the Entity

The simplest way is `Entity.OnSavingRow` (available since version 30725):

```csharp
public class Customers : Entity
{
    public readonly DateColumn LastChangeDate = new DateColumn();
    public readonly TimeColumn LastChangeTime = new TimeColumn();

    protected override void OnSavingRow(IEntityOnSavingRowEventArgs e)
    {
        LastChangeDate.Value = Date.Now;
        LastChangeTime.Value = Time.Now;
    }

    protected override ColumnBase[] GetMandatoryColumns()
        => new ColumnBase[] { LastChangeDate, LastChangeTime };
}
```

`OnSavingRow` runs after the controller's own `OnSavingRow` for inserts, updates, and deletes; `GetMandatoryColumns` makes sure the columns are always selected even if the controller did not list them.

For richer cases — validation that should run in some controllers but not others, or that should respond to `Activity` — the `J8eYQyEFMko` series builds an `ICanValidate` interface. The controller's `OnSavingRow` does:

```csharp
var v = From as ICanValidate;
if (v != null) v.ValidateInput(Activity);
```

Each entity that needs validation implements the interface; the controller does not change. To make this run in *every* controller in the application, mark `ENV.AbstractUIController` as `partial` (one-line edit to ENV) and add a partial-class file in a new `ENV/my code/` folder that overrides the saving-row pipeline once. The partial-class isolation is the re-migration safety story: when ENV is regenerated, your `my code/` folder is preserved, and the migrated `partial` keyword is the only thing that needs to come back.

### Recipe — Move an inner controller class to its own file

The migrator emits inner classes by default to mirror Magic's task hierarchy. When you need the inner class from somewhere else (or just want shorter files), move it to a separate `.cs`. Either:

- **Move the class but keep it dependent on the parent** — change `internal` to `public` (or use `[InternalsVisibleTo]`), accept the parent in the constructor, then in the caller mock the parent: instantiate it without running it, set the columns the inner class reads, instantiate the inner class with that parent, run it, read the result off the parent's columns. The "Calling a migrated inner class without calling its parent" series walks through this. Recap: two changes to migrated code (add `[InternalsVisibleTo]`, change `Totals` to internal/public) plus four lines at the call site.
- **Refactor away the parent dependency entirely** — make the inner class take what it needs as constructor parameters, return what it computes as method return values. Now any caller can use it. Be aware that the moment a `UIController` runs in a non-UI context (web request) it triggers the application's `ApplicationCore.OnStart` — that is fine for most apps but watch for code there that assumes a Windows Forms MainForm.

## Updating the code version (`VersionUpdate.exe`)

`VersionUpdate.exe` (downloadable from the `65-Updating-the-code-version/index.md` article) walks `AssemblyInfo.cs` files and rewrites the version. Two modes:

- No argument — increments the build (third) component:

  ```
  [assembly: AssemblyVersion("4.6.0.32096")]   →   [assembly: AssemblyVersion("4.6.1.32096")]
  ```

- `version=x.y.z.w` — sets the full version explicitly:

  ```
  VersionUpdate.exe version=1.2.3.4
  ```

Optional `path=...` argument points the tool at a different folder (defaults to the current directory):

```
VersionUpdate.exe path=d:\northwind\dotnet version=4.6.1.32099
```

The recommended workflow: run `VersionUpdate.exe` immediately before `buildRelease.bat`, commit the bumped `AssemblyInfo.cs` files. Because the version is embedded in the built dll and visible in Windows' file-properties tab, you can later trace any deployed binary back to its commit.

## Updating the application during runtime (`AppRunner.exe`)

The deployment problem: users run `Northwind.exe` from a server share, so the file is locked while anyone has it open. You cannot copy a new build over it.

`AppRunner.exe` (from `66-Updating-the-application-during-runtime/index.md`) is a tiny launcher that reads `AppRunner.Settings` next to itself and starts the real exe. It holds no lock on the real exe — only on itself, and only for as long as `AppRunner.exe` is running. The pattern:

1. Replace `Northwind.exe` (the shortcut on the user's desktop) with `AppRunner.exe`. `AppRunner.Settings` points at the current `bin\` path.
2. To deploy a new version, drop the new bin into a sibling folder (`bin2\`), then edit `AppRunner.Settings` to point at `bin2\`. Existing user sessions keep running the old `bin\`; next launch uses `bin2\`.
3. You can rename `AppRunner.exe` to anything — the settings file just needs to share the name (`Northwind.exe` + `Northwind.Settings`).

Settings keys:

- `ExeFile` — full path to the real exe (mandatory).
- `WorkingDir` — working directory for the launched process.
- `CommandLineArgs` — passed through to the exe (e.g. `/ini=c:\temp\My.ini`).

## Adding a new project to a migrated solution

When you want to write greenfield .NET code without touching the migrated projects, add a new class library project to the solution. The full walkthrough is in `Adding-a-new-project-to-a-migrated-solution/index.md`. Steps that matter:

1. Right-click solution → Add → New Project → **Class Library** (Windows Classic Desktop), name it `Northwind.ModuleName`.
2. Delete the auto-generated `Class.cs`.
3. Project settings — match the migrated app's .NET framework version exactly. Set the **Output path** to `..\bin\` for both Debug and Release.
4. Add the project to `msbuild.xml` so `BuildDebug.bat` and `BuildRelease.bat` pick it up. Insert it at the right `Step`:

   ```xml
   <Target Name="Step3" DependsOnTargets="Step2">
     <MSBuild Projects=".\Northwind.NewModule\Northwind.NewModule.csproj;
                        .\Northwind.Customers\Northwind.Customers.csproj;
                        .\Northwind.Products\Northwind.Products.csproj;
                        .\Northwind.Orders\Northwind.Orders.csproj;"
              BuildInParallel="true" StopOnFirstFailure="true"/>
   </Target>
   ```

5. References — `System.Windows.Forms`, `System.Drawing`, then from the bin folder: `ENV.dll`, `Firefly.Box.dll`, `NorthwindBase.dll` (and `Northwind.Share.dll` for larger migrations).
6. Reference the new project from wherever you need it. For cross-project controller calls without circular references, use the AbstractFactory pattern documented in the "Calling Controllers across project scopes" article on the docs site.

See `solution-structure.md` for what the existing projects do and where each layer sits.

## Important update: recompute fix for locking + relation

`Important-Updates-to-Migrated-Applications/Fix-Recompute-Issue-regarding-Locking-and-Relation/index.md` documents a real bug in `Firefly.Box.dll` versions before build 30124 (Feb 21, 2018). When the user cancels in response to a locked-row message (Esc/F2) and the program has a `Relation` to the locked table, the recompute engine can enter an unstable state.

**Resolution.** Update to `Firefly.Box.dll` build 30124 or later if you can. If you cannot upgrade, the article shows the two surgical edits to `Engine\ManyToOneRelation.cs` (the `Do()` method of `GetRowMonitoredAction` and the `GetRowFromProvider` of `dummyRow`) needed to apply the fix to your current source. Treat this as one of the "we ship a tiny patch to migrated source" items — commit it isolated, named clearly, so you remember to drop it the next time you upgrade `Firefly.Box.dll`.

## Anti-patterns and dangerous refactors

Things that look like cleanups but are not, or that work but break re-migration:

- **Renaming migrated regions or moving migrated code blocks.** The `#region Models`, `#region Parameters`, `#region CustomCommands`, `#region Streams` markers are how the migrator (and tooling that reads migrated code, including this skill) finds anchors. Rename a region and the next migration round may merge against the wrong anchor.
- **Editing inside `Models/`, `Types/`, `Views/`, `Printing/` controllers without keeping the diff small and named.** These directories belong to the migrator. The recipes in this reference all add to those classes; they do not modify or remove what's there. If you must remove a generated method, leave a comment noting the migration round it came from.
- **Replacing `Number` with `int`/`double`, `Text` with `string`, `Date` with `DateTime`** in migrated code. Firefly's types carry trim semantics, null semantics, and format/picture metadata that BCL types do not. The conversions silently lose information. Stay in `Number`/`Text`/`Date`/`Time`/`Bool` until you are at the seam between migrated code and a fresh project.
- **"Optimizing" by removing `Cached` flags or `ReadOnly` flags on entity instances** without checking how the controller uses them. `ReadOnly = true` on a model declaration tells the engine not to issue `UPDATE` for changes to that model's columns; removing it changes write semantics. Same for `DbReadOnly` on inner-select columns — without it, the column appears in `INSERT`/`UPDATE` statements and SQL Server returns syntax errors.
- **Moving `OnSavingRow` logic into `OnLoad` or constructors.** The save lifecycle is specific; the entity events (`OnSavingRow`, `OnSaveRowFailed`, `OnRowSaved`) fire at exact points relative to transactions and recompute. See `entities-and-data.md` for the order.
- **Bulk-replacing `u.Trim(...)` with `.Trim()`** without thinking about what the value is. `u.Trim(null)` returns `""`; `((Text)null).Trim()` throws. The C# 6 trim-format `:~` is null-safe; chained `.Trim()` is not. Convert `u.Trim` calls one at a time, or wrap them in your own helper.
- **Touching `ENV` in place when you could use `partial class`.** Every direct edit to migrated `ENV` files is a merge conflict the next time someone regenerates ENV. Always prefer a partial-class file under `ENV/my code/` or a new project that ENV references.

## Workflow for a "clean up this codebase" customer ask

When someone hands you a migrated solution and asks to make it more idiomatic, the order that consistently produces the smallest, safest PRs:

1. Run `BuildDebug.bat`. Get a clean build before changing anything.
2. Sweep `MarkParameterColumns(...)` calls with the regex find-and-replace; build again. (Cluster Pattern 1, partial.)
3. Pick a single controller. Rename `Exp_4`/`Exp_5` to meaningful names; commit. (Recipe.)
4. In that same controller, replace `CustomCommand`+`Handler` for buttons with public methods; commit.
5. Replace `NotifyRowWasFoundTo` with `Relations[X].RowFound` or `Type.Exists()`; commit.
6. Replace one `Insert`/`Update`/`Delete` inner class with `Entity.Insert`/`Update`/`Delete`; commit.
7. Move at least one expression to a `Type` or `Entity` (day-of-week onto `Date`, name lookup onto `CustomerID`, total onto `OrderID`); commit.
8. Stop. Ship a release with `VersionUpdate.exe` + `AppRunner.exe`. Get user feedback.

Loop. Each cycle the codebase gets smaller and the migrated patterns get rarer. Resist the urge to chase the same refactor through every controller in one PR — that is the PR most likely to introduce a behavior regression and the hardest to review against the original Magic source.
