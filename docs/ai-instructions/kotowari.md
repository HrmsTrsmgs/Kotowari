# Kotowari project instructions

## Purpose and public API

Keep Kotowari a dependency-free C# parser combinator library that others can build, test, use and review. Favor clear, composable, diagnosable and testable public APIs, concise client code, localized changes and distinct responsibilities. Keep internal complexity out of the user's workflow and keep the library independent of specific grammars and data formats. Add abstractions, generalization or dependencies only for a present need.

Before changing a public API, check callers, tests, examples and target frameworks. Show proposed names, arguments, results and usage as real Red-stage calls wherever possible. Target `net11.0`. Explain the impact on consumers and distribution and get user approval before adding or changing target frameworks. Evaluate package dependencies against the dependency-free product requirement. Distinguish dependencies used only for testing or benchmarks.

## JSON sample and benchmarks

- Test small behaviors with minimal inputs. Preserve existing large benchmark JSON inputs, including their size and origin, unless a change is authorized.
- The JSON parser illustrates Kotowari and supports comparisons. Base the reference implementation on the latest SpracheJSON and port its tests to the Kotowari version. Distinguish the source commit from the comparison package version. Do not independently extend its value models or peripheral features into a separate JSON library.
- You may add missing checks to both implementations using the same inputs and observations. Treat limitations of the reference as part of its behavior. Do not apply an independent JSON standard expectation to only one side. If following upstream changes an agreed grammar or measured workload, explain the difference and confirm scope before changing existing agreements or tests. See the [comparison and its limits](../development-context.md#json比較実装の参照元と検証の目的).
- Record the input file, size, hash, environment, runtime, dependency versions and job settings. Verify full input consumption and generated results before timing. Exclude partial parses and failed adapters. Distinguish parser-combinator comparisons from specialized parsers used only for reference.
- Describe differences in results and amount of work. For older comparison targets, disclose necessary compatibility warnings, manual references or relaxed checks. Report observations made under identical input, environment and measurement conditions. A single run cannot establish general superiority.

## Performance and style

Keep parser scanning loops or Span processing where LINQ enumeration would be inappropriate. Support performance choices with measurements or verifiable allocation/evaluation counts. Preserve consumption, success/failure, value, diagnostics and compatibility. Separate syntax cleanup from algorithm or allocation changes.

## Documentation and release

Keep README build, test and benchmark instructions consistent with the real project. Present purpose, minimum example and limits for new users. Make clear which work belongs to the library, test JSON parser or benchmark adapters. Describe only implemented functionality and verified compatibility. Obtain authorization for publication or release beyond release preparation.

## Skip management and AI scripts

- Keep AI helpers in `scripts/ai/`. Use `scripts/ai/Enable-NextSkippedTest.ps1` with PowerShell 7.6+ and its bundled Roslyn syntax analysis. No added packages are required.
- Follow existing Skip reasons. Use `[グループ名 001] 理由と解除条件` or `[001] 理由と解除条件` for an unnamed group. `グループ名 001: 理由` and `001: 理由` are equivalent metadata. Use unique positive numbers within each group. No renumbering is required after enabling a test.
- Agree on the group with the user, then the agent may run the script. `-Group` requires an exact name. With no group, select only ungrouped tests. Enable one lowest-numbered Skip in the selection. For legacy unnumbered, ungrouped tests, select one at a time after numbered ungrouped tests by filename then source order. Avoid mass renaming or enabling.
- For incremental data cases use xUnit v3 `InlineData.Skip`, or the `Skip` property or `WithSkip` on `TheoryDataRow`. Use a whole `Fact` or `Theory` Skip only if all cases are unavailable. Avoid masking a skipped row with a whole-theory Skip.
- The script supports standard `Fact`, `Theory`, `InlineData`, `MemberData` and `ClassData` attributes, plus `TheoryDataRow` construction and `WithSkip` where the type is identifiable from source. Use string literals for reasons. Stop without evaluating expressions such as constant references. No match, duplicate numbers or syntax errors must result in no write.
- Default search roots are `Kotowari.Tests`, `JsonParserのテスト`, and `SpracheJson.Reference.Tests`. Pass repository-relative `-Path` to narrow to a C# file or directory. Skip links and generated output such as `bin` and `obj`.
- Preview with `-WhatIf`. Check the selected file, line, reason and Git diff. Run the enabled test. Distinguish intended Red from coverage that already passes. Leave passing product behavior intact. Enabling a Skip alone does not authorize another Skip or product implementation.

```powershell
# Preview and enable one test in the named group.
pwsh -NoProfile -File scripts/ai/Enable-NextSkippedTest.ps1 -Group 空白処理 -WhatIf
pwsh -NoProfile -File scripts/ai/Enable-NextSkippedTest.ps1 -Group 空白処理

# Preview and enable one ungrouped test.
pwsh -NoProfile -File scripts/ai/Enable-NextSkippedTest.ps1 -WhatIf
pwsh -NoProfile -File scripts/ai/Enable-NextSkippedTest.ps1

# Script regression check, modifying temporary fixtures only.
pwsh -NoProfile -File scripts/ai/tests/Test-Enable-NextSkippedTest.ps1
```

## Prevent automatic sleep while working

The lead manages temporary OS sleep inhibition throughout requested work, including preparation, investigation, builds, tests, analysis, results processing and tool/agent waits. Keep protection continuous across short-lived commands, measurement workers and subsequent work. Verify the mechanism and its lifetime beyond the immediate invoking thread/process. Record successful acquisition, ongoing coverage and release in the work log. Report inability to acquire or maintain it.

Release on completion, cancellation, interruption or pausing for user input. Bound the protection so an abnormal exit cannot leave it active indefinitely, and renew a timed lease while the task runs. Preserve permanent power plans, timeouts, lid/button settings and explicit user sleep/shutdown. Keeping the display lit is a separate request.

## Performance measurement roles

Delegate setup, repeatable runs, mechanical validation and aggregation to Luna at `medium`, using `gpt-6-luna` only when the coordinating agent can actually launch it. Otherwise report the limitation and measure in the coordinator's current configuration. The lead owns hypotheses, conditions, interpretation and adoption. Measurement staff should not refactor or change the library.

Give the worker the implementation version, input, fixed conditions, existing scripts and record location. Receive a summary and artifacts. Read raw logs at the lead only to diagnose anomalies or questions. Serialize measurements on the same machine and keep other heavy builds/development processes away during the run.
