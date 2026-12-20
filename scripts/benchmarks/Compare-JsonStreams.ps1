<#
.SYNOPSIS
GitHub Actions の同一マシン上で、PR #39 統合版と候補を別プロセスで交互に比較します。
.PARAMETER Baseline
統合版を取得した一時チェックアウト。実行中は計測ホストを追加し、候補用の作業ツリーを関連付けます。
.PARAMETER Plan
validate は動作照合、baseline は同一実装の対照と入力方式の比較、explore は全候補の探索、候補名は独立確認です。
.NOTES
手動ワークフロー専用です。ランナーの一時領域に作成したファイルだけを成果物の対象にします。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Baseline,
    [Parameter(Mandatory)] [string] $Plan
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-StrictMode -Version Latest
if ($env:GITHUB_ACTIONS -cne 'true' -or !$IsWindows) { throw 'Use a Windows GitHub Actions runner.' }
. (Join-Path $PSScriptRoot 'StreamSummary.ps1')

$root = (Resolve-Path -LiteralPath $Baseline).Path
$revision = git -C $root rev-parse HEAD
if ($revision -cne $env:STREAM_BASELINE -or (git -C $root status --porcelain)) { throw 'Unexpected baseline.' }
$patchRoot = Join-Path $PSScriptRoot 'StreamVariants'
$variants = @(Get-ChildItem -LiteralPath $patchRoot -Filter '*.patch' -File | Sort-Object Name | Select-Object -ExpandProperty BaseName)
$inputs = 'original', 'minified', 'dense'
if ($variants.Count -ne 8 -or $Plan -cnotin (@('validate', 'baseline', 'explore') + $variants)) {
    throw 'Missing variants or unknown stream plan.'
}
$results = (New-Item -ItemType Directory -Path "$env:RUNNER_TEMP/stream-results").FullName
$work = (New-Item -ItemType Directory -Path "$env:RUNNER_TEMP/stream-build").FullName
$allowed = [Diagnostics.Process]::GetCurrentProcess().ProcessorAffinity.ToInt64()
$mask = if ($allowed -band 4) { 4L } else { $allowed -band (-$allowed) }
if ($mask -le 0) { throw 'No logical CPU available.' }
$cpu = [int][Math]::Log2($mask)
$utf8 = [Text.UTF8Encoding]::new($false)

<#
.SYNOPSIS
計時外で固定入力を準備します。生成した2入力も計測ホストが既知のバイト列と結果木に照合します。
#>
function New-StreamInputs {
    Copy-Item -LiteralPath "$root/Kotowari.Benchmarks/Data/test.json" -Destination "$work/original.json"
    $text = [IO.File]::ReadAllText("$work/original.json", $utf8)
    # 引用符内はエスケープを含めてそのまま残し、字句間の空白だけを取り除く。
    $compact = [regex]::Replace($text, '("(?:[^"\\]|\\.)*")|[ \t\r\n]+', '$1')
    [IO.File]::WriteAllText("$work/minified.json", $compact, $utf8)

    $name = '日本語😀' * 16
    $dense = [Text.StringBuilder]::new('{"items":[')
    for ($i = 0; $i -lt 32768; $i++) {
        if ($i -ne 0) { [void]$dense.Append(',') }
        $id = $i.ToString([Globalization.CultureInfo]::InvariantCulture)
        [void]$dense.Append('{"id":').Append($id).Append(',"name":"').Append($name).Append('","ok":true}')
    }
    [IO.File]::WriteAllText("$work/dense.json", $dense.Append(']}').ToString(), $utf8)
}

<#
.SYNOPSIS
候補ごとに基準の作業ツリーを作り、本体だけを同じ設定でビルドします。ホストと文法は共通のコピーを使います。
.PARAMETER Name
基準を表す Base またはパッチ名。
.OUTPUTS
実行時に照合する本体、文法、計測ホストの SHA-256。
#>
function New-StreamBinaries([string] $Name) {
    $tree = "$work/src-$Name"
    git -C $root worktree add --quiet --detach $tree $revision
    if ($Name -cne 'Base') {
        git -C $tree apply --whitespace=error -- "$patchRoot/$Name.patch"
        $files = @(git -C $tree diff --name-only)
        if (!$files.Count -or @($files -cnotmatch '^Kotowari/Core/[A-Za-z0-9]+\.cs$').Count) {
            throw "Unexpected changes for $Name."
        }
        git -C $tree diff --check
    }
    $bin = "$work/bin-$Name"
    Copy-Item -LiteralPath "$work/probe" -Destination $bin -Recurse
    dotnet build "$tree/Kotowari/Marimo.Kotowari.csproj" -c Release -o "$work/core-$Name" --disable-build-servers --no-incremental -v:q | Out-Host
    Copy-Item -LiteralPath "$work/core-$Name/Marimo.Kotowari.dll" -Destination "$bin/Marimo.Kotowari.dll" -Force
    return @{
        coreHash = (Get-FileHash -LiteralPath "$bin/Marimo.Kotowari.dll").Hash
        callerHash = (Get-FileHash -LiteralPath "$bin/Marimo.Kotowari.Benchmarks.JsonParser.dll").Hash
        hostHash = (Get-FileHash -LiteralPath "$bin/StreamProbe.dll").Hash
    }
}

