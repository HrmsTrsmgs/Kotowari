#Requires -Version 7.6
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$checkStability = "$PSScriptRoot/../../../Kotowari.Benchmarks/Check-Stability.ps1"

function New-StabilityMeasurementRows([int]$Launch, [string]$Stage, [int[]]$Indices, [int]$Nanoseconds) {
    foreach ($iteration in $Indices) {
        @{
            LaunchIndex = $Launch
            IterationMode = 'Workload'
            IterationStage = $Stage
            IterationIndex = $iteration
            Operations = 1
            Nanoseconds = $Nanoseconds
        }
    }
}

function New-StabilityReportMeasurements([int[]]$ActualCounts, [int[][]]$ResultIndices) {
    foreach ($launch in 1..2) {
        $actualIndices = @(for ($iteration = 1; $iteration -le $ActualCounts[$launch - 1]; $iteration++) {
            $iteration
        })
        New-StabilityMeasurementRows -Launch $launch -Stage Actual -Indices $actualIndices -Nanoseconds 2000000
        New-StabilityMeasurementRows -Launch $launch -Stage Result -Indices $ResultIndices[$launch - 1] -Nanoseconds 1000000
    }
}

function Arrange-StabilityReport(
    [string]$FixturePath,
    [string]$Name,
    [int[]]$ActualIterationsPerLaunch = @(2, 2),
    [int[][]]$ResultIterationIndicesPerLaunch = @(@(1, 2), @(1, 2))
) {
    $path = Join-Path $FixturePath $Name
    $measurements = New-StabilityReportMeasurements $ActualIterationsPerLaunch $ResultIterationIndicesPerLaunch
    @{
        Benchmarks = @(
            @{
                FullName = 'Fixture.Benchmark'
                DisplayInfo = 'Fixture.Benchmark: Job-1(LaunchCount=2)'
                Statistics = @{ N = 4 }
                Measurements = @($measurements)
            }
        )
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path
    $path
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
    $report = Arrange-StabilityReport $FixturePath 'valid-two-launches-report-full.json'

    $summary = & $checkStability -ReportPath $report -MinimumLaunches 2
    $exitCode = $LASTEXITCODE

    if ($exitCode -ne 0 -or !$summary.Passed -or $summary.Launches -ne 2 -or
        ($summary.LaunchResults.Iterations -join ',') -ne '2,2' -or $summary.MeanMs -ne 1) {
        throw "Expected two launches averaging 1 ms from two Result iterations each. Got exit code $exitCode, $($summary | ConvertTo-Json -Compress)."
    }
}

function Test-CopiedReportIsRejected([string]$FixturePath) {
    $reports = ArrangeForTest-CopiedReportIsRejected $FixturePath

    Assert-StabilityReportIsRejected -ReportPath $reports -MinimumLaunches 4 `
        -ExpectedError 'A report was supplied more than once*'
}

function ArrangeForTest-CopiedReportIsRejected([string]$FixturePath) {
    $report = Arrange-StabilityReport $FixturePath 'benchmark-report-full.json'
    $copy = Join-Path $FixturePath 'copied-report-full.json'
    Copy-Item -LiteralPath $report -Destination $copy
    @($report, $copy)
}

function Test-ReportWithUnmatchedLaunchIterationsIsRejected([string]$FixturePath) {
    $report = Arrange-StabilityReport $FixturePath 'unmatched-launch-iterations-report-full.json' `
        -ActualIterationsPerLaunch @(4, 0)

    Assert-StabilityReportIsRejected -ReportPath $report -MinimumLaunches 2 `
        -ExpectedError 'Missing or excluded Result iterations in *'
}

function Test-ReportWithDuplicateResultIterationIndexIsRejected([string]$FixturePath) {
    $report = Arrange-StabilityReport $FixturePath 'duplicate-result-iteration-report-full.json' `
        -ResultIterationIndicesPerLaunch @(@(1, 1), @(1, 2))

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
