using AwesomeAssertions;
using Marimo.Kotowari.Core;
using System.Globalization;
using System.Text;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>単語の照合結果と位置、空白やNULの扱い、および大小文字照合の条件を検証する。</summary>
public class WordParserのテスト
{
    /// <summary>public を大小文字の区別ありで照合する既定のパーサー。</summary>
    readonly WordParser tested;

    /// <summary>既定の単語に一致する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>語末だけが足りない既定単語の入力。</summary>
    readonly Cursol incomplete = new("publi");

    /// <summary>コンストラクターに渡す単一の空白規則。</summary>
    readonly CharParser space = new(' ');

    /// <summary>各テストに public を照合するパーサーを用意します。</summary>
    public WordParserのテスト()
    {
        tested = new("public");
        start = new("public");
    }

    /// <summary>定義と同じ単語 public を入力すれば照合に成功する。</summary>
    [Fact]
    public void 指定した単語の読み込みに成功します()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>定義した単語の末尾が入力に足りなければ照合に失敗する。</summary>
    [Fact]
    public void 指定していない単語の読み込みに失敗します()
    {
        tested.Parse(incomplete).IsSuccess.Should().BeFalse();
    }
    /// <summary>全体が一致した単語 public を解析値として返す。</summary>
    [Fact]
    public void 指定した単語を読み込みます()
    {
        tested.Parse(start).Parsed.Should().Be("public");
    }

    /// <summary>四文字の単語 void が一致すると、結果の位置は4になる。</summary>
    [Fact]
    public void 読み込みに成功した場合に単語の長さだけ進んだカーソルを返します()
    {
        var cursol = new Cursol("void");
        var tested = new WordParser("void");

        tested.Parse(cursol).Cursol.Index.Should().Be(4);
    }

    /// <summary>語末の文字が足りなければ、途中まで一致していても先頭位置を返す。</summary>
    [Fact]
    public void 読み込みに失敗した場合には進んでいないカーソルを返します()
    {
        tested.Parse(incomplete).Cursol.Index.Should().Be(0);
    }

    /// <summary>空白を含まない設定語は、入力の先頭に空白があると開始位置で失敗する。</summary>
    [Fact]
    public void 指定文字列の前に空白があると一致せず入力を消費しません()
    {
        var cursol = new Cursol(" public");

        var result = tested.Parse(cursol);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(cursol);
    }

    /// <summary>空白規則を付けない単語では、一致後の空白を次の入力に残す。</summary>
    [Fact]
    public void 指定文字列に一致しても後ろの空白は消費しません()
    {
        var cursol = new Cursol("public ");

        var result = tested.Parse(cursol);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("public");
        result.Cursol.Index.Should().Be(6);
        result.Cursol.Current.Should().Be(' ');
    }