<#
.SYNOPSIS
各起動前に5秒間の負荷を確認します。無効・高負荷の間は起動せず、10分以内に確認できなければ失敗扱いで停止します。
.OUTPUTS
有効標本数、全体平均、対象CPU最大使用率、起動を見合わせた回数。
#>
function Wait-StreamIdle {
    $until = [DateTime]::UtcNow.AddMinutes(10)
    $rejected = 0
    do {
        $valid = @()
        try {
            $samples = Get-Counter '\Processor(_Total)\% Processor Time', "\Processor($cpu)\% Processor Time" -SampleInterval 1 -MaxSamples 6
            $valid = @($samples | Where-Object {
                $_.CounterSamples.Count -eq 2 -and
                $_.CounterSamples.InstanceName -contains '_total' -and
                $_.CounterSamples.InstanceName -contains "$cpu" -and
                !($_.CounterSamples | Where-Object { $_.Status -gt 1 -or ![double]::IsFinite($_.CookedValue) -or $_.CookedValue -lt 0 })
            })
        }
        catch { Write-Host 'Retrying an unavailable CPU counter.' }
        if ($valid.Count -ge 4) {
            $mean = ($valid.CounterSamples | Where-Object InstanceName -EQ '_total' | Measure-Object CookedValue -Average).Average
            $max = ($valid.CounterSamples | Where-Object InstanceName -EQ "$cpu" | Measure-Object CookedValue -Maximum).Maximum
            $other = @(Get-Process | Where-Object {
                try { $_.Id -ne $PID -and $_.ProcessorAffinity.ToInt64() -eq $mask } catch { $false }
            })
            if ($mean -le 20 -and $max -le 80 -and $other.Count -eq 0) {
                return @{ count = $valid.Count; totalMean = $mean; cpuMax = $max; rejected = $rejected }
            }
        }
        $rejected++
        Start-Sleep -Seconds 30
    } while ([DateTime]::UtcNow -lt $until)
    throw 'Unable to verify an idle runner. Retained partial results must not be treated as a complete comparison.'
}

<#
.SYNOPSIS
検証または計時用にホストを1回起動し、実際にロードされた3個のDLLと実行条件を照合します。
.PARAMETER Name
本体の版。
.PARAMETER Sample
入力名。
.PARAMETER Route
文字列 S または UTF-8 U。
.PARAMETER Mode
validate なら計時なし、measure なら負荷確認後に計時します。
.OUTPUTS
検証結果と各バッチの観測値。計時時は開始前の負荷も含みます。
#>
function Invoke-StreamProbe([string] $Name, [string] $Sample, [string] $Route, [string] $Mode) {
    $load = if ($Mode -eq 'measure') { Wait-StreamIdle }
    $assembly = "$work/bin-$Name/StreamProbe.dll"
    $raw = dotnet exec --fx-version 11.0.1 $assembly $Sample $Route "$work/$Sample.json" $Mode $mask
    $run = $raw | ConvertFrom-Json
    $hashes = $binaries[$Name]
    if ($run.coreHash -cne $hashes.coreHash -or $run.callerHash -cne $binaries.Base.callerHash -or
        $run.hostHash -cne $binaries.Base.hostHash -or $run.input -cne $Sample -or $run.mode -cne $Mode -or
        $run.route -cne $Route -or $run.affinity -ne $mask -or $run.runtime -cne '11.0.1') {
        throw "Unexpected binary, input or runtime for $Name."
    }
    $run | Add-Member -NotePropertyMembers @{ variant = $Name; load = $load }
    return $run
}

<#
.SYNOPSIS
基準と比較先を同一ランナー上で交互に起動します。完了した各起動の結果を先に残し、全組そろってから集計します。
.PARAMETER Name
候補の版。入力方式と同一版の対照では Base を使います。
.PARAMETER Sample
両側に使う入力名。
.PARAMETER RouteA
基準の入力方式。
.PARAMETER RouteB
比較先の入力方式。
.PARAMETER Pairs
独立した2起動の組数。探索と独立確認の観測値は合算しません。
#>
function Compare-StreamPair([string] $Name, [string] $Sample, [string] $RouteA, [string] $RouteB, [int] $Pairs) {
    $case = "$Name-$Sample-$RouteA-$RouteB"
    Write-Host "$case ($Pairs pairs)"
    $runs = foreach ($pair in 1..$Pairs) {
        $order = if ($pair % 2) { 'A', 'B' } else { 'B', 'A' }
        foreach ($side in $order) {
            $run = if ($side -eq 'A') {
                Invoke-StreamProbe Base $Sample $RouteA measure
            } else {
                Invoke-StreamProbe $Name $Sample $RouteB measure
            }
            $run | Add-Member -NotePropertyMembers @{ pair = $pair; side = $side }
            $run | ConvertTo-Json -Depth 6 -Compress | Add-Content -LiteralPath "$results/$case.jsonl" -Encoding utf8
            $run
        }
    }
    $stats = Get-StreamSummary -Runs $runs -Pairs $Pairs
    $stats | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$results/$case.json" -Encoding utf8
    $wall = $stats.wallMs
    $line = '| {0} | {1} | {2:F3} | {3:F3} | {4:F6} | [{5:F6}, {6:F6}] | {7:F6} / {8:F6} | {9:F0} / {10:F0} |' -f
        $case, $Pairs, $wall.meanA, $wall.meanB, $wall.ratio, $wall.lower, $wall.upper, $wall.ab, $wall.ba,
        $stats.bytes.meanA, $stats.bytes.meanB
    Add-Content -LiteralPath "$results/summary.md" -Value $line -Encoding utf8
}

