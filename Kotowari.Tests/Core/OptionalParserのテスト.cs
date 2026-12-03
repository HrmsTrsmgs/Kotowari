using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>任意の子の成否を値の有無へ写す際のカーソルと、例外の扱いを検証する。</summary>
public class OptionalParserのテスト
{
    /// <summary>負の符号があれば一文字読み取るパーサー。</summary>
    readonly OptionalParser<char> tested;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public OptionalParserのテスト() => tested = new(new CharParser('-'));

    /// <summary>子が null で成功した場合は「値あり」、文字が一致しない場合は「不在」として成功する。</summary>
    [Fact]
    public void 子のnull成功値は不在と区別して保持します()
    {
        var tested = ArrangeFor子のnull成功値は不在と区別して保持します(childValue: null);

        var present = tested.Parse(new Cursol("a!"));
        var withoutValue = new Cursol("!");
        var absent = tested.Parse(withoutValue);

        present.IsSuccess.Should().BeTrue();
        present.Parsed.IsPresent.Should().BeTrue();
        present.Parsed.Value.Should().BeNull();
        present.Cursol.Index.Should().Be(1);
        absent.IsSuccess.Should().BeTrue();
        absent.Parsed.IsPresent.Should().BeFalse();
        absent.Cursol.Should().Be(withoutValue);
    }

    /// <summary>一致した子が、指定した成功値を返す任意パーサーを作ります。</summary>
    /// <param name="childValue">子の成功時の値。</param>
    static OptionalParser<string?> ArrangeFor子のnull成功値は不在と区別して保持します(string? childValue)
        => OptionalParser.Create(
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue));

    /// <summary>符号が一致したときはその符号を値ありとして返し、後続の数字を残す。</summary>
    [Fact]
    public void 子が成功したら値が存在し子が消費した位置で成功します()
    {
        var result = tested.Parse(new Cursol("-1"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.IsPresent.Should().BeTrue();
        result.Parsed.Value.Should().Be('-');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>符号のない入力や空入力では、不在として成功し先頭位置を維持する。</summary>
    /// <param name="text">カーソルを作る入力文字列。</param>
    [Theory]
    [InlineData("1")]
    [InlineData("")]
    public void 子が入力を消費せず失敗したら不在の値で成功しカーソルは進みません(string text)
    {
        var start = new Cursol(text);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.IsPresent.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>子が一文字進んで失敗しても不在として成功し、文書途中の呼び出し位置を返す。</summary>
    [Fact]
    public void 子が入力を消費して失敗したら不在の値で成功し呼び出し開始位置に戻ります()
    {
        var cursol = new Cursol("x b").GoFoward(1);
        var tested = ArrangeFor子が入力を消費して失敗したら不在の値で成功し呼び出し開始位置に戻ります();

        var result = tested.Parse(cursol);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.IsPresent.Should().BeFalse();
        result.Cursol.Should().Be(cursol);
    }

    /// <summary>一文字進んで失敗する子を使う任意パーサーを作ります。</summary>
    static OptionalParser<char> ArrangeFor子が入力を消費して失敗したら不在の値で成功し呼び出し開始位置に戻ります()
        => new(new CallbackCharParser((_, _) => (false, '?', 1)));

    /// <summary>子の投げた例外は不在という結果に変換せず、同じ例外を呼び出し元へ渡す。</summary>
    [Fact]
    public void 子の例外は不在とせずそのまま伝播します()
    {
        var (tested, exception) = ArrangeFor子の例外は不在とせずそのまま伝播します();

        var parse = () => tested.Parse(new Cursol("-"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
    }

    /// <summary>子が毎回同じ例外を投げる任意パーサーを作ります。</summary>
    static (OptionalParser<char> Tested, InvalidOperationException Exception) ArrangeFor子の例外は不在とせずそのまま伝播します()
    {
        var exception = new InvalidOperationException();
        var tested = new OptionalParser<char>(new CallbackCharParser((_, _) => throw exception));
        return (tested, exception);
    }
}
