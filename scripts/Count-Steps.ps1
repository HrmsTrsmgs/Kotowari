#Requires -Version 7.0
<#
.SYNOPSIS
Summarizes physical lines and implementation steps in the current working tree.
.DESCRIPTION
Counts current Git tracked and non-ignored untracked files in configured scopes.
Configure arrays named src, tests, scripts, and exclude in scripts/Count-Steps.paths.psd1.
Optional benchmarks and samples arrays report those files separately.
Generated files under src/api are excluded by default. Comment and string classification is lexical
and may be approximate for files mixing language syntaxes (for example Razor with embedded code),
PowerShell here-strings, and language-specific interpolated or verbatim string forms.
Supported extensions are .cs, .ts, .tsx, .mts, .cts, .js, .jsx, .mjs, .cjs, .razor,
.html, .css, .ps1, and .rb (Ruby). A step is a nonblank physical line containing code; code with an
inline comment still counts as one step.
.PARAMETER AsObject
Return rows with Scope, Language, Files, TotalLines, BlankLines, CommentLines, and Steps.
.EXAMPLE
./scripts/Count-Steps.ps1
.EXAMPLE
./scripts/Count-Steps.ps1 -AsObject | Format-Table
#>
[CmdletBinding()]
param([switch]$AsObject)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

function Get-LineKinds([string[]]$Lines, [string]$Language) {
    $blockEnd = $null
    $stringEnd = $null
    $stringAllowsEscape = $false
    $kinds = [Collections.Generic.List[string]]::new()

    foreach ($line in $Lines) {
        $hasCode = $false
        for ($i = 0; $i -lt $line.Length; $i++) {
            $ch = $line[$i]
            $next = if ($i + 1 -lt $line.Length) { $line[$i + 1] } else { [char]0 }
            $third = if ($i + 2 -lt $line.Length) { $line[$i + 2] } else { [char]0 }

            if ($null -ne $blockEnd) {
                if ($blockEnd -eq '=end') {
                    if ($line -match '^=end(?:[ \t]|$)') { $blockEnd = $null; break }
                    continue
                }
                if ($line.Substring($i).StartsWith($blockEnd, [StringComparison]::Ordinal)) {
                    $i += $blockEnd.Length - 1
                    $blockEnd = $null
                }
                continue
            }

            if ($null -ne $stringEnd) {
                $hasCode = $true
                if ($line.Substring($i).StartsWith($stringEnd, [StringComparison]::Ordinal)) {
                    $i += $stringEnd.Length - 1
                    $stringEnd = $null
                    $stringAllowsEscape = $false
                } elseif ($stringAllowsEscape -and $ch -eq '\') {
                    $i++
                }
                continue
            }

            if ([char]::IsWhiteSpace($ch)) { continue }
            if ($Language -in 'PowerShell','Ruby' -and $ch -eq '#') { break }
            if ($Language -eq 'Ruby' -and $i -eq 0 -and $line -match '^=begin(?:[ \t]|$)') { $blockEnd = '=end'; break }
            if ($Language -in 'C#','TypeScript','JavaScript','CSS','Razor' -and $ch -eq '/' -and $next -eq '/') { break }
            if ($Language -in 'C#','TypeScript','JavaScript','CSS','Razor' -and $ch -eq '/' -and $next -eq '*') {
                $blockEnd = '*/'; $i++; continue
            }
            if ($Language -in 'HTML','Razor' -and $line.Substring($i).StartsWith('<!--', [StringComparison]::Ordinal)) {
                $blockEnd = '-->'; $i += 3; continue
            }
            if ($Language -eq 'Razor' -and $line.Substring($i).StartsWith('@*', [StringComparison]::Ordinal)) {
                $blockEnd = '*@'; $i++; continue
            }
            if ($Language -eq 'PowerShell' -and $line.Substring($i).StartsWith('<#', [StringComparison]::Ordinal)) {
                $blockEnd = '#>'; $i++; continue
            }

            if ($Language -eq 'C#' -and $ch -eq '@' -and $next -eq '"') {
                $hasCode = $true; $stringEnd = '"'; $stringAllowsEscape = $false; $i++; continue
            }
            if ($Language -eq 'C#' -and $ch -eq '"' -and $next -eq '"' -and $third -eq '"') {
                $quoteCount = 3
                while ($i + $quoteCount -lt $line.Length -and $line[$i + $quoteCount] -eq '"') { $quoteCount++ }
                $stringEnd = '"' * $quoteCount; $stringAllowsEscape = $false; $hasCode = $true; $i += $quoteCount - 1; continue
            }
            if ($Language -in 'TypeScript','JavaScript' -and $ch -eq '`') {
                $stringEnd = '`'; $stringAllowsEscape = $true; $hasCode = $true; continue
            }
            if ($ch -eq '"' -or $ch -eq "'") {
                $hasCode = $true; $stringEnd = [string]$ch; $stringAllowsEscape = $true; continue
            }
            $hasCode = $true
        }
        if ($stringEnd -in '"', "'") { $stringEnd = $null; $stringAllowsEscape = $false }
        $kinds.Add($(if ($hasCode) { 'Code' } elseif ($line.Trim().Length -eq 0) { 'Blank' } else { 'Comment' }))
    }
    $kinds.ToArray()
}

