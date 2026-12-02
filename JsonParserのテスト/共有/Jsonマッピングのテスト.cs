using AwesomeAssertions;
using Xunit;
using static Marimo.Parser.Test.共有.Jsonリテラルの準備;

namespace Marimo.Parser.Test.共有;

/// <summary>JSON値と文字列からCLR型へのマッピングを確かめる。</summary>
public class Jsonマッピングのテスト
{
    /// <summary>数値リテラルはdoubleとして対応付けられる。</summary>
    [Fact]
    public void 数値をdoubleへマップします()
    {
        Json.Map<double>(new JsonLiteral("12", LiteralType.Number)).Should().Be(12d);
    }

    /// <summary>数値配列は要素の順序を保ってdouble配列に対応付けられる。</summary>
    [Fact]
    public void 数値の配列をdouble配列へマップします()
    {
        var tested = new JsonArray([new JsonLiteral("12", LiteralType.Number), new JsonLiteral("3", LiteralType.Number)]);

        Json.Map<double[]>(tested).Should().Equal(12d, 3d);
    }

    /// <summary>整数として表記した入力でも、マッピングはdoubleからintへ暗黙変換しない。</summary>
    [Fact]
    public void 数値をintへ自動変換してマップしません()
    {
        var map = () => Json.Map<int>(new JsonLiteral("12", LiteralType.Number));

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>トップレベルの変換結果がnullなら、変換先がstringでも例外になる。</summary>
    [Fact]
    public void 参照型へのマッピングでもnullは返せません()
    {
        var map = () => Json.Map<string>(リテラル(null, LiteralType.Null));

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>JSONオブジェクトから同名の公開プロパティとフィールドへ値を設定する。</summary>
    [Fact]
    public void オブジェクトを公開プロパティとフィールドへマップします()
    {
        var tested =
            new JsonObject
            {
                Pairs =
                {
                    ["Name"] = new JsonLiteral("sample", LiteralType.String),
                    ["Count"] = new JsonLiteral("12", LiteralType.Number),
                    ["Marker"] = new JsonLiteral("field", LiteralType.String)
                }
            };

        Json.Map<MappingSample>(tested).Should().BeEquivalentTo(変換後のサンプル());
    }

    /// <summary>JSON文字列から同名の公開プロパティとフィールドを持つCLRオブジェクトを得る。</summary>
    [Fact]
    public void 文字列を公開プロパティとフィールドを持つオブジェクトへデシリアライズします()
    {
        const string text = """{"Name":"sample","Count":12,"Marker":"field"}""";

        Json.Deserialize<MappingSample>(text).Should().BeEquivalentTo(変換後のサンプル());
    }

    /// <summary>各変換が設定するべきCLRオブジェクトのメンバーを示す。</summary>
    static MappingSample 変換後のサンプル()
        => new() { Name = "sample", Count = 12, Marker = "field" };
}
