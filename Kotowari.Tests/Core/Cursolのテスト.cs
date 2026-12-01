using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>文書上の位置、範囲外の文字、移動と複製、および文書の同一性を含むカーソルの等価性を検証する。</summary>
public class Cursolのテスト
{
    /// <summary>文書内では実際の文字（NULを含む）を返し、負の位置・末尾・空入力ではNULを返す。</summary>
    /// <param name="text">カーソルを作る入力文字列。</param>
    /// <param name="step">入力先頭からの相対移動量。</param>
    /// <param name="expected">移動後に期待する文字。</param>
    [Theory]
    [InlineData("", 0, '\0')]
    [InlineData("a", 0, 'a')]
    [InlineData("a", 1, '\0')]
    [InlineData("a", -1, '\0')]
    [InlineData("a\0b", 1, '\0')]
    [InlineData("aあb", 1, 'あ')]
    public void Currentは範囲内の文字を返し範囲外ではヌル文字を返します(
        string text, int step, char expected)
    {
        new Cursol(text).GoFoward(step).Current.Should().Be(expected);
    }

    /// <summary>空の文書でも、新しいカーソルの開始位置は0である。</summary>
    [Fact]
    public void 初期状態のIndexは0です()
    {
        var tested = new Cursol("");
        tested.Index.Should().Be(0);
    }

    /// <summary>新しいカーソルの Text は初期化に使った文字列と同じ内容を持つ。</summary>
    [Fact]
    public void 初期状態のTextはコンストラクタで指定したものです()
    {
        var text = "ABC";
        var tested = new Cursol(text);
        new string(tested.Text).Should().Be(text);
    }

    /// <summary>三文字の文書の先頭から二つ進むと位置2を指す。</summary>
    [Fact]
    public void GoFowardでIndexが進んだCursolが手に入ります()
    {
        var tested = new Cursol("ABC");
        tested = tested.GoFoward(2);
        tested.Index.Should().Be(2);
    }
    /// <summary>連続する移動はそれぞれ直前の位置を基準とする。</summary>
    [Fact]
    public void GoFowardは前の状態と比較して進んだ値を指定します()
    {
        var tested = new Cursol("ABC");
        tested = tested.GoFoward(1);
        tested = tested.GoFoward(1);
        tested.Index.Should().Be(2);
    }
    /// <summary>文書の長さを超えて進めても、末尾の次の位置で止まる。</summary>
    [Fact]
    public void GoFowardは最後の文字の一個先までしか進むことができません()
    {
        var tested = new Cursol("ABC");
        tested = tested.GoFoward(4);
        tested.Index.Should().Be(3);
    }

    /// <summary>途中から int.MaxValue だけ進めても位置が負に回り込まず末尾で止まる。</summary>
    [Fact]
    public void GoFowardは非常に大きな正の移動でも文書末尾で止まります()
    {
        var tested = new Cursol("ABC").GoFoward(1);

        tested.GoFoward(int.MaxValue).Index.Should().Be(3);
    }

    /// <summary>移動結果を使わなければ元のカーソルは開始位置のまま変わらない。</summary>
    [Fact]
    public void GoFowardは元の値をCursolを変更しません()
    {
        var tested = new Cursol("ABC");
        tested.GoFoward(1);
        tested.Index.Should().Be(0);
    }

    /// <summary>複製したカーソルからも元と同じ内容の文書を読める。</summary>
    [Fact]
    public void Copyは同じTextを持つCursolを返します()
    {
        var tested = new Cursol("ABC");
        new string(tested.Copy().Text).Should().Be("ABC");
    }

    /// <summary>移動後に複製すると、その時点の位置を保持する。</summary>
    [Fact]
    public void Copyは同じIndexを持つCursolを返します()
    {
        var tested = new Cursol("ABC");
        tested = tested.GoFoward(1);
        tested.Copy().Index.Should().Be(1);
    }

    /// <summary>同じ文書の同じ位置を指す複製は元のカーソルと等しい。</summary>
    [Fact]
    public void 同じ文書の同じ位置にあるCopyは等価です()
    {
        var tested = new Cursol("ABC").GoFoward(1);

        var copied = tested.Copy();

        (copied == tested).Should().BeTrue();
    }

    /// <summary>同じ文書上でも、移動して位置が異なれば二つのカーソルは等しくない。</summary>
    [Fact]
    public void 同じ文書でも異なる位置にあるCursolは等価ではありません()
    {
        var tested = new Cursol("ABC");

        var moved = tested.GoFoward(1);

        (moved != tested).Should().BeTrue();
    }

    /// <summary>同じ文字列で別々に初期化したカーソルは同じ文書を指すものとは扱わない。</summary>
    [Fact]
    public void 同じ内容から別々に作ったCursolは異なる文書を指します()
    {
        var first = new Cursol("ABC");
        var second = new Cursol("ABC");

        (first != second).Should().BeTrue();
    }

}
