namespace Marimo.Kotowari.Benchmarks;

/// <summary>測定で切り替える文字の収集方式。列挙値を候補配列の添字にも使う。</summary>
internal enum WordParserAccumulationStrategy
{
    /// <summary>初期容量を指定せずリストを伸ばす方式。</summary>
    List,
    /// <summary>リストの初期容量を語長にする方式。</summary>
    ListCapacity,
    /// <summary>既定容量のStringBuilderへ追記する方式。</summary>
    StringBuilder,
    /// <summary>StringBuilderの初期容量を語長にする方式。</summary>
    StringBuilderCapacity,
    /// <summary>固定長配列を先に確保する方式。</summary>
    Array,
    /// <summary>最初の一致で固定長配列を確保する方式。</summary>
    DeferredArray,
    /// <summary>短い語にスタック領域、長い語に配列を使う方式。</summary>
    StackBuffer
}
