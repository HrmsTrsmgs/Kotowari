using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Dsl.Grammar;

namespace Marimo.Kotowari.Tests.Dsl;

using Marimo.Kotowari.Dsl;

public sealed class 公開メソッドのテスト
{
    [Fact(Skip = "[公開DSL 033] 解析時に参照を解決する再帰の公開形を確認し、遅延参照を実装する際に解除する。")]
    public void 再帰規則を組み立てた後に括弧の内側で同じ規則を使えます()
    {
        Parser<char>? 式 = null;
        var 括弧付きの式 = Char('(') >> Deferred(() => 式 ?? throw new InvalidOperationException()) << Char(')');
        式 = 括弧付きの式 / Char('x');

        式.ParseAll("((x))").Value.Should().Be('x');
    }

    [Fact(Skip = "[公開DSL 034] 合成された規則への空白指定を実装する際に解除する。")]
    public void トップレベルの空白指定が反復の中の選択まで伝わります()
    {
        var 要素 = (Char('a') >> Char('b')) / (Char('c') >> Char('d'));
        var tested = (+要素).WithWhiteSpace(Char(' '));

        tested.ParseAll("a b c d").Value.Should().Equal('b', 'd');
    }

    [Fact(Skip = "[公開DSL 035] 子が明示した空白規則の優先を実装する際に解除する。")]
    public void 子の規則は明示した空白を読み飛ばします()
    {
        var tested = 空白が異なる文法();

        tested.ParseAll("[ a\tb ]").Value.Should().Be('b');
    }

    [Fact(Skip = "[公開DSL 036] 子が明示した空白規則の優先を実装する際に解除する。")]
    public void 子の規則は親だけで指定した空白を内部で読み飛ばしません()
    {
        var tested = 空白が異なる文法();

        tested.ParseAll("[ a b ]").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 037] 字句内での空白の扱いを実装する際に解除する。")]
    public void 空白指定は文字列リテラルの途中にある空白を読み飛ばしません()
    {
        var tested = Text("let").WithWhiteSpace(Char(' '));

        tested.ParseAll("l et").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 042] Producing の呼び出し条件の候補を確認し、値の変換を実装する際に解除する。")]
    public void 一致に失敗した規則の変換は呼ばれません()
    {
        var 数字を変換した回数 = 0;
        var tested = Char(char.IsAsciiDigit)
            .Producing(it =>
            {
                数字を変換した回数++;
                return it - '0';
            });

        tested.ParseAll("x").IsSuccess.Should().BeFalse();
        数字を変換した回数.Should().Be(0);
    }

    [Fact(Skip = "[公開DSL 043] OnAccepted の名前と実行条件の候補を確認し、採用時の通知を実装する際に解除する。")]
    public void 採用された候補の各一致だけが一度ずつ通知されます()
    {
        var 通知 = new List<string>();
        var 後で棄却される候補 = Char('a').OnAccepted(_ => 通知.Add("aだった候補")) >> Char('!');
        var 採用される候補 = Chars("ab").OnAccepted(it => 通知.Add(it.ToString()));
        var tested = +(後で棄却される候補 / 採用される候補);

        tested.ParseAll("ab").IsSuccess.Should().BeTrue();
        通知.Should().Equal("a", "b");
    }

    [Fact(Skip = "[公開DSL 044] OnAccepted の名前と最終採用時に実行する候補を確認し、採用時の通知を実装する際に解除する。")]
    public void 全文解析に失敗すると途中の一致は通知されません()
    {
        var 通知 = new List<char>();
        var tested = Char('a').OnAccepted(通知.Add);

        tested.ParseAll("a?").IsSuccess.Should().BeFalse();
        通知.Should().BeEmpty();
    }

    [Fact(Skip = "[公開DSL 045] Producing の公開名を確認し、成功値の変換を実装する際に解除する。")]
    public void 成功値を変換関数に渡して変換結果を返します()
    {
        var tested = Char('7').Producing(it => it - '0');

        tested.ParseAll("7").Value.Should().Be(7);
    }

    [Fact(Skip = "[公開DSL 046] ParseAll の公開名を確認し、入力末尾の検査を実装する際に解除する。")]
    public void 全文解析は一文字の一致後に入力が残ると失敗します()
    {
        Char('a').ParseAll("ab").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 047] 単独の規則の後置空白を処理する際に解除する。")]
    public void 空白指定は一文字の直後に指定した空白を読み飛ばします()
    {
        var tested = Char('a').WithWhiteSpace(Char(' '));

        tested.ParseAll("a ").Value.Should().Be('a');
    }

    [Fact(Skip = "[公開DSL 049] Raw が継承した空白を引用符の内側だけで無効にする処理を実装する際に解除する。")]
    public void 引用符内の空白は値に残り閉じ引用符の後の空白は読み飛ばします()
    {
        var 引用符 = Char('"');
        var 本文 = ~Chars(" ab");
        var tested = (引用符 >> 本文 << 引用符).Raw().WithWhiteSpace(Char(' '));

        tested.ParseAll("\"  a b  \"  ").Value.Should().Equal("  a b  ");
    }

    [Fact(Skip = "[公開DSL 051] Raw を元の規則と別の場所で使えるようにする際に解除する。")]
    public void 共有する規則の一方をRawで囲んでも元の規則は空白を継承します()
    {
        var 共有する規則 = Char('a') >> Char('b');
        var tested = (共有する規則.Raw() + 共有する規則).WithWhiteSpace(Char(' '));

        tested.ParseAll("ab a b").Value.Should().Be(('b', 'b'));
    }

    static Parser<char> 空白が異なる文法()
    {
        var 子 = (Char('a') >> Char('b')).WithWhiteSpace(Char('\t'));
        return (Char('[') >> 子 << Char(']')).WithWhiteSpace(Char(' '));
    }
}
