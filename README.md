# Weather Station Data Pipeline

A .NET console application that ingests, validates, analyses and archives readings from multiple weather stations.

## Overview

The pipeline takes in raw readings from several (simulated) weather stations, stores them, raises alerts, produces reports, and archives the data. Key techniques and where they are used:

| Technique | Where it is used |
|---|---|
| **Generics** | One reusable storage abstraction that works for stations, readings and alerts alike |
| **Delegates & events** | Stations or the importer *announce* things (a reading arrived, a value looks wrong, a station went silent); alert handlers *subscribe*. Alert rules are passed in as behaviour, not hard-coded |
| **LINQ** | Reports: averages per station, extremes per day, grouping, top-N, "which stations broke a rule most often" |
| **Streams** | Import large text files line by line without loading them whole; export a compact **binary archive** and read it back |
| **Exceptions** | Bad lines in the input (wrong number format, missing fields, impossible values): a defined policy for what is fatal and what is skipped and logged |
| **Threading** | Import several station files **at the same time**, with a shared progress counter, a thread-safe logger and cancellation. Implemented with dedicated threads and with the thread pool, with a performance comparison |
| **Tests** | Every layer except the console UI |

A built-in **data generator** creates large sample files (100k lines per station) with deliberately broken lines, used for streaming, error-handling and performance testing.

## Folder and file structure

```
WeatherPipeline/
├── WeatherPipeline.sln
├── README.md                      ← what it does, how to run, design decisions
├── Directory.Build.props          ← settings for every project: warnings are errors
├── data/                          ← generated sample files (git-ignored)
├── src/
│   ├── WeatherPipeline.Core/      ← class library: all the logic, no Console calls
│   │   ├── Models/                ← the domain types (a reading, a station, an alert)
│   │   ├── Storage/               ← the generic storage abstraction + implementation
│   │   ├── Parsing/               ← turning one text line into a model; validation
│   │   ├── IO/                    ← streaming file reader, binary archive writer/reader
│   │   ├── Alerts/                ← event publisher, rule definitions, alert handlers
│   │   ├── Reports/               ← LINQ queries, each report a small focused unit
│   │   ├── Processing/            ← concurrent import: threads version, pool version
│   │   ├── Logging/               ← thread-safe logger
│   │   └── Generation/            ← the sample-data generator
│   └── WeatherPipeline.App/       ← console app: only input/output and wiring
│       ├── Program.cs             ← Main: build the pieces, run the menu, done
│       └── Menu/                  ← one file per command (import, report, archive…)
└── tests/
    └── WeatherPipeline.Tests/     ← xUnit; folders mirror Core's folders
```

### Guiding rules

- **One type per file, file name = type name.**
- **Core never touches the console.** It takes things in (paths, writers, rules) and returns results. That's what makes it testable.
- **`Main` only wires things:** create the objects, connect events, start the menu. If `Main` grows past a screen, logic has leaked into it.

## How code is shared across files and projects

1. **The project file decides what's compiled together.** A modern (SDK-style) `.csproj` automatically includes **every `.cs` file in its folder and all subfolders**. They're compiled together into one assembly (one `.dll` or `.exe`). So a class in `Models/Reading.cs` is already "seen" by `Program.cs` in the same project, with nothing to list or include. Moving a file into a subfolder changes nothing for the compiler; folders are only for humans.
2. **Namespaces are just names, not locations.** Each file declares which namespace its types belong to. Code in another namespace refers to them either by the full name or, normally, with a `using` directive at the top of the file. By convention the namespace mirrors the folder path (`WeatherPipeline.Core.Models`), but the compiler doesn't require it.
3. **Access modifiers decide who's allowed to use a type.** `internal` (the default for a top-level type) means "only inside this project". `public` means "any project that references this one". `private` hides members inside their class.
4. **Separate projects need an explicit reference.** Because the logic is in a separate project (`Core`), the `App` project must declare a **project reference** to it, and so must the test project. Only `public` types cross that boundary. (`InternalsVisibleTo` can expose `internal` types to the test project.)

