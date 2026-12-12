# Migrated Data Types — Number, Text, Date, Bool, Time

## When to read this

Read this when a migrated expression behaves differently than a normal C# expression would: dividing by zero does not throw, two strings that look equal compare unequal, a `Bool` shows three possible truth values, or a `Date` holds something the .NET `DateTime` cannot. This reference covers the four core migrated data types from the `Firefly.Box` namespace — `Number`, `Text`, `Bool`, `Date` — plus `Time`, and explains how each preserves the semantics of the original Magic uniPaaS application. It also covers the case-sensitivity quirk that surprises almost every migrated-app developer the first time they hit it. Pair this with `uicontroller-data` when you are looking at column values, and with `methods-and-parameters` when these types appear as parameters or return values.

## Why migrated types exist at all

The CLR ships perfectly good primitive types: `int`, `double`, `decimal`, `string`, `bool`, `DateTime`. Firefly Migration deliberately does not use them in migrated code. The reason is semantic preservation: the original Magic application relied on behaviors that .NET primitives do not provide, and a migration that silently changed those behaviors would silently change the application's results.

Three behaviors come up over and over:

1. **Null is a real value.** Every Magic field could be empty regardless of its type. .NET value types like `int` and `bool` cannot be null, and `DateTime` cannot represent an empty date.
2. **Divide-by-zero must not throw.** Magic returns the original numerator when the denominator is zero. A lot of migrated logic depends on this.
3. **Trailing-space and case rules differ from `string`.** Magic compared text by trimming trailing spaces. The original application's case sensitivity is also preserved.

The migrated types — `Number`, `Text`, `Bool`, `Date`, `Time` — are all reference types (classes, not structs) defined in `Firefly.Box`. Because they are classes, they are nullable by default. The `ENV.Data.NumberColumn`, `TextColumn`, `BoolColumn`, and `DateColumn` wrap them as model columns and add migration-specific behavior on top.

## Number

### Magic semantics

In Magic, a numeric field could be empty, and arithmetic on an empty operand or a divide by zero produced a defined, non-fatal result. There is no `int` vs `double` vs `decimal` distinction in the source — there is just "numeric, with this format string."

### Migrated C#

`Firefly.Box.Number` is a class. It is nullable. The field types `NumberColumn` and the typed alias `Northwind.Types.Amount` (defined in `tmp/Dotnet/NorthwindBase/Types/Amount.cs`) both wrap it:

```csharp
public class Amount : NumberColumn
{
    public Amount(string name = "Amount", string format = "5.2CZ +$;", string caption = null)
        : base(name, format, caption) { }
}
```

The format string `"5.2CZ +$;"` is the original Magic picture preserved verbatim.

### The divide-by-zero behavior

The single most distinctive Number behavior, demonstrated in `01_Demo-Number.md` and its video:

```csharp
Number i = 5;
var result = i / 0;     // result == 5, no exception
```

Compare with the .NET primitive equivalent:

```csharp
int i = 5;
var result = i / 0;     // System.DivideByZeroException
```

The migrated runtime returns the numerator unchanged when the denominator is zero. Many migrated calculations depend on this — totals, averages, allocation formulas — and changing it would change results. Do not "fix" this by introducing `int` or `decimal`.

### Null

Because `Number` is a class:

```csharp
Number n;        // n is null until assigned
n = 5;           // n now holds 5
n = null;        // legal — n is empty again
n = 5.5;         // legal — Number is not integer-typed
```

A `NumberColumn` value starts null and stays nullable unless you set `DefaultValue` or bind it to a non-null expression.

### Formatting and parsing

Number exposes `ToString` overloads that take a Magic-style picture string:

```csharp
Number n = 3;
n.ToString("3.2");        // "3.00" — three digits left, two right
n.ToString("3.2P0");      // padded with zeros
```

Parsing back from a string is `Number.Parse`, the migrated equivalent of Magic's `StrToNum` / `Str` function:

```csharp
var n = Number.Parse("3.2", "1.1");
```

The second argument is the format the input string is in, not the format the result will print as.

### Casting from other migrated types

`NumberColumn.Cast` (in `tmp/Dotnet/ENV/Data/NumberColumn.cs`) accepts not only numeric input but also `Time` and `Date`, routing them through `UserMethods.ToNumber`. That is how Magic-style implicit conversions between Date/Time and Number are preserved — for example, treating a date as days since the Magic epoch.

## Text

### Magic semantics

In Magic, a Text field has a fixed maximum length and is trailing-space-insensitive when compared. `"a"` and `"a  "` are the same value.

### Migrated C#

`Firefly.Box.Text` is a class, nullable, and overrides equality so that trailing spaces do not matter. The migrated `TextColumn` (`tmp/Dotnet/ENV/Data/TextColumn.cs`) adds storage type, length-aware semantics, and the `DbCaseInsensitive` switch.

