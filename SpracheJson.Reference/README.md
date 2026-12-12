# SpracheJson test reference

This project builds an independent copy of SpracheJson so we can check whether Kotowari's JSON sample behaves like its upstream source. Both projects run the same tests, with the same inputs, expected values, and assertions. The shared test files use aliases to select the parser and model types for each project.

Run the tests from the repository root with the normal solution command, `dotnet test --solution Kotowari.sln -c Release`. It includes both `SpracheJson.Reference.Tests` and `JsonParserのテスト`.

## Source and build settings

The [`Upstream/`](Upstream/) directory contains the original C# files from [IanWold/SpracheJson at commit `aa8092aa4f5a7f1675200ac908d20c06e285aec4`](https://github.com/IanWold/SpracheJson/tree/aa8092aa4f5a7f1675200ac908d20c06e285aec4). See the [original README](UPSTREAM-README.md) and [MIT license](LICENSE.md).

The build wrapper targets this repository's `net11.0`. The upstream project targeted `net6.0`. The wrapper preserves the upstream nullable and implicit using settings, builds the original parser, models, mapping, and serialization code, and disables packaging. Its `VersionOverride` selects upstream's Sprache `3.0.0-develop-00049`. The standalone BenchmarkDotNet project still uses Sprache `2.3.1` and the legacy SpracheJSON `1.0.1` package.

## Comparing parser combinators

In [Giant JSON benchmark](../.github/workflows/giant-json-benchmark.yml), select `libraries`, set `baseline` to the source commit and leave `candidate` blank. The selected workflow branch supplies the [comparison grammars](../scripts/benchmarks/JsonLibraries). The baseline supplies the libraries, the upstream source and the JSON file.

[SpracheJson](Upstream/JsonParser.cs) defines the algorithm and the result types. The Kotowari, Pidgin and Superpower adapters use their own combinators to apply the same rules. The comparison uses a dedicated Kotowari adapter, so its times do not describe the separate `JsonParser` sample.

- Try an object, an array, then a literal. Try literals in string, number, boolean and null order. If a number consumed no input, try the remaining choices before accepting the empty number. This preserves the upstream result for `[]`.
- Read whitespace on both sides of structural punctuation. Preserve the spelling of numbers and booleans. Build the upstream objects, arrays and literals directly.
- Before timing, verify complete consumption and compare the trees, including key order, element order, literal types and values. Time only the root parse on the same in-memory text. Error diagnostics and recovery on malformed documents are outside this comparison.

One Windows job starts eight .NET 11 processes in sequence. Each runs all four adapters on the same logical CPU with Dynamic PGO enabled. Each adapter gets 16 warmups and four batches of two parses. The order rotates across launches. Collection before each batch is outside the timer. Each result reports elapsed time, process CPU time and managed allocations on the parsing thread per parse.
