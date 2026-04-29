# Unit Testing Migrated Code

## When to read this

Read this when you want to add unit tests to a Firefly-migrated solution — to lock in current behavior before a refactor, to drive new development with TDD, or just to find out which parts of migrated code are testable at all and which require special setup. This reference covers the practical pattern that has been used to ship Firefly itself for over a decade: a real test runner against the real database, with mock data inserted per-test, plus a small amount of one-time framework wiring so the migrated app does not start its main MDI when the test process loads. It also covers the most common failure mode — your tests hang on a `MessageBox` or sit forever in `OnStart` because the migrated `Application` class runs its full startup path. Pair with `solution-structure.md` (where the test project sits in the solution), `entities-and-data.md` (how to insert/delete with `Entity` from a test), and `refactoring-and-maintenance.md` (the refactoring loop that tests enable).

## Why test migrated code at all

Two reasons, in order of frequency:

1. **Scaffolding for a refactor.** Before you replace 100 lines of inner-class `BusinessProcess` plumbing with a one-line `Entity.Sum(...)` call, you write three or four tests against the current behavior. They are throwaway-cheap to write because the calculation already exists. After the refactor they protect the new code.
2. **Catching regressions early.** Migrated code has the same bug profile as any old code — change one place, break another. The classic example from the unit-testing series: a developer rewrites the order-total expression to use `discount` as a percentage (`* discount / 100`) instead of as a flat amount. Three out of four tests fail in seconds, not weeks.

The series is explicit about scale: Firefly itself runs ~15,000 automatic tests on every change, takes 2–3 minutes total, and that is what allows daily releases through massive internal rewrites. The same approach works for your migrated app.

## Test project setup

The test project is a standard Visual Studio MSTest project added to the migrated solution alongside `Northwind`, `Northwind.Customers`, `Northwind.Orders`, etc.

References the test project needs:

- The migrated app project (`Northwind`) — so it can call programs and use the `ApplicationCore` / `Application` class.
- The `ENV` project — for `ENV.Common`, `ENV.UserSettings`, `ENV.PathDecoder`.
- `Firefly.Box.dll` — for `Entity`, `BusinessProcess`, `Number`, `Date`, etc.
- `System.Windows.Forms` — even when you are not testing UI, migrated code references it transitively.
- The `Firefly.Box.Testing` namespace — provides the `should be` assertion style used throughout the series.

The default MSTest class template generates more code than you want. Strip it down to:

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Firefly.Box;
using Firefly.Box.Testing;
using Northwind;

[TestClass]
public class TestOrdersCSV
{
    [TestMethod]
    public void TestMethod1()
    {
        // ...
    }
}
```

In Visual Studio, enable **Run Tests After Build** in Test Explorer. Each test runs in well under one millisecond after the first DB connection, so the cycle from change to feedback is virtually instant.

### Two assertion styles

Out of the box MSTest gives you `Assert.AreEqual(expected, actual)`. The Firefly series prefers a behavioral style supplied by `Firefly.Box.Testing`:

```csharp
(a + b).should_be(3);          // instead of Assert.AreEqual(3, a + b);
file.Exists(fileName).should_be(true);
```

Both work; the `should_be` syntax reads more like a spec. Use whichever style your team agrees on.

## The framework startup problem (most important)

When you write a test that calls a migrated `BusinessProcess` or `UIController` cold, the first run fails with something like:

> Could not find connection named 'Northwind'. No connections were loaded — are you missing the .ini file?

The migrated app normally bootstraps in `Program.Main` (`Init(args)` then `ApplicationCore.Run()`), which loads `Northwind.ini`, sets `UserSettings.Version10Compatible`, sets the `DateColumn.GlobalDefault`, etc. In a test process, none of that has run.

The fix is an `[AssemblyInitialize]` method that runs once per test-project load and replays the parts of `Program.Init` you actually need. This is the test-project equivalent of `Program.Main`:

```csharp
[TestClass]
public class TestSetup
{
    [AssemblyInitialize]
    public static void AssemblySetup(TestContext context)
    {
        ENV.UserSettings.Version10Compatible = true;
        ENV.Data.DateColumn.GlobalDefault = new Date(1901, 1, 1);
        ENV.UserSettings.InitUserSettings(
            @"C:\firefly\migration\Northwind\app.net\Northwind\Northwind.ini",
            new string[0]);
        ENV.Common.SuppressDialogs();
        Northwind.ApplicationCore.IAmRunningInTestMode = true;
    }
}
```

Three lines deserve attention:

- **`ENV.Common.SuppressDialogs()`** — without it, every migrated `MessageBox`, error dialog, or warning that fires during a test will block the whole run on a modal. This is the difference between a test suite that finishes and one you have to kill from Task Manager.
- **`ENV.UserSettings.InitUserSettings(...)`** — point it at the migrated app's actual `.ini` file (full path or relative to the test project). Without this, every `Entity` operation fails to find its connection.
- **`IAmRunningInTestMode = true`** — see next section. This is your hook for skipping `OnStart` work.

### Disabling `Application.OnStart` for tests

When migrated code calls a program from a different module, the framework executes `ApplicationCore.OnStart` first, exactly like Magic running the main program when you press F7 on a child task. If your `OnStart` shows a welcome dialog, sends an email, or pre-warms a cache, that fires on every test run.

`SuppressDialogs()` will not save you here, because user code can call `System.Windows.Forms.MessageBox.Show` directly, which is outside `ENV` control.

The pattern is to add a static flag to the application class and gate the `OnStart` body on it. Modify `ApplicationCore.cs` (the migrated file is regenerated, but a `partial class` extension in `my code/` survives re-migration):

```csharp
// In ApplicationCore.my.cs (your file, not migrated)
public partial class ApplicationCore
{
    public static bool IAmRunningInTestMode;
}

