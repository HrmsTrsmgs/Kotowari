namespace Marimo.Kotowari.Core;

/// <summary>二つの子を順に解析し、両方が成功したときだけそれぞれの値を返します。</summary>
/// <remarks>どちらかが失敗したら残りの子は呼ばず、シーケンスの開始位置に戻って失敗します。</remarks>
/// <typeparam name="T1">第 1 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T2">第 2 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <param name="parser1">開始位置から解析する子。</param>
/// <param name="parser2">最初の子が成功した位置から解析する子。</param>
public class SequenceParser<T1, T2>(Parser<T1> parser1, Parser<T2> parser2) : Parser<(T1, T2)>
{
    /// <summary>実行順に保持する二つの子。後の子には先の子が成功した位置を渡します。</summary>
    (Parser<T1>, Parser<T2>) Parsers { get; } = (parser1, parser2);

    /// <summary>第2子が利用者の字句ではなく、同じシーケンスの残りを表す場合に限り、その内部にも親の空白規則を渡します。</summary>
    bool HasContinuation { get; init; }

    /// <summary>最初の子と残りのシーケンスを結び、内部の字句境界に空白規則を適用できるようにします。</summary>
    internal static SequenceParser<T1, T2> CreateWithContinuation(Parser<T1> first, Parser<T2> remaining)
        => new(first, remaining) { HasContinuation = true };

    /// <summary>第1子に字句末の空白規則を渡します。第2子が内部の続きなら、残りの子の間にも規則を渡します。</summary>
    /// <remarks>派生型の解析を基底型に置き換えないよう、派生インスタンスはそのまま返します。</remarks>
    internal override Parser<(T1, T2)> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
    {
        if (GetType() != typeof(SequenceParser<T1, T2>)) return this;

        var first = Parsers.Item1.InheritWhiteSpace(whiteSpace);
        return HasContinuation
            ? CreateWithContinuation(first, Parsers.Item2.PrepareWhiteSpace(whiteSpace))
            : new SequenceParser<T1, T2>(first, Parsers.Item2);
    }

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, out (T1, T2) parsed)
    {
        if (Parsers.Item1.TryParseCore(start, out var next1, out var parsed1)
            && Parsers.Item2.TryParseCore(next1, out var next2, out var parsed2))
        {
            next = next2;
            parsed = (parsed1, parsed2);
            return true;
        }

        next = start;
        parsed = default;
        return false;
    }
}
