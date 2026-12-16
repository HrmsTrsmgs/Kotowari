using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有.Jsonリテラルの準備;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSON配列の要素の保持、置換、JSON出力を確かめる。</summary>
public class JsonArrayのテスト
{
    /// <summary>位置で既存の配列要素を置換しても要素数は変わらない。</summary>
    [Fact]
    public void インデクサーで既存の配列要素を置換します()
    {
        var (tested, array) = ArrangeForインデクサーで既存の配列要素を置換します();
        var replacement = ArrangeLiteral("2", LiteralType.Number);

        tested["a"][0] = replacement;

        array.Elements.Should().ContainSingle();
        tested["a"][0].Should().BeSameAs(replacement);
    }

    /// <summary>配列を一つのメンバーとして持つオブジェクトを共通のインデクサーで参照できるようにします。</summary>
    static (IJsonValue Tested, JsonArray Array) ArrangeForインデクサーで既存の配列要素を置換します()
    {
        var array = new JsonArray([new JsonLiteral("1", LiteralType.Number)]);
#pragma warning disable CA1859 // Exercise both indexers through the public interface.
        IJsonValue tested = new JsonObject { Pairs = { ["a"] = array } };
#pragma warning restore CA1859
        return (tested, array);
    }

    /// <summary>配列の要素列は元リストの変更から独立し、元の要素の参照を保持する。</summary>
    [Fact]
    public void 元リストを空にしても配列は元の要素を一つ保持します()
    {
        var (source, element) = ArrangeFor元リストを空にしても配列は元の要素を一つ保持します();

        var tested = new JsonArray(source);
        source.Clear();

        tested.Elements.Should().ContainSingle().Which.Should().BeSameAs(element);
    }

    /// <summary>リストと、コピー前から入っている検証用の要素を用意します。</summary>
    static (List<IJsonValue> Source, JsonLiteral Element) ArrangeFor元リストを空にしても配列は元の要素を一つ保持します()
    {
        var element = new JsonLiteral("1", LiteralType.Number);
        return ([element], element);
    }

    /// <summary>要素がない配列のJSON出力は範囲外例外になる。</summary>
    [Fact]
    public void 空配列のJSON出力は範囲外例外になります()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JsonArray().ToJson());
    }
}
