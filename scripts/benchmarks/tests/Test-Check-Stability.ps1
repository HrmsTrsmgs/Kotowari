#Requires -Version 7.6
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$checkStability = "$PSScriptRoot/../../../Kotowari.Benchmarks/Check-Stability.ps1"

function Write-StabilityReport(
    [string]$Path,
    [int[]]$ActualIterationsPerLaunch = @(2, 2),
    [int[][]]$ResultIterationIndicesPerLaunch = @(@(1, 2), @(1, 2))
) {
    $measurements = foreach ($launch in 1..2) {
        $actualIterationCount = $ActualIterationsPerLaunch[$launch - 1]
        $indicesByStage = [ordered]@{
            Actual = @(for ($iteration = 1; $iteration -le $actualIterationCount; $iteration++) {
                $iteration
            })
            Result = $ResultIterationIndicesPerLaunch[$launch - 1]
        }
        foreach ($stage in $indicesByStage.Keys) {
            foreach ($iteration in $indicesByStage[$stage]) {
                @{
                    LaunchIndex = $launch
                    IterationMode = 'Workload'
                    IterationStage = $stage
                    IterationIndex = $iteration
                    Operations = 1
                    Nanoseconds = if ($stage -eq 'Result') { 1000000 } else { 2000000 }
                }
            }
        }
    }
    @{
        Benchmarks = @(
            @{
                FullName = 'Fixture.Benchmark'
                DisplayInfo = 'Fixture.Benchmark: Job-1(LaunchCount=2)'
                Statistics = @{ N = 4 }
                Measurements = @($measurements)
            }
        )
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $Path
}

function Assert-StabilityReportIsRejected([string[]]$ReportPath, [int]$MinimumLaunches, [string]$ExpectedError) {
    try {
        $summary = & $checkStability -ReportPath $ReportPath -MinimumLaunches $MinimumLaunches
        $exitCode = $LASTEXITCODE
    }
    catch {
        if ($_.Exception.Message -notlike $ExpectedError) {
            throw
        }
        return
    }

    throw "Expected error '$ExpectedError'. Got $($summary.Launches) launches, Passed=$($summary.Passed), exit code $exitCode."
}

function Test-StabilityUsesResultIterationsOncePerLaunch([string]$FixturePath) {
    $report = Join-Path $FixturePath 'valid-two-launches-report-full.json'
    Write-StabilityReport $report

    $summary = & $checkStability -ReportPath $report -MinimumLaunches 2
    $exitCode = $LASTEXITCODE

    if ($exitCode -ne 0 -or !$summary.Passed -or $summary.Launches -ne 2 -or
        ($summary.LaunchResults.Iterations -join ',') -ne '2,2' -or $summary.MeanMs -ne 1) {
        throw "Expected two launches averaging 1 ms from two Result iterations each. Got exit code $exitCode, $($summary | ConvertTo-Json -Compress)."
    }
}

function Test-CopiedReportIsRejected([string]$FixturePath) {
    $report = Join-Path $FixturePath 'benchmark-report-full.json'
    $copy = Join-Path $FixturePath 'copied-report-full.json'
    Write-StabilityReport $report
    Copy-Item -LiteralPath $report -Destination $copy

    Assert-StabilityReportIsRejected -ReportPath @($report, $copy) -MinimumLaunches 4 `
        -ExpectedError 'A report was supplied more than once*'
}

function Test-ReportWithUnmatchedLaunchIterationsIsRejected([string]$FixturePath) {
    $report = Join-Path $FixturePath 'unmatched-launch-iterations-report-full.json'
    Write-StabilityReport -Path $report -ActualIterationsPerLaunch @(4, 0)

    Assert-StabilityReportIsRejected -ReportPath $report -MinimumLaunches 2 `
        -ExpectedError 'Missing or excluded Result iterations in *'
}

function Test-ReportWithDuplicateResultIterationIndexIsRejected([string]$FixturePath) {
    $report = Join-Path $FixturePath 'duplicate-result-iteration-report-full.json'
    Write-StabilityReport -Path $report -ResultIterationIndicesPerLaunch @(@(1, 1), @(1, 2))

    Assert-StabilityReportIsRejected -ReportPath $report -MinimumLaunches 2 `
        -ExpectedError 'Duplicate iteration index*'
}

$fixture = [IO.Directory]::CreateTempSubdirectory('kotowari-stability-')
try {
    Test-StabilityUsesResultIterationsOncePerLaunch $fixture.FullName
    Test-CopiedReportIsRejected $fixture.FullName
    Test-ReportWithUnmatchedLaunchIterationsIsRejected $fixture.FullName
    Test-ReportWithDuplicateResultIterationIndexIsRejected $fixture.FullName
}
finally {
    $tempRoot = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    $fixturePath = (Resolve-Path -LiteralPath $fixture.FullName).ProviderPath
    if ((Split-Path $fixturePath -Parent) -ne $tempRoot) { throw "Unexpected fixture path: $fixturePath" }
    Remove-Item -LiteralPath $fixturePath -Recurse -Force
}
