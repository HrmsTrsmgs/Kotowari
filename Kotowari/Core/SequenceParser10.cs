namespace Marimo.Kotowari.Core;

/// <summary>10 個の子を順に解析し、すべて成功したときに同じ順序のタプルを返します。</summary>
/// <remarks>どれかが失敗したら残りの子は呼ばず、シーケンスの開始位置に戻って失敗します。</remarks>
/// <typeparam name="T1">第 1 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T2">第 2 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T3">第 3 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T4">第 4 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T5">第 5 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T6">第 6 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T7">第 7 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T8">第 8 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T9">第 9 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <typeparam name="T10">第 10 子の成功値の型。結果タプルの同じ位置に対応します。</typeparam>
/// <param name="parser1">開始位置から解析する子。</param>
/// <param name="parser2">第 1 子が成功した位置から解析する子。</param>
/// <param name="parser3">第 2 子が成功した位置から解析する子。</param>
/// <param name="parser4">第 3 子が成功した位置から解析する子。</param>
/// <param name="parser5">第 4 子が成功した位置から解析する子。</param>
/// <param name="parser6">第 5 子が成功した位置から解析する子。</param>
/// <param name="parser7">第 6 子が成功した位置から解析する子。</param>
/// <param name="parser8">第 7 子が成功した位置から解析する子。</param>
/// <param name="parser9">第 8 子が成功した位置から解析する子。</param>
/// <param name="parser10">第 9 子が成功した位置から解析する子。</param>
public class SequenceParser<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(
    Parser<T1> parser1,
    Parser<T2> parser2,
    Parser<T3> parser3,
    Parser<T4> parser4,
    Parser<T5> parser5,
    Parser<T6> parser6,
    Parser<T7> parser7,
    Parser<T8> parser8,
    Parser<T9> parser9,
    Parser<T10> parser10)
    : Parser<(T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)>
{
    /// <summary>先頭と残りのシーケンスを解析し、入れ子になった成功値を宣言順のタプルに戻す変換器。</summary>
    ParserConverter<(T1, (T2, T3, T4, T5, T6, T7, T8, T9, T10)), (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)> Parser { get; } =
        ParserConverter.Create(
            SequenceParser<T1, (T2, T3, T4, T5, T6, T7, T8, T9, T10)>.CreateWithContinuation(
                parser1,
                new SequenceParser<T2, T3, T4, T5, T6, T7, T8, T9, T10>(
                    parser2,
                    parser3,
                    parser4,
                    parser5,
                    parser6,
                    parser7,
                    parser8,
                    parser9,
                    parser10)),
            static values =>
            {
                var (first, (second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth)) = values;
                return (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth);
            });

    /// <summary>変換元の子の間に空白規則を渡し、結果タプルの形は保ちます。派生型の解析は置き換えません。</summary>
    internal override Parser<(T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(SequenceParser<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>)
            ? Parser.PrepareSourceWhiteSpace(whiteSpace)
            : this;

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, out (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10) parsed)
        => Parser.TryParseCore(start, out next, out parsed);
}
