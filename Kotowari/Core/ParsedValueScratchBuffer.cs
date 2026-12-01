using System.Runtime.CompilerServices;

namespace Marimo.Kotowari.Core;

/// <summary>反復の先頭8要素のための固定長領域。大きな値型でも、入力長に比例したスタック確保を避けます。</summary>
[InlineArray(8)]
struct ParsedValueScratchBuffer<T>
{
    /// <summary>インライン配列の先頭要素。後続要素の領域は InlineArray が確保します。</summary>
    T first;
}