**Checklist when "it can't find my class":** Is the file in a project that's compiled? Is there a project reference? Is the type `public`? Is there a matching `using`?

## Build, run and test

Needs the .NET 10 SDK. From the repository folder:

```
dotnet build
dotnet test
dotnet run --project src/WeatherPipeline.App
```

A first tour: choose 1 (generate) and press Enter at every question, then 2 (import) and Enter, then 3 (reports). Enter always accepts the value in square brackets. Generated files go to `data/`, which Git ignores.

Ctrl+C during an import cancels the import. At the menu it closes the app.

Rejected lines, silent stations and import summaries are logged to `data/pipeline.log`. Each start of the app begins a new log.

### Demo (about 5 minutes)

| Step | Type | Shows |
|---|---|---|
| 1 | `1`, Enter, Enter, `1000000`, Enter, Enter | Generating five large files |
| 2 | `2`, Enter, `3`, then Ctrl+C after about a second | Alerts as they happen, live progress, cancelling; the summary says what finished |
| 3 | `0`, start again, `1`, then Enter five times | Back to the normal size: five files of 100,000 lines |
| 4 | `2`, Enter, `1`; then `2`, Enter, `2`; then `2`, Enter, `3` | The three ways to import, with their times. Nothing is stored twice |
| 5 | `3`, then `1` to `6`, then `0` | Every report |
| 6 | `4`, Enter | Alerts per rule and the latest ones |
| 7 | `5`, Enter, then `0` | Saving the archive, then leaving the app |
| 8 | Start again, `6`, Enter, `3`, `1` | The archive restores the same data |
| 9 | `0`, `abc`, then `2`, `nope.csv`, Enter | Wrong input shows a message and returns to the menu |

## Input format

One UTF-8 text file per station. The first line is exactly this header, followed by one reading per line:

```
StationId,Timestamp,TemperatureC,HumidityPct,PressureHPa,WindSpeedMs
ST-01,2026-01-01T00:00:00Z,11.4,59.6,1013.0,4.8
ST-01,2026-01-01T00:01:00Z,11.4,59.6,1012.9,5.0
ST-01,2026-01-01T00:02:00Z,11.4,59.6,1012.8,4.9
```

| Field | Valid values |
|---|---|
| StationId | 1 to 16 characters, the same in the whole file, case-sensitive |
| Timestamp | `yyyy-MM-ddTHH:mm:ss`, optional fraction, then `Z` or `+00:00` |
| TemperatureC | -60 to 60 |
| HumidityPct | 0 to 100 |
| PressureHPa | 870 to 1085 |
| WindSpeedMs | 0 to 120 |

The decimal separator is a point. Spaces around a field are ignored. There is no quoting.

| Kind of problem | Meaning |
|---|---|
| `WrongFieldCount` | Not exactly six fields |
| `EmptyField` | A field is empty or only whitespace |
| `InvalidFormat` | A number or date cannot be parsed, or the time is not UTC |
| `OutOfRange` | A value is outside its valid range, the id is too long, or the line is longer than 10,000 characters |
| `EmptyLine` | The line is empty or only whitespace |
| `StationMismatch` | The id is not the file's station |

### Generated data: visual check

Station `ST-01`, 2 January, from 5 stations × 100,000 lines, 10% broken, seed 42. One reading every two hours (02:00 is a broken line, so 02:01 is shown). Temperature follows the day and the other values drift:

| Time | °C | % | hPa | m/s |
|---|---|---|---|---|
| 00:00 | 14.3 | 49.1 | 1015.3 | 1.2 |
| 02:01 | 11.7 | 50.6 | 1015.5 | 4.0 |
| 04:00 | 11.7 | 46.5 | 1015.1 | 4.1 |
| 06:00 | 13.3 | 48.5 | 1014.2 | 6.2 |
| 08:00 | 16.3 | 49.7 | 1014.3 | 4.2 |
| 10:00 | 19.2 | 48.7 | 1012.5 | 5.6 |
| 12:00 | 20.5 | 48.3 | 1011.4 | 4.8 |
| 14:00 | 21.0 | 52.3 | 1011.8 | 5.2 |
| 16:00 | 20.3 | 53.7 | 1010.8 | 4.3 |
| 18:00 | 18.7 | 52.8 | 1010.7 | 4.3 |
| 20:00 | 17.7 | 53.8 | 1010.1 | 4.4 |
| 22:00 | 15.2 | 54.2 | 1009.4 | 5.7 |

