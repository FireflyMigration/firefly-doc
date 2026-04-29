---
name: firefly-migrated-code
description: Use when working with C# code migrated from Magic uniPaaS by Firefly Migration, or when reading, understanding, or maintaining .NET applications that reference Firefly.Box. Triggers on files containing `UIController`, `FlowUIController`, `BusinessProcess`, `Entity`, `Cached`, `Columns.Add`, `BindValue`, `Flow.Add`, `Flow.StartBlock`, `RegisterCachedController`, `Handlers.Add`, `BindParameter`, `NumberParameter`, `TextParameter`, `BusinessProcessBase`, `UIControllerBase`, `FlowUIControllerBase`, `MarkParameterColumns`, `KeepViewVisibleAfterExit`, `FlowAbortException`, `DynamicSQLEntity`, or `using Firefly.Box`. Also triggers on user mentions of "migrated code", "Firefly", "Magic migration", "uniPaaS", "Firefly.Box", "ENV.UIController", "u-class" / "user methods", or questions about how migrated code works.
---

# Firefly Migrated Code

## What this skill is

This skill provides domain knowledge for reading, understanding, and maintaining C# code produced by **Firefly Migration**, which automatically migrates legacy **Magic uniPaaS** applications to .NET. Migrated code looks superficially like idiomatic C# but preserves Magic's semantics: reactive recomputation, case-insensitive text by default, expression-based control properties, parameter passing by mirrored local columns, master/detail caching via long-lived controller instances, and a runtime sitting between the application code and the standard .NET BCL. Naive C# instincts ("just use `==` for strings", "just `new` the controller", "catch the exception") will introduce subtle bugs.

The skill is built for two audiences: **Magic developers** newly working in C#, and **C# developers** taking ownership of a migrated codebase they did not write. Both need the same map: how Magic concepts translate into C# class shapes, where the migrator made non-obvious choices, and which patterns are safe to rewrite versus which must be left alone for re-migration to keep working.

## Mental model

The runtime types live in the `Firefly.Box` namespace; the application's framework helpers usually live in an `ENV` project. The translation:

| Magic uniPaaS concept | C# class shape |
|---|---|
| Online Program (with screen) | `UIControllerBase` subclass |
| Online Task (with Record Main / task flow) | `FlowUIControllerBase` subclass — flow lives in the constructor |
| Logic Program (no UI, batch) | `BusinessProcessBase` subclass |
| Report Task | `BusinessProcessBase` subclass paired with a `Printing.*Layout` partial class |
| Data Source / Table definition | `Entity` subclass (typically in `Models/`) |
| Dataview (View) | `From` (the entity), `Columns` collection, `Relations`, `Where`, `OrderBy` |
| Init expression / column re-evaluation | `BindValue(() => …)` lambda recomputed reactively |
| Local column | declared with `Columns.Add(new NumberColumn(), name: "x")` etc. |
| Parameter passing | `NumberParameter`/`TextParameter` field + matching local column + `BindParameter` + `MarkParameterColumns` |
| Logic Unit's Event Handlers table | `Handlers.Add(trigger, (s,e) => …)` in the constructor |
| Internal events (Exit, GoToNextRow, …) | `InternalEvent.*` constants |
| User-defined commands | `CustomCommand` instances raised with `Raise(...)` / `Invoke(...)` |
| Cached call (master/detail) | `Cached<TController>()` plus `RegisterCachedController`, optional `KeepViewVisibleAfterExit = true` |
| Form file split | three pieces — `Foo.cs` (controller), `Views/FooView.cs` (code-behind), `Views/FooView.Designer.cs` (designer-generated) |
| Magic Number / Alpha / Logical / Date | `Number`, `Text`, `Bool`, `Date` types — Magic semantics preserved |
| User methods (the `U` cabinet) | `u.Foo(...)` instance proxy backed by a `UserMethods` class |
| `FlowAbort` operation | `FlowAbortException` — **normal control flow, not a bug** |

## When to use this skill

Activate this skill any time the active task involves migrated Firefly code. Concrete signals:

- The current file's namespace, base class, or any `using` line references `Firefly.Box`, `ENV`, or app-specific bases like `*UIControllerBase`, `*FlowUIControllerBase`, `*BusinessProcessBase`.
- The user mentions "migrated", "Firefly", "Magic", "uniPaaS", "BindValue", "Cached", "FlowAbort", "u-class", "ENV", or any other terminology in the trigger list.
- A solution contains a project named `*.Customers`/`*.Orders`/`*.Products` style next to a `*Base` and `*Interfaces` project, references `Firefly.Box.Dll`, and uses the partial `View` / `Designer.cs` / code-behind triple.
- A `.cs` file uses `Columns.Add`, `Handlers.Add`, `Flow.Add`, `BindValue`, `BindParameter`, or `MarkParameterColumns`.

When the skill activates, read this file end-to-end, then load the targeted reference(s) below for the specific area in question. Don't load all references at once — they're sized to be loaded on demand.

## Navigation

The 22 reference files cover one topic each. Use this table to pick which to load.