The contrast with `string` is shown directly in `02-Demo-Text.md`:

```csharp
using Firefly.Box;
using System.Diagnostics;

class DemoText
{
    public void Run()
    {
        string s1 = "a";
        string s2 = "a  ";
        Text   t1 = "a";
        Text   t2 = "a  ";

        if (s1 == s2)
            Debug.WriteLine("Strings are equal");
        else
            Debug.WriteLine("Strings are not equal");

        if (t1 == t2)
            Debug.WriteLine("Texts are equal");
        else
            Debug.WriteLine("Texts are not equal");
    }
}
```

Output: `Strings are not equal` and `Texts are equal`. If you change a `Text` to `string` in a migrated method, you will silently change comparison behavior on every value that has trailing spaces — and Magic-stored values frequently do, because of fixed-length storage.

### Useful Text members

- `Length` — character count.
- `Trim`, `TrimStart`, `TrimEnd` — same as `string`, return `Text`.
- `Substring`, `Remove`, `Replace`, `Reverse`, `ToLower`, `ToUpper` — `string`-style.
- `ToString(format)` — accepts a Magic picture, e.g. a phone-number mask.
- `Text.IsNullOrEmpty(t)` — handles null gracefully, mirrors `string.IsNullOrEmpty`.

```csharp
Text phone = "5551234567";
phone.ToString("(###) ###-####");   // formats with picture
```

### Storage type

`TextColumn` has a `StorageType` property (`Ansi`, `AnsiFixedLength`, `Oem`, `Unicode`, etc., from the `TextStorageType` enum). The migration picks one based on the original Magic field's storage; do not change it casually because it controls how the value is read from and written to the database.

## Bool

### Magic semantics

In Magic, a Logical field has three states: True, False, and Empty (null). Empty is treated as False in conditionals.

### Migrated C#

`Firefly.Box.Bool` is a class — capital B, in `Firefly.Box`. It is nullable and accepts assignment from `null`, `true`, or `false`. The lowercase `bool` is the .NET `System.Boolean` struct and is not nullable.

From `03-Demo-Bool.md`:

```csharp
using Firefly.Box;
using System.Diagnostics;

class DemoBool
{
    public void Run()
    {
        bool b1 = false;
        Bool b2 = null;
        Bool b3 = true;
        Bool b4 = false;

        if (b3)
            Debug.WriteLine("b3 is true");
        if (!b4)
            Debug.WriteLine("not b4 is actually true - because b4 is false");
        if (b2)
            Debug.WriteLine("b2 is null and is regarded as true");
        else
            Debug.WriteLine("b2 is null and is regarded as false");
    }
}
```

Output includes the third branch printing "b2 is null and is regarded as false" — when a `Bool` is null and you use it in an `if`, it goes to the false branch. The same applies inside `&&` and `||` operators on `Bool` values.

You cannot assign `null` to lowercase `bool`:

```csharp
bool b = null;       // compile error: non-nullable value type
Bool B = null;       // legal
```

### When you see Bool in migrated code

A common pattern from `NumberColumn.cs` and `TextColumn.cs`:

```csharp
public Bool WasChanged { get { return UserMethods.InternalVarMod(this); } }
```

`WasChanged` is a `Bool` (capital B) precisely because the underlying tri-state semantic matters: a column that has never been touched is conceptually different from one that was set to `false`. Treating these the same by collapsing to `bool` would lose information.

## Date

### Magic semantics

In Magic, a Date field can be empty (the so-called "0000/00/00 date"), and many migrated programs use that empty date as a sentinel — for example, "no shipped date yet" — and check it with `Date == 0` in the original code.

### Migrated C#

`Firefly.Box.Date` is a class, nullable, day-precision (no time component). Compare with `System.DateTime`, which is a struct, has time-of-day, and cannot represent the all-zero date — `new DateTime(0, 0, 0)` throws `ArgumentOutOfRangeException`. From `04-Demo-Date.md` and the transcript:

```csharp
DateTime dt;        // defaults to 0001-01-01
Date     d;         // null

DateTime bad = new DateTime(0, 0, 0);   // throws
Date     ok  = new Date(0, 0, 0);       // legal — empty date
```

`Northwind.Types.Date` (`tmp/Dotnet/NorthwindBase/Types/Date.cs`) sets `DefaultValue = Firefly.Box.Date.Empty` so a fresh column starts on the empty date rather than a real one — preserving the original Magic default.

### Useful Date members

- `Date.Now` — current date (no time). Compare `DateTime.Now`, which returns a date *and* time; arithmetic on `Date.Now + 2` adds two days.
- `Date.Empty` — the all-zero sentinel.
- `BeginningOfMonth`, `EndOfMonth`, `BeginningOfYear`, `EndOfYear`, `DayOfWeek`, `Day`, `Month`, `Year` — properties for date arithmetic without manual math.
- `Date.IsNullOrEmpty(d)` — true for both `null` and the all-zero sentinel.
- `Date.Parse("1976...", format)` — Magic-style parse with explicit picture.

