# firefly-migrated-code Skill Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a portable Claude Code plugin `firefly-migrated-code` that distills the in-scope contents of the firefly-doc repository (markdown + 368 YouTube transcripts) into a self-contained skill with ~22 reference files, so customer developers reading/maintaining migrated Magic-to-C# code get domain-aware AI assistance without needing firefly-doc cloned.

**Architecture:** Single skill, rich `references/` pattern. `SKILL.md` is concise (triggers, mental model, navigation). Domain knowledge lives in topic-clustered reference files loaded on-demand. Knowledge sources are distilled — never raw transcripts or wholesale doc copies — and grounded against the Northwind sample at `tmp/Dotnet`.

**Tech Stack:** Markdown only. Build tooling: `yt-dlp` for YouTube subtitle extraction. No runtime code. Distribution: portable plugin folder, customers install via `/plugin` or by copying.

**Spec:** `.claude/specs/2026-04-28-firefly-migrated-code-skill-design.md`

---

## File Structure

**Created by this plan (committed):**

```
firefly-migrated-code/                          (plugin root, sibling to docs folders)
├── .claude-plugin/
│   └── plugin.json                             (plugin metadata)
└── skills/
    └── firefly-migrated-code/
        ├── SKILL.md
        └── references/
            ├── INDEX.md
            ├── solution-structure.md
            ├── uicontroller-fundamentals.md
            ├── uicontroller-data.md
            ├── uicontroller-properties-events.md
            ├── flowuicontroller.md
            ├── methods-and-parameters.md
            ├── businessprocess.md
            ├── handlers-and-commands.md
            ├── entities-and-data.md
            ├── datatypes.md
            ├── bindvalue-and-recompute.md
            ├── cached-and-keepviewvisible.md
            ├── reports.md
            ├── selection-lists-and-list-controls.md
            ├── subforms.md
            ├── refactoring-and-maintenance.md
            ├── debugging.md
            ├── testing.md
            ├── performance.md
            ├── multilingual-and-misc.md
            ├── common-pitfalls.md
            └── cookbook.md
```

**Created by this plan (NOT committed — gitignored):**

```
_build/
├── video-ids.txt                               (one YouTube ID per line)
├── manifest.json                               (md-file → topic-cluster, video-id → topic-cluster)
├── transcripts/
│   ├── <video-id>.txt                          (plain-text transcripts, one per video)
│   └── _failures.txt                           (videos that couldn't be downloaded)
└── cluster-sources/
    └── <cluster>.txt                           (per-cluster: list of source MD files + transcript IDs)
```

**Modified:**
- `.gitignore` — add `_build/` if not already present.

---

## Topic Cluster Map

This map drives the distillation phase. Each row is one reference file produced by one subagent.

