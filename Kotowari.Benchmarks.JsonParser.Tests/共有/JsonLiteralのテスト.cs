using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有.Jsonリテラルの準備;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSONリテラルのCLR値、表示文字列、JSON出力を確かめる。</summary>
public class JsonLiteralのテスト
{
    /// <summary>文字列のCLR値はエスケープを加えずに返す。</summary>
    [Fact]
    public void 文字列リテラルを取得すると元の文字列を返します()
    {
        const string text = "/\"\\\b\f\n\r\t";

        ArrangeLiteral(text, LiteralType.String).Get().Should().BeOfType<string>().Which.Should().Be(text);
    }

    /// <summary>文字列値を持たない文字列種別のリテラルを取得するとnullを返す。</summary>
    [Fact]
    public void 文字列値がない文字列リテラルを取得するとnullを返します()
    {
        ArrangeLiteral(null, LiteralType.String).Get().Should().BeNull();
    }

    /// <summary>数値種別のリテラルを取得するとdoubleを返す。</summary>
    [Theory]
    [InlineData("12", 12d)]
    [InlineData(null, 0d)]
    public void 数値リテラルを取得するとdoubleを返します(string? text, double number)
    {
        ArrangeLiteral(text, LiteralType.Number).Get().Should().BeOfType<double>().Which.Should().Be(number);
    }

    /// <summary>真偽値種別のリテラルを取得するとboolを返す。</summary>
    [Theory]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData(null, false)]
    public void 真偽値リテラルを取得するとboolを返します(string? text, bool boolean)
    {
        ArrangeLiteral(text, LiteralType.Boolean).Get().Should().BeOfType<bool>().Which.Should().Be(boolean);
    }

    /// <summary>null種別のリテラルを取得するとnullを返す。</summary>
    [Fact]
    public void Nullリテラルを取得するとnullを返します()
    {
        ArrangeLiteral(null, LiteralType.Null).Get().Should().BeNull();
    }

    /// <summary>表示にはエスケープや正規化を行わず、文字列値がない場合は空文字列を使う。</summary>
    [Theory]
    [InlineData("/\"\\\b\f\n\r\t", LiteralType.String, "/\"\\\b\f\n\r\t")]
    [InlineData(null, LiteralType.String, "")]
    [InlineData("12", LiteralType.Number, "12")]
    [InlineData(null, LiteralType.Number, "")]
    [InlineData("TRUE", LiteralType.Boolean, "TRUE")]
    [InlineData("false", LiteralType.Boolean, "false")]
    [InlineData(null, LiteralType.Boolean, "")]
    [InlineData(null, LiteralType.Null, "")]
    public void リテラルを表示すると保存した文字列または空文字列を返します(
        string? text, LiteralType type, string display)
    {
        ArrangeLiteral(text, type).ToString().Should().Be(display);
    }

    /// <summary>文字列リテラルのJSON出力はエスケープした値を引用符で囲む。</summary>
    [Theory]
    [InlineData("/\"\\\b\f\n\r\t", "\"\\/\\\"\\\\\\b\\f\\n\\r\\t\"")]
    [InlineData(null, "\"\"")]
    public void 文字列リテラルは引用符とエスケープ付きで出力します(string? text, string json)
    {
        ArrangeLiteral(text, LiteralType.String).ToJson().Should().Be(json);
    }

    /// <summary>数値と真偽値のJSON出力は元の綴りを保持し、値がなければ空文字列を返す。</summary>
    [Theory]
    [InlineData("12", LiteralType.Number, "12")]
    [InlineData(null, LiteralType.Number, "")]
    [InlineData("TRUE", LiteralType.Boolean, "TRUE")]
    [InlineData("false", LiteralType.Boolean, "false")]
    [InlineData(null, LiteralType.Boolean, "")]
    public void 数値と真偽値のリテラルは保存した綴りで出力します(string? text, LiteralType type, string json)
    {
        ArrangeLiteral(text, type).ToJson().Should().Be(json);
    }

    /// <summary>null種別のリテラルをJSONのnullキーワードとして出力する。</summary>
    [Fact]
    public void Nullリテラルはnullキーワードで出力します()
    {
        ArrangeLiteral(null, LiteralType.Null).ToJson().Should().Be("null");
    }
}
