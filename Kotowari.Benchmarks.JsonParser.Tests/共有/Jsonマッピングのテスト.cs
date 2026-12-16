using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有.Jsonリテラルの準備;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSON値と文字列からCLR型へのマッピングを確かめる。</summary>
public partial class Jsonのテスト
{
    /// <summary>数値リテラルはdoubleとして対応付けられる。</summary>
    [Fact]
    public void 数値をdoubleへマップします()
    {
        Json.Map<double>(ArrangeLiteral("12", LiteralType.Number)).Should().Be(12d);
    }

    /// <summary>数値配列は要素の順序を保ってdouble配列に対応付けられる。</summary>
    [Fact]
    public void 数値の配列をdouble配列へマップします()
    {
        var tested = ArrangeFor数値の配列をdouble配列へマップします("12", "3");

        Json.Map<double[]>(tested).Should().Equal(12d, 3d);
    }

    /// <summary>二つの数値を順に含むJSON配列を作ります。</summary>
    /// <param name="first">最初の数値の綴り。</param>
    /// <param name="second">二番目の数値の綴り。</param>
    static JsonArray ArrangeFor数値の配列をdouble配列へマップします(string first, string second)
        => new([ArrangeLiteral(first, LiteralType.Number), ArrangeLiteral(second, LiteralType.Number)]);

    /// <summary>整数として表記した入力でも、マッピングはdoubleからintへ暗黙変換しない。</summary>
    [Fact]
    public void 数値をintへ自動変換してマップしません()
    {
        var map = () => Json.Map<int>(ArrangeLiteral("12", LiteralType.Number));

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>トップレベルの変換結果がnullなら、変換先がstringでも例外になる。</summary>
    [Fact]
    public void 参照型へのマッピングでもnullは返せません()
    {
        var map = () => Json.Map<string>(ArrangeLiteral(null, LiteralType.Null));

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>JSONオブジェクトから同名の公開プロパティとフィールドへ値を設定する。</summary>
    [Fact]
    public void オブジェクトを公開プロパティとフィールドへマップします()
    {
        var tested = ArrangeForオブジェクトを公開プロパティとフィールドへマップします();

        Json.Map<MappingSample>(tested).Should().BeEquivalentTo(ArrangeMappingSample());
    }

    /// <summary>三つの名前付きメンバーを持つマッピング入力を作ります。</summary>
    static JsonObject ArrangeForオブジェクトを公開プロパティとフィールドへマップします()
        => new()
        {
            Pairs =
            {
                ["Name"] = new JsonLiteral("sample", LiteralType.String),
                ["Count"] = new JsonLiteral("12", LiteralType.Number),
                ["Marker"] = new JsonLiteral("field", LiteralType.String)
            }
        };

    /// <summary>JSON文字列から同名の公開プロパティとフィールドを持つCLRオブジェクトを得る。</summary>
    [Fact]
    public void 文字列を公開プロパティとフィールドを持つオブジェクトへデシリアライズします()
    {
        const string text = """{"Name":"sample","Count":12,"Marker":"field"}""";

        Json.Deserialize<MappingSample>(text).Should().BeEquivalentTo(ArrangeMappingSample());
    }

    /// <summary>マッピングの期待値とシリアライズの入力に使うCLRのサンプルを作ります。</summary>
    static MappingSample ArrangeMappingSample()
        => new() { Name = "sample", Count = 12, Marker = "field" };
}
