#Requires -Version 7.6
$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '../Enable-NextSkippedTest.ps1'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$fixtureRoot = Join-Path $repositoryRoot ('artifacts/skip-script-tests/' + [guid]::NewGuid().ToString('N'))
$passed = 0
$failed = 0

function Assert-Equal($Actual, $Expected) {
    if ($Actual -cne $Expected) { throw "期待値: <$Expected> / 実際: <$Actual>" }
}

function Arrange-Fixture([string] $Content, [string] $Name = 'a.cs', [bool] $Bom = $false) {
    $path = Join-Path $script:caseRoot $Name
    [IO.Directory]::CreateDirectory((Split-Path $path -Parent)) | Out-Null
    [IO.File]::WriteAllText($path, $Content, [Text.UTF8Encoding]::new($Bom))
    return $path
}

function Invoke-SkipFixture([string] $Path, [hashtable] $Selection = @{}) {
    $result = & $scriptPath -Path $caseRoot @Selection
    [pscustomobject]@{
        Result = $result
        Source = [IO.File]::ReadAllText($path)
    }
}

function Assert-Fails([scriptblock] $Action, [string] $Message) {
    $caught = $false
    try { & $Action | Out-Null } catch {
        if ($_.Exception.Message -notlike $Message) { throw }
        $caught = $true
    }
    if (-not $caught) { throw '失敗せず終了しました。' }
}