| # | Reference file | Source MD path globs (under in-scope roots) | Notes |
|---|---|---|---|
| 1 | `solution-structure.md` | `10-Developer-Guide/65-Working-and-Navigating-in-Large-Migrated-Solutions/**`, `20-Getting-Familiar-with-Migrated-Code/05-How-to-Find-my-Controllers/**`, `20-Getting-Familiar-with-Migrated-Code/Standard-Solution-vs-Full-Solution.md`, `20-Getting-Familiar-with-Migrated-Code/20-Large-Applications-Architecture-for-Projects-Migrated-up-to-2016/**` | Solutions, projects, namespaces, finding controllers |
| 2 | `uicontroller-fundamentals.md` | `10-Developer-Guide/15-UI-Controller/**` | What UIController is, basic lifecycle |
| 3 | `uicontroller-data.md` | `10-Developer-Guide/35-Tables-and-Entities/**`, `10-Developer-Guide/77-Column-Collection-and-Recompute/**` (data-side parts) | Columns collection, View, Filter, Sort, Relations |
| 4 | `uicontroller-properties-events.md` | `10-Developer-Guide/30-Control-Properties-and-Events/**` | Properties, events, control bindings |
| 5 | `flowuicontroller.md` | `10-Developer-Guide/93-FlowUIController/**` | Flow.Add, StartBlock, tab order |
| 6 | `methods-and-parameters.md` | `10-Developer-Guide/20-Methods/**`, `10-Developer-Guide/45-Parameters/**`, `10-Developer-Guide/55-Migrated-Style-Parameters/**` | Methods, in/out/ref params, migrated style params |
| 7 | `businessprocess.md` | `10-Developer-Guide/50-BusinessProcess-and-Out-Parameters/**`, `10-Developer-Guide/99-Creating-a-program-that-can-be-called-across-projects/**`, `10-Developer-Guide/70-Calling-a-Program-Across-Projects/**` | BusinessProcess: definition, Sum/Get patterns, cross-project calls |
| 8 | `handlers-and-commands.md` | `10-Developer-Guide/75-Handlers-and-commands/**` | Handlers, keyboard events, internal/custom commands |
| 9 | `entities-and-data.md` | `10-Developer-Guide/35-Tables-and-Entities/**` (entity-side), `10-Developer-Guide/82-Dynamic-SQL-Entity/**`, `20-Getting-Familiar-with-Migrated-Code/50-DataAccess/**` | Entities, dynamic SQL, direct DB access |
| 10 | `datatypes.md` | `20-Getting-Familiar-with-Migrated-Code/40-Migrated-DataTypes-Demos/**`, `20-Getting-Familiar-with-Migrated-Code/70-Why-Migrated-Application-is-Case-Sensitive-when-Comparing-Text/**` | Number, Text, Date, Bool — Magic semantics in C# |
| 11 | `bindvalue-and-recompute.md` | `10-Developer-Guide/40-Local-Columns-and-BindValue/**`, `10-Developer-Guide/77-Column-Collection-and-Recompute/**`, `10-Developer-Guide/25-Binding-controls-data-to-method/**`, `10-Developer-Guide/86_Binding-Controls/**` | BindValue, Recompute, expression-based binding |
| 12 | `cached-and-keepviewvisible.md` | `10-Developer-Guide/95-Child-Forms-and-KeepViewVisibleAfterExit/**`, `20-Getting-Familiar-with-Migrated-Code/97-Clicking-on-a-form-with-KeepViewVisibleAfterExit/**` | Cached, RegisterCachedController, KeepViewVisibleAfterExit |
| 13 | `reports.md` | `10-Developer-Guide/81-Reports/**` | Reports basics, groups, dates, page numbers |
| 14 | `selection-lists-and-list-controls.md` | `10-Developer-Guide/85-List-Controls/**`, `10-Developer-Guide/88-Selection-Lists/**` | Selection lists, list controls |
| 15 | `subforms.md` | `10-Developer-Guide/79-Subforms/**` | Subforms |
| 16 | `refactoring-and-maintenance.md` | `30-Maintaining-the-Migrated-Application/10-Common-migrated-code-patterns-and-how-to-improve-on-them-in-new-code-in-NET/**`, `30-Maintaining-the-Migrated-Application/25-Refactoring-Migrated-Code/**` | Refactoring patterns, anti-patterns, improvements |
| 17 | `debugging.md` | `30-Maintaining-the-Migrated-Application/27-Debugging-the-Migrated-Application/**`, `20-Getting-Familiar-with-Migrated-Code/95-Understanding-Error-Message-Details/**` | Debugging, error messages |
| 18 | `testing.md` | `30-Maintaining-the-Migrated-Application/30-Unit-Tests-and-Migrated-Code/**` | Unit tests for migrated code |
| 19 | `performance.md` | `30-Maintaining-the-Migrated-Application/50-Improve-Performance/**`, `30-Maintaining-the-Migrated-Application/63-EasySql-Writing-Better-Sql/**` | Perf, SQL tuning |
| 20 | `multilingual-and-misc.md` | `20-Getting-Familiar-with-Migrated-Code/Multilingual-Support.md`, `30-Maintaining-the-Migrated-Application/Multi-Threading-and-Contexts/**`, `20-Getting-Familiar-with-Migrated-Code/60-User-methods-and-u-class.md`, `30-Maintaining-the-Migrated-Application/Using-user-methods-class-in-non-migrated-code.md` | Multilingual, contexts, u-class |
| 21 | `common-pitfalls.md` | `20-Getting-Familiar-with-Migrated-Code/70-Why-Migrated-Application-is-Case-Sensitive-when-Comparing-Text/**`, `30-Maintaining-the-Migrated-Application/SEHException/**`, `.raw/dev-docs/basic-training/14_Appendix/03_C-Suppressing-FlowAbortException/**` (in-scope mirror if exists), `80-Recommendations/**` | Case sensitivity, FlowAbortException, SEHException, contexts traps |
| 22 | `cookbook.md` | `30-Maintaining-the-Migrated-Application/SaveRowAndDo.md`, `30-Maintaining-the-Migrated-Application/ReadAllRows and ReadSelectedRows`, `30-Maintaining-the-Migrated-Application/IsDifferentFrom.md`, `30-Maintaining-the-Migrated-Application/working-with-lists.md`, `30-Maintaining-the-Migrated-Application/BindValueToColumnChange.md` | Common idioms / recipes |

