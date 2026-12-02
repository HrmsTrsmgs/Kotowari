using System.Buffers;
using System.Runtime.CompilerServices;

namespace Marimo.Kotowari.Core;

/// <summary>反復解析の一時値を集め、借用領域と独立した結果配列を作る。</summary>
/// <remarks>
/// 呼び出し側の小さな領域から始め、不足した場合だけ配列を借りて拡張する。
/// ToArrayは確定した値を所有する新しい配列を返し、借用した配列を外部へ渡さない。
/// 子パーサーや結果配列の生成で例外が出る場合も、呼び出し側のfinallyでDisposeする。
/// 参照を含む配列は返却時にクリアし、解析結果をpoolに保持させない。
/// Listへの単純化は、成長途中の配列とList本体の確保を再導入するため性能を再確認する。
/// 文字列専用版・PGO有効・MemoryStreamから巨大JSONを解析する独立確認では、
/// List版より約3.1%短縮し、割り当ても約64.50MBから55.34MBへ減った。
/// 全入力やTでの優位を保証するものではなく、固定8要素の一時領域もTの大きさに依存する。
/// 条件・全測定値・採用理由: Kotowari.Benchmarks/Results/2026-10-18-string-tuning.md。
/// </remarks>
ref struct ParsedValueBuffer<T>
{
    /// <summary>成功値の格納先。最初は呼び出し側の領域を、拡張後は借りた配列を指します。</summary>
    Span<T> buffer;
    /// <summary>返却責任のある配列。初期領域だけで収まる間は借りません。</summary>
    T[]? rented;
    /// <summary>先頭から格納済みの成功値の数。未使用部分を結果に含めません。</summary>
    int count;

    /// <summary>反復回数の下限・上限との比較に用いる、格納済みの成功値の数。</summary>
    internal readonly int Count => count;

    /// <summary>子の成功値をまず呼び出し側の初期領域に格納します。</summary>
    internal ParsedValueBuffer(Span<T> initialBuffer)
        => buffer = initialBuffer;

    /// <summary>末尾に成功値を追加します。空きがなくなるまでは配列を借りません。</summary>
    internal void Add(T value)
    {
        if (count == buffer.Length)
        {
            Grow();
        }

        buffer[count++] = value;
    }

    /// <summary>確定した値だけを独立した配列にコピーし、借用領域を返却した後も利用できるようにします。</summary>
    internal readonly T[] ToArray()
        => [.. buffer[..count]];

    /// <summary>借りた配列だけを返し、値の件数と格納領域への参照をリセットします。</summary>
    internal void Dispose()
    {
        ReturnRentedArray();
        rented = null;
        buffer = default;
        count = 0;
    }

    /// <summary>格納済みの値をより大きな借用配列へ移します。元の領域も借用配列ならここで返します。</summary>
    void Grow()
    {
        var capacity = (int)Math.Min(Math.Max(16L, buffer.Length * 2L), Array.MaxLength);
        if (capacity <= count)
        {
            throw new OutOfMemoryException();
        }

        var next = ArrayPool<T>.Shared.Rent(capacity);
        buffer.CopyTo(next);
        ReturnRentedArray();
        rented = next;
        buffer = next;
    }

    /// <summary>現在の借用配列をプールへ返し、参照を含む場合は配列全体をクリアします。</summary>
    readonly void ReturnRentedArray()
    {
        if (rented is not null)
        {
            ArrayPool<T>.Shared.Return(rented, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        }
    }
}
