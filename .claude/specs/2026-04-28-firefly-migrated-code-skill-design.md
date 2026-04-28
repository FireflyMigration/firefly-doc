# Firefly Migrated Code Skill — Design

**Date:** 2026-04-28
**Status:** Draft, awaiting user review
**Author:** Claude (in collaboration with Noam Honig, founder of Firefly Migration)

---

## Goal

Create a portable Claude Code plugin/skill, `firefly-migrated-code`, that gives Claude domain knowledge to help **customer developers read, understand, and maintain C# code migrated from Magic uniPaaS by Firefly Migration**. The skill must be self-contained: knowledge embedded as reference markdown files inside the plugin, not relying on the customer having `firefly-doc` cloned.

## Audience

- Magic developers trained in C# who now own migrated codebases.
- C# developers taking ownership of large migrated codebases.

In both cases the customer runs Claude Code on their migrated solution with this skill installed.

## Non-Goals (v1)

- Web/Angular extension surface (`30-Maintaining-the-Migrated-Application/95-Web-Development`, `40-Introduction to Angular and Typescript`). Future v2 as a separate skill.
- Migration project lifecycle (`40-Migration-project`) — about *doing* the migration, not maintaining the result.
- General C#/.NET/VS/Git training (`50-Technologies`) — already in every C# AI's prior knowledge.
- Helping with the source code of Firefly itself (`tmp/Witch`) — that is internal-only.

## In-Scope Source Material

- `10-Developer-Guide/` — structured curriculum (UIController, BusinessProcess, FlowUIController, Handlers, Reports, etc.)
- `20-Getting-Familiar-with-Migrated-Code/` — pattern reference (DataTypes, DataAccess, Multilingual, KeepViewVisibleAfterExit, etc.)
- `30-Maintaining-the-Migrated-Application/` — refactoring, debugging, perf, unit tests, BindValue, contexts, etc. **Excluding** the `95-Web-Development` and `40-Introduction to Angular and Typescript` subtrees.
- `80-Recommendations/` — best practices.

In-scope corpus: roughly 700 markdown files and 99 unique YouTube videos (counted from in-scope iframe embeds).

Reference material for grounding (not shipped with the skill):
- `tmp/Dotnet/` — Northwind sample migrated project, used to extract realistic code patterns.
- `tmp/Witch/` — Firefly source code, used only when a reference detail can't be inferred from public docs.

## Skill Identity

| | |
|---|---|
| Plugin slug | `firefly-migrated-code` |
| Skill name | `firefly-migrated-code` |
| Category | Domain knowledge / code understanding |
| Target | Claude Code (also works in Copilot CLI, Codex, Gemini CLI per skill portability) |

## Trigger Surface

The skill description must catch any task that involves migrated Firefly code without the customer having to invoke it explicitly. Trigger phrases include:

- File-level: `.cs` files in projects referencing `Firefly.Box.Dll`, files containing `using Firefly.Box`.
- Class names: `UIController`, `FlowUIController`, `BusinessProcess`, `Entity`, `Cached`, `RegisteredCachedController`, `Columns.Add`, `Flow.Add`, `Flow.StartBlock`, `BindValue`, `Filter`, `Sort`, `Relations`.
- Concept names: "migrated code", "Firefly", "Magic migration", "uniPaaS", "BindValue", "FlowAbortException", "u-class", "user methods".
- Filename / project markers: solutions containing `Firefly.Box.csproj` references, files named `*.MGRequest`, `Northwind*` sample project artifacts.

## Architecture

Single skill, rich `references/` pattern. Body of the skill is concise; deep knowledge lives in reference files loaded on-demand.

