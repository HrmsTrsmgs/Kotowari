$giantJsonPairs = 1..4
$giantJsonSides = 'baseline', 'candidate'
$giantJsonIterations = 1..5

# BenchmarkDotNet may exit successfully without producing a valid measurement.
function Get-GiantJsonMeasurements($Benchmark, [string] $Directory) {
    $results = @($Benchmark.Measurements | Where-Object { $_.IterationMode -eq 'Workload' -and $_.IterationStage -eq 'Result' })
    if ($Benchmark.Statistics.N -ne $giantJsonIterations.Count -or
        ($results.IterationIndex -join ',') -ne ($giantJsonIterations -join ',') -or
        $null -eq $Benchmark.Memory.BytesAllocatedPerOperation -or $Benchmark.Memory.BytesAllocatedPerOperation -lt 0 -or
        $Benchmark.Memory.TotalOperations -le 0) {
        throw "Incomplete workload or allocation results: $Directory"
    }
    foreach ($result in $results) {
        if ($result.LaunchIndex -ne 1 -or $result.Operations -le 0 -or $result.Nanoseconds -le 0 -or
            ![double]::IsFinite($result.Nanoseconds)) { throw "Invalid workload measurement: $Directory" }
    }
    $results
}

function Read-GiantJsonRun([string] $Directory, [int] $Pair, [string] $Side) {
    $files = @(Get-ChildItem -LiteralPath "$Directory/results" -Filter '*-report-full-compressed.json' -File)
    if ($files.Count -ne 1) { throw "Expected one full BenchmarkDotNet report: $Directory" }
    $report = Get-Content -Raw -LiteralPath $files[0].FullName | ConvertFrom-Json
    $benchmarks = $report.Benchmarks
    if ($benchmarks.Count -ne 1 -or $benchmarks[0].FullName -cne 'Marimo.Kotowari.Benchmarks.JsonParserBenchmarks.Kotowari') {
        throw "Expected exactly the Kotowari JSON benchmark: $Directory"
    }
    $benchmark = $benchmarks[0]
    $results = Get-GiantJsonMeasurements $benchmark $Directory
    $ns = 0.0
    $ops = 0L
    foreach ($result in $results) {
        $ns += $result.Nanoseconds
        $ops += $result.Operations
    }
    $info = $report.HostEnvironmentInfo
    [pscustomobject]@{
        Pair = $Pair; Side = $Side; Milliseconds = $ns / $ops / 1e6; Bytes = $benchmark.Memory.BytesAllocatedPerOperation
        Environment = "$($info.ProcessorName) | $($info.OsVersion) | $($info.Architecture) | $($info.RuntimeVersion) | SDK $($info.DotNetCliVersion) | BDN $($info.BenchmarkDotNetVersion)"
    }
}

function Get-GiantJsonLaunchPairs([object[]] $Rows) {
    foreach ($pair in $giantJsonPairs) {
        $launches = @($Rows | Where-Object Pair -eq $pair)
        $baseline = @($launches | Where-Object Side -eq 'baseline')
        $candidate = @($launches | Where-Object Side -eq 'candidate')
        if ($baseline.Count -ne 1 -or $candidate.Count -ne 1) { throw "Invalid pair $pair" }
        [pscustomobject]@{
            Number = $pair
            Order = $launches.Side -join ' → '
            Baseline = $baseline[0]
            Candidate = $candidate[0]
        }
    }
}

function Get-GiantJsonTimeRatio([object[]] $Pairs, [int] $DegreesOfFreedom, [double] $CriticalValue) {
    # One observation is the ratio from one paired set of processes.
    $logRatios = foreach ($pair in $Pairs) {
        [Math]::Log($pair.Candidate.Milliseconds / $pair.Baseline.Milliseconds)
    }
    $mean = ($logRatios | Measure-Object -Average).Average
    $squares = ($logRatios | ForEach-Object { [Math]::Pow($_ - $mean, 2) } | Measure-Object -Sum).Sum
    $margin = $CriticalValue * [Math]::Sqrt($squares / $DegreesOfFreedom / $Pairs.Count)
    [pscustomobject]@{
        Estimate = [Math]::Exp($mean)
        Lower = [Math]::Exp($mean - $margin)
        Upper = [Math]::Exp($mean + $margin)
    }
}

function Write-GiantJsonSummary([string] $Directory, [object[]] $Rows, $Evidence) {
    $pairCount = $giantJsonPairs.Count
    $degreesOfFreedom = $pairCount - 1
    $criticalValue = switch ($degreesOfFreedom) {
        3 { 3.182446305 } # 95% paired t interval
        default { throw "No 95% paired t critical value for $degreesOfFreedom degrees of freedom." }
    }
    $expectedLaunches = $pairCount * $giantJsonSides.Count
    if ($Rows.Count -ne $expectedLaunches -or @($Rows.Environment | Sort-Object -Unique).Count -ne 1) {
        throw "Expected $expectedLaunches valid launches in the same environment."
    }
    $Rows | ConvertTo-Json | Set-Content -LiteralPath "$Directory/launches.json"
    $pairs = @(Get-GiantJsonLaunchPairs $Rows)
    $ratio = Get-GiantJsonTimeRatio $pairs $degreesOfFreedom $criticalValue

    $kind = if ($Evidence.Baseline.Sha -eq $Evidence.Candidate.Sha) { 'A/A (same commit)' } else { 'A/B' }
    $summary = @(
        "## Giant JSON — $kind"
        ''
        ('Baseline: `{0}` · Candidate: `{1}`' -f $Evidence.Baseline.Sha, $Evidence.Candidate.Sha)
        ('Verified: {0:N0} input bytes, {1:N0}/{2:N0} characters consumed, {3:N0} matching nodes.' -f
            $Evidence.Baseline.InputBytes, $Evidence.Baseline.Consumed, $Evidence.Baseline.Characters, $Evidence.Baseline.Nodes)
        ('Host: {0} · affinity {1}, PGO on, R2R off.' -f $Rows[0].Environment.Replace('|', '·'), $Evidence.Affinity)
        ''
        '| Pair | Order | Baseline ms/parse | Candidate ms/parse | Baseline B/parse | Candidate B/parse |'
        '|---:|:---|---:|---:|---:|---:|'
        foreach ($pair in $pairs) {
            '| {0} | {1} | {2:F2} | {3:F2} | {4:N0} | {5:N0} |' -f $pair.Number, $pair.Order,
                $pair.Baseline.Milliseconds, $pair.Candidate.Milliseconds, $pair.Baseline.Bytes, $pair.Candidate.Bytes
        }
        ''
        ('Candidate/baseline time ratio (paired geometric mean): **{0:F3}**; approximate 95% interval **{1:F3}–{2:F3}** ({3} pairs).' -f
            $ratio.Estimate, $ratio.Lower, $ratio.Upper, $pairCount)
        'Below 1 means the candidate took less time. This is not a pass/fail threshold; compare only within this run.'
    )
    $summary | Set-Content -LiteralPath "$Directory/summary.md"
}
