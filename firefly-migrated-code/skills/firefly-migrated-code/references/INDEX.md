# Reference Index

This is the routing map for the `firefly-migrated-code` skill. `SKILL.md` covers the trigger surface, mental model, and most-likely navigation. Use this index when the task signal is more specific than the SKILL.md table covers — by scenario, by keyword, or by alphabetical lookup.

## By task

- **Reading a UIController class for the first time** → [uicontroller-fundamentals.md](uicontroller-fundamentals.md), [uicontroller-data.md](uicontroller-data.md)
- **Reading a FlowUIController and what its `Flow.Add` chain does** → [flowuicontroller.md](flowuicontroller.md), [cached-and-keepviewvisible.md](cached-and-keepviewvisible.md)
- **Tracing a `BindValue` chain or debugging Recompute** → [bindvalue-and-recompute.md](bindvalue-and-recompute.md), [uicontroller-data.md](uicontroller-data.md)
- **Adding a column or property to a migrated screen** → [uicontroller-data.md](uicontroller-data.md), [uicontroller-properties-events.md](uicontroller-properties-events.md), [bindvalue-and-recompute.md](bindvalue-and-recompute.md)
- **Adding or modifying a button click / keyboard handler** → [handlers-and-commands.md](handlers-and-commands.md), [uicontroller-properties-events.md](uicontroller-properties-events.md)
- **Adding a new BusinessProcess called from another project** → [businessprocess.md](businessprocess.md), [methods-and-parameters.md](methods-and-parameters.md), [solution-structure.md](solution-structure.md)
- **Diagnosing a `FlowAbortException`, `SEHException`, or context-related crash** → [common-pitfalls.md](common-pitfalls.md), [debugging.md](debugging.md)
- **Investigating a slow controller / BusinessProcess** → [performance.md](performance.md), [entities-and-data.md](entities-and-data.md)
- **Adding unit tests to a migrated solution** → [testing.md](testing.md), [refactoring-and-maintenance.md](refactoring-and-maintenance.md)
- **Cleaning up / refactoring migrated code idiomatically** → [refactoring-and-maintenance.md](refactoring-and-maintenance.md), [methods-and-parameters.md](methods-and-parameters.md), [entities-and-data.md](entities-and-data.md)
- **Understanding a `Number`/`Text`/`Date`/`Bool` quirk** → [datatypes.md](datatypes.md), [common-pitfalls.md](common-pitfalls.md)
- **Working with a master/detail screen pair** → [cached-and-keepviewvisible.md](cached-and-keepviewvisible.md), [subforms.md](subforms.md), [flowuicontroller.md](flowuicontroller.md)
- **Adding/changing a printed report** → [reports.md](reports.md), [businessprocess.md](businessprocess.md), [cookbook.md](cookbook.md)
- **Adding a selection list / picker / list control** → [selection-lists-and-list-controls.md](selection-lists-and-list-controls.md), [uicontroller-data.md](uicontroller-data.md)
- **Adding a column to an Entity / migrating an entity** → [entities-and-data.md](entities-and-data.md), [cookbook.md](cookbook.md)
- **Translating UI strings / multilingual support** → [multilingual-and-misc.md](multilingual-and-misc.md)
- **Calling across project scopes / cross-project program calls** → [businessprocess.md](businessprocess.md), [solution-structure.md](solution-structure.md)
- **Working with the `u` / `UserMethods` class** → [multilingual-and-misc.md](multilingual-and-misc.md)
- **Threading / `Context` / running async** → [multilingual-and-misc.md](multilingual-and-misc.md), [common-pitfalls.md](common-pitfalls.md)
- **Looking up a "how do I X" recipe (one-paragraph answer)** → [cookbook.md](cookbook.md)
- **Orienting in an unfamiliar migrated solution** → [solution-structure.md](solution-structure.md), [uicontroller-fundamentals.md](uicontroller-fundamentals.md)

## By keyword / identifier

