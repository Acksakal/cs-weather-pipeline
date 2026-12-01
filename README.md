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
- **The store is not thread-safe yet.** Concurrent import (day 6) must address this.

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

- Replace `Thread.Sleep`-style waits with async.
- Benchmark the dedicated-thread version against the pool version and publish the results here.
- Add continuous integration.
