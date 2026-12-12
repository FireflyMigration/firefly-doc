# Cookbook

## When to read this

Read this when a developer asks "how do I..." about a focused task on migrated code: a one-off operation, a small UI tweak, an environment/config concern, or a code pattern that exists as a named recipe rather than a deep concept. Each section here is a short recipe — a description plus the minimal code from the source — pointing you at the right method, property, or workflow. Recipes are organised roughly by area: data and filtering, copy/duplicate, customer-specific code, printing, UI/views, environment, and a few miscellaneous tips. For deeper background on the underlying machinery (entities, business processes, reports, UI controllers, etc.) cross-read the matching subject reference.

## Table of contents

- [SaveRowAndDo](#saverowanddo) - save then run a follow-up action
- [ReadAllRows and ReadSelectedRows](#readallrows-and-readselectedrows) - iterate the current data view
- [IsDifferentFrom](#isdifferentfrom) - the "not equal" filter operator
- [BindValueToColumnChange](#bindvaluetocolumnchange) - control the recompute path explicitly
- [Working with lists](#working-with-lists) - drive a BusinessProcess from a `List<T>`
- [Adding a global filter to an Entity](#adding-a-global-filter-to-an-entity) - apply a filter everywhere the entity is used
- [Adding a View to a Nested Class](#adding-a-view-to-a-nested-class) - attach a second view to an inner controller
- [Advanced printing techniques](#advanced-printing-techniques) - reusable headers, sections, custom PrinterWriter
- [Printing the total page count on every page](#printing-the-total-page-count-on-every-page) - `TotalPagesPlaceholderToken`
- [Send report as email attachment](#send-report-as-email-attachment) - using the Firefly print preview
- [Changing Btrieve table definitions](#changing-btrieve-table-definitions) - automatic and code-driven conversion
- [Creating DDF files](#creating-ddf-files) - generate Btrieve DDFs from the Entity Browser
- [Moving from Oracle to SQL basics](#moving-from-oracle-to-sql-basics) - the typical pitfalls
- [Adding a new database to the application](#adding-a-new-database-to-the-application) - `DataSources.cs` and the INI
- [Defining a calculated entity column](#defining-a-calculated-entity-column) - SQL expression as a column
- [Saving data to a file from code](#saving-data-to-a-file-from-code) - `SerializeEntity` / `DeserializeEntity`
- [Export to DataTable](#export-to-datatable) - drop migrated data into any .NET grid
- [Copying controllers - alternatives](#copying-controllers-alternatives) - why DRY matters first
- [Copying a basic controller](#copying-a-basic-controller) - rename the class and constructor
- [Copying a controller with a View](#copying-a-controller-with-a-view) - rename view + designer + fix references
- [Copying a controller with inner controllers and views](#copying-a-controller-with-inner-controllers-and-views) - all of the above plus parent references
- [Creating different code for different clients](#creating-different-code-for-different-clients) - per-customer exe project
- [Customer-specific implementation of a controller](#customer-specific-implementation-of-a-controller) - register with `AbstractFactory`
- [Customer-specific implementation of smaller bits of code](#customer-specific-implementation-of-smaller-bits-of-code) - swap out a strategy instance
- [Enabling the developer tools based on application logic](#enabling-the-developer-tools-based-on-application-logic) - guard the `Developer Tools` menu
- [Show expand button](#show-expand-button) - F5 zoom indicator on a TextBox
- [Resolve missing namespaces in code samples](#resolve-missing-namespaces-in-code-samples) - StackOverflow snippet doesn't compile
- [The migrated solution file strategy](#the-migrated-solution-file-strategy) - reference-to-dlls and `BuildDebug.bat`
- [Getting the updated migrated code](#getting-the-updated-migrated-code) - upgrade ENV and Firefly.Box
- [The migrated code has changes](#the-migrated-code-has-changes) - merge a re-migration into your code
- [Reporting an issue after the final migration](#reporting-an-issue-after-the-final-migration) - reproduce-with-fresh-migration first
- [Using a resource file instead of images on drive](#using-a-resource-file-instead-of-images-on-drive) - embed images
- [Using values from ini in the Visual Studio Designer](#using-values-from-ini-in-the-visual-studio-designer) - resolve `%logical%` paths at design time
- [Toolbox and controls in migrated code](#toolbox-and-controls-in-migrated-code) - cleaning up the VS toolbox
- [Tabbing into buttons](#tabbing-into-buttons) - `AllowFocusWithoutBoundColumn`
- [Controlling the tab order](#controlling-the-tab-order) - `TabOrderMode` Auto/Manual
- [Changing the way a tab control or any control paints](#changing-the-way-a-tab-control-or-any-control-paints) - custom painting
- [How to move menu entries between menus](#how-to-move-menu-entries-between-menus) - VS edit cut/paste in the menu designer
- [Using WPF Menu](#using-wpf-menu) - `Firefly.Wpf.MenuDemo`
- [Enrich WinForms with HTML and CSS](#enrich-winforms-with-html-and-css) - embed an HTML dashboard
- [Enable Facelift and Pivot](#enable-facelift-and-pivot) - turn on the modern look across the app
- [Adjust grid enhancements to your needs](#adjust-grid-enhancements-to-your-needs) - tweak EnhancedGridFeatures
- [Improving the user ability to select columns](#improving-the-user-ability-to-select-columns) - persist user column choice
- [Adding custom column filters](#adding-custom-column-filters) - per-column quick-filter menu items
- [Loading data into a DevExpress Data Grid (or any grid)](#loading-data-into-a-devexpress-data-grid-or-any-grid) - bridge to non-Firefly grids
- [Integrating DevExpress PivotGrid](#integrating-devexpress-pivotgrid) - pivot on top of migrated data
- [Integrating DevExpress Scheduler](#integrating-devexpress-scheduler) - scheduler control on top of an entity
- [Class columns in column wizard](#class-columns-in-column-wizard) - `[ContainsData]`
- [Using non-migrated controls - Part 1](#using-non-migrated-controls---part-1) - one-off third-party control
- [Creating a user control based on a non-migrated control](#creating-a-user-control-based-on-a-non-migrated-control) - reusable wrapper around a `System.Windows.Forms` control
- [Use Class Columns in Column Wizard - control type per column](#use-class-columns-in-column-wizard---control-type-per-column) - `ControlTypeOnGrid`
- [How to adjust the column wizard to use my own controls](#how-to-adjust-the-column-wizard-to-use-my-own-controls) - `AfterWizardAddedControl`
- [Use type as ComboBox with data from a table](#use-type-as-combobox-with-data-from-a-table) - `ICanConfigureCombo`
- [Take control over ColumnsWizard](#take-control-over-columnswizard) - per-form wizard customisation
- [Automatic Views overview](#automatic-views-overview) - alternatives to designing every form
- [Using GridView and FormView to create automatic views](#using-gridview-and-formview-to-create-automatic-views) - `ENV.UI.GridView` / `FormView`
- [Stop designing forms](#stop-designing-forms) - dynamic screens built from code
- [Creating reusable Views and Controllers](#creating-reusable-views-and-controllers) - reuse across many entities
- [Understanding the Scaling code sample](#understanding-the-scaling-code-sample) - automatic screen scaling
- [99-Screens (we love screens)](#99-screens-we-love-screens) - Firefly's monitor-rich workstations
- [FormBuilder utility](#formbuilder-utility) - smallest one-screen form
- [Adding an action to a generic view](#adding-an-action-to-a-generic-view) - inject buttons into a reusable view

## SaveRowAndDo

`SaveRowAndDo()` saves the current row to the database and *then* runs the action you pass it. If the save fails, the action does not run — so it replaces the Magic pattern of using a "Manager program" to commit data before continuing. The sequence is: `OnLeaveRow` -> `OnSavingRow` -> save -> action -> `OnEnterRow` (data is reloaded).

```csharp
void MyMethod()
{
    SaveRowAndDo(o => PrintDoc());
}
```

## ReadAllRows and ReadSelectedRows

`ReadAllRows` (on the controller) iterates every row currently in the data view, respecting `Where`, calculated filters, and related-table filters. `ReadSelectedRows` (on the grid) iterates only what the user multi-selected. Both accept an `Action`, so you typically pass a closure that aggregates.

```csharp
// On the controller:
Number sum = 0;
ReadAllRows(() => sum += orders.Freight);

// On the grid control inside the view:
grid1.ReadSelectedRows(() => sum += _controller.orders.Freight);
```

## IsDifferentFrom

The `IsDifferentFrom` method on a column is the "not equal" filter operator — a useful counterpart to `IsEqualTo` / `IsGreaterThan`. Combine multiple `IsDifferentFrom` calls with `.And(...)` to exclude several values.

```csharp
Where.Add(Flights.DestinationCity.IsDifferentFrom("London"));
// Exclude two:
Where.Add(Flights.DestinationCity.IsDifferentFrom("London")
    .And(Flights.DestinationCity.IsDifferentFrom("Tel-Aviv")));
```

## BindValueToColumnChange

A normal `BindValue` infers the recompute path automatically based on column position. `BindValueToColumnChange` lets you specify, via its second parameter, exactly which columns trigger the recompute, regardless of where they sit on the form. There is no Magic equivalent — use it when the auto-inferred recompute path is wrong or insufficient.

## Working with lists

Drive a `BusinessProcessBase` from an in-memory `List<T>` instead of an entity: hold a `List<T>.Enumerator` on the controller, prime it in `Run()`, use `enumerator.Current` in `Relations`, advance it (and `Exit()`) in `OnLeaveRow`.

```csharp
public class DemoWorkWithListBP : BusinessProcessBase
{
    public readonly Models.Products Products = new Models.Products();
    List<StockInfo>.Enumerator enumerator;
    public DemoWorkWithListBP()
    {
        Relations.Add(Products,
            Products.ProductID.IsEqualTo(() => enumerator.Current.ProductID));
    }
    protected override void OnLeaveRow()
    {
        if (!enumerator.MoveNext()) Exit();
    }
    public void Run()
    {
        enumerator = StockInfo.CreateTestData().GetEnumerator();
        if (!enumerator.MoveNext()) return;
        Execute();
    }
}
```

## Adding a global filter to an Entity

Override `GetGlobalFilter()` on an entity to return a filter the framework auto-applies *every* time the entity is queried — no need to repeat it in each controller. Useful for tenant/city restrictions. The migrated `Entity.cs` and `SqlClient.cs` need a small `DecorateWhere` helper so the filter joins selects, joins, and `CountRows` correctly. For master/detail restrictions (e.g. only `Order_Details` whose `Orders.ShipCity` is "London") use a sub-select with the `{0}` / `{1}` placeholder syntax so aliases resolve correctly.

```csharp
// Base:
protected virtual FilterBase GetGlobalFilter() => null;

// Specific entity:
protected override FilterBase GetGlobalFilter()
{
    return City.IsEqualTo("London");
}
```

## Adding a View to a Nested Class

Video-only recipe (`RNMBHlCBdLM`). The mechanics: a `UIController` already has a designer-generated view; to give the same controller a second view (e.g. a "detail" form alongside the grid), add another `partial class` view that takes the controller as its constructor parameter and follow the same designer-code pattern (`Controls.Add`, `_controller.Foo.Bar` data binding). Wire it from the controller using a different `View = () => new Views.MyDetailView(this);` path.

## Advanced printing techniques

Video-only recipe (`O635_tfAYzk`). Covers four extensions to the basic report shape: adding a layout to an existing controller; creating and reusing a page header across reports; subclassing `PrinterWriter` so the page header is configured once; and creating reusable layout sections that multiple report layouts can pull in. Pairs with `reports.md`.

## Printing the total page count on every page

Use `TotalPagesPlaceholderToken` on the `PrinterWriter`. Pick any token that won't appear in your data (the docs use `"!Total"`), then concatenate it into the value the layout prints. Firefly first renders the report into memory and then replaces the token with the real total — so it costs more memory and is best used on smaller or moderate reports.

```csharp
_ioPrint_Order = new ENV.Printing.PrinterWriter()
{
    Name = "Print - Order",
    PageHeader = _layout.Header,
    PrinterName = Northwind.Shared.Printing.Printers.Printer1.PrinterName,
    PrintPreview = true,
    TotalPagesPlaceholderToken = "!Total"
};

internal Text NumberOfPage() => _ioPrint_Order.Page + " of !Total";
```

## Send report as email attachment

Firefly's print preview screen has more options than the Magic preview: save as TIFF or PDF, send as email attachment (TIFF or PDF), and jump to a specific page. The zoom is also vector-quality (clean text at 500% vs. pixelated in Magic). No code change is required to get this — it is the default print preview chrome.

## Changing Btrieve table definitions

Two flavours: dev-time auto-converter, or running a stored conversion in code. Enable the auto-converter with `ENV.Utilities.TableDefinitionConverter.EnableBtrieveAutoConversion()` — the next time you open the table in the Entity Browser you are prompted to convert (a dated backup is made automatically). The Entity Browser then offers to copy a "code that did the conversion" snippet you can paste into a database-migration program so the conversion runs on every customer install. Get the Base64 strings via right-click `Copy Btrieve Definition as Base64 string`; decode with `FromBase64` if you need to inspect them.

```csharp
ENV.Utilities.TableDefinitionConverter.EnableBtrieveAutoConversion();

// Programmatic conversion:
var customers = new Northwind.Models.Customers();
ENV.Utilities.TableDefinitionConverter.Convert(
    newDef, oldDef, customers.DataProvider, @"nwfil001.dat");
```

## Creating DDF files

DDF (Data Definition Files) let Pervasive/Actian's SQL engine read your Btrieve tables. To produce them: right-click an entity (or multi-select several) in the Entity Browser (`Shift+F2`) and choose `Create DDF`. The files appear in the application working directory.

## Moving from Oracle to SQL basics

Video-only recipe (`UyAeEpyXnJo`). Walks through migrating an Oracle-backed application to SQL Server: creating the SQL database, isolation-level differences, and the most common sticking point — tables that relied on Oracle's `ROWID` (no direct equivalent in SQL Server, so you typically introduce a surrogate key or use a different strategy).

## Adding a new database to the application

Two files to touch: **`Models/DataSources.cs`** (Base project) — add a property returning a `DynamicSQLSupportingDataProvider` from `ConnectionManager.GetSQLDataProvider("name")`; Memory and XML providers have analogous shapes. **The INI file** (root project) — add an entry under `[MAGIC_DATABASES]` whose name matches the string passed to `GetSQLDataProvider`. `ConnectionManager` is populated from the INI at startup, so the two files are joined by that database-entry name.

## Defining a calculated entity column

You can declare a column whose value is a SQL expression (e.g. `FirstName + ' ' + LastName`) instead of a real column. This avoids creating a SQL view (which has to be maintained, recompiled, and is read-only). When the entity is also self-joined (e.g. `Employees` joined to `Employees` on `ReportsTo`), set the column's `Name` so the generated SQL knows which alias to use, and tweak the ENV builder to skip its default alias rule for that column — see the migrated `Employees` sample (video `MYvLYb0zVjk`).

## Saving data to a file from code

`u.SerializeEntity(entity)` dumps an entity's data as a byte array; `u.Blb2File(bytes, path)` writes it. The reverse pair is `u.File2Blb` / `u.DeserializeEntity`. Pass a filter to `SerializeEntity` to limit what is exported, and override `EntityName` first if the entity uses a table-name expression (e.g. `Orders_2024`). `System.IO.File.WriteAllBytes` / `ReadAllBytes` work as drop-in replacements for `Blb2File` / `File2Blb`.

```csharp
var o = new Models.Orders();
var dataBytes = u.SerializeEntity(o);                              // all rows
var dataBytes = u.SerializeEntity(o, o.ShipCountry.IsEqualTo("France")); // filtered
o.EntityName = "Orders_" + Date.Now.Year;                          // table expression
u.Blb2File(dataBytes, @"c:\temp\orders.data");

// Load:
var dataBytes = u.File2Blb(@"c:\temp\orders.data");
u.DeserializeEntity(o, dataBytes);
```

## Export to DataTable

`GridExports.ExportToDataTableBuilder` writes the controller's current data view into a `DataTable` you can hand to a `DataGridView`, a DevExpress grid, or any control that takes a DataTable as DataSource. Note `_uiController` is `internal` to `AbstractUIController` — change its visibility to `protected internal` if you want to call this from arbitrary controllers.

```csharp
internal void ExportToDataTable()
{
    var dtb = new DataTableBuilder();
    GridExports.ExportToDataTableBuilder(this._uiController, () =>
    {
        var f = new System.Windows.Forms.Form();
        var gv = new DataGridView { Dock = DockStyle.Fill, DataSource = dtb.Result };
        f.Controls.Add(gv);
        f.ShowDialog();
    }, dtb);
}
```

## Copying controllers - alternatives

Read this *before* duplicating a controller. Code duplication is technical debt — every later change has to be made twice and one of them will get missed. Magic-era reasons for copying (same view different data, same data different view, "backup before a big change", "it's too easy") all have better .NET answers: reusable views, inheritance, source control. Throwaway code and the "second time, then generalise" rule are fine; otherwise default to reuse.

## Copying a basic controller

Duplicate the class file, rename the class and the constructor. That's it.

```csharp
- class Totals : Northwind.BusinessProcessBase
+ class TotalsNew : Northwind.BusinessProcessBase
{
-   public Totals(ShowOrders parent) { ... }
+   public TotalsNew(ShowOrders parent) { ... }
}
```

## Copying a controller with a View

Add three more steps to the basic recipe: duplicate the view class (and its `.Designer.cs`), rename both `partial class` declarations, fix the controller-to-view reference in `OnLoad` and the view's `_controller` field type and constructor parameter type.

```csharp
// Controller -> View:
- View = () => new Views.ShowOrdersDetails(this);
+ View = () => new Views.ShowOrdersDetailsCopy(this);

// View -> Controller:
- ShowOrders.Details _controller;
+ ShowOrders.DetailsNew _controller;
- internal ShowOrdersDetailsCopy(ShowOrders.Details controller)
+ internal ShowOrdersDetailsCopy(ShowOrders.DetailsNew controller)
```

## Copying a controller with inner controllers and views

Same as above plus: for each inner controller, retype its `_parent` field and constructor parameter to the *new* outer class; and repeat the view-duplication for each inner view.

```csharp
internal class Details : Northwind.UIControllerBase
{
-   ShowOrders _parent;
+   ShowOrdersCopy _parent;
-   public Details(ShowOrders parent)
+   public Details(ShowOrdersCopy parent) { ... }
}
```

## Creating different code for different clients

For software houses with a shared product and per-customer variations: create a new WinForms exe project (e.g. `Northwind.AClient`) that references `ENV`, `Firefly.Box`, and the application's `Base`/`Shared` DLLs from the solution's `bin` folder. Delete the auto-generated `Form.cs` and `App.config`; change build output to `..\bin\`; replace `Main` so it just delegates to the original `Northwind.Program.Main(args)`. That new exe is the per-customer entry point.

```csharp
static void Main(string[] args)
{
    Northwind.Program.Main(args);
}
```

## Customer-specific implementation of a controller

Swap out a controller by registering an alternative against an interface with `ENV.AbstractFactory.AddFactory` in the customer exe's `Main`. The original controller exposes an interface (e.g. `IShowCustomers`); the customer-specific class implements it; the factory call ensures the new one is used whenever the framework requests that interface.

```csharp
ENV.AbstractFactory.AddFactory(
    typeof(Customers.IShowCustomers),
    typeof(NewShowCustomersScreenForOurGreatNewCustomer));
```

## Customer-specific implementation of smaller bits of code

For non-controller pieces (pricing, validation, formatting), use a static singleton strategy that shared code calls into, and replace the instance in the customer-specific `Main`.

```csharp
OrderStrategy.Instance = new NewCustomerOrderStrategy();
Northwind.Program.Main(args);
```

## Enabling the developer tools based on application logic

Video-only recipe (`aaBPc_zMo_0`). The `Developer Tools` menu (Entity Browser, run-arbitrary-program, etc.) is powerful and dangerous in users' hands. Hide or show it based on app logic — e.g. an authentication check or a config flag — by gating the menu's `Visible` property at startup so end users never see it but developers and support staff still can.

## Show expand button

A small TextBox property: `ShowExpandButton = true` paints a visible "expand" icon on the control to advertise that pressing F5 (or double-clicking) opens a zoom window. The button only appears if both the property is `true` and an `Expand` event is wired on the control. Clearer than the small "Zoom" text in the status bar.

## Resolve missing namespaces in code samples

When a copied snippet (often StackOverflow) doesn't compile: (1) **Missing using directive** — Visual Studio's `Ctrl+.` lightbulb offers it, and can also fix wrong casing. (2) **Missing assembly reference** — common with `System.Configuration`, `System.Web` etc.; ReSharper offers it, otherwise look the class up on MSDN to find the assembly. (3) **Missing third-party reference** — DevExpress, Newtonsoft.Json etc.; search for the class name to identify the package, then add it via NuGet or browse-and-reference.

## The migrated solution file strategy

Migrated apps use **reference-to-DLLs** (not reference-to-projects): every project compiles to a shared `bin` folder at the solution root, references point at those DLLs, build order lives in `build.xml`. This keeps Visual Studio fast on huge codebases. Day-to-day: after pulling, run `BuildDebug.bat` *outside* VS to build everything; inside VS only build the project(s) you're editing; periodically run `BuildDebug.bat` again to verify a full build. **Do not** click `Build Solution` inside VS — it builds in parallel and fails because VS doesn't know the order. The migration ships `<App>.sln` (standard, startup projects only) and `<App> full.sln` (everything, slow); build small custom solutions on top of the standard one.

## Getting the updated migrated code

To pick up a newer ENV/Firefly.Box without re-migrating the whole app: in `AutomaticMigration`, rename `Start.Done` -> `Start` to trigger a new migration; download the resulting .rar; extract it; copy the **ENV folder** and **Firefly.Box.dll** into your code folder; run `BuildDebug.bat`. Always test in a non-production branch first.

## The migrated code has changes

If the upgrade also changed migrated app code (not just ENV), copying the two artefacts is not enough — you have to merge. Migrate a *new* version, save as `[appname]_new`; migrate again forcing the *old* version (`Start.<version>`), save as `[appname]_old`; diff `_old` vs `_new` (Beyond Compare), merge only the *differences* into your code (ignore the ENV folder during the merge); then copy `ENV` + `Firefly.Box.dll` and run `BuildDebug.bat`.

## Reporting an issue after the final migration

Before opening a ticket, isolate whether the bug is in your changes or the framework: (1) reproduce against fresh-from-server migrated code — if it shows there, file it; (2) otherwise re-migrate using the **final-migration version** (`Start.<version>` — last 5 digits of the status bar). If reproducible there, the fix is in a newer ENV/Firefly — apply the "getting the updated migrated code" recipe. (3) Otherwise the bug is in *your* changes — use Beyond Compare against the original migrated output, or bisect via source control, to find the culprit.

## Using a resource file instead of images on drive

Set `ENV.Utilities.ImageLoader.ResourceManager` at startup; from then on every image lookup checks resources first (key = file name without extension, `-` replaced by `_`), and only falls back to disk if the resource isn't found. Lets you ship without loose image files.

```csharp
// In Program.cs:
ENV.Utilities.ImageLoader.ResourceManager = Northwind.Properties.Resources.ResourceManager;

// And in ENV/Utilities/ImageLoader.cs, before the file-system fallback:
if (ResourceManager != null)
{
    var key = Path.GetFileNameWithoutExtension(filePath).Replace("-", "_");
    if (ResourceManager.GetObject(key) is Bitmap bmp) return bmp;
}
```

## Using values from ini in the Visual Studio Designer

Video-only recipe (`-amoUTp_nvQ`). Hard-coded paths are bad practice; logical-name tokens like `%Images%logo.png` are good practice — but Visual Studio's designer doesn't know how to resolve them, so the form looks wrong at design time. The recipe shows how to wire `PathDecoder` early enough that the designer also resolves `%Images%` etc., letting you keep tokens in the designer-serialised properties.

## Toolbox and controls in migrated code

Video-only recipe (`TVYO6sN7zdo`). The Toolbox in a freshly opened migrated solution often has two extra "found through assembly scanning" sections at the top — these are Visual Studio mis-detecting controls across all referenced projects. Clean them up by configuring the Toolbox properly so only the controls you actually use appear, which makes the designer noticeably faster.

## Tabbing into buttons

Magic only allowed focus on buttons that had a column attached via `Data`. The migrated default matches that. The ENV `Button` exposes `AllowFocusWithoutBoundColumn` — set it to `true` and the button can be tabbed to even with no bound column.

## Controlling the tab order

Video-only recipe (`K67uoMFfCSU`). The `TabOrderMode` property on a form is `Auto` by default — the tab order follows visual layout. Set it to `Manual` and use each control's `TabIndex` to define an explicit order (handy when "required first field" needs to receive focus regardless of where it sits visually).

## Changing the way a tab control or any control paints

Video-only recipe (`dCKcGccajq8`). Custom painting (e.g. different colour per tab on a TabControl) requires changes inside Firefly itself — the recipe is to reference the Firefly project as a project reference temporarily so you can override its painting. Clone the relevant Firefly classes locally and tweak the `OnPaint` overload that controls the visual.

## How to move menu entries between menus

Video-only recipe (`LLKvqFwI96o`). In the menu designer in Visual Studio, regular `Edit` -> `Cut` and `Edit` -> `Paste` move whole entries (or several selected entries) between menus and submenus. Useful when restructuring a deep migrated menu — group items into "demo a / demo b / demo c" submenus by selecting and cutting them, then pasting under the new parent.

## Using WPF Menu

`Firefly.Wpf.MenuDemo` is a WPF replacement for the migrated WinForms menu — three menu levels (root / second / third), a background image and a logo. Wrap image paths in `PathDecoder.DecodePath("%Images%bg.jpg")` to use logical names. Items can be hard-coded or loaded from the database via `ForEachRow`. Pass an `Action` as the second parameter for clickable menus, `null` for grouping-only.

```csharp
Firefly.Wpf.MenuDemo.WpfMenu.Run(
    addRootMenu =>
    {
        addRootMenu("Show Orders", () => new ShowOrders().Run(), _ => { });

        var c = new Models.Customers();
        c.ForEachRow(() =>
        {
            addRootMenu(c.CompanyName.Value.Trim(), null,
                addSecondLevelMenu =>
                {
                    var o = new Models.Orders();
                    o.ForEachRow(o.CustomerID.IsEqualTo(c.CustomerID), () =>
                    {
                        var orderId = o.OrderID.Value; // capture: closure over live cursor
                        addSecondLevelMenu("Order: " + o.OrderID.ToString().Trim(),
                            () => new Print_Order().Run(orderId),
                            _ => { });
                    });
                });
        });
    },
    title: "the title",
    image: PathDecoder.DecodePath(@"%Images%backgroundImage.jpg"),
    logoImage: PathDecoder.DecodePath(@"%Images%logo-big.png"));
```

The `var orderId = o.OrderID.Value` capture is critical — without it every click prints the *last* order's id (closure over the live cursor).

## Enrich WinForms with HTML and CSS

Video-only recipe (`dWE-eN2ezHk`). External UI designers tend to produce mock-ups WinForms cannot natively render. The recipe is to embed an HTML/CSS dashboard as a panel inside the migrated form (using a WebView or similar) so the look-and-feel work happens in HTML/CSS while the WinForms application keeps owning the business logic. Useful for one-off dashboard or login screens that need to look modern.

## Enable Facelift and Pivot

Video-only recipe (`PgkC7v_WlUA`). Facelift is the ENV "modernise the migrated look" code sample; Pivot is the DevExpress pivot integration. Both ship as code samples, not turn-key features — copy them into your code and tweak. The video shows the one-line entry point that turns Facelift on for the whole application (vs. on a single screen) and the equivalent for Pivot.

## Adjust grid enhancements to your needs

Video-only recipe (`5K9VswAGj6c`, transcript missing). Walk-through of customising `EnhancedGridFeatures` — the migrated grid's column-filter, sort-and-find, and quick-filter bars — to match your application's needs.

## Improving the user ability to select columns

Video-only recipe (`WGEg7XCTyiM`). The migrated grid already lets users pick which columns to show and persists the choice; the recipe shows the ENV-side improvement that enforces "if a column is hidden by code, the user can't add it back." Useful for security-sensitive columns. The video walks through the ENV change so older versions can be patched.

## Adding custom column filters

`gridColumn.AddFilterOption(name, filter, defaultActive)` adds a quick-filter menu item to a grid column header — one-click toggle, and you can mark some as on by default. For older ENV versions the recipe also shows the changes needed in `GridColumn.cs` and `Grid.cs` (`ColumnHelper`) so the API exists.

```csharp
gclCity.AddFilterOption("London", _controller.Customers.City.IsEqualTo("London"), true);
gclCity.AddFilterOption("Berlin", _controller.Customers.City.IsEqualTo("Berlin"), false);
```

## Loading data into a DevExpress Data Grid (or any grid)

Video-only recipe (`G_olSXalRiY`). Bridge from migrated data to a non-Firefly grid (DevExpress, third-party). The pattern is to use the `ExportToDataTable` recipe to produce a `DataTable`, then assign it to the third-party grid's `DataSource`. The video shows the wiring end-to-end on Northwind.

## Integrating DevExpress PivotGrid

Video-only recipe (`lfOZgjkeCfI`). When you enable EnhancedGridFeatures, the migrated grid gets a "Pivot" option that opens a DevExpress PivotGrid populated from the current data view. The video shows the demo and walks through the moving parts — useful for ad-hoc reporting on top of an existing migrated screen.

## Integrating DevExpress Scheduler

Video-only recipe (`5r2_Rx_qDSw`). Build a scheduler view on top of an entity (e.g. orders shown as appointments by `ShipDate`). Click an appointment to open the migrated detail screen for that row; left panel filters by `ShipCity`. End-to-end demo is in the video.

## Class columns in column wizard

Add `[Firefly.Box.UI.Advanced.ContainsData]` to a regular C# class so the column wizard recognises it as a source of fields. Columns inside the class (e.g. `First`, `Last`) then appear in the wizard as if they were on the controller.

```csharp
[Firefly.Box.UI.Advanced.ContainsData]
public class MyClass
{
    readonly TextColumn First = new TextColumn("First");
    readonly TextColumn Last = new TextColumn("Last");
}
```

## Using non-migrated controls - Part 1

Video-only recipe (`-64J_qmH_g8`). Drop a third-party control (DevExpress, Telerik, plain WinForms) into a migrated screen for one-off use. Use `ControlExtender` to opt the control into Firefly's `BindVisible`, `BindEnabled`, `Enter`, `Leave`, `InputValidation` events even though the control wasn't designed for that. Best for sporadic usage; for repeated use see the next recipe.

## Creating a user control based on a non-migrated control

For controls used many times, wrap a `System.Windows.Forms` control in a Firefly-aware partial class implementing `IDataBoundControl`, with a `TextDataControlBinding` (or `ListControlBinding` for combo-style) so it participates in `Data`, `BindAllowFocus`, `BindVisible`, etc. The cookbook source has two ready-to-paste templates — a TextBox-based wrapper and a ComboBox-based wrapper — that are the right starting point. The ComboBox template additionally exposes `ListSource`, `ValueColumn`, `DisplayColumn`, `ListWhere`, `ListOrderBy`, `Values`, and `DisplayValues` like the migrated `ENV.UI.ComboBox`.

## Use Class Columns in Column Wizard - control type per column

Set `ControlTypeOnGrid` on a column (or in a type) so the column wizard drops a specific control type (e.g. `ComboBox`) when that column lands on a grid, instead of the default TextBox.

```csharp
public readonly NumberColumn SupplierID = new NumberColumn("SupplierID", "N10")
{
    ControlTypeOnGrid = typeof(Shared.Theme.Controls.ComboBox)
};
```

## How to adjust the column wizard to use my own controls

Video-only recipe (`2nQdUX6f-zA`). Customise the column wizard so it inserts your own user controls (the kind you built in the previous recipe) instead of stock Firefly ones. Plug into the form-level wizard hook so the choice of control depends on the column type or its attributes.

## Use type as ComboBox with data from a table

Have a column type drive its own combo population: define a custom type (e.g. `ProductID`), set `ControlType = typeof(ComboBox)`, and have it implement an `ICanConfigureCombo` interface that the form's ComboBox calls at `OnLoad` time. The type fills `ListSource`, `DisplayColumn`, `ValueColumn`.

```csharp
public class ProductID : NumberColumn, Shared.Theme.Controls.ICanConfigureCombo
{
    public ProductID() : base("ProductID", "N10")
    {
        ControlType = typeof(Shared.Theme.Controls.ComboBox);
    }
    public void Configure(ComboBox c)
    {
        var p = new Models.Products();
        c.ListSource = p;
        c.DisplayColumn = p.ProductName;
        c.ValueColumn = p.ProductID;
    }
}

// In Shared/Theme/Controls/ComboBox.cs:
public interface ICanConfigureCombo { void Configure(ComboBox c); }
protected override void OnLoad()
{
    if (Data?.Column is ICanConfigureCombo c) c.Configure(this);
    base.OnLoad();
}
```

## Take control over ColumnsWizard

Override `AfterWizardAddedControl` on the shared `Form` base so every form in the application can tweak controls the wizard added. Common uses: append `" :"` to every label, force a control type, set width by column metadata. Combine with `ICanConfigureCombo` to make types fully self-configuring.

```csharp
public override void AfterWizardAddedControl(
    Firefly.Box.UI.Label label,
    InputControlBase control,
    ColumnBase column)
{
    label.Text += " :";
    base.AfterWizardAddedControl(label, control, column);
}
```

To make a *local* column show as a combo, give it `ControlType = typeof(Shared.Theme.Controls.ComboBox)`.

## Automatic Views overview

Three approaches for skipping the form designer: **GridView/FormView** (out-of-the-box reusable views you parameterise with columns), **Stop Designing Forms** (a series of tutorials showing how to build a dynamic view from scratch), and **Creating Reusable Views and Controllers** (a video series that takes the same idea further). Pick GridView/FormView when you just want it to work; pick the deeper recipes when you need to customise the result.

## Using GridView and FormView to create automatic views

Replace `View = () => new Views.SomeView(this)` with `View = () => new ENV.UI.GridView(col1, col2, ...)` (or `FormView`). They auto-build labels, textboxes, comboboxes, and resize columns based on `FormatInfo.MaxLength`. Both expose `AddAction`, `AddCheckBox`, `AddCombo<T>(column, sourceEntity, valueColumn, displayColumn, ...)`. The full source for `ENV.UI.GridView` and `ENV.UI.FormView` is in the cookbook source — useful as a template if you want to build your own variant.

```csharp
View = () =>
{
    var result = new ENV.UI.GridView(Products.ProductID, Products.ProductName);
    var sup = new Models.Suppliers();
    result.AddCombo(Products.SupplierID, sup, sup.SupplierID, sup.CompanyName);
    result.AddCheckBox(Products.Discontinued);
    result.AddAction("Do Something", () => MessageBox.Show("Test"));
    return result;
};
```

## Stop designing forms

Nine-part tutorial that builds an `AddColumn(ColumnBase)` on a generic view, progressing from the designer-generated code shape to a fully reusable view: add one column from view code, parameterise it, loop through `entity.Columns`, size from `FormatInfo.MaxLength`, remove the typed controller reference, reuse from a second controller, add `AddAction(string, Action)` for buttons, finish by replacing it all with `ENV.UI.FormBuilder`. The core column adder ends up at:

```csharp
void AddColumn(ColumnBase colToAdd)
{
    var gc = new Shared.Theme.Controls.GridColumn { Text = colToAdd.Caption };
    var tb = new Shared.Theme.Controls.TextBox { Style = ControlStyle.Flat, Data = colToAdd };
    tb.ResizeToFit(Math.Min(25, Math.Max(5, colToAdd.FormatInfo.MaxLength)));
    gc.ResizeToFitContent();
    gc.Controls.Add(tb);
    grid1.Controls.Add(gc);
}
```

## Creating reusable Views and Controllers

Seven-part video series (`92dRt5rlI9k`, `_hat8jj1mmM`, `8nHZlL2RKlY`, `sRAxTHJHsbI`, `QNN8SYwkFn0`, `s0T43INZBzk`, `ROAHkNtGXUc`): (1) extract designer code into code-behind; (2) create several columns from code; (3) auto-resize by content; (4) detach the view and reuse across multiple controllers; (5) reuse controllers via inheritance; (6) override and call base for per-screen tweaks; (7) refactor view configuration up to the base class.

## Understanding the Scaling code sample

Activate from `Developer Tools` -> `Demo Scaling`. `ToggleScalingDemo` in ENV's `Form` calls `GetCurrentScreenSize` (opens a `FitToMdi=true` form to measure the user's screen) then `MatchScreenSize` (sets a `ScalingFactor` applied to every subsequent form). The "original developer screen" used in the ratio is auto-detected from the largest `Right`/`Bottom` of any opened form (`_maxRight` / `_maxBottom`, updated in `OnBeforeBinding`) — fine for a demo, but in production opening a wider screen mid-session changes the factor for following screens. Call `SetOriginalSize` (or `SetOriginalSizeTo800X600`) at startup to fix the baseline. You can also override `ScalingFactor` per screen before `OnBeforeBinding`. Note the size is *the MDI client area* (804x489 for a "800x600" baseline), not the raw screen resolution.

## 99-Screens (we love screens)

Three opinion posts on Firefly's love of multi-monitor setups: the original (2013) describing four-to-six-screen developer setups; the 2015 update with three vertical 29" panels per developer; and the 4K experiment using a 55" Samsung curved 4K TV (HDMI 2+ for 60Hz, 4:4:4 colour subsampling, curve not worth the cost). Not technical recipes — culture/context for working productively on a large migrated codebase.

## FormBuilder utility

`ENV.UI.FormBuilder` is the smallest one-screen form: pass a title, add columns (real or local), add named actions, call `Run()`. Useful for parameter-input dialogs and quick utilities.

```csharp
var firstName = new TextColumn("First Name", "30");
var lastName = new TextColumn("Last Name", "30");
var fb = new ENV.UI.FormBuilder("My Form Builder");
fb.AddColumn(firstName);
fb.AddColumn(lastName);
fb.AddAction("Show Full Name",
    () => MessageBox.Show(firstName.Trim() + " " + lastName.Trim()));
fb.Run();
```

## Adding an action to a generic view

Inside a reusable view, expose `AddAction(string caption, Action whatToDo)` that creates a button, hooks `Click` to the delegate, and positions it relative to the grid. Controllers can then inject behaviour without editing the view (`view.AddAction("Hello", () => MessageBox.Show("hello"))`).

```csharp
public void AddAction(string caption, Action whatToDo)
{
    var pb = new Shared.Theme.Controls.Button { Text = caption };
    pb.ResizeToFit(caption);
    pb.Click += (sender, e) => whatToDo();
    Controls.Add(pb);
    pb.Left = grid1.Right - pb.Width;
    pb.Top = grid1.Bottom + 10;
}
```