## Design decisions

### Day 1: models and storage

- **Models cannot change after creation.** The constructor checks every value and there are no setters, so a reading that exists is valid. If it could change, it could become invalid, or its key could stop matching the one it is stored under.
- **Models are sealed records.** Two readings with the same values are equal, which the archive round-trip test needs.
- **Measurements are `double`.** Sensor values are approximate, and a `double` takes half the space of a `decimal`. `NaN` and infinity are rejected.
- **Timestamps are `DateTimeOffset` with offset zero.** Anything else is refused, so a local time cannot slip in.
- **Keys.** Station: its id. Reading: station id + timestamp, so two stored readings cannot share a key. Alert: station id + timestamp + rule name, because one reading can break several rules. Ids are case-sensitive.
- **Duplicate key: the first item stays and `TryAdd` returns `false`.** A bad line must never stop an import, so this is not an exception, and the caller can still count and report it.
- **Missing key: `TryGet` and `Remove` return `false`.** Not finding something is a normal outcome.
- **Storage is given a function that extracts the key.** One generic type serves every model, and models need no storage interface.
- **Listing and filtering return copies,** so callers cannot alter the store's collection, and the store can change while they loop.
- **The store is safe to use from several threads** (since day 6, see there).

### Day 2: generator, parsing and errors

- **A bad line is a value, an unusable file is an exception.** Bad lines are expected, and 10% of 100,000 lines would make exceptions slow, so the parser returns a `ParseResult` that holds either a reading or a rejection. A missing, unreadable, empty or wrongly headed file throws `StationFileException`; the importer catches only that type, reports the file and goes on. Any other exception is a bug and is not hidden.
- **A blank path is a bug in the caller, not a bad file.** A null, empty or whitespace-only path throws `ArgumentException` straight away and is never turned into `StationFileException`. Otherwise a bug would be reported as "file cannot be opened" and someone would go looking at files that are fine. Text typed by the user is checked by the console app before it reaches Core (FR-U2). A well-formed path that leads nowhere (missing, locked, a directory) is still a bad file. The importer checks every path before importing any, so a bug has no half-done effects. The reader checks its path when it is called, not when the loop starts, because a check inside an iterator would only run at the first loop step.
- **Each rejected line has one kind: the first problem found.** Order: empty line, field count, empty field, format, range, station. Counts per kind therefore add up to the number of rejected lines.
- **`12,5` counts as a wrong number of fields.** The separator is also a comma, so it cannot be told apart from two fields.
- **The file's station is the most common id in its first 100 lines.** If the first line decided, one wrong first line would reject all the others. A fixed number of lines keeps memory use constant.
- **If a file fails part-way, readings already delivered are kept.** Each one is valid, and the result says the file was not finished.
- **The importer is told what to do with readings and rejections** (two delegates), so it does not depend on storage or logging and need not keep every result in memory.
- **The valid ranges are in one place,** `ReadingLimits`, used by the models, the parser and the generator.
- **Time order inside a file is not checked,** because it is not one of the six kinds of problem.
- **One seeded random generator produces everything,** in a fixed order, with a fixed line ending, culture and start date. This makes the files identical every time.
- **The number of broken lines is exact and the kinds take turns,** so every kind occurs. Settings that give fewer than six broken lines per file are refused, unless the share is zero.

### Day 3: streaming import and binary archive

