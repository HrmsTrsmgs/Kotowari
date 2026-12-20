<#
.SYNOPSIS
合成した数値だけで、プロセス単位の集計と不完全な入力の拒否を検査します。
.DESCRIPTION
PowerShell 7 で直接実行します。ファイルやプロセスを生成せず、不一致があれば例外で停止します。
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../StreamSummary.ps1"

function New-SyntheticRuns {
    <#
    .SYNOPSIS
    対数平均の差が奇数組で −log(2)、偶数組で log(2) になる独立した入力を作ります。
    .PARAMETER Pairs
    AB と BA を交互に作る組数。
    .OUTPUTS
    1 起動ごとに 8 バッチを持つオブジェクトを実行順に返します。
    #>
    param([int] $Pairs)
    foreach ($pair in 1..$Pairs) {
        $order = if ($pair % 2) { 'A', 'B' } else { 'B', 'A' }
        foreach ($side in $order) {
            $batches = foreach ($i in 1..8) {
                $wall = if ($side -eq 'A') { (1, 9)[$i % 2] } elseif ($pair % 2) { 1.5 } else { 6 }
                $bytes = if ($side -eq 'A') { 100L } else { 80L }
                @{ wallMs = $wall; cpuMs = 2.0; bytes = $bytes }
            }
            [pscustomobject]@{ pair = $pair; side = $side; batches = $batches }
        }
    }
}

function Assert-Near {
    <#
    .SYNOPSIS
    集計値の欠落と絶対誤差を検出し、不一致時だけ例外を送出します。
    .PARAMETER Actual
    実際の集計値。null と非有限値は拒否します。
    .PARAMETER Expected
    手計算に基づく期待値。
    #>
    param($Actual, [double] $Expected)
    if ($null -eq $Actual -or ![double]::IsFinite($Actual) -or [Math]::Abs($Actual - $Expected) -gt 1e-10) {
        throw "期待値 $Expected と集計値 $Actual が一致しません。"
    }
}

# A の幾何平均は 3、B は 1.5 または 6。区間の端点は 2^(±t / √(組数−1))。
$intervals = @{
    4 = 0.2798282979147593, 3.573619992873693
    6 = 0.4507504555282875, 2.218522439046639
    12 = 0.6312914010001845, 1.584054524448857
    24 = 0.7415701459978693, 1.348490099550034
}
foreach ($n in $intervals.Keys) {
    $summary = Get-StreamSummary -Runs (New-SyntheticRuns $n) -Pairs $n
    if ($summary -is [array]) { throw '集計結果が複数あります。' }
    Assert-Near $summary.wallMs.meanA 5
    Assert-Near $summary.wallMs.meanB 3.75
    Assert-Near $summary.wallMs.ratio 1
    Assert-Near $summary.wallMs.lower $intervals[$n][0]
    Assert-Near $summary.wallMs.upper $intervals[$n][1]
    Assert-Near $summary.wallMs.ab 0.5
    Assert-Near $summary.wallMs.ba 2
    Assert-Near $summary.wallMs.wins ($n / 2)
    Assert-Near $summary.cpuMs.wins 0
    Assert-Near $summary.bytes.lower 0.8
    Assert-Near $summary.bytes.upper 0.8
    Assert-Near $summary.bytes.wins $n
}

$runs = New-SyntheticRuns 4
$runs[0].batches[0].cpuMs = 0
$summary = Get-StreamSummary -Runs $runs -Pairs 4
Assert-Near $summary.cpuMs.meanA (62 / 32)
Assert-Near $summary.cpuMs.meanB 2
foreach ($property in 'ratio', 'lower', 'upper', 'ab', 'ba', 'wins') {
    if ($null -ne $summary.cpuMs.$property) { throw "CPU が 0 を含むのに $property が算出されました。" }
}
Assert-Near $summary.wallMs.ab 0.5
Assert-Near $summary.bytes.ratio 0.8

foreach ($damage in @(
    { $runs[0].pair = 0 }
    { $runs[2].side = 'A' }
    { $runs[1].side = 'b' }
    { $runs = $runs[0..6] }
    { $runs[1].batches = $runs[1].batches[0..6] }
    { $runs[0].batches[0].Remove('cpuMs') }
    { $runs[0].batches[0].cpuMs = -1 }
    { $runs[0].batches[0].bytes = 0 }
    { $runs[0].batches[0].wallMs = 0 }
    { $runs[0].batches[0].wallMs = [double]::NaN }
    { $runs[0].batches[0].bytes = [double]::PositiveInfinity }
    { $runs[0].batches[0].cpuMs = $null }
    { $runs[0].batches[0].wallMs = '2' }
    { $runs = New-SyntheticRuns 8 }
)) {
    $runs = New-SyntheticRuns 4
    . $damage
    try { $null = Get-StreamSummary -Runs $runs -Pairs ($runs.Count / 2) }
    catch { continue }
    throw "不正な入力を受け付けました。$damage"
}
'StreamSummary synthetic checks passed.'