function Test-Case([string] $Name, [scriptblock] $Action) {
    $script:caseRoot = Join-Path $fixtureRoot ([guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($script:caseRoot) | Out-Null
    try {
        & $Action
        $script:passed++
        Write-Output "PASS: $Name"
    } catch {
        $script:failed++
        Write-Output "FAIL: $Name / $_"
    }
}

try {
    Test-Case '既存の角括弧形式もグループと番号として認識する' {
        $path = Arrange-Fixture 'class T { [Fact(Skip = "[空白責務分離 04] 後")] void A() {} [Fact(Skip = "[空白責務分離 01] 先")] void B() {} }'
        Assert-Fails { & $scriptPath -Path $caseRoot } '*該当するSkip*'
        $result = & $scriptPath -Path $caseRoot -Group 空白責務分離
        Assert-Equal $result.Group '空白責務分離'
        Assert-Equal $result.Number 1
        Assert-Equal ([IO.File]::ReadAllText($path)) 'class T { [Fact(Skip = "[空白責務分離 04] 後")] void A() {} [Fact] void B() {} }'
    }
    Test-Case '改行を含む角括弧形式の理由からグループと番号を認識する' {
        $path = Arrange-Fixture 'using Xunit; public class T { [Fact(Skip = "[G 001] 前半\n後半")] public void A() {} [Fact(Skip = "[Other 001] 別")] public void B() {} }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Result.Group 'G'
        Assert-Equal $fixture.Result.Number 1
        Assert-Equal $fixture.Result.Reason "[G 001] 前半`n後半"
        Assert-Equal $fixture.Source 'using Xunit; public class T { [Fact] public void A() {} [Fact(Skip = "[Other 001] 別")] public void B() {} }'
    }
    Test-Case '角括弧形式の無グループ番号にも対応する' {
        $path = Arrange-Fixture 'class T { [Theory] [InlineData(2, Skip = "[002] 後")] [InlineData(1, Skip = "[001] 先")] void A(int n) {} }'
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Result.Group ''
        Assert-Equal $fixture.Result.Number 1
        Assert-Equal $fixture.Source 'class T { [Theory] [InlineData(2, Skip = "[002] 後")] [InlineData(1)] void A(int n) {} }'
    }
    Test-Case '改行を含むコロン形式の理由からグループと番号を認識する' {
        $path = Arrange-Fixture 'using Xunit; public class T { [Fact(Skip = "G 001: 前半\n後半")] public void A() {} [Fact(Skip = "Other 001: 別")] public void B() {} }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Result.Group 'G'
        Assert-Equal $fixture.Result.Number 1
        Assert-Equal $fixture.Result.Reason "G 001: 前半`n後半"
        Assert-Equal $fixture.Source 'using Xunit; public class T { [Fact] public void A() {} [Fact(Skip = "Other 001: 別")] public void B() {} }'
    }
    Test-Case '角括弧とコロン形式で重複する番号も止める' {
        $source = 'class T { [Fact(Skip = "[G 01] A")] void A() {} [Fact(Skip = "G 01: B")] void B() {} }'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot -Group G } '*重複*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case '指定グループの番号順で一件だけ解除する' {
        $a = Arrange-Fixture -Name 'a.cs' -Content 'class T { [Fact(Skip = "Group 02: 後で")] void A() {} }'
        $b = Arrange-Fixture -Name 'b.cs' -Content 'class T { [Fact(Skip = "Group 01: 先に")] void B() {} }'
        $other = Arrange-Fixture -Name 'c.cs' -Content 'class T { [Fact(Skip = "Other 01: 別")] void C() {} }'
        $result = & $scriptPath -Path $caseRoot -Group Group
        Assert-Equal $result.File $b
        Assert-Equal $result.Number 1
        Assert-Equal $result.Changed $true
        Assert-Equal ([IO.File]::ReadAllText($b)) 'class T { [Fact] void B() {} }'
        Assert-Equal ([IO.File]::ReadAllText($a)) 'class T { [Fact(Skip = "Group 02: 後で")] void A() {} }'
        Assert-Equal ([IO.File]::ReadAllText($other)) 'class T { [Fact(Skip = "Other 01: 別")] void C() {} }'
    }
    Test-Case 'グループ省略時は無グループの番号付きから選ぶ' {
        $path = Arrange-Fixture 'class T { [Fact(Skip = "Named 01: 別")] void A() {} [Fact(Skip = "02: 後")] void B() {} [Fact(Skip = "01: 先")] void C() {} [Fact(Skip = "従来の理由")] void D() {} }'
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Result.Group ''
        Assert-Equal $fixture.Result.Number 1
        Assert-Equal $fixture.Source 'class T { [Fact(Skip = "Named 01: 別")] void A() {} [Fact(Skip = "02: 後")] void B() {} [Fact] void C() {} [Fact(Skip = "従来の理由")] void D() {} }'
    }
    Test-Case '番号なしはファイル名と出現順で選び次回は次へ進む' {
        $b = Arrange-Fixture -Name 'b.cs' -Content 'class T { [Fact(Skip = "B")] void B() {} }'
        $a = Arrange-Fixture -Name 'a.cs' -Content 'class T { [Fact(Skip = "A1")] void A() {} [Fact(Skip = "A2")] void B() {} }'
        $first = & $scriptPath -Path $caseRoot
        Assert-Equal $first.Reason 'A1'
        $second = & $scriptPath -Path $caseRoot
        Assert-Equal $second.Reason 'A2'
        Assert-Equal ([IO.File]::ReadAllText($a)) 'class T { [Fact] void A() {} [Fact] void B() {} }'
        Assert-Equal ([IO.File]::ReadAllText($b)) 'class T { [Fact(Skip = "B")] void B() {} }'
    }
    Test-Case '同じグループで番号が重複したら変更しない' {
        $source = 'class T { [Fact(Skip = "G 01: A")] void A() {} [Fact(Skip = "G 01: B")] void B() {} }'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot -Group G } '*重複*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case '対象なしは別グループを解除しない' {
        $source = 'class T { [Fact(Skip = "G 01: A")] void A() {} }'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot } '*該当するSkip*'
        Assert-Fails { & $scriptPath -Path $caseRoot -Group Other } '*該当するSkip*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case 'WhatIfは選択結果だけ返して書き込まない' {
        $source = 'class T { [Fact(Skip = "01: A")] void A() {} }'
        $path = Arrange-Fixture $source
        $result = & $scriptPath -Path $caseRoot -WhatIf
        Assert-Equal $result.Changed $false
        Assert-Equal $result.Number 1
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case 'InlineDataの一行だけ解除し他の引数を保つ' {
        $path = Arrange-Fixture 'class T { [Theory] [InlineData(1, Skip = "G 01: A")] [InlineData(2, Skip = "G 02: B")] void A(int value) {} }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Source 'class T { [Theory] [InlineData(1)] [InlineData(2, Skip = "G 02: B")] void A(int value) {} }'
    }
    Test-Case 'Theoryの他の名前付き引数を保つ' {
        $path = Arrange-Fixture 'class T { [Theory(Skip = "A", DisplayName = "名前")] void A(int n) {} }'
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Source 'class T { [Theory( DisplayName = "名前")] void A(int n) {} }'
    }
    Test-Case 'MemberDataの参照先を保つ' {
        $path = Arrange-Fixture 'class T { [Theory] [MemberData(nameof(Data), Skip = "A")] void A(int n) {} }'
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Source 'class T { [Theory] [MemberData(nameof(Data))] void A(int n) {} }'
    }
    Test-Case 'TheoryDataRowのSkipプロパティだけ解除する' {
        $path = Arrange-Fixture 'class T { object Data => new TheoryDataRow<int>(1) { Skip = "G 01: A", Label = "保持" }; }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Source 'class T { object Data => new TheoryDataRow<int>(1) {  Label = "保持" }; }'
    }
    Test-Case 'TheoryDataRowの初期化子にSkipだけがあれば末尾のカンマも除く' {
        $path = Arrange-Fixture 'using Xunit; public class T { public TheoryDataRow<int> Row => new TheoryDataRow<int>(1) { Skip = "[G 001] test", }; }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Result.Number 1
        Assert-Equal $fixture.Source 'using Xunit; public class T { public TheoryDataRow<int> Row => new TheoryDataRow<int>(1) {  }; }'
    }
    Test-Case '型が明示されたデータ列のtarget-typed newにも対応する' {
        $path = Arrange-Fixture 'class T { TheoryDataRow<int>[] Data => [new(1) { Skip = "01: A" }]; }'
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Source 'class T { TheoryDataRow<int>[] Data => [new(1) {  }]; }'
    }
    Test-Case 'TheoryDataRowのデータとして作る別の型のSkipは解除しない' {
        $source = @'
using Xunit;

public class T
{
    public TheoryDataRow<Options> Row => new(new() { Skip = "[G 001] config" });

    [Fact(Skip = "[G 002] test")]
    public void A() {}
}

public sealed class Options
{
    public string? Skip { get; init; }
}
'@
        $path = Arrange-Fixture $source
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Result.Number 2
        Assert-Equal $fixture.Source ($source.Replace('[Fact(Skip = "[G 002] test")]', '[Fact]'))
    }
    Test-Case 'WithSkipだけ解除しデータと他のメタデータを保つ' {
        $path = Arrange-Fixture 'class T { object Data => new TheoryDataRow<int>(1).WithSkip("G 01: A").WithTimeout(500); }'
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Source 'class T { object Data => new TheoryDataRow<int>(1).WithTimeout(500); }'
    }
    Test-Case 'TheoryDataRowから別の型を返す呼び出しのWithSkipは解除しない' {
        $source = @'
using Xunit;

public class T
{
    private Options Config => new TheoryDataRow<int>(1).AsOptions().WithSkip("[G 001] config");

    [Fact(Skip = "[G 002] test")]
    public void A() {}
}

internal static class TheoryDataRowExtensions
{
    public static Options AsOptions(this TheoryDataRow<int> row) => new();
}

internal sealed record Options(string? Skip = null)
{
    public Options WithSkip(string reason) => new(reason);
}
'@
        $path = Arrange-Fixture $source
        $fixture = Invoke-SkipFixture $path @{ Group = 'G' }
        Assert-Equal $fixture.Result.Number 2
        Assert-Equal $fixture.Source ($source.Replace('[Fact(Skip = "[G 002] test")]', '[Fact]'))
    }
    Test-Case '文字列・コメント内とテスト以外のSkipは変更しない' {
        $source = @'
class T {
    string Text = "[Fact(Skip = \"偽物\")]";
    // [Fact(Skip = "偽物")]
    object Config => new Options { Skip = "設定" };
    [Fact(Skip = "本物")] void A() {}
}
'@
        $path = Arrange-Fixture $source
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Source ($source.Replace('[Fact(Skip = "本物")]', '[Fact]'))
    }
    Test-Case 'UTF-8 BOMとCRLFを維持する' {
        $source = "class T {`r`n    [Fact(Skip = @`"未対応`")]`r`n    void A() {}`r`n}`r`n"
        $path = Arrange-Fixture $source -Bom $true
        & $scriptPath -Path $caseRoot | Out-Null
        $bytes = [IO.File]::ReadAllBytes($path)
        Assert-Equal ([Convert]::ToHexString($bytes[0..2])) 'EFBBBF'
        Assert-Equal ([IO.File]::ReadAllText($path)) ($source.Replace('[Fact(Skip = @"未対応")]', '[Fact]'))
    }
    Test-Case '文字列定数の参照は評価せず変更しない' {
        $source = 'class T { const string Reason = "A"; [Fact(Skip = Reason)] void A() {} }'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot } '*文字列リテラル*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case '構文エラーがあれば変更しない' {
        $source = 'class T { [Fact(Skip = "A")] void A() {'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot } '*C#構文エラー*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case '三つのSkip構文でnullを候補にしない' {
        $source = @'
using Xunit;

public class T
{
    private TheoryDataRow<int> InitializedRow => new TheoryDataRow<int>(1) { Skip = null };
    private TheoryDataRow<int> FluentRow => new TheoryDataRow<int>(2).WithSkip(null);

    [Fact(Skip = null)]
    public void A() {}

    [Fact(Skip = "対象")]
    public void B() {}
}
'@
        $path = Arrange-Fixture $source
        $fixture = Invoke-SkipFixture $path
        Assert-Equal $fixture.Result.Reason '対象'
        Assert-Equal $fixture.Source ($source.Replace('[Fact(Skip = "対象")]', '[Fact]'))
    }
    Test-Case '解除後に構文エラーが生じる場合は変更しない' {
        $source = @'
using Xunit;

public class T
{
    [Theory(
#if true
        Skip = "対象"
#endif
        , DisplayName = "保持")]
    public void A(int value) {}
}
'@
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot } '*解除後のC#構文*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
    Test-Case '外側のTheoryでSkipされたデータの解除は止める' {
        $source = 'class T { [Theory(Skip = "親")] [InlineData(1, Skip = "G 01: A")] void A(int n) {} }'
        $path = Arrange-Fixture $source
        Assert-Fails { & $scriptPath -Path $caseRoot -Group G } '*Theory全体*'
        Assert-Equal ([IO.File]::ReadAllText($path)) $source
    }
} finally {
    $artifactsRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'artifacts')) + [IO.Path]::DirectorySeparatorChar
    if ($fixtureRoot.StartsWith($artifactsRoot, [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path -LiteralPath $fixtureRoot)) {
        Remove-Item -LiteralPath $fixtureRoot -Recurse -Force
    }
}
Write-Output "結果: $passed 成功 / $failed 失敗"
if ($failed -gt 0) { exit 1 }