```
firefly-migrated-code/                              (plugin root)
├── .claude-plugin/
│   └── plugin.json                                 (plugin metadata)
└── skills/
    └── firefly-migrated-code/
        ├── SKILL.md                                (~150-250 lines: triggers, mental model, navigation)
        └── references/
            ├── INDEX.md                            ("if X then load Y" routing map)
            ├── solution-structure.md
            ├── uicontroller-fundamentals.md
            ├── uicontroller-data.md                (Columns collection, View, Filter, Sort, Relations)
            ├── uicontroller-properties-events.md
            ├── flowuicontroller.md                 (Flow, Add, StartBlock, tab order)
            ├── methods-and-parameters.md
            ├── businessprocess.md                  (incl. Sum/Get patterns, Cached usage)
            ├── handlers-and-commands.md
            ├── entities-and-data.md                (entities, columns, queries, ReadAllRows, dynamic SQL)
            ├── datatypes.md                        (Number, Text, Date, Bool — Magic semantics in C#)
            ├── bindvalue-and-recompute.md
            ├── cached-and-keepviewvisible.md       (Cached, RegisterCachedController, KeepViewVisibleAfterExit)
            ├── reports.md
            ├── selection-lists-and-list-controls.md
            ├── subforms.md
            ├── refactoring-and-maintenance.md
            ├── debugging.md
            ├── testing.md
            ├── performance.md
            ├── multilingual-and-misc.md            (multilingual, multi-threading & contexts, u-class)
            ├── common-pitfalls.md                  (case sensitivity, FlowAbortException, SEHException, contexts)
            └── cookbook.md                         (SaveRowAndDo, ReadAllRows, dictionary-cache, etc.)
```

`SKILL.md` structure:

1. Frontmatter with strong `description` (the trigger string).
2. Mental-model overview (what migrated code is, the Magic→C# correspondence at a glance).
3. When-to-use guidance.
4. Navigation table — concrete "if you're working with X, read references/Y.md".
5. Anti-pattern warnings ("don't refactor without reading refactoring-and-maintenance.md first").

Each reference file is self-contained, ~200-600 lines. Code examples are extracted/synthesized from the docs and the Northwind demo at `tmp/Dotnet`.

## Build Process (Implementation Plan Sketch)

Detailed implementation plan to be written by `superpowers:writing-plans` after this spec is approved. High-level phases:

1. **Tooling setup** (~10 min) — install yt-dlp via winget, smoke-test transcript download.
2. **Source extraction** (parallel, ~30 min) — extract YouTube IDs from in-scope markdown, batch-pull all 99 transcripts to a scratch `_build/transcripts/` folder, build a manifest mapping each in-scope MD file and transcript to a topic cluster.
3. **Distillation** (parallel subagents, main work) — one subagent per topic cluster (≈22 reference files). Each subagent receives the source MD subset, transcripts, the Northwind demo, and a target reference file template. Subagents run in parallel since topic clusters are independent.
4. **Skill body & navigation** (~30 min) — write `SKILL.md`, `references/INDEX.md`, `plugin.json`.
5. **Verification** (~30 min) — spot-check 3-4 reference files against sources, run a synthetic test (5-6 representative customer questions, verify trigger and reference loading), apply `superpowers:writing-skills` checklist.
6. **Commit** — commit spec first, then commit the skill plugin folder.

## Output Location

- **Spec:** `.claude/specs/2026-04-28-firefly-migrated-code-skill-design.md` (this file).
- **Plugin source:** `firefly-migrated-code/` at the repo root, sibling to the docs folders. Customers can clone this folder, or the firefly team can publish it as a standalone plugin marketplace entry.
- **Build scratch:** `_build/` at repo root, gitignored.

## Open Questions

None at the time of writing. All scope/architecture decisions are settled (see conversation log: distribution=portable customer-facing, scope=tight core 10/20/30+80, videos=all 99, architecture=single skill with rich references).

## Success Criteria

1. **Trigger reliability** — the skill description fires on a `.cs` file containing `using Firefly.Box` without the customer mentioning Firefly.
2. **Coverage** — for every major migrated-code concept in the docs (UIController, FlowUIController, BusinessProcess, Cached, Entity, BindValue, Handlers, Reports, etc.), there's an obvious reference file to load.
3. **Faithfulness** — distilled references accurately reflect the source markdown and transcripts. Spot-check passes on at least 3 randomly-chosen pairs.
4. **Self-contained** — installing the skill on a fresh machine without `firefly-doc` is sufficient for Claude to answer the synthetic test questions correctly.
5. **Right size** — `SKILL.md` ≤ 250 lines; each reference file ≤ 600 lines; total skill (excluding plugin metadata) ≤ ~10k lines of distilled markdown.