// Inside the migrated OnStart, guarded:
protected override void OnLoad()
{
    OnDatabaseErrorRetry = true;
    if (!IAmRunningInTestMode)
    {
        // expensive startup, welcome dialog, email send, etc.
    }
}
```

The series calls this "a ridiculously simple solution to a problem that troubles many people." It is. Do it once per app.

## Testing a BusinessProcess (program)

The most common shape: call a migrated `BusinessProcess` with parameters, then assert on the side effect (a CSV file written, a row inserted, a calculation stored).

The walk-through uses a program `Northwind.Orders.OrderCSV` that takes a `CustomerID` and writes `%output%orders<CustomerID>.csv`. The migrator generates `BusinessProcess` subclasses as `internal` by default; either flip it to `public` or use `[InternalsVisibleTo]`. The walk-through uses `public` for simplicity.

```csharp
[TestMethod]
public void TestCustomerWithOneOrderAndNoDetailsHasZeroSum()
{
    const string testCustomerId = "TSTID";

    // Arrange — clean slate
    var orders = new Northwind.Models.Orders();
    var details = new Northwind.Models.Order_Details();
    details.Delete(od => od.OrderID.IsEqualTo(1));
    orders.Delete(o => o.CustomerID.IsEqualTo(testCustomerId));

    orders.Insert(() =>
    {
        orders.OrderID.Value = 1;
        orders.CustomerID.Value = testCustomerId;
        orders.OrderDate.Value = new Date(2020, 1, 1);
        orders.RequiredDate.Value = new Date(2020, 1, 8);
    });

    // Act
    new Northwind.Orders.OrderCSV().Run(testCustomerId);

    // Assert
    AssertCSVResult(expectedLines: 1, expectedValues: new[] { "0.00" });
}
```

A few details that matter:

- **`OrderID` must allow inserts.** The migrator may emit `OrderID` as `DbReadOnly = true` assuming a SQL `IDENTITY` column. If your DB is not actually `IDENTITY`, either remove `DbReadOnly`, set `Identity = false` in the column, or use a known-free ID like `1` and let the test own it. The series hits this exact issue and resolves it by removing `DbReadOnly` from `OrderID`.
- **`CustomerID` width matters.** `Customers.CustomerID` is `NCHAR(5)`. A test ID like `"TESTID"` (6 chars) silently truncates and breaks downstream filtering. The series hits this too — `"TSTID"` works, `"TESTID"` does not.
- **Always include the filter column in `Delete`.** `details.Delete(od => 1 == 1)` does not delete nothing — it deletes everything. The series wipes a developer's local `Order_Details` table this way. Always pass a real predicate that references a column on the entity being deleted.

### Helper: `AssertCSVResult`

The CSV verification logic is repetitive. Extract it:

```csharp
string fileName;

[TestInitialize]
public void TestInit()
{
    const string testCustomerId = "TSTID";
    fileName = ENV.PathDecoder.DecodePath("%output%orders" + testCustomerId + ".csv");
    if (System.IO.File.Exists(fileName)) System.IO.File.Delete(fileName);

    // arrange common test data
    new Northwind.Models.Order_Details().Delete(od => od.OrderID.IsEqualTo(1));
    new Northwind.Models.Orders().Delete(o => o.CustomerID.IsEqualTo(testCustomerId));
    CreateOrderWithId(1, testCustomerId);
}

