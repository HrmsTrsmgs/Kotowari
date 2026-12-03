using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>値の有無、存在する null の表現、および Optional の等価性を検証します。</summary>
public class Optionalのテスト
{
    /// <summary>値ありとして生成すると存在フラグが立ち、指定した文字列を取得できる。</summary>
    [Fact]
    public void 存在する値を保持します()
    {
        var tested = new Optional<string>(true, "value");

        tested.IsPresent.Should().BeTrue();
        tested.Value.Should().Be("value");
    }

    /// <summary>不在として生成した場合は渡した文字列を格納せず、値は null になる。</summary>
    [Fact]
    public void 不在の場合は指定された値を保持しません()
    {
        var tested = new Optional<string>(false, "value");

        tested.IsPresent.Should().BeFalse();
        tested.Value.Should().BeNull();
    }

    /// <summary>値が同じ null でも、値ありと不在は等価ではない。</summary>
    [Fact]
    public void 存在するnullは不在と区別されます()
    {
        var present = new Optional<string?>(true, null);
        var absent = new Optional<string?>(false, null);

        present.IsPresent.Should().BeTrue();
        present.Value.Should().BeNull();
        absent.IsPresent.Should().BeFalse();
        (present == absent).Should().BeFalse();
    }

    /// <summary>nullable な整数の null も、値ありのまま保持できる。</summary>
    [Fact]
    public void 存在するnull許容値型のnullも保持します()
    {
        var present = new Optional<int?>(true, null);

        present.IsPresent.Should().BeTrue();
        present.Value.Should().BeNull();
    }

    /// <summary>別々の文字列インスタンスでも、内容が等しければ存在値同士は等価になります。</summary>
    [Fact]
    public void 等しい値を持つ存在値同士は等価です()
    {
        var first = new Optional<string>(true, "value");
        var second = new Optional<string>(true, new string("value".AsSpan()));

        first.Should().Be(second);
    }

    /// <summary>どちらも値が存在していても、内容が異なれば等価になりません。</summary>
    [Fact]
    public void 異なる値を持つ存在値同士は等価ではありません()
    {
        var first = new Optional<string>(true, "first");
        var second = new Optional<string>(true, "second");

        first.Should().NotBe(second);
    }

    /// <summary>不在として作った二つの値は、生成時の文字列が違っても等しい。</summary>
    [Fact]
    public void 不在のOptionalは指定された値にかかわらず等価です()
    {
        var first = new Optional<string>(false, "first");
        var second = new Optional<string>(false, "second");

        (first == second).Should().BeTrue();
    }
}
