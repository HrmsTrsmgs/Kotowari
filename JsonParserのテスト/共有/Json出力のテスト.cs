using AwesomeAssertions;
using Xunit;
using static Marimo.Parser.Test.共有.Jsonリテラルの準備;

namespace Marimo.Parser.Test.共有;

/// <summary>JSON値およびCLR値からのJSON出力を確かめる。</summary>
public class Json出力のテスト
{
    /// <summary>文字列リテラルのJSON出力はエスケープした値を引用符で囲む。</summary>
    [Theory]
    [InlineData("/\"\\\b\f\n\r\t", "\"\\/\\\"\\\\\\b\\f\\n\\r\\t\"")]
    [InlineData(null, "\"\"")]
    public void 文字列リテラルは引用符とエスケープ付きで出力します(string? text, string json)
    {
        リテラル(text, LiteralType.String).ToJson().Should().Be(json);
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
        リテラル(text, type).ToJson().Should().Be(json);
    }

    /// <summary>null種別のリテラルをJSONのnullキーワードとして出力する。</summary>
    [Fact]
    public void Nullリテラルはnullキーワードで出力します()
    {
        リテラル(null, LiteralType.Null).ToJson().Should().Be("null");
    }

    /// <summary>配列を含むオブジェクトの出力は要素の順序と改行・インデントを維持する。</summary>
    [Fact]
    public void ネストしたオブジェクトと配列をJSON文字列へ戻します()
    {
        var tested =
            new JsonObject
            {
                Pairs =
                {
                    ["a"] = new JsonArray([new JsonLiteral("1", LiteralType.Number), new JsonLiteral("b", LiteralType.String)])
                }
            };

        tested.ToJson().Should().Be(
            "{\r\n\t\"a\": [\r\n\t\t1,\r\n\t\t\"b\"\r\n\t]\r\n}");
    }

    /// <summary>メンバーがないオブジェクトのJSON出力は範囲外例外になる。</summary>
    [Fact]
    public void 空オブジェクトのJSON出力は範囲外例外になります()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JsonObject().ToJson());
    }

    /// <summary>要素がない配列のJSON出力は範囲外例外になる。</summary>
    [Fact]
    public void 空配列のJSON出力は範囲外例外になります()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JsonArray().ToJson());
    }

    /// <summary>CLR文字列はエスケープし引用符で囲む。</summary>
    [Fact]
    public void CLR文字列をシリアライズします()
    {
        Json.Serialize("a/b").Should().Be("\"a\\/b\"");
    }

    /// <summary>double型の値はJSONの数値として出力する。</summary>
    [Fact]
    public void CLR数値をシリアライズします()
    {
        Json.Serialize(12d).Should().Be("12");
    }

    /// <summary>bool型の値は対応する小文字のJSONキーワードにする。</summary>
    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void CLR真偽値をシリアライズします(bool value, string json)
    {
        Json.Serialize(value).Should().Be(json);
    }

    /// <summary>nullのCLR値はJSONのnullキーワードにする。</summary>
    [Fact]
    public void CLRのnullをシリアライズします()
    {
        Json.Serialize<object?>(null).Should().Be("null");
    }

    /// <summary>CLR配列の出力は要素の順序と改行・インデントを維持する。</summary>
    [Fact]
    public void CLR数値の配列をシリアライズします()
    {
        double[] numbers = [12d, 3d];

        Json.Serialize(numbers).Should().Be("[\r\n\t12,\r\n\t3\r\n]");
    }

    /// <summary>JSONオブジェクトを渡すとJSON値の出力規則を使う。</summary>
    [Fact]
    public void JSONオブジェクトをシリアライズします()
    {
        var tested = new JsonObject { Pairs = { ["a"] = new JsonLiteral("12", LiteralType.Number) } };

        Json.Serialize(tested).Should().Be("{\r\n\t\"a\": 12\r\n}");
    }

    /// <summary>CLRオブジェクトの文字列化で、公開プロパティに続いてフィールドの値も出力する。</summary>
    [Fact]
    public void CLRオブジェクトのプロパティとフィールドをシリアライズします()
    {
        var sample = new MappingSample { Name = "sample", Count = 12, Marker = "field" };

        Json.Serialize(sample).Should().Be(
            "{\r\n\t\"Name\": \"sample\",\r\n\t\"Count\": 12,\r\n\t\"Marker\": \"field\"\r\n}");
    }

    /// <summary>intをプリミティブ値として文字列化しようとすると例外になる。</summary>
    [Fact]
    public void 整数のシリアライズには対応しません()
    {
        var serialize = () => Json.Serialize(12);

        serialize.Should().Throw<ArgumentException>();
    }
}
