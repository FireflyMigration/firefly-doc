# Solution Structure of Migrated Codebases

## When to read this

Read this when you're orienting yourself in a migrated codebase you haven't seen before, when a developer asks "where do I find X," when deciding which solution file to open, or when a controller in one project needs to call a controller in another project. It explains the project layout produced by Firefly Migration, the difference between the Standard and Full solution files, the reference graph between projects, and the abstract base class / abstract factory pattern used by codebases migrated up to 2016. It does not cover individual class internals — see other references for controller anatomy, data view, and event mapping.

## The two solution files

Every migrated solution folder ships with two `.sln` files:

- **Standard solution** — e.g. `Northwind.sln`. Contains only the startup project. You add other projects to it by hand as you need them.
- **Full solution** — e.g. `Northwind Full.sln`. Contains every migrated project in one big solution.

You add projects to the Standard solution with **right-click solution → Add → Existing Project**, then point at the project folder (e.g. `Northwind.Orders`) and pick the `.csproj` file.

### Why Standard is the daily driver

Visual Studio is a 32-bit application capped at roughly 2 GB of address space. Loading the Full solution of a real-world migrated app pushes VS toward that limit before you've done anything; every subsequent operation (Find Reference, IntelliSense, navigation) becomes slower because VS is already saturated.

A reference data point from a 57-project migrated solution:

- Standard solution: ~41 seconds to load, ~229 MB resident.
- Full solution: appears in under a minute but takes up to **7:37 minutes** for all background indexing to settle, ~1,441 MB resident.

The 16 GB of RAM on the dev machine is irrelevant — VS can't use it.

### When to use Full

Only when you genuinely need a cross-project operation:

- Solution-wide Find All References.
- Refactor / rename of something used everywhere.
- Bulk search that the Standard solution can't reach because the project isn't loaded.

For everything else — feature work, debugging, reading code — use Standard with only the projects you need.

### Multiple Standard solutions are encouraged

Treat `.sln` files as workspace preference files. Have several:

- One per module you actively work on.
- One per developer.
- A throwaway one for a specific bug.

They all reference the same `.csproj` files, so there's nothing to keep in sync.

## Project layout (the Northwind reference)

Northwind is the canonical small migrated sample. Real customer apps follow the same skeleton, just with more module projects.

```
<solution-root>/
  Northwind.sln              <- Standard solution (startup only)
  Northwind Full.sln         <- Full solution (every project)
  Firefly.Box.Dll            <- runtime DLL, shipped with migration
  lib/                       <- external dependencies (COM interop, third-party DLLs)
  bin/                       <- build output (all projects emit here)
  ENV/                       <- ENV project (cross-customer common code)
  NorthwindBase/             <- application-wide shared project
  NorthwindInterfaces/       <- abstract interfaces (2016-pattern apps only)
  Northwind/                 <- startup / entry point project
  Northwind.Customers/       <- module project (one per Magic component)
  Northwind.Orders/          <- module project
  Northwind.Products/        <- module project
```

A larger migrated app keeps the same five roles but multiplies the module projects. The 57-project example referenced in the training videos has one module project per Magic component plus the same `ENV`, base, interfaces, and entry-point projects.

## What lives in each project

### `ENV`

Common code shared across all customer migrations. Not customer-specific. Contains:

- User settings / INI reader.
- The `UserMethods` class with .NET equivalents of every Magic function that ever existed.
- Gateway code (SQL, Oracle, etc.).
- All external DLL references that came in via COM or otherwise.
- The base classes everything else inherits from: `UIControllerBase`, `BusinessProcessBase`, `FlowUIControllerBase`, `ApplicationControllerBase`, `ProgramCollection`, `ApplicationEntityCollection`.

Every project in the solution references `ENV`. You usually don't edit `ENV` — treat it as a vendor library.

### `<App>Base` (e.g. `NorthwindBase`)

The application-wide shared project. Everything that's common to every module of *this* application:

- **`Models/`** — one class per database table (`Customers.cs`, `Orders.cs`, `Products.cs`, etc.). These are the migrated data sources.
- **`Types/`** — typed parameter classes (`CustomerID.cs`, `OrderID.cs`, `Amount.cs`) used as method arguments and column types.
- **`Shared/`** — printing definitions, themes, colors, fonts, controls, anything UI-shared.
- **`Views/`** — shared view assets.
- **`Application.cs`**, **`UIControllerBase.cs`**, **`BusinessProcessBase.cs`**, **`FlowUIControllerBase.cs`** — the application-specific base classes that the module controllers inherit from.
- **Data source / connection definitions** — connection strings live in a `DataSources` class.
- **Rights, helps, application-specific magic-version flags** — anything global.

Every module project references `<App>Base`. `<App>Base` references only `ENV`.

### `<App>Interfaces` (e.g. `NorthwindInterfaces`) — 2016-pattern apps

Used by codebases migrated up to 2016 with the abstract-factory cross-project calling pattern. Holds the abstract definitions / interfaces of programs that are callable from outside their owning module. Organized by module:

```
NorthwindInterfaces/
  Customers/
    IShowCustomers.cs        <- public interface, signature only
  Orders/
  Products/
  AsyncHelperBase.cs
```

The interfaces are tiny (declaration of `Run` and parameter shape). The implementations live in the module project. See "Calling controllers across projects" below.

### `<App>` (entry-point project, e.g. `Northwind`)

Compiles to the `.exe`. Small. Contents:

- **`Program.cs`** — `Main`, INI init, sets global flags, calls `ApplicationCore.Run()`.
- **`ApplicationCore.cs`** — migrated version of the Magic *Main Program*. Inherits `ENV.Application`. Holds startup logic, MDI wiring, global error handling.
- **`ApplicationPrograms.cs`** — `ProgramCollection` listing every program with its number, name, public name (if any), and the type that implements it. This is the lookup table the runtime uses by program number.
- **`ApplicationEntities.cs`** — `ApplicationEntityCollection` listing every entity (table) with its number and name.
- **`Views/ApplicationMdi.cs`** — the MDI shell with all the menus.
- **`<App>.ini`** — runtime INI file.

Real example from `ApplicationPrograms.cs`:

```csharp
namespace Northwind
{
    class ApplicationPrograms : ENV.ProgramCollection
    {
        public ApplicationPrograms()
        {
            Add(3, "Show Customers", "", typeof(Customers.IShowCustomers));
            Add(4, "Show Products", "", typeof(Products.IShowProducts));
            Add(5, "Show Orders",   "", typeof(Orders.IShowOrders));
            Add(6, "Print - Order",  "", "Northwind.Orders.Print_Order");
            Add(7, "Print - Orders", "", "Northwind.Orders.Print_Orders");
        }
    }
}
```

Note the two registration styles: `typeof(IShowCustomers)` resolves through the abstract factory; the string forms (`"Northwind.Orders.Print_Order"`) name a concrete class directly.

### `<App>.<Module>` (module projects, e.g. `Northwind.Customers`)

One module project per Magic component (the `<App>U`, `<App>Tab`, `<App>Model`, `<App>Function` components in the original). Naming usually mirrors the original component names; in newer Northwind the dotted form `Northwind.Customers` is used, in older migrations the concatenated form (`CRSCustomers`, `CRSU`, `CRSTab`) is common.

A module project contains:

- **The migrated controllers** — one `.cs` file per program in that module. `ShowCustomers.cs`, `Print_Order.cs`, `Print_Orders.cs`.
- **`Views/`** — the WinForms `.cs` / `.Designer.cs` files for that program's screens.
- **`Printing/`** — print layouts, when present.

Each controller is a class inheriting `UIControllerBase` (interactive) or `BusinessProcessBase` (batch) from `<App>Base`. Subtasks become **inner classes** of the parent controller.

A module project references `ENV`, `<App>Base`, and (when present) `<App>Interfaces`. It does **not** reference other module projects.

## Reference graph