- **The import never holds more than one line, apart from the first 100.** The reader yields one result at a time and the importer only counts. Readings go wherever the caller sends them, so the import itself keeps nothing.
- **Every file gets a summary:** lines read, accepted, rejected per kind (all six kinds listed, zeros too) and duration. "Lines read" means lines after the header, so it always equals accepted + rejected. A file that stops early still gets a summary, with its error.
- **The summary is a class, not a record.** It holds a dictionary and a duration, so value equality would mean nothing.
- **Archive layout.** A 16-byte header holds the letters `WPAR`, the format version and the body length. Then comes the body: each station id once, then per reading a station index, the UTC ticks and four `double`s (41 bytes). The file ends with a SHA-256 hash of the body.
  - **Letters:** a file of another type is refused before anything else is read.
  - **Version:** first in the header after the letters, so a future format can change everything after it. Any version other than 1 is refused.
  - **Body length:** a truncated file is detected and reported as truncated, instead of failing somewhere in the middle.
  - **Hash:** a changed byte anywhere is detected. A plain sum could miss two changes that cancel out.
- **Values are stored exactly** (all 64 bits of each `double`, and ticks rather than text), so a round trip gives identical readings. Storing values as `float` or as tenths would be smaller but would change some values.
- **Station ids are stored once,** not once per reading. This saves 5 bytes per reading and is why the archive is smaller than the text.
- **Loading is all or nothing.** The header, the length and the hash are checked before any reading is built, and the list is returned only at the end. Each reading goes through its constructor again, so even a faulty writer cannot create an invalid one.
- **Saving writes a temporary file and then renames it,** so a failed save never leaves a half-written archive or destroys the previous one.
- **Problems with an archive throw `ArchiveException`,** with a message for the user. As on Day 2, only file-related errors are converted. Anything else is a bug and is not hidden.
- **The order of readings is kept,** so the loaded list equals the saved list item by item.

### Day 4: events and alert rules

- **One publisher, `PipelinePublisher`, sits between the importer and everything else.** Its `Accept` and `Reject` methods are the two delegates the importer already takes (`new StationFileImporter(publisher.Accept, publisher.Reject)`), so the importer did not change. Storage, logging and the console subscribe to the publisher's events instead.
- **Four events:** `ReadingAccepted`, `LineRejected`, `StationSilent` and `AlertRaised`. They use the standard `EventHandler<T>` shape (sender + arguments), so any .NET developer recognises them and new fields can be added to an arguments class without breaking handlers.
- **Events, not a list of callbacks.** The `event` keyword lets outsiders only subscribe (`+=`) and unsubscribe (`-=`). They cannot raise the event or remove other handlers. Any number of handlers can subscribe or unsubscribe at run time, including from inside a handler: a multicast delegate cannot change, so a raise that has already started still calls the list it began with.
- **A rule is a small object holding a name and a delegate (`Func<RuleContext, string?>`).** A plain delegate would be enough to check a reading, but every alert must say which rule it broke, and a delegate has no name. An interface would make each new rule a new class. With this shape a new rule is one lambda, and the publisher never changes (FR-E3). The delegate returns the reason, or null when the rule holds, so one call both checks and explains.
- **Limits are parameters of factory methods** (`AlertRules.TemperatureAbove(30)`, `WindAbove(15)`, `SilentLongerThan(10 min)`). The limit is part of the rule's name, for example `TemperatureAbove(30)`. Two rules of one kind with different limits can then run side by side without sharing alert keys. Two rules with exactly the same name are refused.
- **"Above" means strictly above.** A value equal to the limit does not raise an alert.
- **A rule sees the new reading and the station's previous one (`RuleContext`).** This is enough for the silent-station rule and for rules about change, such as a temperature jump. The publisher keeps only the latest reading per station, so memory grows with the number of stations, not readings.
- **Silence is measured between readings, not against the clock.** The data is historical, so "now" means nothing. A station counts as silent when its next accepted reading comes more than the threshold after the previous one. The alert carries the time of the reading that ended the silence, because that is when it was noticed. A rejected line does not count as hearing from the station. Time going backwards is not a silence.
- **`StationSilent` and the silent-station rule both exist.** The event is a happening the pipeline always announces (FR-E1), with its own threshold. The rule is optional, has its own limit, and produces a stored `Alert` that reports can count.
- **Order of events for one reading:** `ReadingAccepted`, then `StationSilent` if there was a gap, then one `AlertRaised` per broken rule, in rule order.
- **If a handler or a rule throws, the import stops and the exception is not hidden.** This follows the Day 2 policy: bad data is expected and handled, but an exception from our own code is a bug. Swallowing it would leave a store or a log silently incomplete. The publisher saves the station's last reading before raising any event, so its own state is still correct after an exception.
- **The publisher is safe to use from several threads** (since day 6, see there).