| If the task involves... | Read |
|---|---|
| Orienting in a migrated solution; Standard vs Full solution; finding a controller; cross-project structure | [references/solution-structure.md](references/solution-structure.md) |
| Reading a UIController class for the first time; lifecycle (`OnLoad`, `Run`, `End`); class shape | [references/uicontroller-fundamentals.md](references/uicontroller-fundamentals.md) |
| `Columns` collection, `From`, `Relations`, `Where`, `OrderBy`, recompute order | [references/uicontroller-data.md](references/uicontroller-data.md) |
| The View partial class, `.Designer.cs`, code-behind; control properties; expression-bound vs static; button events | [references/uicontroller-properties-events.md](references/uicontroller-properties-events.md) |
| `FlowUIController`, `Flow.Add`, `Flow.StartBlock`, tab order, embedded child UIControllers | [references/flowuicontroller.md](references/flowuicontroller.md) |
| Methods, the `NumberParameter`/`TextParameter` + local-column + `BindParameter` + `MarkParameterColumns` pattern, in/out/ref semantics, inner classes as parameter blocks | [references/methods-and-parameters.md](references/methods-and-parameters.md) |
| `BusinessProcessBase`, out-parameters via `NumberColumn`, calling across project scopes, sum/aggregate cookbook | [references/businessprocess.md](references/businessprocess.md) |
| `Handlers.Add`, `e.Handled`, `Raise`/`Invoke`, `CustomCommand`, `BindEnabled`, handler scope | [references/handlers-and-commands.md](references/handlers-and-commands.md) |
| `Entity` subclasses in `Models/`, columns and types, indexes, `DynamicSQLEntity`, direct `IDbCommand`, `ColumnNotAddedToColumnCollection` | [references/entities-and-data.md](references/entities-and-data.md) |
| `Number`/`Text`/`Date`/`Bool`/`Time` semantics; division-by-zero; tri-state Bool; Magic-style Date; case sensitivity in `==` | [references/datatypes.md](references/datatypes.md) |
| `BindValue(() => …)`, recompute order, `BindValueToColumnChange`, debugging double-fire/no-fire | [references/bindvalue-and-recompute.md](references/bindvalue-and-recompute.md) |
| `Cached<T>()`, `RegisterCachedController`, `RegisterCachedControllerCalledByControlEvent`, `KeepViewVisibleAfterExit` | [references/cached-and-keepviewvisible.md](references/cached-and-keepviewvisible.md) |
| `Print_*` controllers, layout sections, `WriteTo`, page numbers, groups | [references/reports.md](references/reports.md) |
| `ComboBox`/`ListBox`/`RadioButton`/`TabControl` bound via `ListSource`/`ValueColumn`/`DisplayColumn`; selection-list pickers; `AllowSelect`; `OnSavingRow` returning a value | [references/selection-lists-and-list-controls.md](references/selection-lists-and-list-controls.md) |
| `SubForm` control hosting a child UIController; `subForm.SetController(...)`; refresh on parent navigation | [references/subforms.md](references/subforms.md) |
| Cleaning up migrated code; which patterns are safe to rewrite; re-migration safety; `VersionUpdate`/`AppRunner`; adding a new project | [references/refactoring-and-maintenance.md](references/refactoring-and-maintenance.md) |
| Visual Studio debugger setup; framework breakpoint hooks; reading a Firefly error report; exception unwrapping | [references/debugging.md](references/debugging.md) |
| Setting up a unit test project; testing UIController/BusinessProcess/Entity; the framework-startup problem | [references/testing.md](references/testing.md) |
| A controller or BusinessProcess is slow; `Cached`/inner select/in-memory/`SQLGroupBy`; profiling; EasySql | [references/performance.md](references/performance.md) |
| Multilingual / `Languages.Translate`, `u`/`UserMethods`, `Context`/threading, remoting/Enterprise Server, 32-bit vs 64-bit, users data | [references/multilingual-and-misc.md](references/multilingual-and-misc.md) |
| `FlowAbortException`, `SEHException`, case sensitivity surprises, Magic↔C# pattern translation traps, `CMDL.exe` / public-name calls | [references/common-pitfalls.md](references/common-pitfalls.md) |
| Recipe lookups: `SaveRowAndDo`, `ReadAllRows`/`ReadSelectedRows`, `IsDifferentFrom`, global filter on Entity, calculated entity column, send report as email, copy controllers, ENV resource files, etc. | [references/cookbook.md](references/cookbook.md) |

For broader topic browsing or keyword search, see [references/INDEX.md](references/INDEX.md).

## Anti-patterns to flag

These are the most common ways idiomatic-C# instincts produce bugs in migrated code. Push back when the user (or another agent) is about to do any of them:

- **Catching or suppressing `FlowAbortException`.** It's how `flow.Abort()` and `Cancel` propagate in the migrated runtime — a normal signal, not an error. See `common-pitfalls.md`.
- **Replacing `BindValue(() => …)` with imperative setters.** The lambda is reactive; assignment is one-shot. The replacement will look right and silently stop updating later when its inputs change. See `bindvalue-and-recompute.md`.
- **Using `string ==` for migrated `Text` comparisons.** Migrated `Text` defaults to case-insensitive equality (Magic semantics). Use the migrated comparison helpers, or read `datatypes.md` and `common-pitfalls.md` first.
- **Refactoring without checking re-migration safety.** Migrated code is regenerated when the customer re-runs migration; refactors that touch generated regions get clobbered. See `refactoring-and-maintenance.md` for the guardrails.
- **Manually `new`-ing a child UIController instead of using `Cached<T>()`.** Bypasses the long-lived-instance contract, breaks `KeepViewVisibleAfterExit` and `OnEnterRow` refresh chains. See `cached-and-keepviewvisible.md`.
- **Catching `SEHException`.** It almost always indicates a real native-side crash (network share, COM, P/Invoke); swallowing it leaves the process in an undefined state. See `common-pitfalls.md`.
- **Adding `try`/`finally` around `Message.ShowError(...)`.** `ShowError` raises `FlowAbortException` to skip the rest of the current handler — a `finally` will run, but code after `ShowError` in the same block will be skipped. See `common-pitfalls.md`.
- **Setting `Where` on a cached child controller in `Run`** — but only if the parent calls it via `RegisterCachedController` and reuses the instance. Use `Where.Clear()` first, or set `Where` from the parent's `OnEnterRow`. See `cached-and-keepviewvisible.md` and `subforms.md`.
