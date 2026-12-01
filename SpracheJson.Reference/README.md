# SpracheJson test reference

This project builds an independent copy of SpracheJson so we can check whether Kotowari's JSON sample behaves like its upstream source. Both projects run the same tests, with the same inputs, expected values, and assertions. The shared test files use aliases to select the parser and model types for each project.

Run the tests from the repository root with the normal solution command, `dotnet test --solution Kotowari.sln -c Release`. It includes both `SpracheJson.Reference.Tests` and `JsonParserのテスト`.

## Source and build settings

The [`Upstream/`](Upstream/) directory contains the original C# files from [IanWold/SpracheJson at commit `aa8092aa4f5a7f1675200ac908d20c06e285aec4`](https://github.com/IanWold/SpracheJson/tree/aa8092aa4f5a7f1675200ac908d20c06e285aec4). See the [original README](UPSTREAM-README.md) and [MIT license](LICENSE.md).

The build wrapper targets this repository's `net11.0`. The upstream project targeted `net6.0`. The wrapper preserves the upstream nullable and implicit using settings, builds the original parser, models, mapping, and serialization code, and disables packaging. Its `VersionOverride` selects upstream's Sprache `3.0.0-develop-00049`. The benchmarks continue to use the centrally configured Sprache `2.3.1` and the legacy SpracheJSON `1.0.1` package. The reference project is used by the tests only.