### Day 5: reports

| Report | Built from | Rows |
|---|---|---|
| `StationTemperatureReport` (FR-R1) | readings | Average, minimum and maximum temperature per station |
| `DailyTemperatureReport` (FR-R2) | readings | Highest and lowest temperature per station per day |
| `WindiestReadingsReport` (FR-R3) | readings, N | The N readings with the most wind, across all stations |
| `TopRuleBreakersReport` (FR-R4) | alerts | Per rule, the station or stations that broke it most often |
| `RejectedLinesReport` (FR-R5) | import summaries | Rejected lines per file and kind of problem |
| `HourlyReadingsReport` (FR-R6) | readings | Number of readings per station per hour of the day |

- **A report is one static method that takes items and returns rows.** It has no state, so it needs no object. It takes an `IEnumerable<T>` rather than the store, so a test can pass a small array.
- **Reports return data, not text.** Text would force tests to compare formatted strings and would decide number formats inside Core. The console app will turn rows into text.
- **The result is a finished list, not a running query.** A LINQ query runs again each time it is looped over, so its answer could change after the report was made.
- **The order of rows is always defined.** The store promises no order, so each report sorts its own rows. Ids are compared by character code (`StringComparer.Ordinal`), so the order is the same on every machine.
- **The average does not depend on the order of readings.** Adding `double`s in another order can change the last digit, so temperatures are sorted before they are added. A concurrent import (FR-C4) can then be compared exactly. The price is one sort per station.
- **Days and hours are UTC,** like the timestamps.
- **Top N: equal winds are ordered by time, then station.** The list never has more than N rows, so a tie at the end is cut. An N larger than the data returns everything. An N below 1 is a bug in the caller and throws; the console app checks what the user types.
- **Ties for a rule: every tied station gets a row.** Picking one would be arbitrary and would hide the others. A rule that nobody broke has no row, because the report sees only alerts.
- **Zeros are shown** for kinds of problem and for hours, because "no readings at 03:00" is information. A day without readings has no row: it has no highest or lowest temperature.
- **Rejected lines are counted from the import summaries,** which already hold the counts, so the rejected lines need not be kept in memory. If one path was imported twice, its counts are added.
- **No data gives an empty list** (FR-R7). `Average`, `Min` and `Max` throw on an empty sequence, but they only run inside a group, and a group always has at least one item.

### Day 6: concurrent import and logging

