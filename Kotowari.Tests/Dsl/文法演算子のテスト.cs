using Marimo.Kotowari.Dsl;
using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Dsl.Grammar;

namespace Marimo.Kotowari.Tests.Dsl;

public sealed class 文法演算子のテスト
{
    [Fact(Skip = "[公開DSL 001] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 三つの規則を左から連結すると成功値を平坦なタプルで返します()
    {
        var tested = Char('a') + Text("bc") + Char('d');

        tested.ParseAll("abcd").Value.Should().Be(('a', "bc", 'd'));
    }

    [Fact(Skip = "[公開DSL 002] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 選択は複数の候補が一致しても最初の候補の値を返します()
    {
        var tested = Char('a').Producing(_ => "先") / Text("a").Producing(_ => "後");

        tested.ParseAll("a").Value.Should().Be("先");
    }

    [Fact(Skip = "[公開DSL 003] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 選択は先の候補が途中で失敗しても次の候補を元の位置から試します()
    {
        var tested = (Char('a') >> Char('b')) / (Char('a') >> Char('c'));

        tested.ParseAll("ac").Value.Should().Be('c');
    }

    [Fact(Skip = "[公開DSL 004] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 右の値を選ぶ連結は両方の入力を消費して右のタプルを返します()
    {
        var tested = Char('(') >> (Char('a') + Char(')'));

        tested.ParseAll("(a)").Value.Should().Be(('a', ')'));
    }

    [Fact(Skip = "[公開DSL 005] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 左の値を選ぶ連結は両方の入力を消費して左のタプルを返します()
    {
        var tested = (Char('(') + Char('a')) << Char(')');

        tested.ParseAll("(a)").Value.Should().Be(('(', 'a'));
    }

    [Theory(Skip = "[公開DSL 006] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    [InlineData("b")]
    [InlineData("ab")]
    public void 省略可能な規則は一致がなくても一つあっても成功します(string input)
    {
        var tested = -Char('a') >> Char('b');

        tested.ParseAll(input).Value.Should().Be('b');
    }

    [Fact(Skip = "[公開DSL 007] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 省略可能な規則は二つ目の一致を後続の規則に残します()
    {
        var tested = -Char('a') >> Text("ab");

        tested.ParseAll("aab").Value.Should().Be("ab");
    }

    [Fact(Skip = "[公開DSL 008] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void ゼロ回以上の反復は一致がなければ空の列を返します()
    {
        var tested = ~Char('a');

        tested.ParseAll("").Value.Should().BeEmpty();
    }

    [Fact(Skip = "[公開DSL 009] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void ゼロ回以上の反復は一致した値を入力順に返します()
    {
        var tested = ~Chars("abc");

        tested.ParseAll("cab").Value.Should().Equal('c', 'a', 'b');
    }

    [Fact(Skip = "[公開DSL 010] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 一回以上の反復は一致がなければ失敗します()
    {
        var tested = +Char('a');

        tested.ParseAll("").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 011] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 一回以上の反復は一致した値を入力順に返します()
    {
        var tested = +Chars("abc");

        tested.ParseAll("bac").Value.Should().Equal('b', 'a', 'c');
    }

    [Fact(Skip = "[公開DSL 012] 区切り付き反復の候補を確認し、実装する際に解除する。")]
    public void 区切り付き反復は区切りを除いた要素を入力順に返します()
    {
        var tested = Chars("ab") % Char(',');

        tested.ParseAll("a,b,a").Value.Should().Equal('a', 'b', 'a');
    }

    [Fact(Skip = "[公開DSL 013] 空列を認める候補を確認し、区切り付き反復を実装する際に解除する。")]
    public void 区切り付き反復は要素がなければ空の列を返します()
    {
        var tested = Char('a') % Char(',');

        tested.ParseAll("").Value.Should().BeEmpty();
    }

    [Fact(Skip = "[公開DSL 014] 末尾の区切りを残す候補を確認し、区切り付き反復を実装する際に解除する。")]
    public void 区切り付き反復は末尾の区切りを後続の規則に残します()
    {
        var tested = (Char('a') % Char(',')) << Char(',');

        tested.ParseAll("a,a,").Value.Should().Equal('a', 'a');
    }

    [Fact(Skip = "[公開DSL 015] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 回数指定は指定した個数を返して次の一致を後続に残します()
    {
        var tested = (Char('a') * 3) << Text("ab");

        tested.ParseAll("aaaab").Value.Should().Equal('a', 'a', 'a');
    }

    [Fact(Skip = "[公開DSL 016] 演算子の公開契約を確認し、対象の演算子を実装する際に解除する。")]
    public void 回数指定は指定個数に達しなければ失敗します()
    {
        var tested = Char('a') * 3;

        tested.ParseAll("aa").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 017] 有限範囲の右端とモードの候補を確認し、回数指定を実装する際に解除する。")]
    public void 回数の範囲指定は下端の回数で成功します()
    {
        var tested = Char('a') * 2..5;

        tested.ParseAll("aa").Value.Should().Equal('a', 'a');
    }

    [Fact(Skip = "[公開DSL 018] 有限範囲の右端とモードの候補を確認し、回数指定を実装する際に解除する。")]
    public void 回数の範囲指定は下端に達しなければ失敗します()
    {
        var tested = Char('a') * 2..5;

        tested.ParseAll("a").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 019] 有限範囲の右端とモードの候補を確認し、回数指定を実装する際に解除する。")]
    public void 範囲の右端は既定で回数に含まれず上限で次の一致を試しません()
    {
        var 試した回数 = 0;
        var 要素 = Char(
            it =>
            {
                試した回数++;
                return it == 'a';
            });
        var tested = (要素 * 2..5) << Text("ab");

        tested.ParseAll("aaaaab").Value.Should().Equal('a', 'a', 'a', 'a');
        試した回数.Should().Be(4);
    }

    [Fact(Skip = "[公開DSL 020] 有限範囲の右端とモードの候補を確認し、回数指定を実装する際に解除する。")]
    public void 右端を含むモードは有効な間だけ右端の回数を許します()
    {
        using (KotowariMode.InclusiveRangeEnd)
        {
            var tested = Char('a') * 2..5;
            tested.ParseAll("aaaaa").Value.Should().Equal('a', 'a', 'a', 'a', 'a');
        }

        (Char('a') * 2..5).ParseAll("aaaaa").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 021] 否定先読みの公開構文を確認し、先読みを実装する際に解除する。")]
    public void 否定先読みは先の規則が途中まで一致しても入力を残します()
    {
        var tested = !Text("ab") >> Text("ac");

        tested.ParseAll("ac").Value.Should().Be("ac");
    }

    [Fact(Skip = "[公開DSL 022] 否定先読みの公開構文を確認し、先読みを実装する際に解除する。")]
    public void 否定先読みは先の規則が一致すると失敗します()
    {
        var tested = !Text("ab") >> Text("ab");

        tested.ParseAll("ab").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 023] 二重否定による肯定先読みの候補を確認し、先読みを実装する際に解除する。")]
    public void 肯定先読みは一致しても入力を残します()
    {
        var tested = !!Text("ab") >> Text("ab");

        tested.ParseAll("ab").Value.Should().Be("ab");
    }

    [Fact(Skip = "[公開DSL 024] 二重否定による肯定先読みの候補を確認し、先読みを実装する際に解除する。")]
    public void 肯定先読みは先の規則が一致しなければ失敗します()
    {
        var tested = !!Text("ab") >> Text("ac");

        tested.ParseAll("ac").IsSuccess.Should().BeFalse();
    }
}
