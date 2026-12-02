using AwesomeAssertions;
using Xunit;

namespace Marimo.Parser.Test.共有;

/// <summary>JSONオブジェクトと配列の要素の保持と操作を確かめる。</summary>
public class Jsonコンテナーのテスト
{
    /// <summary>位置で既存の配列要素を置換しても要素数は変わらない。</summary>
    [Fact]
    public void インデクサーで既存の配列要素を置換します()
    {
        var array = new JsonArray([new JsonLiteral("1", LiteralType.Number)]);
#pragma warning disable CA1859 // Exercise both indexers through the public interface.
        IJsonValue tested = new JsonObject { Pairs = { ["a"] = array } };
#pragma warning restore CA1859
        var replacement = new JsonLiteral("2", LiteralType.Number);

        tested["a"][0] = replacement;

        array.Elements.Should().ContainSingle();
        tested["a"][0].Should().BeSameAs(replacement);
    }

    /// <summary>位置で既存のオブジェクトメンバーを置換してもメンバー数は変わらない。</summary>
    [Fact]
    public void インデクサーで既存のオブジェクトの値を置換します()
    {
        var tested =
            new JsonObject
            {
                Pairs =
                {
                    ["a"] = new JsonArray([new JsonLiteral("1", LiteralType.Number)]),
                    ["b"] = new JsonLiteral("before", LiteralType.String)
                }
            };
#pragma warning disable CA1859 // Exercise the position indexer through the public interface.
        IJsonValue value = tested;
#pragma warning restore CA1859
        var replacement = new JsonLiteral("after", LiteralType.String);

        value[1] = replacement;

        tested.Pairs.Should().HaveCount(2);
        tested["b"].Should().BeSameAs(replacement);
    }

    /// <summary>文字列インデクサーは辞書が持つ比較規則に従って既存の値を取得する。</summary>
    [Fact]
    public void 大小文字を無視する辞書なら異なる綴りで値を読み取れます()
    {
        var tested = 大小文字を無視するオブジェクト();

        tested["name"].Should().BeSameAs(tested.Pairs["Name"]);
    }

    /// <summary>文字列インデクサーは辞書が持つ比較規則に従って既存の値を置換する。</summary>
    [Fact]
    public void 大小文字を無視する辞書なら異なる綴りで既存の値を置換できます()
    {
        var tested = 大小文字を無視するオブジェクト();
        var replacement = new JsonLiteral("after", LiteralType.String);

        tested["name"] = replacement;

        tested.Pairs.Should().ContainSingle().Which.Key.Should().Be("Name");
        tested.Pairs["Name"].Should().BeSameAs(replacement);
    }

    /// <summary>存在しないキーは読み取れず、辞書の件数は維持される。</summary>
    [Fact]
    public void 未知のキーを読み取ると例外になり件数を維持します()
    {
        var tested = 大小文字を無視するオブジェクト();

        Assert.Throws<ArgumentException>(() => tested["missing"]);
        tested.Pairs.Should().ContainSingle();
    }

    /// <summary>存在しないキーには代入できず、辞書の件数は維持される。</summary>
    [Fact]
    public void 未知のキーへ代入すると例外になり件数を維持します()
    {
        var tested = 大小文字を無視するオブジェクト();
        var replacement = new JsonLiteral("after", LiteralType.String);

        Assert.Throws<ArgumentException>(() => tested["missing"] = replacement);
        tested.Pairs.Should().ContainSingle();
    }

    /// <summary>配列の要素列は元リストの変更から独立し、元の要素の参照を保持する。</summary>
    [Fact]
    public void 元リストを空にしても配列は元の要素を一つ保持します()
    {
        var element = new JsonLiteral("1", LiteralType.Number);
        var source = new List<IJsonValue> { element };

        var tested = new JsonArray(source);
        source.Clear();

        tested.Elements.Should().ContainSingle().Which.Should().BeSameAs(element);
    }

    /// <summary>既存キーを大小文字に関係なく検索できる辞書を使う。</summary>
    static JsonObject 大小文字を無視するオブジェクト() =>
        new()
        {
            Pairs =
                new(StringComparer.OrdinalIgnoreCase)
                {
                    ["Name"] = new JsonLiteral("before", LiteralType.String)
                }
        };
}