void AssertCSVResult(int expectedLines, params string[] expectedValues)
{
    System.IO.File.Exists(fileName).should_be(true, "result file was not found");
    using (var sr = new System.IO.StreamReader(fileName))
    {
        string line; int i = 0;
        while ((line = sr.ReadLine()) != null)
        {
            var cells = line.Split(',');
            cells[4].should_be(expectedValues[i]);
            i++;
        }
        i.should_be(expectedLines);
    }
}
```

`[TestInitialize]` runs before each test in the class — same idea as `[AssemblyInitialize]` but per-test.

## Testing a UIController

UIControllers are harder than BusinessProcesses because they expect a window. Two practical approaches:

1. **Don't.** Move the logic you want to test off the UIController and onto the `Entity`, `Type`, or a plain method. Test the method, not the controller. This is the dominant pattern in the series — the order-total calculation gets moved from a UIController inner class to `Orders.GetTotal()` so it can be tested directly.
2. **Run it headless via the underlying `BusinessProcess`.** Many "UI" controllers are really data flows with a screen attached. The `BusinessProcess` part runs without a UI if `SuppressDialogs()` is on and the controller does not require user interaction. Set parameters, call `.Execute()`, assert.

Trying to drive form events, button clicks, and grid scrolls from a test is possible but rarely worth it. Refactor outward instead.

## Testing an Entity (true unit test)

Methods you add to an `Entity` or a `Type` — `Orders.GetTotal()`, `Order_Details.GetLineTotal()`, `CustomerID.Exists()` — are the easiest things in the codebase to test, because they have no UI and minimal DB dependencies. From the series:

```csharp
[TestMethod]
public void TestBasicGetLineTotal()
{
    var od = new Northwind.Models.Order_Details();
    od.UnitPrice.Value = 10;
    od.Quantity.Value = 5;
    od.GetLineTotal().should_be(50);

    od.Discount.Value = 7;
    od.GetLineTotal().should_be(43);
}
```

No DB. No setup. Sub-millisecond. This is the kind of test you write hundreds of, and it is the kind that makes refactoring safe.

## Database setup: real DB or memory?

The series rejects in-memory mocking for migrated code. The reason: migrated apps are deeply tied to their database — direct SQL, stored procedures, views, inner-select columns (see `entities-and-data.md`). A mock `Entity` that does not hit SQL Server cannot exercise the actual code path the production app uses, so its tests are lying.

The accepted pattern is **real database, mock data**:

- Tests run against the same DB connection the app uses (often a developer-local copy of the production schema).
- Each test deletes rows for its own test ID, inserts the rows it needs, runs the code, and asserts. It never depends on data left by another test or by a developer browsing the app.
- `[TestInitialize]` does the per-test cleanup.

This catches integration bugs (wrong join, wrong filter, store-proc mismatch) that pure mocks miss, and the per-test setup keeps tests independent. The trade-off is that the first test in a run pays the DB connect cost (~600 ms in the series) — every subsequent test reuses the connection (~7 ms each).

## Common pitfalls

| Symptom | Cause | Fix |
|---|---|---|
| `Could not find connection named ...` | `Program.Init` never ran in the test process | Add `[AssemblyInitialize]` calling `InitUserSettings` |
| Test hangs on a dialog | Migrated code or `OnStart` shows a `MessageBox` | `ENV.Common.SuppressDialogs()` plus the `IAmRunningInTestMode` flag |
| Welcome screen appears at test start | `Application.OnStart` ran a UI init | Gate `OnStart` body on `IAmRunningInTestMode` |
| `Cannot insert duplicate key into Order` | An earlier failed test left a row behind | Run setup `Delete` with the right predicate, then `Insert` |
| Whole `Order_Details` table emptied | `Delete` predicate referenced a column not on the entity, so it filtered `1 = 1` | Always reference a real column: `od.Delete(o => o.OrderID.IsEqualTo(1))` |
| Test ID silently truncated | Used a 6-char CustomerID against `NCHAR(5)` | Match the column width, e.g. `"TSTID"` |
| `Insert` fails with `OrderID` complaint | Migrator emitted `DbReadOnly = true` expecting `IDENTITY` | Remove `DbReadOnly` from the column, or assign the ID explicitly |

## Profiling tests

`ENV.Utilities.Profiler` works inside tests just like in the running app. Wrap a slow test or a section of one in `Profiler.SaveTo(...)` and inspect the resulting `.xx` file in the profiler viewer to see every SQL statement issued. Group sections with `Profiler.StartContext("label") { ... }` to make the output readable. This is invaluable when a refactor moves a calculation from in-memory iteration to an inner-select column and you want to confirm the SQL actually changed.

## Workflow that the series demonstrates

1. Write 3–4 tests against the current migrated behavior (the "scaffolding").
2. Run them. Watch them pass.
3. Refactor — extract the calculation to `Entity.GetLineTotal()`, replace the inner class with `Entity.Sum`, swap iteration for an inner-select column.
4. Run the same tests. They either still pass (refactor was safe) or fail with a clear diff (you broke it; fix it now while the change is fresh).
5. Add unit tests against the new `Entity`/`Type` methods, since they are now testable in isolation.
6. Commit.

The whole cycle is seconds per iteration. That is the point.
