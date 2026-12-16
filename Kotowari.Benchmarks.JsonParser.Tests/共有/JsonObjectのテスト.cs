using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有.Jsonリテラルの準備;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSONオブジェクトのメンバーの操作とJSON出力を確かめる。</summary>
public class JsonObjectのテスト
{
    /// <summary>値の置換と未知キーへの代入に使う既定の参照。</summary>
    readonly JsonLiteral replacement = ArrangeLiteral("after", LiteralType.String);

    /// <summary>位置で既存のオブジェクトメンバーを置換してもメンバー数は変わらない。</summary>
    [Fact]
    public void インデクサーで既存のオブジェクトの値を置換します()
    {
        var tested = ArrangeForインデクサーで既存のオブジェクトの値を置換します();

        ((IJsonValue)tested)[1] = replacement;

        tested.Pairs.Should().HaveCount(2);
        tested["b"].Should().BeSameAs(replacement);
    }

    /// <summary>位置で二番目のメンバーを選べるオブジェクトを用意します。</summary>
    static JsonObject ArrangeForインデクサーで既存のオブジェクトの値を置換します()
        => new()
        {
            Pairs =
            {
                ["a"] = new JsonArray([new JsonLiteral("1", LiteralType.Number)]),
                ["b"] = new JsonLiteral("before", LiteralType.String)
            }
        };

    /// <summary>文字列インデクサーは辞書が持つ比較規則に従って既存の値を取得する。</summary>
    [Fact]
    public void 大小文字を無視する辞書なら異なる綴りで値を読み取れます()
    {
        var tested = ArrangeCaseInsensitiveObject();

        tested["name"].Should().BeSameAs(tested.Pairs["Name"]);
    }

    /// <summary>文字列インデクサーは辞書が持つ比較規則に従って既存の値を置換する。</summary>
    [Fact]
    public void 大小文字を無視する辞書なら異なる綴りで既存の値を置換できます()
    {
        var tested = ArrangeCaseInsensitiveObject();

        tested["name"] = replacement;

        tested.Pairs.Should().ContainSingle().Which.Key.Should().Be("Name");
        tested.Pairs["Name"].Should().BeSameAs(replacement);
    }

    /// <summary>存在しないキーは読み取れず、辞書の件数は維持される。</summary>
    [Fact]
    public void 未知のキーを読み取ると例外になり件数を維持します()
    {
        var tested = ArrangeCaseInsensitiveObject();

        Assert.Throws<ArgumentException>(() => tested["missing"]);
        tested.Pairs.Should().ContainSingle();
    }

    /// <summary>存在しないキーには代入できず、辞書の件数は維持される。</summary>
    [Fact]
    public void 未知のキーへ代入すると例外になり件数を維持します()
    {
        var tested = ArrangeCaseInsensitiveObject();

        Assert.Throws<ArgumentException>(() => tested["missing"] = replacement);
        tested.Pairs.Should().ContainSingle();
    }

    /// <summary>配列を含むオブジェクトの出力は要素の順序と改行・インデントを維持する。</summary>
    [Fact]
    public void ネストしたオブジェクトと配列をJSON文字列へ戻します()
    {
        var tested = ArrangeForネストしたオブジェクトと配列をJSON文字列へ戻します();

        tested.ToJson().Should().Be(
            "{\r\n\t\"a\": [\r\n\t\t1,\r\n\t\t\"b\"\r\n\t]\r\n}");
    }

    /// <summary>数値と文字列を順に含む配列を、オブジェクトのメンバーにします。</summary>
    static JsonObject ArrangeForネストしたオブジェクトと配列をJSON文字列へ戻します()
        => new()
        {
            Pairs =
            {
                ["a"] =
                    new JsonArray([new JsonLiteral("1", LiteralType.Number), new JsonLiteral("b", LiteralType.String)])
            }
        };

    /// <summary>メンバーがないオブジェクトのJSON出力は範囲外例外になる。</summary>
    [Fact]
    public void 空オブジェクトのJSON出力は範囲外例外になります()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JsonObject().ToJson());
    }

    /// <summary>既存キーを大小文字に関係なく検索できる辞書を使う。</summary>
    static JsonObject ArrangeCaseInsensitiveObject() =>
        new()
        {
            Pairs =
                new(StringComparer.OrdinalIgnoreCase)
                {
                    ["Name"] = new JsonLiteral("before", LiteralType.String)
                }
        };
}