```
                  ┌──────────────┐
                  │     ENV      │   (referenced by everything)
                  └──────┬───────┘
                         │
                  ┌──────▼───────┐
                  │ <App>Base    │   (models, types, shared)
                  └──────┬───────┘
            ┌────────────┼────────────┬─────────────┐
            │            │            │             │
   ┌────────▼──────┐ ┌───▼────────┐ ┌─▼──────────┐  │
   │ <App>.Customers│ │ <App>.Orders│ │ <App>.Products│ │
   └────────┬──────┘ └────┬───────┘ └─┬──────────┘  │
            │             │           │              │
            └─────────────┴───────────┴──────────────┤
                                                     │
                                              ┌──────▼──────┐
                                              │   <App>     │  (entry point)
                                              └─────────────┘
```

- Module projects do not reference each other. A `Northwind.Customers` controller cannot directly `new` a class from `Northwind.Orders`.
- The startup `<App>` project references all module projects (so `ApplicationPrograms` can resolve every program).
- `<App>Base` is the only thing every module sees.
- `<App>Interfaces` (when present) is also referenced by module projects and the startup project, providing the cross-module surface area.

### What this means for visibility

From inside a module project, you only see public types in:

- The current module project.
- `<App>Base`.
- `<App>Interfaces` (if present).
- `ENV`.

You will *not* see another module's concrete controller class. That's deliberate.

## Calling controllers across projects (2016 pattern)

Applies to applications migrated up to 2016 that use the abstract-factory pattern. Newer migrations may use a different mechanism — confirm against your specific codebase.

The problem: `Northwind.Customers/ShowCustomers.cs` wants to invoke `Northwind.Orders/CustomerOrders`. Module projects don't reference each other, so `new CustomerOrders(...)` won't compile.

The solution has five moving parts, by convention:

1. **Implementation lives in the module project, suffixed `_Core`.** In `Northwind.Orders`, the class is `CustomerOrders_Core`. (Older docs and some code use the suffix `Core` without underscore — match what the codebase uses.)
2. **Abstract definition lives in `<App>Interfaces` (or `<App>Base`).** `Northwind.Orders.CustomerOrders` is an abstract class (or interface) declaring the public surface — typically `Run(...)` with the right parameter types. Same namespace as the implementation.
3. **`_Core` inherits the abstract.** `class CustomerOrders_Core : CustomerOrders` and `override` the abstract methods.
4. **The abstract has a `Create()` factory method.** It loads the module DLL by name, finds the class with the same name plus `_Core`, returns it cast to the abstract type.
5. **Callers use `CustomerOrders.Create()`, never `new`.**

Resulting call site in `Northwind.Customers`:

```csharp
Orders.CustomerOrders.Create().Run(customerID);
```

The naming convention is load-bearing: the factory finds the implementation by string-matching `<abstract name> + "_Core"` inside the module DLL, so renaming one without the other will fail at runtime, not compile time.

For the same shape with a real interface (the `IShowCustomers` style), the entry-point project registers the type via `typeof(IShowCustomers)` in `ApplicationPrograms`, and the runtime resolves the implementation through `ENV`'s factory.

## Finding a controller (orientation moves)

Several techniques, in rough order of usefulness when you don't know where something lives:

1. **Run the app, find the program in the running UI, then use Developer Tools (Shift+F3 → Controllers).** Right-click the row → Copy Code Path. In VS, Ctrl+, (or Ctrl+T in VS 2015) and paste. If the project isn't loaded in your Standard solution, you'll only see the *interface* hit — that tells you which module project to add. **Stop debugging before adding the project.**
2. **Shift+F12 while running** pauses straight into the relevant code path — fastest when you can reproduce the operation.
3. **Ctrl+F12** opens the user call stack.
4. **F12 / Goto Definition** on any reference. If it lands on an interface, use **Goto Implementation** to jump from the abstract definition to the `_Core` class.
5. **`ApplicationPrograms` in the entry-point project** is the master list of every program with its number and class type. Useful when you only have a program number from a bug report.
6. **CallStack window during a debug break** — double-click any frame to navigate.
7. **Stack-trace explorer extension** for navigating a copy-pasted error report.