- **Each file is imported by one thread, and different files run at the same time.** The readings of a file stay in order, which the silence rule needs. Splitting one file would need its line numbers and its station to be known in advance.
- **Two versions share everything except how the work is started.** `ThreadImporter` creates up to 32 threads, and each takes the next file until none are left. `PoolImporter` gives every file to the thread pool. Both are a `ConcurrentImporter`, and both run the same test class.
- **A lock protects data only while it is being used.** The store locks around each dictionary call. The publisher locks only to swap a station's last reading. Rules and event handlers run outside the lock, so a slow handler does not hold up the other threads.
- **Handlers must therefore be thread-safe.** In a concurrent import they run on the import threads, several at once. The stores and the logger are, and the alert counter uses `Interlocked`.
- **Progress uses `Interlocked.Increment`.** `lines++` is three steps (read, add, write). Two threads could read the same number and one line would be lost. `Interlocked` does it in one step, so the final figure is exact. The console reads the figure ten times a second on a timer, so showing it does not slow down the import.
- **A cancelled import reports every file:** finished, stopped part-way (with its counts so far), or not started. Each thread checks between two lines, so each file stops after at most one more line.
- **A bug on an import thread reaches the caller.** An exception that leaves a thread ends the whole process. It is caught, the other files are stopped, and it is thrown again where `Import` was called. This is the Day 2 policy again: bad lines are logged and skipped, an unusable file stops only itself, and only a bug stops the whole run.
- **Same results as one at a time, if each station has one file,** as the input format says. If two files held the same station and time with different values, the first to arrive would win, and that can differ between runs.
- **Archives are sorted by station and time before saving,** so the same readings always give the same file, whichever way they were imported.
- **The logger gets a function that says where entries go** (FR-L3). The app passes a file, tests pass a list. It calls that function for one entry at a time, so the function need not be thread-safe. The clock can be replaced too, so a test knows the exact time.
- **If the log file cannot be opened, the app says so and runs without one.** A log is useful, but not worth refusing to start.

### Day 7: console app and robustness

- **`Program.cs` does three things:** it creates the objects, connects the events and starts the menu. Everything the user sees is in `Menu/`, one file per command.
- **A menu item is a title and an `Action`.** `ConsoleMenu.Run` is itself an `Action`, so the report menu is just another item of the main menu.
- **Wrong input throws `UserInputException`, and only the menu catches it.** It shows the message and returns to the menu (FR-U2). Commands stay a straight list of steps. File errors (`ArchiveException`, `IOException`, `UnauthorizedAccessException`) are handled in the same place. Any other exception is a bug and is not hidden, as in Core.
- **The import command subscribes to `AlertRaised` only while it runs,** to print alerts as they happen. It prints the first 10 and counts the rest, because thousands of lines would hide the summary. All alerts are stored.
- **Loading an archive adds to the stored readings; it does not replace them.** Readings already stored are skipped, so nothing is lost or doubled. The archive holds only readings, so they go through the publisher like an import, and the alerts are found again. Rejected lines are not in the archive, so that report covers only files imported since the app started.
- **The culture is set to invariant once, at the start,** so numbers look the same on every machine and match the input files.
- **Cancelling uses a `CancellationToken`, checked before every line.** The import stops between two lines, so a reading is either fully handled or not at all. Ctrl+C only sets the token. Killing the work instead could leave a reading half-stored.
- **A cancelled import returns its results; it does not throw.** The user asked for it, so it is not an error, and an exception would lose the summary. Every file has a result: finished, cancelled part-way with its counts so far, or cancelled before it started. Readings already stored are kept, and importing again adds only the missing ones.
- **A line is cut at 10,000 characters and rejected.** `StreamReader.ReadLine` would load a huge file without line breaks as one line and run out of memory. `BoundedLineReader` skips the rest of such a line, and the import goes on (NFR-8).
- **Device names such as `con` and `nul` are refused as paths.** On Windows `con` is the keyboard, so importing it would wait for ever.
- **Warnings are errors in every project,** set once in `Directory.Build.props`. NuGet's security messages stay warnings, because they depend on the network and the date, and would break a build whose code did not change.
- **A test checks that Core does not use the console** (NFR-1), by looking at the assemblies Core was compiled against.

## Measured numbers

From `StreamingMeasurementTests` (run them with `dotnet test --filter "FullyQualifiedName~StreamingMeasurementTests" --logger "console;verbosity=detailed"`). Machine: the author's Windows 10 PC, .NET 10, Debug build.

**Memory during import (FR-I1).** Live managed memory after a full garbage collection, sampled every 50,000 lines, minus the amount before the import. Readings are counted and dropped, so only the import itself is measured.

| File | Size | Peak extra live memory |
|---|---|---|
| 100,000 lines | 4.4 MB | 21 KB |
| 1,000,000 lines | 44.5 MB | 21 KB |

Ten times the data uses the same memory: the reader's buffer and the first 100 lines.

