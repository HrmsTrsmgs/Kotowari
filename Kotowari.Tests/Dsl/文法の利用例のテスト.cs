using System.Globalization;
using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Dsl.Grammar;

namespace Marimo.Kotowari.Tests.Dsl;

using Marimo.Kotowari.Dsl;

public sealed class 文法の利用例のテスト
{
    [Fact(Skip = "[公開DSL 038] Raw で数字の反復を一字句として扱う処理を実装する際に解除する。")]
    public void 空白指定は一つの数値の途中にある空白を読み飛ばしません()
    {
        var tested = 式の数値().WithWhiteSpace(Char(' '));

        tested.ParseAll("1 2").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 039] Producing と全文解析の公開名を確認し、式の文法を実装する際に解除する。")]
    public void 算術式を全文解析すると生成した計算結果を返します()
    {
        算術式().ParseAll("2+3-1").Value.Should().Be(4);
    }

    [Fact(Skip = "[公開DSL 040] 全文解析の公開名を確認し、入力末尾の検査を実装する際に解除する。")]
    public void 演算子の後に数がない算術式は全文解析に失敗します()
    {
        算術式().ParseAll("2+").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 041] 全文解析の公開名を確認し、入力末尾の検査を実装する際に解除する。")]
    public void 式の後に未知の文字が残ると全文解析に失敗します()
    {
        算術式().ParseAll("2?").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 048] 算術式の字句境界に空白規則を継承する処理を実装する際に解除する。")]
    public void 算術式に空白を一度指定すると数値と演算子の間の空白を読み飛ばします()
    {
        var tested = 算術式().WithWhiteSpace(Char(' '));

        tested.ParseAll("2 + 3").Value.Should().Be(5);
    }

    [Fact(Skip = "[公開DSL 050] Raw の内部で埋め込み式が明示した空白規則を使えるようにする際に解除する。")]
    public void 補間式の値を埋め込み本文の空白を保ったまま文字列を連結します()
    {
        var 空白 = Char(' ');
        var 文字列 = 補間できる文字列(空白);
        var tested =
            (文字列 + ~(Char('+') >> 文字列))
                .Producing(it => it.Item1 + string.Concat(it.Item2))
                .WithWhiteSpace(空白);

        tested.ParseAll(
            """
            "合計: ${ 2 + 3 }  円" + "です"
            """).Value.Should().Be("合計: 5  円です");
    }

    static Parser<string> 補間できる文字列(Parser<char> 空白)
    {
        var 引用符 = Char('"');
        var 埋め込み開始 = Text("${");
        var 任意の一文字 = Char(_ => true);
        var 本文の一文字 = !埋め込み開始 >> !引用符 >> 任意の一文字;
        var 本文 = (+本文の一文字).Producing(it => new string([.. it]));
        var 埋め込み式 =
            (埋め込み開始 >> ~空白 >> 算術式().WithWhiteSpace(空白) << Char('}'))
                .Producing(it => it.ToString(CultureInfo.InvariantCulture));

        return (引用符 >> ~(本文 / 埋め込み式) << 引用符).Raw().Producing(string.Concat);
    }

    static Parser<int> 算術式()
    {
        var 数値 = 式の数値();
        var 項 = (Chars("+-") + 数値).Producing(it => it.Item1 == '+' ? it.Item2 : -it.Item2);
        return (数値 + ~項).Producing(it => it.Item1 + it.Item2.Sum());
    }

    static Parser<int> 式の数値() =>
        (+Char(char.IsAsciiDigit)).Raw()
            .Producing(it => int.Parse(new string([.. it]), CultureInfo.InvariantCulture));
}