## Reading a large controller

When you open a controller and find 4,000+ lines, the orientation moves are:

- **Ctrl+M, O** — collapse-to-definition. Reveals the top-level structure: the controller class, its fields (Models, Parameters), its lifecycle methods (`Run`, `OnLoad`, `OnStart`, `OnLeaveRow`, `OnEnd`), and its inner classes.
- **Subtasks become inner classes.** A Magic program with three subtasks becomes a class with three inner classes; their names match the original task names.
- **Class Outline panel** (View → Other Windows → Class Outline) shows the inner-class tree, the same way Magic showed the task tree. It will:
  - Highlight the class your cursor is currently in.
  - Toggle a UI-controller filter to hide non-UI inner classes.
  - Right-click an inner class to jump to its `Constructor`, `InitializeDataView`, `Run`, `OnLoad`, `OnStart` (= Magic Task Prefix), `OnLeaveRow` (= Record Suffix), or `OnEnd`.
  - Right-click a `UIControllerBase` to jump straight to its WinForms `View`. Use **Ctrl+−** to jump back.

## Naming gotchas and conventions

- **Controller class name = original Magic program name**, with characters that aren't valid in C# identifiers replaced. Spaces and dashes typically become underscores: `Print - Order` → `Print_Order`.
- **Inner-class name = original subtask name.** Hover the class in Class Outline to see the original Magic task number.
- **Module project name = original component name.** `CRSU` (UI), `CRSTab` (tables), `CRSModel`, `CRSShared` style for older migrations; `<App>.<Module>` dotted style for newer ones.
- **The startup project name has no suffix** — it's just `Northwind` or `CRS`. Don't confuse it with `NorthwindBase`.
- **Database tables** live in `<App>Base/Models/`, one class per table. Look here when you need to know the schema, not in the module that uses the table.
- **Typed parameters** live in `<App>Base/Types/`. `CustomerID`, `OrderID`, `Amount`, `Date`. These are the .NET counterparts to Magic's typed variables.

## Cross-project quick reference

| You're looking for... | Open this project | Look in... |
| --- | --- | --- |
| A program / controller | `<App>.<Module>` | top-level `.cs` files |
| A subtask | same module | inner class of the parent controller |
| The form / view | same module | `Views/` |
| A table / data source | `<App>Base` | `Models/` |
| A typed parameter | `<App>Base` | `Types/` |
| Connection strings | `<App>Base` | `DataSources` class in `Shared/` |
| Application-wide rights/helps | `<App>Base` | `Shared/` |
| The MDI / menus | `<App>` (startup) | `Views/ApplicationMdi.cs` |
| The list of all programs | `<App>` (startup) | `ApplicationPrograms.cs` |
| The list of all entities | `<App>` (startup) | `ApplicationEntities.cs` |
| Magic Main Program logic | `<App>` (startup) | `ApplicationCore.cs` |
| Cross-module abstract / interface | `<App>Interfaces` | `<Module>/I<Program>.cs` |
| Magic user methods | `ENV` | `UserMethods` class |
| INI reading / settings | `ENV` | `UserSettings` class |
| Migration runtime base classes | `ENV` | `ControllerBase`, `BusinessProcessBase`, etc. |

## Sanity checks before assuming

- If two module projects appear to reference each other, the codebase has been hand-modified after migration. The generated layout never does this.
- If `ApplicationPrograms.cs` registers a program with `typeof(...)`, that program is callable across modules via the factory. If it's registered as a string, it's typically a print job or batch and is invoked by name.
- If you see both `Foo.cs` (abstract) and `Foo_Core.cs` (or `FooCore.cs`), the second is the implementation and the first is the cross-project surface — **edit logic in `_Core`**, edit signatures in both.
- If a project is missing from your Standard solution and Goto Definition only finds interfaces, stop debugging and add the implementation project before searching again.
