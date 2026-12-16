# SpracheJson test reference

This project builds an independent copy of SpracheJson so we can check whether Kotowari's JSON sample behaves like its upstream source. Both projects run the same tests, with the same inputs, expected values, and assertions. The shared test files use aliases to select the parser and model types for each project.

Run the tests from the repository root with the normal solution command, `dotnet test --solution Kotowari.sln -c Release`. It includes both `SpracheJson.Reference.Tests` and `Marimo.Kotowari.Benchmarks.JsonParser.Tests`.

## Source and build settings

The [`Upstream/`](Upstream/) directory contains the original C# files from [IanWold/SpracheJson at commit `aa8092aa4f5a7f1675200ac908d20c06e285aec4`](https://github.com/IanWold/SpracheJson/tree/aa8092aa4f5a7f1675200ac908d20c06e285aec4). See the [original README](UPSTREAM-README.md) and [MIT license](LICENSE.md).

The build wrapper targets this repository's `net11.0`. The upstream project targeted `net6.0`. The wrapper preserves the upstream nullable and implicit using settings, builds the original parser, models, mapping, and serialization code, and disables packaging. Its `VersionOverride` selects upstream's Sprache `3.0.0-develop-00049`. The standalone BenchmarkDotNet project still uses Sprache `2.3.1` and the legacy SpracheJSON `1.0.1` package.

## Comparing parser combinators

In [Giant JSON benchmark](../.github/workflows/giant-json-benchmark.yml), select the branch with the comparison tools, enable `libraries`, set `baseline` to a full commit SHA and leave `candidate` blank. That commit supplies Kotowari, the upstream source, the package versions for Pidgin and Superpower, and [the input](../Kotowari.Benchmarks/Data/test.json). The workflow branch supplies the [comparison project](../scripts/benchmarks/Measure-JsonLibraries.csproj) and [grammars](../scripts/benchmarks/JsonLibraries).

The comparison project pins BenchmarkDotNet `0.16.0-preview.2` for .NET 11. It uses the same [SpracheJson](Upstream/JsonParser.cs) grammar as the reference. Kotowari, Pidgin and Superpower build the upstream result types with their own combinators. All three adapters return `IJsonValue` directly for recursive alternatives. The Kotowari adapter is separate from the existing `Marimo.Kotowari.Benchmarks.JsonParser` sample.

- Try an object, an array, then a literal. Try literals in string, number, boolean and null order. If a number consumes no input, try the remaining choices before accepting the empty number. This preserves the upstream result for `[]`, an array containing one empty number.
- Read whitespace on both sides of structural punctuation. Preserve the spelling of numbers and booleans. Individual character matching, backtracking and allocation strategies vary by library.
- Use the original Windows CRLF input (4,172,062 bytes) and a copy with only whitespace outside strings removed (1,473,224 bytes). Check both SHA-256 hashes. Before timing, verify complete consumption and compare both parse entry points with the original upstream tree, including key order, element order, literal types and values.
- Time only the root parse and construction of the tree from the in-memory string. The comparison covers these grammars and inputs. It does not test diagnostics, malformed documents or general JSON conformance.

The Windows job runs eight .NET 11 processes sequentially with Dynamic PGO enabled, ReadyToRun disabled and a single logical CPU. Each process runs all eight conditions using BenchmarkDotNet's in-process toolchain. The order rotates so each condition occupies every position once and follows every other condition once across the eight processes. Before BenchmarkDotNet starts, the process runs eight untimed rounds of all eight conditions in that order. BenchmarkDotNet then runs each condition for eight warmup iterations and four measured iterations with two parses per iteration. Outliers are retained.

The artifact contains the package and runtime versions, input checks, execution order, elapsed time per parse in each warmup and measured iteration, and allocated bytes per operation from MemoryDiagnoser. The summary reports the median and range of eight process means for time, and the median of eight allocation values. Iterations in the same process share runtime state. Compare inputs separately and keep results from the earlier stopwatch harness separate.

To check the inputs locally on Windows, run the following from the repository root with a CRLF checkout of the sample.

```powershell
dotnet run -c Release --project scripts/benchmarks/Measure-JsonLibraries.csproj -- --validate
```
