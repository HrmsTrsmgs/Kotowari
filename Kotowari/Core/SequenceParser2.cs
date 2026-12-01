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

    /// <summary>先頭の子の成功後と、末尾の子の内部にある境界に空白規則を適用します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">シーケンスに指定された空白規則。</param>
    /// <returns>空白規則を子へ伝えるシーケンス。派生型は自身を返します。</returns>
    internal override Parser<(T1, T2)> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
    {
        if (GetType() != typeof(SequenceParser<T1, T2>)) return this;

        return SequenceParser.Create(
            Parsers.Item1.InheritWhiteSpace(whiteSpace),
            Parsers.Item2.PrepareWhiteSpace(whiteSpace));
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
