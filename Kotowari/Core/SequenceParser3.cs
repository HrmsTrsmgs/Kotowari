namespace Marimo.Kotowari.Core;

/// <summary>3 個の子を順に解析し、すべて成功したときに同じ順序のタプルを返します。</summary>
/// <remarks>どれかが失敗したら残りの子は呼ばず、シーケンスの開始位置に戻って失敗します。</remarks>
/// <typeparam name="T1">第 1 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T2">第 2 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T3">第 3 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
public class SequenceParser<T1, T2, T3> : Parser<(T1, T2, T3)>
{
    /// <summary>最初に解析する子。</summary>
    Parser<T1> First { get; }
    /// <summary>二番目と三番目の子を順に解析するシーケンス。</summary>
    Parser<(T2, T3)> Rest { get; }

    /// <summary>三つの子を順に解析するシーケンスを作ります。</summary>
    /// <param name="parser1">最初の子。</param>
    /// <param name="parser2">二番目の子。</param>
    /// <param name="parser3">三番目の子。</param>
    public SequenceParser(Parser<T1> parser1, Parser<T2> parser2, Parser<T3> parser3)
        : this(parser1, new SequenceParser<T2, T3>(parser2, parser3)) { }

    /// <summary>先頭の子の後と残りの子の境界に空白規則を適用します。派生型は自身を返します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">子の境界に継承する空白規則。</param>
    /// <returns>空白規則を子へ伝えるシーケンス。派生型の場合はこのインスタンス。</returns>
    internal override Parser<(T1, T2, T3)> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(SequenceParser<T1, T2, T3>)
            ? new SequenceParser<T1, T2, T3>(First.InheritWhiteSpace(whiteSpace), Rest.PrepareWhiteSpace(whiteSpace))
            : this;

    /// <summary>先頭の子と残りのシーケンスを保持します。</summary>
    /// <param name="first">最初に解析する子。</param>
    /// <param name="rest">残りの二つの子を解析するパーサー。</param>
    SequenceParser(Parser<T1> first, Parser<(T2, T3)> rest)
    {
        First = first;
        Rest = rest;
    }

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, out (T1, T2, T3) parsed)
    {
        // 解析時間を短縮するため、入れ子のタプルを ParserConverter で平坦化する処理を省き、3要素のタプルを直接作る。
        // 測定結果: Kotowari.Benchmarks/Results/2026-12-19-sequence3-tuple.md
        if (First.TryParseCore(start, out var next1, out var first)
            && Rest.TryParseCore(next1, out var next2, out var rest))
        {
            next = next2;
            parsed = (first, rest.Item1, rest.Item2);
            return true;
        }

        next = start;
        parsed = default;
        return false;
    }
}
