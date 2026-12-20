function Get-StreamSummary {
    <#
    .SYNOPSIS
    一つの比較の全プロセスを対応付け、主指標の経過時間と補助指標の CPU 時間、割り当てを集計します。
    .DESCRIPTION
    入力の件数、実行順、値を検査し、不備があれば集計せず例外を送出します。
    各起動の 8 バッチの対数平均の差 B−A を 1 組の観測とし、全組で両側 95% t 区間を求めます。
    .PARAMETER Runs
    実行順の配列。各要素は 1 始まりの pair、side、8 要素の batches を持ちます。
    奇数組は AB、偶数組は BA。各バッチの wallMs、cpuMs、bytes は 1 解析当たりの有限の正数です。
    cpuMs のみ 0 も受け付けます。
    .PARAMETER Pairs
    予定した独立プロセスの組数。4、6、12、24 のいずれかです。
    .OUTPUTS
    wallMs、cpuMs、bytes ごとに全バッチの算術平均 meanA、meanB、幾何平均比 B/A の ratio、
    その区間 lower、upper、順序別の比 ab、ba、B の対数平均が小さい組数 wins を返す単一のオブジェクト。
    CPU 時間に 0 があれば、全バッチを平均に残し、cpuMs の対数に基づく項目はすべて null にします。
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][object[]] $Runs,
        [Parameter(Mandatory)][ValidateSet(4, 6, 12, 24)][int] $Pairs
    )

    Set-StrictMode -Version Latest
    $ErrorActionPreference = 'Stop'
    if ($Runs.Count -ne 2 * $Pairs) { throw '起動数が予定した組数の 2 倍ではありません。' }
    for ($i = 0; $i -lt $Runs.Count; $i++) {
        $run = $Runs[$i]
        $pair = 1 + ($i -shr 1)
        $side = ('A', 'B', 'B', 'A')[$i % 4]
        if (($run.pair -isnot [int] -and $run.pair -isnot [long]) -or $run.pair -ne $pair -or
            $run.side -isnot [string] -or $run.side -cne $side) {
            throw "実行順が不正です。$pair 組目の $side を期待しました。"
        }
        if ($run.batches -isnot [array] -or $run.batches.Count -ne 8) {
            throw "$pair 組目の $side のバッチ数が 8 ではありません。"
        }
    }

    # 自由度が組数より 1 小さい Student の t 分布の 97.5 パーセンタイル。
    $critical = @{ 4 = 3.182446305284263; 6 = 2.570581835636305; 12 = 2.200985160082949; 24 = 2.068657610419041 }[$Pairs]
    $summary = [ordered]@{}
    foreach ($metric in 'wallMs', 'cpuMs', 'bytes') {
        $means = @{ A = 0.0; B = 0.0 }
        $differences = [double[]]::new($Pairs)
        $hasZero = $false
        foreach ($run in $Runs) {
            $logSum = 0.0
            foreach ($batch in $run.batches) {
                $value = $batch.$metric
                if ($null -eq $value -or $value.GetType() -notin [double], [float], [decimal], [int], [long], [uint], [ulong], [short], [ushort], [byte], [sbyte] -or
                    ![double]::IsFinite($value) -or $value -lt 0 -or ($value -eq 0 -and $metric -ne 'cpuMs')) {
                    throw "$($run.pair) 組目の $($run.side) で $metric が不正です。"
                }
                $means[$run.side] += [double]$value / (8 * $Pairs)
                if ($value -eq 0) { $hasZero = $true }
                else { $logSum += [Math]::Log([double]$value) }
            }
            $sign = if ($run.side -eq 'B') { 1 } else { -1 }
            $differences[$run.pair - 1] += $sign * ($logSum / 8)
        }

        $result = [pscustomobject]@{
            meanA = $means.A
            meanB = $means.B
            ratio = $null
            lower = $null
            upper = $null
            ab = $null
            ba = $null
            wins = $null
        }
        $summary[$metric] = $result
        if ($hasZero) { continue }

        $stats = $differences | Measure-Object -Average -StandardDeviation
        $margin = $critical * $stats.StandardDeviation / [Math]::Sqrt($Pairs)
        $result.ratio = [Math]::Exp($stats.Average)
        $result.lower = [Math]::Exp($stats.Average - $margin)
        $result.upper = [Math]::Exp($stats.Average + $margin)
        $result.wins = @($differences | Where-Object { $_ -lt 0 }).Count
        $ab = 0..($Pairs - 1) | Where-Object { $_ % 2 -eq 0 }
        $ba = 0..($Pairs - 1) | Where-Object { $_ % 2 -eq 1 }
        $result.ab = [Math]::Exp(($differences[$ab] | Measure-Object -Average).Average)
        $result.ba = [Math]::Exp(($differences[$ba] | Measure-Object -Average).Average)
    }
    [pscustomobject]$summary
}