- `BindValue`, `BindValueToColumnChange`, `Recompute`, "reactive expression" → [bindvalue-and-recompute.md](bindvalue-and-recompute.md)
- `BindParameter`, `MarkParameterColumns`, `NumberParameter`, `TextParameter`, `BoolParameter`, `DateParameter` → [methods-and-parameters.md](methods-and-parameters.md), [businessprocess.md](businessprocess.md)
- `BusinessProcessBase`, `BusinessProcess`, `Run` (BP) → [businessprocess.md](businessprocess.md)
- `Cached<T>()`, `RegisterCachedController`, `RegisterCachedControllerCalledByControlEvent`, `KeepViewVisibleAfterExit` → [cached-and-keepviewvisible.md](cached-and-keepviewvisible.md)
- `Columns.Add`, `Columns[`, `View.From`, `Where`, `OrderBy`, `Relations`, `AddRelation`, `BindEqualTo`, `RelationType` → [uicontroller-data.md](uicontroller-data.md)
- `ColumnNotAddedToColumnCollection` exception → [entities-and-data.md](entities-and-data.md)
- `CustomCommand`, `Handlers.Add`, `e.Handled`, `Raise`, `Invoke`, `BindEnabled`, `InternalEvent.*`, "hand snippet" → [handlers-and-commands.md](handlers-and-commands.md)
- `DebugHelper`, breakpoint hooks, error reports, `InUIException`, `TargetInvocationException` → [debugging.md](debugging.md)
- `DynamicSQLEntity`, `IDbCommand`, `Maintaining-an-SQL-database-from-code` → [entities-and-data.md](entities-and-data.md)
- `EasySql`, `SQLGroupBy`, `InsertIfNotFound`, `InMemory`, `Cache`, `InnerSelect`, `Cached = true` (entity) → [performance.md](performance.md)
- `Entity` base class, `Models/`, columns and types, primary key, `EntityName`, `ShouldDetermineNameAccordingToCallStack` → [entities-and-data.md](entities-and-data.md)
- `Flow.Add`, `Flow.StartBlock`, `Flow.EndBlock`, `Flow.StartBlockElse`, `FlowMode`, tab order, `AddCallByIndex` → [flowuicontroller.md](flowuicontroller.md)
- `FlowAbortException`, `FlowAbort` operation → [common-pitfalls.md](common-pitfalls.md)
- `Languages.Translate`, `.mls` files, `ContextAndSharedValue` → [multilingual-and-misc.md](multilingual-and-misc.md)
- `ListSource`, `ValueColumn`, `DisplayColumn`, `ListWhere`, `ListOrderBy`, `Values`, `BindValues`, `AllowSelect` → [selection-lists-and-list-controls.md](selection-lists-and-list-controls.md)
- `Message.ShowError`, `Message.ShowConfirm`, `Message` static class → [debugging.md](debugging.md), [common-pitfalls.md](common-pitfalls.md)
- `Number`, `Text`, `Bool`, `Date`, `Time`, case-insensitive comparison, division-by-zero, tri-state `Bool` → [datatypes.md](datatypes.md)
- `OnEnterRow`, `OnLeaveRow`, `OnSavingRow`, `OnLoad`, `OnEnd` (lifecycle) → [uicontroller-fundamentals.md](uicontroller-fundamentals.md), [bindvalue-and-recompute.md](bindvalue-and-recompute.md)
- `Print_*` controllers, `WriteTo`, `ReportLayout`, `NewPage`, page numbers → [reports.md](reports.md)
- `ReadAllRows`, `ReadSelectedRows`, `SaveRowAndDo`, `IsDifferentFrom`, "working with lists" → [cookbook.md](cookbook.md)
- `RowLocking`, `TransactionScope`, `Activity` → [performance.md](performance.md), [businessprocess.md](businessprocess.md)
- `RunOnNewThread`, `AsyncHelperBase`, `Context.Current` → [multilingual-and-misc.md](multilingual-and-misc.md)
- `SubForm`, `subForm.SetController`, `SubFormControl` → [subforms.md](subforms.md)
- `SEHException` → [common-pitfalls.md](common-pitfalls.md)
- `u.*` / `UserMethods` class → [multilingual-and-misc.md](multilingual-and-misc.md)
- `UIControllerBase`, `FlowUIControllerBase`, `Run` (UI), `MainView` → [uicontroller-fundamentals.md](uicontroller-fundamentals.md), [flowuicontroller.md](flowuicontroller.md)
- `VersionUpdate`, `AppRunner` → [refactoring-and-maintenance.md](refactoring-and-maintenance.md)
- `View` partial class, `*.Designer.cs`, `_controller`, code-behind → [uicontroller-properties-events.md](uicontroller-properties-events.md)