    /// <summary>設定語自身に含まれる前後の空白は単語の一部として返し、その分も消費する。</summary>
    [Fact]
    public void 指定文字列に含まれる前後の空白もそのまま照合します()
    {
        var tested = new WordParser(" public ");

        var result = tested.Parse(new Cursol(" public !"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(" public ");
        result.Cursol.Index.Should().Be(8);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>空語は先頭が空白でも空文字列として成功し、位置は変わらない。</summary>
    [Fact]
    public void 指定文字列が空でも空白は消費しません()
    {
        var cursol = new Cursol(" x");
        var tested = new WordParser("");

        var result = tested.Parse(cursol);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeEmpty();
        result.Cursol.Should().Be(cursol);
    }

    /// <summary>空白指定付きのコンストラクターは null を引数 whiteSpace のエラーとして拒否する。</summary>
    [Fact]
    public void 空白パーサーにnullは指定できません()
    {
        var action = () => new WordParser("public", false, null!);

        action.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("whiteSpace");
    }

    /// <summary>単語と空白パーサーを取るコンストラクターでも、空白パーサーに null は指定できない。</summary>
    [Fact]
    public void 単語と空白パーサーを指定する場合も空白パーサーにnullは指定できません()
    {
        var action = () => new WordParser("public", whiteSpace: null!);

        action.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("whiteSpace");
    }

    /// <summary>単語と空白パーサーを指定すると、照合時に大小文字を区別する。</summary>
    [Fact]
    public void 単語と空白パーサーを指定した場合は大小文字を区別します()
    {
        var tested = new WordParser("Public", space);

        tested.Parse(new Cursol("public")).IsSuccess.Should().BeFalse();
    }

    /// <summary>コンストラクターに空白パーサーを指定しても、単語直後の空白は入力に残る。</summary>
    [Fact]
    public void 単語と空白パーサーを指定した場合も単語の直後に空白を残します()
    {
        var tested = new WordParser("public", space);
        var start = new Cursol("public ");

        var result = tested.Parse(start);

        result.Cursol.Should().Be(start.GoFoward(6));
    }

    /// <summary>照合に失敗したパーサーを再利用しても、次の入力の大文字表記を得られる。</summary>
    [Fact]
    public void 同じパーサーで失敗後にも別の入力を読み込めます()
    {
        var tested = ArrangeFor同じパーサーで失敗後にも別の入力を読み込めます();

        var failure = tested.Parse(new Cursol("publiX,"));
        var success = tested.Parse(new Cursol("PUBLIC,"));

        failure.IsSuccess.Should().BeFalse();
        failure.Cursol.Index.Should().Be(0);
        success.IsSuccess.Should().BeTrue();
        success.Parsed.Should().Be("PUBLIC");
        success.Cursol.Index.Should().Be(6);
    }

    /// <summary>再解析で大文字の入力も受け付ける単語パーサーを作ります。</summary>
    static WordParser ArrangeFor同じパーサーで失敗後にも別の入力を読み込めます()
        => new("public", ignoreCase: true);

    /// <summary>大小文字を区別する設定では、先頭文字の大小が違う単語は失敗する。</summary>
    [Fact]
    public void 大文字小文字を無視しない場合には異なる文字を読み込みません()
    {
        var tested = new WordParser("Public");

        tested.Parse(new Cursol("public,")).IsSuccess.Should().BeFalse();
    }

    /// <summary>文書途中からの照合が最後に失敗しても、その呼び出しの開始カーソルを返す。</summary>
    [Fact]
    public void 開始位置が0でなくても単語の照合に失敗したら元のカーソルを返します()
    {
        var cursol = new Cursol("xpubliX").GoFoward(1);

        var result = tested.Parse(cursol);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(cursol);
    }

    /// <summary>文書内のNULも末尾で得るNULも設定語に照合でき、位置は入力長を超えない。</summary>
    /// <param name="word">照合する単語の定義。</param>
    /// <param name="input">解析に渡す入力文字列。</param>
    [Theory]
    [InlineData("a\0\0", "a")]
    [InlineData("\0", "")]
    [InlineData("a\0", "a\0")]
    public void 入力終端のNULも単語の文字として読み込めます(string word, string input)
    {
        var tested = new WordParser(word);

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(word);
        result.Cursol.Index.Should().Be(input.Length);
    }

    /// <summary>負位置のNULから文書の先頭へ進み、続く実文字まで一つの単語として照合する。</summary>
    [Fact]
    public void 負の位置では終端文字を読み込んでから文書の先頭へ進みます()
    {
        var tested = new WordParser("\0\0ab");

        var result = tested.Parse(new Cursol("ab,").GoFoward(-2));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("\0\0ab");
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>同じパーサーでもトルコ語と英語で I の照合結果が変わり、構築時でなく解析時のカルチャーを使う。</summary>
    [Fact]
    public void 大文字小文字の比較には解析時のカルチャーを使用します()
    {
        WithRestoredCulture(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var parser = new WordParser("I", true);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var turkish = parser.Parse(new Cursol("ı,"));
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var english = parser.Parse(new Cursol("ı,"));

            turkish.IsSuccess.Should().BeTrue();
            turkish.Parsed.Should().Be("ı");
            turkish.Cursol.Index.Should().Be(1);
            english.IsSuccess.Should().BeFalse();
            english.Cursol.Index.Should().Be(0);
        });
    }

    /// <summary>IgnoreCase からは、構築時に渡した真偽値を取得できる。</summary>
    /// <param name="ignoreCase">大小文字を区別しない場合は true。</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IgnoreCaseはコンストラクターで指定した値を返します(bool ignoreCase)
    {
        var tested = new WordParser("public", ignoreCase);

        tested.IgnoreCase.Should().Be(ignoreCase);
    }

    /// <summary>大小文字の設定を省略した単語では IgnoreCase は false になる。</summary>
    [Fact]
    public void IgnoreCaseは大文字小文字の指定を省略するとfalseを返します()
    {
        tested.IgnoreCase.Should().BeFalse();
    }

    /// <summary>アクセント付き英字とひらがなを含む単語を読み、その三文字の直後を返す。</summary>
    [Fact]
    public void 文字列入力を同じ単語パーサーで読み込めます()
    {
        Parser<string> tested = new WordParser("éあb");

        var result = tested.Parse(new Cursol("éあb,"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("éあb");
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>UTF-8入力の単語を読み、UTF-16コード単位で単語の直後の文字を指す。</summary>
    [Fact]
    public void UTF8ストリーム入力を同じ単語パーサーで読み込めます()
    {
        Parser<string> tested = new WordParser("éあ😀b");
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("éあ😀b,"));

        var result = tested.Parse(Cursol.FromUtf8(stream));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("éあ😀b");
        result.Cursol.Index.Should().Be(5);
        result.Cursol.Current.Should().Be(',');
    }

    /// <summary>テスト内のカルチャー変更が他のテストに残らないよう、実行前の値を復元します。</summary>
    /// <param name="test">現在のカルチャーを切り替えて動作を確認する処理。</param>
    static void WithRestoredCulture(Action test)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            test();
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