Subagents will not error out if a glob is empty — the manifest task (Task 3) detects in-scope MD files exhaustively, and any file not matched by the table above is reported as "uncategorized" so we can decide where it goes.

---

## Task 1: Set up build tooling

**Files:**
- Modify: `.gitignore`
- Create: `_build/` (folder)

- [ ] **Step 1: Check yt-dlp availability**

Run: `which yt-dlp 2>/dev/null && yt-dlp --version || echo "MISSING"`
Expected: either a version string (≥ 2024.x) or `MISSING`.

- [ ] **Step 2: Install yt-dlp via winget if missing**

If Step 1 returned `MISSING`:

Run: `winget install --id=yt-dlp.yt-dlp -e --accept-package-agreements --accept-source-agreements`
Expected: install succeeds. If winget refuses (no source agreement, etc.), fall back to downloading the standalone `yt-dlp.exe` from the official GitHub release into `_build/bin/yt-dlp.exe` and `export PATH=$PWD/_build/bin:$PATH` for this session.

Verify: `yt-dlp --version` prints a version.

- [ ] **Step 3: Smoke-test transcript download**

Pick a known in-scope video, e.g. `9ab4lf7afTk` from `20-Getting-Familiar-with-Migrated-Code/70-Going-to-an-expression-from-the-designer.md`.

Run:
```
mkdir -p _build/transcripts
yt-dlp --skip-download --write-subs --write-auto-subs --sub-format "vtt" --sub-langs "en.*" -o "_build/transcripts/%(id)s" "https://www.youtube.com/watch?v=9ab4lf7afTk"
```
Expected: a file like `_build/transcripts/9ab4lf7afTk.en.vtt` (or `.en-US.vtt`) is created. If neither manual nor auto-captions exist, log to `_build/transcripts/_failures.txt`.

- [ ] **Step 4: Verify gitignore covers _build**

Read `.gitignore`. If `_build/` is not listed, add it.

```
# Build scratch for firefly-migrated-code skill
_build/
```

- [ ] **Step 5: Commit gitignore change (if any)**

```bash
git add .gitignore
git commit -m "chore: gitignore _build for firefly-migrated-code skill build"
```

If no change was made (because `_build/` was already covered), skip the commit.

---

## Task 2: Extract YouTube IDs from in-scope markdown

**Files:**
- Create: `_build/video-ids.txt`

- [ ] **Step 1: Run extraction**

In-scope roots are `10-Developer-Guide/`, `20-Getting-Familiar-with-Migrated-Code/`, `30-Maintaining-the-Migrated-Application/`, `80-Recommendations/`. Web subtree to exclude: `30-Maintaining-the-Migrated-Application/95-Web-Development/` and `30-Maintaining-the-Migrated-Application/40-Introduction to Angular and Typescript/`.

Use the Grep tool with this pattern, applied per-root:
- pattern: `youtube\.com/embed/[A-Za-z0-9_-]+`
- output_mode: `content`
- glob: `**/*.md`

For each root, exclude the web subpaths from results post-hoc by filtering paths that contain `/95-Web-Development/` or `/40-Introduction to Angular and Typescript/`.

Extract the bare video ID from each match (the segment after `embed/`, before any `?`).

- [ ] **Step 2: Deduplicate and save**

Sort unique IDs. Write to `_build/video-ids.txt`, one ID per line.

- [ ] **Step 3: Verify count**

