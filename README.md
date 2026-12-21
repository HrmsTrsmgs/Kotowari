# Kotowari

Kotowari is a C# library for parsing text. You build a parser by combining small rules, such as matching a word, reading a character, or reading two items in sequence. These building blocks are called parser combinators. The library has no package dependencies.

## Windowsで開発を始める

**`開発環境セットアップ/開発環境をセットアップ.cmd` をダブルクリックしてください。** PowerShell 7、VS Code、Git、GitHub CLI（`gh`）、ripgrepを用意します。.NET 11 SDKを用意し、ライブラリのビルド・テストを確認します。 [手動セットアップ](docs/development-environment.md)

## Requirements

Use .NET 11 in the application that calls Kotowari. From a checkout of this repository, add a project reference to [`Kotowari/Marimo.Kotowari.csproj`](Kotowari/Marimo.Kotowari.csproj). To build this repository or run its tests, use the .NET SDK specified in [`global.json`](global.json).

## Parse a sequence

This example reads the words `public` and `static` in that order and skips spaces between them. The exclamation mark remains in the input.

```csharp
using System;
using Marimo.Kotowari;
using Marimo.Kotowari.Core;

var keywords = SequenceParser.Create(new WordParser("public"), new WordParser("static"))
    .WithWhiteSpace(new CharParser(' '));

var result = keywords.Parse(new Cursol("public static!"));
if (result.IsSuccess)
{
    var (first, second) = result.Parsed;
    Console.WriteLine($"{first}, {second}"); // public, static
    Console.WriteLine(result.Cursol.Current); // !
}
```

Check `IsSuccess` before reading `Parsed`. On success, `Parsed` contains the matched values and `Cursol` points to the next unread character. A parser can succeed after consuming only part of the input.

A sequence applies its whitespace rule between its elements, including inside nested sequences. Calling `WithWhiteSpace` on an `OrParser` also applies the rule between elements of a sequence tried as an alternative. The rule also applies between elements of a `ZeroOrMoreParser`, `OneOrMoreParser`, or `RepeatParser`. For a quoted string, `quoted.Raw().WithWhiteSpace(space)` preserves the characters between the quotes and consumes matching whitespace after the closing quote.

For a larger example, see the [JSON parser](Kotowari.Benchmarks.JsonParser/Marimo.Kotowari.Benchmarks.JsonParser.csproj) built with Kotowari. It is a separate sample project used in the tests and benchmarks.

## Build and test

From the repository root, build the solution and run its tests:

```powershell
dotnet build Kotowari.sln -c Release
dotnet test --solution Kotowari.sln -c Release
```

The solution runs its tests with Microsoft.Testing.Platform. To run one test class, pass its full name or a wildcard to `--filter-class`:

```powershell
dotnet test --project Kotowari.Tests/Marimo.Kotowari.Tests.csproj -c Release --filter-class '*Cursolのテスト'
```

The following command writes TRX test reports and Cobertura coverage reports for all three test projects. Each project gets its own output directory under `TestResults`.

```powershell
dotnet test --solution Kotowari.sln -c Release --results-directory TestResults --results-directory-layout per-module --report-xunit-trx --report-xunit-trx-filename results.trx --coverlet --coverlet-output-format cobertura
```

The test projects use xUnit v3 and AwesomeAssertions.

## Benchmarks

The JSON benchmark compares Kotowari, Pidgin, Sprache, Superpower, and the legacy SpracheJSON package using the same bundled 4 MB input. Kotowari is the baseline. `System.Text.Json` provides a separate reference for a dedicated JSON parser.

First check that each parser can consume the entire sample:

```powershell
dotnet run --project Kotowari.Benchmarks/Marimo.Kotowari.Benchmarks.csproj -c Release -- --validate
```

If validation succeeds, run the benchmark:

```powershell
dotnet run --project Kotowari.Benchmarks/Marimo.Kotowari.Benchmarks.csproj -c Release
```

See the [benchmark records](Kotowari.Benchmarks/Results/README.md) for the inputs, environments, dependency versions, results, and limitations of past measurements. The [UTF-8 experiment archive](docs/utf8-experiment-archive.md) lists the suspended UTF-8 experiments and the tags and baselines used to reproduce them.

### Compare two commits on GitHub Actions

With repository write access, open **Actions → Giant JSON benchmark → Run workflow**. Use trusted commits already pushed to this repository. Enter the full 40-character SHAs of the baseline and candidate. Leave the candidate blank to use the selected branch's commit, or use the same SHA twice to see how much the timings vary when the code is identical (an A/A comparison). The [workflow](.github/workflows/giant-json-benchmark.yml) supports [manual runs from the default branch](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow).

The same Windows runner builds both revisions in Release. Before measuring, it checks that they use the same benchmark code and SDK and that they both consume the entire Windows sample (4,172,062 bytes, CRLF) and produce identical JSON trees. It measures parsing and result creation in four pairs of fresh processes, reversing the order each pair. Dynamic PGO is enabled and file reading is outside the measured time.

The summary shows time and allocated bytes per parse, plus the candidate-to-baseline time ratio and its approximate 95% interval. A ratio below 1 means the candidate took less time in that run. Compare results within the same run, where both revisions use the same machine. The downloadable artifact contains commit SHAs, SDK and runtime information, input and tree hashes, and raw BenchmarkDotNet reports. GitHub retains it for 14 days. Save results that support a decision in the benchmark records so they can be found later.

## Implementation and development

The [sequence example](#parse-a-sequence) shows how to assemble and run a parser. Follow it into the [parser source](Kotowari) and [parser tests](Kotowari.Tests) to see the combinators and their contracts. See the [development context](docs/development-context.md) for design decisions and the [research and handoff index](ai-notes/README.md) for planned work and open questions. [AGENTS.md](AGENTS.md) contains instructions for AI contributors.

## License

Kotowari is licensed under the [Apache License 2.0](LICENSE).