# SDK はランナーに共存する他のバージョンを選ばないよう、作業用ディレクトリで固定する。
Push-Location -LiteralPath $work
try {
    '{"sdk":{"version":"11.0.101","rollForward":"disable"}}' | Set-Content -LiteralPath global.json -Encoding utf8
    $sdk = dotnet --version
    if ($sdk -cne '11.0.101') { throw 'Unexpected SDK.' }
    New-StreamInputs
    $probe = "$root/scripts/benchmarks/StreamProbe"
    Copy-Item -LiteralPath "$PSScriptRoot/StreamProbe" -Destination $probe -Recurse
    dotnet build "$probe/StreamProbe.csproj" -c Release -o "$work/probe" --disable-build-servers --no-incremental -v:q
    $selected = switch ($Plan) {
        'baseline' { 'Base' }
        { $_ -in 'validate', 'explore' } { 'Base'; $variants }
        default { 'Base'; $Plan }
    }
    $binaries = @{}
    foreach ($name in $selected) {
        $binaries[$name] = New-StreamBinaries $name
        if ($name -ne 'Base' -and $binaries[$name].coreHash -eq $binaries.Base.coreHash) {
            throw "Candidate $name did not change the library."
        }
    }
    $env:DOTNET_TieredCompilation = '1'
    $env:DOTNET_TieredPGO = '1'
    $env:DOTNET_ReadyToRun = '0'
    @{
        revision = $revision; control = $env:GITHUB_SHA; plan = $Plan; sdk = $sdk; mask = $mask
        image = $env:ImageOS; imageVersion = $env:ImageVersion; binaries = $binaries
        cpuModel = @(Get-CimInstance Win32_Processor | Select-Object -ExpandProperty Name -Unique)
        warmups = 32; batches = 8; parses = 2; tieredCompilation = 1; tieredPgo = 1; readyToRun = 0
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$results/environment.json" -Encoding utf8

    foreach ($name in $selected) {
        foreach ($sample in $inputs) {
            foreach ($route in 'S', 'U') {
                $check = Invoke-StreamProbe $name $sample $route validate
                $check | ConvertTo-Json -Depth 5 -Compress | Add-Content -LiteralPath "$results/validation.jsonl" -Encoding utf8
            }
        }
    }
    @(
        "## ストリーム比較 $Plan"
        "基準 $revision / SDK $sdk / .NET 11.0.1 x64 / Dynamic PGO 有効 / CPUマスク $mask"
        'S は文字列、U は UTF-8。入力読み取りから結果生成と全文消費の確認まで。時刻やマシンが異なるジョブの観測値は合算しません。'
        "全 $(@($selected).Count * 6) 通りの入力、結果木、実行ファイルの照合に成功しました。"
    ) | Set-Content -LiteralPath "$results/summary.md" -Encoding utf8
    if ($Plan -eq 'validate') { return }
    @(
        ''
        '| 比較（版・入力・A・B） | 組 | A ms | B ms | B/A | 95%区間 | AB / BA | 割当 B/解析（A / B） |'
        '|---|---:|---:|---:|---:|---:|---:|---:|'
    ) | Add-Content -LiteralPath "$results/summary.md" -Encoding utf8
    switch ($Plan) {
        'baseline' {
            Compare-StreamPair Base original U U 4
            Compare-StreamPair Base original S U 24
            Compare-StreamPair Base dense S U 12
        }
        'explore' {
            foreach ($name in $variants) {
                $sample = if ($name -eq 'Relative') { 'dense' } else { 'original' }
                Compare-StreamPair $name $sample U U 6
            }
        }
        default {
            Compare-StreamPair $Plan original U U 24
            Compare-StreamPair $Plan minified U U 24
            Compare-StreamPair $Plan original S S 24
            $densePairs = if ($Plan -eq 'Relative') { 24 } else { 12 }
            Compare-StreamPair $Plan dense U U $densePairs
        }
    }
}
finally { Pop-Location }