`ShowOrders.cs` uses `Date.Now` to default the order date and to push a required date forward:

```csharp
Columns.Add(Orders.OrderDate).BindValue(() => Date.Now);
Columns.Add(Orders.RequiredDate).BindValue(() => Date.Now + 2);
```

### Why Date.IsNullOrEmpty exists

A migrated check like `if (Orders.ShippedDate == null)` would miss values that are the all-zero date but not actually null in storage. The original Magic code checked `Date = 0`. `Date.IsNullOrEmpty` covers both, and you should reach for it instead of `== null` when the original logic was about emptiness rather than strict null.

## Time

### Magic semantics

A separate Time field, hour/minute/second precision, no calendar component.

### Migrated C#

`Firefly.Box.Time` is a class. From `05-Demo-Time.md`:

```csharp
class DemoTime
{
    public void Run()
    {
        Time t   = new Time(8, 30, 25);
        var  now = Time.Now;
    }
}
```

Useful members: `Time.Now`, `Time.StartOfDay`, `Time.IsNullOrEmpty`, plus `Hour`, `Minutes`, `Seconds`. The transcript notes that `Time` values can also flow through `Date.Cast` and `Number.Cast` — Magic allowed implicit numeric/date/time conversions, and the migrated columns preserve that.

## Case sensitivity and string comparison

This is the single most reported "bug that isn't a bug" in migrated applications, documented in `70-Why-Migrated-Application-is-Case-Sensitive-when-Comparing-Text/index.md`.

### The scenario

You filter the Orders grid by `ShipCity = "LONDON"`. The grid shows nothing. Run the same SQL by hand against the database and dozens of rows come back. Filter by `"London"` instead and they appear.

### Why it happens

The original Magic application was case-sensitive when comparing text — that was its default. A migration must preserve behavior, so the migrated runtime *also* compares case-sensitively, even when the underlying database is case-insensitive. After the database returns rows that match the SQL filter, the application **revalidates** those rows in memory using the original case-sensitive comparison and discards anything that does not match exactly. The SQL run by hand skips that revalidation step.

### Three ways to fix it

The choice depends on scope: one column, one controller, or the whole app.

**Per database column.** Set `DbCaseInsensitive` on the model's `TextColumn`. The runtime then uses `ENV.Common.IgnoreCaseTextComparer` for that column's comparisons (see `tmp/Dotnet/ENV/Data/TextColumn.cs`):

```csharp
public readonly TextColumn ShipCity = new TextColumn("ShipCity", "20")
{
    AllowNull = false,
    DbCaseInsensitive = true
};
```

**Per controller.** Convert the controller's `Where` clause into a `SqlWhere`, which runs entirely in the database and skips in-memory revalidation. Useful when one screen needs case-insensitive filtering but the rest of the application's case-sensitive behavior is correct.

**Globally, for the whole application.** Call `ENV.Common.SetAsCaseInsensitive()` from `Program.Main()`. This swaps the global `Text.TextComparer` and the in-memory database default. The method returns an `IDisposable`, so you can also scope it tightly:

```csharp
using (ENV.Common.SetAsCaseInsensitive())
{
    // text comparisons inside this block are case-insensitive
}
```

After the global change, equality on `Text` values ignores case, plus trailing spaces.

### Why this matters when reading code

When you see `Text` equality (`==`, `.Equals`, `IsEqualTo` filters) in migrated code, do not assume `string`-style ordinal comparison. Trailing spaces are ignored; case is honored or ignored depending on `DbCaseInsensitive`, the global comparer, and whether the comparison happens in SQL or in memory. If a filter behaves unexpectedly, the question to ask first is "what comparer is in scope here?", not "is the data wrong?"

## Quick reference: idiomatic-C# vs migrated equivalents

| You see in migrated code | Idiomatic .NET equivalent | Key behavioral difference |
| --- | --- | --- |
| `Number` | `decimal?` / `double?` | divide-by-zero returns numerator, not exception |
| `Text` | `string` | equality ignores trailing spaces; case rules configurable |
| `Bool` | `bool?` | `null` evaluates as `false` in conditionals and logical ops |
| `Date` | `DateTime?` (date-only) | supports the all-zero "empty" date as a sentinel |
| `Time` | `TimeSpan` | independent of calendar; `Time.Now` gives wall-clock time |

When you are tempted to "modernize" by replacing a migrated type with its primitive equivalent: don't, unless you have audited every comparison, every divide, every null check, and every comparison-by-format that touches the value. The migrated types exist precisely so this audit is unnecessary.