## By file (alphabetical)

- [bindvalue-and-recompute.md](bindvalue-and-recompute.md) — Reactive `BindValue` lambdas, recompute order, `BindValueToColumnChange`, debugging stale or double-fired bindings.
- [businessprocess.md](businessprocess.md) — `BusinessProcessBase` (Magic Logic Programs), out-parameters via `NumberColumn`, sum/aggregate cookbook, cross-project program calls.
- [cached-and-keepviewvisible.md](cached-and-keepviewvisible.md) — Long-lived cached controllers, `RegisterCachedController`, `KeepViewVisibleAfterExit`, master/detail lifecycle traps.
- [common-pitfalls.md](common-pitfalls.md) — `FlowAbortException`, `SEHException`, case-sensitivity, context/threading crashes, Magic↔C# translation gotchas, `CMDL.exe`/public-name calls, recommendations.
- [cookbook.md](cookbook.md) — One-paragraph "how do I X" recipes (60+) for common operations: data, copying, customer-specific code, printing, UI/views, environment, misc.
- [datatypes.md](datatypes.md) — Migrated `Number`, `Text`, `Date`, `Bool`, `Time` semantics; the case-insensitivity quirk.
- [debugging.md](debugging.md) — Visual Studio debugger setup, framework breakpoint hooks, anatomy of a Firefly error report, exception unwrapping, `DebugHelper`.
- [entities-and-data.md](entities-and-data.md) — `Entity` base class, columns/indexes, `DynamicSQLEntity`, direct DB access, schema maintenance.
- [flowuicontroller.md](flowuicontroller.md) — Magic Online Tasks in C#: `Flow.Add`, `Flow.StartBlock`, tab order, embedded child controllers.
- [handlers-and-commands.md](handlers-and-commands.md) — Magic Logic Unit's Event Handlers in C#: `Handlers.Add`, internal events, `CustomCommand`, `Raise`/`Invoke`, scope, `e.Handled`.
- [methods-and-parameters.md](methods-and-parameters.md) — Methods in migrated controllers, the parameter+local-column+`BindParameter`+`MarkParameterColumns` pattern, in/out/ref semantics, inner classes as parameter blocks.
- [multilingual-and-misc.md](multilingual-and-misc.md) — Translations, `u`/`UserMethods`, `Context`/threading, remoting/Enterprise Server, 32-bit vs 64-bit, file I/O, POCOs/JSON/XML, Windows services.
- [performance.md](performance.md) — Slow-pattern diagnosis: cache vs join vs inner-select, `BindValue` N+1, `InsertIfNotFound`, `InMemory`, `SQLGroupBy`, EasySql, profiling.
- [refactoring-and-maintenance.md](refactoring-and-maintenance.md) — Re-migration safety, common cleanups, `VersionUpdate`/`AppRunner`, adding a project, dangerous refactors.
- [reports.md](reports.md) — `Print_*` controllers, layout sections, page number/date, group enter/leave, calling a report.
- [selection-lists-and-list-controls.md](selection-lists-and-list-controls.md) — `ListSource`/`Values` on combos/lists, selection-list pickers, `AllowSelect`, returning a value via `OnSavingRow`.
- [solution-structure.md](solution-structure.md) — Standard vs Full solution, project layout, reference graph, finding controllers, abstract-factory cross-project calls.
- [subforms.md](subforms.md) — `SubForm.SetController(...)`, parent-child binding, refresh on parent navigation, vs `cached-and-keepviewvisible`.
- [testing.md](testing.md) — Unit-test setup for migrated code, the framework-startup problem, testing UIControllers/BusinessProcesses/Entities.
- [uicontroller-data.md](uicontroller-data.md) — `Columns` collection, `From`, `Relations`, `Where`, `OrderBy`, recompute order.
- [uicontroller-fundamentals.md](uicontroller-fundamentals.md) — `UIControllerBase` mental model, class shape, lifecycle, where in the solution it lives.
- [uicontroller-properties-events.md](uicontroller-properties-events.md) — View partial + `.Designer.cs` + code-behind; static vs expression-bound properties; control events; firing order.