$pathSettingsFile = Join-Path $PSScriptRoot 'Count-Steps.paths.psd1'
if (Test-Path -LiteralPath $pathSettingsFile -PathType Leaf) { $pathSettings = Import-PowerShellDataFile -LiteralPath $pathSettingsFile }
else { $pathSettings = @{ src=@('src'); tests=@('tests'); scripts=@('scripts'); exclude=@('src/api') } }
$optionalGroups = @('benchmarks','samples' | Where-Object { $pathSettings.ContainsKey($_) })
$configuredGroups = @('src','tests','scripts','exclude') + $optionalGroups
foreach ($scopeName in $configuredGroups) {
    if ($pathSettings[$scopeName] -isnot [array]) { throw "設定の '$scopeName' は相対パスの配列で指定してください。" }
}
$pathGroups = @{}
foreach ($scopeName in $configuredGroups) {
    $pathGroups[$scopeName] = @($pathSettings[$scopeName] | ForEach-Object {
        $normalized = ([string]$_).Replace('\','/')
        if ([string]::IsNullOrWhiteSpace($normalized) -or $normalized.StartsWith('/') -or $normalized -match '^[A-Za-z]:' -or $normalized -match '(^|/)\.\.?(/|$)') { throw '対象パスはリポジトリ内の相対パスで指定してください。' }
        $normalized = $normalized.TrimEnd('/')
        $normalized
    })
}
$files = @(& git -C $repositoryRoot -c core.quotepath=false ls-files --cached --others --exclude-standard --deduplicate)
if ($LASTEXITCODE -ne 0) { throw 'Git から作業ファイル一覧を取得できませんでした。' }
function Test-PathWithin([string]$Path, [string[]]$Roots) { foreach ($root in $Roots) { if ($Path -ceq $root -or $Path.StartsWith($root + '/', [StringComparison]::Ordinal)) { return $true } }; return $false }
function Get-PathScope([string]$Path) {
    if (Test-PathWithin $Path $pathGroups.exclude) { return $null }
    foreach ($scopeName in 'tests','scripts','benchmarks','samples','src') { if (Test-PathWithin $Path $pathGroups[$scopeName]) { return $scopeName } }
    return $null
}

$counts = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
foreach ($relativePath in $files) {
    if ([string]::IsNullOrWhiteSpace($relativePath)) { continue }
    $normalizedPath = $relativePath.Replace('\','/')
    $scope = Get-PathScope $normalizedPath
    if ($null -eq $scope) { continue }
    $fullPath = Join-Path $repositoryRoot $relativePath
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) { continue }
    $extension = [IO.Path]::GetExtension($relativePath).ToLowerInvariant()
    $language = switch ($extension) {
        '.cs' { 'C#' }
        { $_ -in '.ts', '.tsx', '.mts', '.cts' } { 'TypeScript' }
        { $_ -in '.js', '.jsx', '.mjs', '.cjs' } { 'JavaScript' }
        '.razor' { 'Razor' }
        '.html' { 'HTML' }
        '.css' { 'CSS' }
        '.ps1' { 'PowerShell' }
        '.rb' { 'Ruby' }
        default { $null }
    }
    if ($null -eq $language) { continue }
    $key = "$scope`0$language"
    if (-not $counts.ContainsKey($key)) {
        $counts[$key] = [pscustomobject]@{ Scope=$scope; Language=$language; Files=0; TotalLines=0; BlankLines=0; CommentLines=0; Steps=0 }
    }
    $row = $counts[$key]
    $row.Files++
    $content = [IO.File]::ReadAllText($fullPath)
    if ($content.Length -eq 0) { continue }
    $lines = [regex]::Split($content, "\r\n|\n|\r")
    if ($content.EndsWith("`n") -or $content.EndsWith("`r")) { $lines = $lines[0..($lines.Length - 2)] }
    foreach ($kind in (Get-LineKinds $lines $language)) {
        $row.TotalLines++
        if ($kind -eq 'Blank') { $row.BlankLines++ }
        elseif ($kind -eq 'Comment') { $row.CommentLines++ }
        else { $row.Steps++ }
    }
}

$rows = @($counts.Values | Sort-Object @{Expression={ @('src','benchmarks','samples','tests','scripts').IndexOf($_.Scope) }}, @{Expression={ $_.Language }})
$total = [pscustomobject]@{
    Scope='Total'; Language='All'; Files=0; TotalLines=0; BlankLines=0; CommentLines=0; Steps=0
}
foreach ($row in $rows) {
    $total.Files += $row.Files; $total.TotalLines += $row.TotalLines; $total.BlankLines += $row.BlankLines
    $total.CommentLines += $row.CommentLines; $total.Steps += $row.Steps
}
$result = @($rows) + $total
if ($AsObject) { $result; exit }
$result | Format-Table -AutoSize | Out-String | Write-Host