**Archive size (FR-A2).** 5 stations × 100,000 lines, 10% broken, seed 42. Of these lines, 450,000 are valid readings.

| | Bytes |
|---|---|
| Text files | 23,486,124 |
| Archive | 18,450,087 (79%) |

The text includes the broken lines, which are not archived. Per valid reading, the archive takes 41 bytes and a text line about 48.

**Import times (FR-C6, NFR-7).** 5 × 100,000 lines, 10% broken, Release build, 32 logical processors. Median of 5 runs, with the fastest and slowest in brackets. "Full import" includes storing the readings, the rules and the alerts. Run it with `dotnet test -c Release --filter "FullyQualifiedName~ImportTimingTests" --logger "console;verbosity=detailed"`, and set the environment variable `DOTNET_gcServer=1` for the last column.

| Version | Reading and parsing only | Full import, normal GC | Full import, server GC (used by the app) |
|---|---|---|---|
| One file at a time | 315 ms (313 to 323) | 535 ms (524 to 562) | 468 ms (454 to 483) |
| Dedicated threads | 81 ms (78 to 85) | 360 ms (345 to 384) | 232 ms (204 to 246) |
| Thread pool | 83 ms (81 to 87) | 358 ms (343 to 361) | 227 ms (206 to 230) |

- **Both concurrent versions are about twice as fast as one at a time,** and far below the limit of 10 s.
- **Threads and pool are equally fast here.** The differences are smaller than those between two runs of the same version. The pool saves the cost of creating threads, but that is well under a millisecond each, and here there are only five, each with a lot of work. The pool would win with thousands of tiny jobs. It is the default because it also limits itself to what the machine can handle.
- **Why not five times as fast with five files?** Reading and parsing alone is almost four times as fast. Storing is the rest: all threads share one store, and they all stop during a garbage collection. The collector has much to do, because 450,000 readings are created and kept.
- **What that measurement changed.** The store first used a `ConcurrentDictionary`. It makes an extra object per item, and a full import took about 500 ms, more than half of it in garbage collection. A lock around a normal `Dictionary` was faster. The app also uses the server garbage collector, whose stops are much shorter. It may use more memory in exchange.

**Cancelling (FR-C5):** with 5 × 100,000 lines, both versions stopped less than 5 ms after cancelling. In the app, with 5 × 1,000,000 lines, the summary was on the screen 24 ms after Ctrl+C. The limit is 1 s.

## Status

| Check | State |
|---|---|
| Build with warnings as errors: 0 warnings, 0 errors | Done |
| All tests pass, 5 runs in a row | Done |
| Every requirement has a test or a demo step | Done |
| A 10%-broken file imports to the end with a correct summary | Done |
| Archive round trip gives identical data | Done |
| Concurrent import counts are exact on 20 repeated runs | Done, for both versions |
| Cancelling stops within 1 second and leaves consistent data | Done |
| Core has no reference to the console; `Main` fits on one screen | Done |

## Delivery plan (7 days)

| Day | Focus | Done when… |
|---|---|---|
| 1 | Solution with three projects and references, models, generic storage | Solution and project references in place; storage passes its tests |
| 2 | Generator + line parsing + error handling | Broken lines are detected, reported and tested; nothing crashes on bad input |
| 3 | Streaming import + binary archive | A large file imports without loading it whole; archive → read back gives identical data (a round-trip test) |
| 4 | Events and pluggable alert rules | Subscribing, unsubscribing and rules passed as delegates are all tested |
| 5 | LINQ reports | Each report has a test with a small hand-made dataset and a known answer |
| 6 | Concurrent import (threads, then the pool), progress, logger, cancellation | Several files import in parallel, counts are exact on every run, cancelling stops cleanly |
| 7 | Console menu, README, clean-up | Warnings as errors and zero warnings; the README documents the design decisions and their rationale |

### Future work

- Read files with async methods, so that waiting for the disk does not occupy a thread.
- Save a report to a text file (optional in the requirements).
- Add continuous integration.
