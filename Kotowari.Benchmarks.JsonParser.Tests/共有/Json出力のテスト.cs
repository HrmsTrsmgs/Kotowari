using AwesomeAssertions;
using Xunit;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSON値およびCLR値のシリアライズを確かめる。</summary>
public partial class Jsonのテスト
{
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
        var tested = ArrangeForJSONオブジェクトをシリアライズします();

        Json.Serialize(tested).Should().Be("{\r\n\t\"a\": 12\r\n}");
    }

    /// <summary>数値のメンバーを一つ持つJSONオブジェクトを作ります。</summary>
    static JsonObject ArrangeForJSONオブジェクトをシリアライズします()
        => new() { Pairs = { ["a"] = new JsonLiteral("12", LiteralType.Number) } };

    /// <summary>CLRオブジェクトの文字列化で、公開プロパティに続いてフィールドの値も出力する。</summary>
    [Fact]
    public void CLRオブジェクトのプロパティとフィールドをシリアライズします()
    {
        var sample = ArrangeMappingSample();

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
