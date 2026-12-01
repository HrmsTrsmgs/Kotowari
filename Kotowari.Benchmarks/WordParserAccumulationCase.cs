namespace Marimo.Kotowari.Benchmarks;

/// <summary>照合する語と不一致の位置を組み合わせた測定条件。各語は成功・先頭失敗・末尾失敗の順に並べる。</summary>
public enum WordParserAccumulationCase
{
    /// <summary>5文字の「false」をすべて照合できる入力。</summary>
    False5Success,
    /// <summary>5文字の「false」に対して先頭文字が異なる入力。</summary>
    False5FirstFailure,
    /// <summary>5文字の「false」に対して末尾文字だけが異なる入力。</summary>
    False5LastFailure,
    /// <summary>4文字の「true」をすべて照合できる入力。</summary>
    True4Success,
    /// <summary>4文字の「true」に対して先頭文字が異なる入力。</summary>
    True4FirstFailure,
    /// <summary>4文字の「true」に対して末尾文字だけが異なる入力。</summary>
    True4LastFailure,
    /// <summary>末尾をzとする32文字の語をすべて照合できる入力。</summary>
    Long32Success,
    /// <summary>末尾をzとする32文字の語に対して先頭文字が異なる入力。</summary>
    Long32FirstFailure,
    /// <summary>末尾をzとする32文字の語に対して末尾文字だけが異なる入力。</summary>
    Long32LastFailure,
    /// <summary>末尾をzとする128文字の語をすべて照合できる入力。</summary>
    Long128Success,
    /// <summary>末尾をzとする128文字の語に対して先頭文字が異なる入力。</summary>
    Long128FirstFailure,
    /// <summary>末尾をzとする128文字の語に対して末尾文字だけが異なる入力。</summary>
    Long128LastFailure
}