Run: `wc -l _build/video-ids.txt`
Expected: ~368 lines (counted in the actual build; the spec's earlier "~99" figure was a brainstorming-time miscount caused by `head_limit: 100` truncating the grep). If the count differs by >20, investigate which path-filter produced the discrepancy before proceeding.

Filter out non-video embed artifacts: e.g. `videoseries` (the playlist-landing pseudo-ID — 12 chars) appears in `20-Getting-Familiar-with-Migrated-Code\40-Migrated-DataTypes-Demos\00-index.md` and must be excluded. All retained IDs must match exactly `[A-Za-z0-9_-]{11}`.

---

## Task 3: Build the source manifest

**Files:**
- Create: `_build/manifest.json`
- Create: `_build/cluster-sources/<cluster>.txt` (one per cluster, 22 files)

- [ ] **Step 1: Inventory in-scope MD files**

Use Glob with pattern `**/*.md` against each in-scope root, excluding the web subpaths and excluding `.raw/`, `.Articles/`, `.InternalDocs/`, `.Noam/`, `.claude/`, `.vs/`, `tmp/`. Build a list of absolute paths.

- [ ] **Step 2: Map each MD file to a topic cluster**

Use the Topic Cluster Map at the top of this plan. For each MD file, find the first cluster whose source path globs match. Record:
```
{ "path": "<rel-path>", "cluster": "<cluster-name>" }
```

If a file matches no cluster, record `"cluster": "uncategorized"`.

- [ ] **Step 3: Map each video to a topic cluster**

For each video ID in `_build/video-ids.txt`, find the MD file(s) that embed it (Grep again, content mode, save the embedding paths). The video inherits the cluster of the embedding MD file. If a video is embedded in multiple MD files in different clusters, attach it to all of them.

- [ ] **Step 4: Write manifest.json and per-cluster source lists**

`manifest.json` shape:
```json
{
  "clusters": {
    "<cluster-name>": {
      "md_files": ["<rel-path>", ...],
      "video_ids": ["<id>", ...]
    },
    ...
  },
  "uncategorized_md": ["<rel-path>", ...]
}
```

For each cluster, also write `_build/cluster-sources/<cluster>.txt` containing:
```
# md_files
<rel-path>
<rel-path>
# video_ids
<id>
<id>
```

This per-cluster file is what each distillation subagent will consume.

- [ ] **Step 5: Inspect uncategorized list**

Read the `uncategorized_md` array. If it contains more than ~10 files, the cluster map needs adjustment — extend the Topic Cluster Map (in this plan) to absorb them and re-run Step 2. If it's small, decide case-by-case: either fold each into an existing cluster or accept that it won't be in v1.

---

## Task 4: Download all transcripts (parallel fan-out)

**Files:**
- Populate: `_build/transcripts/<video-id>.txt` (plain text per video)
- Populate: `_build/transcripts/_failures.txt`

- [ ] **Step 1: Partition the ~368 IDs into 10 chunks**

Read `_build/video-ids.txt`. Split into 10 roughly-equal chunks (≈37 IDs each). The actual count was 368 unique IDs at extraction time (Task 2); use the real line count from the file rather than this number.

- [ ] **Step 2: Dispatch 10 parallel subagents (general-purpose)**

Send a single message with 10 Agent tool calls. Each subagent prompt is the same template, parameterized by the chunk:

```
Download YouTube subtitle transcripts for these video IDs and save plain-text versions to _build/transcripts/.

VIDEO_IDS:
<id1>
<id2>
...

For each ID:
1. Run: yt-dlp --skip-download --write-subs --write-auto-subs --sub-format "vtt" --sub-langs "en.*" -o "_build/transcripts/%(id)s" "https://www.youtube.com/watch?v=<id>"
2. If a manual `.en.vtt` was downloaded, prefer it. Otherwise use the auto-generated one.
3. Convert the VTT to plain text: strip WEBVTT header, timestamps, cue settings, and HTML tags. Collapse repeated lines and preserve order. Write the result to `_build/transcripts/<id>.txt`.
4. If no captions exist (yt-dlp returns no .vtt), append the ID to `_build/transcripts/_failures.txt`.
5. Report: number of IDs processed, number with manual captions, number with auto only, number of failures.

Constraints:
- Do not commit anything.
- Do not edit any file outside _build/.
- If yt-dlp throws on a single ID, log the failure and continue.
- Final report should be under 200 words.
```

- [ ] **Step 3: Aggregate results and reconcile**

After all 10 subagents return, run: `ls _build/transcripts/*.txt | wc -l` and compare with the line count of `_build/video-ids.txt`. Read `_build/transcripts/_failures.txt`. If failures > 30, investigate (rate-limiting? IP block? caption-disabled videos?) and decide whether to retry with a delay or accept the gaps.

---

## Task 5: Create plugin scaffold

**Files:**
- Create: `firefly-migrated-code/.claude-plugin/plugin.json`
- Create: `firefly-migrated-code/skills/firefly-migrated-code/SKILL.md` (placeholder, real content in Task 7)
- Create: `firefly-migrated-code/skills/firefly-migrated-code/references/` (empty folder marker)

- [ ] **Step 1: Write plugin.json**

```json
{
  "name": "firefly-migrated-code",
  "displayName": "Firefly Migrated Code",
  "version": "0.1.0",
  "description": "Domain knowledge for reading, understanding, and maintaining C# code migrated from Magic uniPaaS by Firefly Migration. Customer-facing skill distilled from Firefly's public training docs.",
  "author": {
    "name": "Firefly Migration",
    "url": "https://www.fireflymigration.com"
  },
  "homepage": "https://www.fireflymigration.com",
  "license": "Proprietary"
}
```

- [ ] **Step 2: Write placeholder SKILL.md**

```markdown
---
name: firefly-migrated-code
description: PLACEHOLDER — replaced in Task 7 once references exist.
---

# Placeholder
This file is replaced in Task 7 after references are written.
```

- [ ] **Step 3: Create references folder**

Use Bash: `mkdir -p firefly-migrated-code/skills/firefly-migrated-code/references`. (Folder must exist for downstream tasks; an empty folder won't be tracked by git, but Task 6 will populate it.)

- [ ] **Step 4: Commit scaffold**

```bash
git add firefly-migrated-code/.claude-plugin/plugin.json firefly-migrated-code/skills/firefly-migrated-code/SKILL.md
git commit -m "scaffold(firefly-migrated-code): plugin.json + skill placeholder"
```

---

## Task 6: Distill the 22 reference files (parallel fan-out)

**Files:**
- Create: each `firefly-migrated-code/skills/firefly-migrated-code/references/<file>.md` listed in the Topic Cluster Map.

This is the largest task. We dispatch one general-purpose subagent per cluster. Run in batches of 5-7 in parallel (within a single message of Agent calls) to avoid swamping the system.

- [ ] **Step 1: Dispatch batch 1 — fundamentals (7 agents)**

In one message, fire 7 Agent calls for these clusters: `solution-structure`, `uicontroller-fundamentals`, `uicontroller-data`, `uicontroller-properties-events`, `flowuicontroller`, `methods-and-parameters`, `businessprocess`.

Each agent prompt template:

```
You are writing one reference file for the firefly-migrated-code skill, a portable Claude Code plugin that helps developers maintain C# code migrated from Magic uniPaaS by Firefly Migration.

YOUR TARGET FILE: firefly-migrated-code/skills/firefly-migrated-code/references/<CLUSTER>.md
YOUR SOURCE LIST: _build/cluster-sources/<CLUSTER>.txt
SUPPORTING CODE: tmp/Dotnet/ (Northwind sample migrated project — read for grounding code examples; do not write to it)

What to do:
1. Read every md file listed under "# md_files" in your sources file. Read them with the Read tool, fully.
2. Read every transcript listed under "# video_ids" by reading _build/transcripts/<id>.txt.
3. Skim relevant tmp/Dotnet/ code to verify how the patterns actually appear in real migrated code.
4. Synthesize a single self-contained reference file at the target path.

Reference file requirements:
- Length: 200-600 lines. Smaller is fine; never pad.
- Frontmatter: NONE. This is a reference, not a skill.
- First section: a 3-5 sentence summary stating what this reference covers and when Claude should consult it.
- Subsequent sections: the actual knowledge — concepts, signatures, patterns, gotchas.
- Code examples: extract from the source docs verbatim where possible; otherwise synthesize from the Northwind sample. Never invent.
- No marketing language. No "in this guide we will learn." Write for an experienced developer who needs the reference, not a tutorial reader.
- Cite source filenames inline only when the source has a specific quirky claim that's worth attributing (e.g., "per `Standard-Solution-vs-Full-Solution.md`, only Full Solutions support X"). Do not cite for ordinary content.
- Every code example must be syntactically valid C# unless explicitly marked as Magic source for comparison.

Constraints:
- Do not modify any file outside firefly-migrated-code/skills/firefly-migrated-code/references/<CLUSTER>.md.
- Do not commit.
- Do not run yt-dlp or any network operations — transcripts are already local.
- Do not invent class names, method names, or behaviors. If two sources contradict, prefer the more recent commit's source (use `git log -- <path>` if needed).
- If a source file is empty or malformed, note the gap in your final report but do not block the file.

Final report: under 200 words. State the file's section headings, line count, and any gaps where the sources were thin.
```

- [ ] **Step 2: Dispatch batch 2 — control & data flow (7 agents)**

After batch 1 completes, fire 7 Agent calls for: `handlers-and-commands`, `entities-and-data`, `datatypes`, `bindvalue-and-recompute`, `cached-and-keepviewvisible`, `reports`, `selection-lists-and-list-controls`.

Same prompt template, parameterized by cluster name.

- [ ] **Step 3: Dispatch batch 3 — maintenance & misc (8 agents)**

After batch 2 completes, fire 8 Agent calls for: `subforms`, `refactoring-and-maintenance`, `debugging`, `testing`, `performance`, `multilingual-and-misc`, `common-pitfalls`, `cookbook`.

- [ ] **Step 4: Verify all 22 files exist**

Run: `ls firefly-migrated-code/skills/firefly-migrated-code/references/*.md | wc -l`
Expected: 22.

If any file is missing, re-dispatch a single subagent for the missing cluster.

- [ ] **Step 5: Commit references**

```bash
git add firefly-migrated-code/skills/firefly-migrated-code/references/
git commit -m "feat(firefly-migrated-code): add 22 distilled reference files"
```

---

## Task 7: Write the real SKILL.md

**Files:**
- Replace: `firefly-migrated-code/skills/firefly-migrated-code/SKILL.md`

- [ ] **Step 1: Read every reference file's first section**

Use Read on each of the 22 reference files, just enough to learn each one's "what this covers" summary. Use this to inform the navigation table.

- [ ] **Step 2: Write SKILL.md**

Structure (max 250 lines):

```markdown
---
name: firefly-migrated-code
description: Use when working with C# code migrated from Magic uniPaaS by Firefly Migration, or when reading/understanding/maintaining .NET applications that reference Firefly.Box. Triggers on files containing UIController, FlowUIController, BusinessProcess, Entity, Cached, Columns.Add, BindValue, Flow.Add, Flow.StartBlock, RegisterCachedController, or any code in a project referencing Firefly.Box.Dll. Also triggers on user mentions of "migrated code", "Firefly", "Magic migration", "uniPaaS", FlowAbortException, or questions about how migrated code works.
---

# Firefly Migrated Code

## What this skill is

[2-3 paragraphs: this is migrated Magic uniPaaS code in C#; the runtime is Firefly.Box.Dll; the customer's developers may be ex-Magic devs learning C# or new C# devs taking over the codebase. This skill is the distilled training material.]

## Mental model

[8-15 lines mapping the core abstractions:
- UIController = a Magic Program with a screen
- FlowUIController = a Magic Task that orchestrates other tasks
- BusinessProcess = a Magic Logic Program (no UI)
- Entity = a Magic Data Source / Table definition
- Cached / RegisterCachedController = caching/lifecycle controls
- BindValue = expression-based reactive binding
- Columns / View / Filter / Sort / Relations = the data layer of a UIController
- Flow.Add / Flow.StartBlock = task orchestration
- Handlers = event/keyboard/internal/custom command handlers
]

## When to use this skill

[A bulleted list of triggers, deliberately overlapping with the description so Claude has redundancy.]

## Navigation

[A markdown table:
| If you're working with... | Read |
|---|---|
| UIController class definitions, lifecycle | references/uicontroller-fundamentals.md |
| Columns collection, View, Filter, Sort | references/uicontroller-data.md |
| Flow.Add, Flow.StartBlock, FlowUIController | references/flowuicontroller.md |
| ... etc, one row per reference file ...
]

## Anti-patterns

[A short bulleted list:
- Don't refactor migrated code without first reading references/refactoring-and-maintenance.md
- Don't add catch blocks for FlowAbortException — see references/common-pitfalls.md
- Don't compare strings with == before reading datatypes.md (case-sensitivity quirk)
- Don't replace BindValue with imperative setters — see references/bindvalue-and-recompute.md
]
```

- [ ] **Step 3: Validate description triggers**

Open the trigger string. Verify every concrete identifier in it (`UIController`, `FlowUIController`, `BusinessProcess`, `Entity`, `Cached`, `Columns.Add`, `BindValue`, `Flow.Add`, `Flow.StartBlock`, `RegisterCachedController`, `Firefly.Box.Dll`) appears in at least one reference file. If a name in the trigger doesn't appear in any reference, either it's wrong or that reference is missing content.

Run a quick check:
```
for term in UIController FlowUIController BusinessProcess Entity Cached "Columns.Add" BindValue "Flow.Add" "Flow.StartBlock" RegisterCachedController; do
  echo -n "$term: "
  grep -rl "$term" firefly-migrated-code/skills/firefly-migrated-code/references/ | wc -l
done
```
Expected: every term has ≥ 1 hit.

- [ ] **Step 4: Commit SKILL.md**

```bash
git add firefly-migrated-code/skills/firefly-migrated-code/SKILL.md
git commit -m "feat(firefly-migrated-code): write SKILL.md with mental model and navigation"
```

---

## Task 8: Write references/INDEX.md

**Files:**
- Create: `firefly-migrated-code/skills/firefly-migrated-code/references/INDEX.md`

- [ ] **Step 1: Write the index**

Structure:

```markdown
# Reference Index

This is the routing map for the firefly-migrated-code skill. SKILL.md links here when more detail is needed than the navigation table provides.

## By task

- **Reading a UIController class for the first time** → uicontroller-fundamentals.md, uicontroller-data.md
- **Understanding a FlowUIController and how it composes child controllers** → flowuicontroller.md, cached-and-keepviewvisible.md
- **Tracing a BindValue chain or a Recompute trigger** → bindvalue-and-recompute.md
- **Adding a new BusinessProcess called from another project** → businessprocess.md, methods-and-parameters.md
- **Diagnosing a FlowAbortException, SEHException, or context-related crash** → common-pitfalls.md, debugging.md
- ... etc, one row per common task ...

## By keyword

- `BindValue`, `BindValueToColumnChange`, `Recompute` → bindvalue-and-recompute.md
- `Flow.Add`, `Flow.StartBlock`, FlowUIController → flowuicontroller.md
- `Cached`, `RegisterCachedController`, `KeepViewVisibleAfterExit` → cached-and-keepviewvisible.md
- `Columns.Add`, `Columns[`, `View.AddRelation` → uicontroller-data.md
- ... etc ...

## By file (alphabetical)

- bindvalue-and-recompute.md — BindValue, Recompute, expression-based reactive binding
- businessprocess.md — Logic-program-equivalent units, Sum/Get patterns, cross-project calls
- ... etc, one line per reference, with its first-section summary trimmed to one line ...
```

Build the keyword and by-file sections from the actual reference files (Read each, extract the first-section summary).

- [ ] **Step 2: Commit INDEX.md**

```bash
git add firefly-migrated-code/skills/firefly-migrated-code/references/INDEX.md
git commit -m "feat(firefly-migrated-code): add references/INDEX.md routing map"
```

---

## Task 9: Verification

**Files:** None modified by this task.

- [ ] **Step 1: Spot-check 3 reference files**

Pick 3 reference files at random (use `shuf -n 3 <(ls firefly-migrated-code/skills/firefly-migrated-code/references/*.md)` or just choose mentally). For each:
1. Read the file fully.
2. Read 2-3 of its source MD files from `_build/cluster-sources/<cluster>.txt`.
3. Confirm: every concept in the reference traces back to a source. Every code example is either verbatim from a source or a faithful Northwind-sample-grounded synthesis. No invented method names.

If any file fails the spot-check, dispatch a fix-up subagent for that cluster with specific feedback.

- [ ] **Step 2: Synthetic customer questions**

Mentally simulate a customer firing these questions on their migrated codebase, and verify the right reference would be loaded:

1. *"What does `Cached` do here? Why is `RegisterCachedController` being called inside `Init`?"* → expect `cached-and-keepviewvisible.md` to be the load target.
2. *"This `BindValue` keeps recomputing twice — what triggers re-evaluation?"* → expect `bindvalue-and-recompute.md`.
3. *"How do I add a new entity to this project and use it from a UIController?"* → expect `entities-and-data.md` + `uicontroller-data.md`.
4. *"Why does my string comparison fail when the case differs?"* → expect `datatypes.md` and `common-pitfalls.md`.
5. *"How do I call a BusinessProcess from a different solution project?"* → expect `businessprocess.md`.

For each, look at SKILL.md's navigation table and INDEX.md and confirm the target reference is unambiguously findable. If a question has no obvious target, the navigation needs improving — fix it.

- [ ] **Step 3: Apply superpowers:writing-skills checklist**

Invoke `superpowers:writing-skills` (it's an established skill checklist). Apply its checklist to SKILL.md. Fix any flagged issues inline.

- [ ] **Step 4: Sanity-check size**

Run:
```
wc -l firefly-migrated-code/skills/firefly-migrated-code/SKILL.md
wc -l firefly-migrated-code/skills/firefly-migrated-code/references/*.md
```

Expected:
- SKILL.md: ≤ 250 lines.
- Each reference: ≤ 600 lines.
- Total references: typically 4000-9000 lines combined.

If SKILL.md exceeds 250 lines, push detail into references. If a reference exceeds 600 lines, consider splitting (rare — most clusters are well-bounded).

- [ ] **Step 5: Commit verification fixes (if any)**

```bash
git add firefly-migrated-code/
git commit -m "fix(firefly-migrated-code): verification pass adjustments"
```

If no fixes were needed, skip the commit.

---

## Task 10: Final integration and PR

**Files:** No code changes. Just final review and optional PR.

- [ ] **Step 1: Final tree review**

Run:
```
ls -la firefly-migrated-code/
ls -la firefly-migrated-code/.claude-plugin/
ls -la firefly-migrated-code/skills/firefly-migrated-code/
ls firefly-migrated-code/skills/firefly-migrated-code/references/
```

Expected: 22 reference files + `INDEX.md` + `SKILL.md` + `plugin.json`. No stray files.

- [ ] **Step 2: Verify the build scratch is excluded**

Run: `git status _build/`
Expected: ignored (no output, or "ignored" status). If `_build/` shows as tracked or untracked-but-uncommitted, fix `.gitignore` and verify.

- [ ] **Step 3: Show diff summary**

Run: `git log --oneline origin/master..HEAD`
Expected: a clean linear history of the scaffolding, references, SKILL.md, INDEX.md, and any fixes — readable and individually-revertable commits.

- [ ] **Step 4: Decide on PR**

Ask the user (Noam) whether to:
1. Stay on `master` — push directly when ready.
2. Move commits to a feature branch (`feat/firefly-migrated-code-skill`) and open a PR.

Default to (2) unless the user prefers otherwise. Do not push without explicit user approval — the repo is customer-visible.

---

## Self-Review

Spec coverage check (against `.claude/specs/2026-04-28-firefly-migrated-code-skill-design.md`):

- ✅ "In-Scope Source Material" → Tasks 2 + 3 enumerate the same trees.
- ✅ "Skill Identity" → Task 5 produces `plugin.json` with the same name.
- ✅ "Trigger Surface" → Task 7's SKILL.md description carries the trigger string verbatim from the spec; Task 7 Step 3 verifies every named identifier is grounded in references.
- ✅ "Architecture" — single skill with 22 references → Task 6 produces them; tree matches spec exactly.
- ✅ "Build Process" 6 phases → mapped to Tasks 1-10.
- ✅ "Output Location" → spec at `.claude/specs/`, plugin at `firefly-migrated-code/`, scratch at `_build/`.
- ✅ "Success Criteria":
  - Trigger reliability → Task 7 Step 3
  - Coverage → Task 9 Step 2 (synthetic questions)
  - Faithfulness → Task 9 Step 1 (spot-check)
  - Self-contained → Task 9 Step 2 implicitly verifies (questions answerable from references alone)
  - Right size → Task 9 Step 4

Placeholder scan: no "TBD" / "implement later" / "fill in details" / "add appropriate error handling" / "Similar to Task N" patterns. Code blocks present where needed.

Type/identifier consistency: cluster names in the Topic Cluster Map are used consistently in Task 3 (`<cluster-name>`), Task 6 (per-batch lists), and Task 8 (file references). The 22 reference filenames match between Task 6 and the SKILL.md navigation in Task 7.

Open issue (acceptable): Task 6's "tmp/Dotnet" reference assumes the Northwind sample is locally available during the build — it is, per the user's setup. The skill itself does NOT depend on tmp/Dotnet (per the spec's "Self-contained" criterion); tmp/Dotnet is only used as a grounding aid during distillation.
