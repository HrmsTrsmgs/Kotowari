using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>子が失敗するまで成功値を順に集めます。最初から失敗しても空の列で成功し、停止した子のカーソルを返します。</summary>
/// <param name="parser">反復するパーサー。成功した場合は、親から継承した空白以外の入力を消費する必要があります。</param>
/// <typeparam name="T">反復して集める各成功値の型。</typeparam>
public class ZeroOrMoreParser<T>(Parser<T> parser) : Parser<IEnumerable<T>>
{
    /// <summary>空白規則を値を集めずに反復し、失敗位置を捨てます。</summary>
    /// <param name="parser">反復する空白規則。</param>
    /// <param name="start">反復の開始位置。</param>
    /// <returns>最後に成功した位置。最初から失敗した場合は開始位置。</returns>
    /// <exception cref="InvalidOperationException">空白規則が同じ位置で成功した場合。</exception>
    internal static Cursol MatchWhiteSpace(Parser<T> parser, Cursol start)
        => Match(parser, start, whiteSpace: true);

    /// <summary>最低0回、上限なしの反復を共通の回数制御に委ねます。</summary>
    readonly RepeatParser<T> repetition = new(parser, min: 0, max: null);

    /// <summary>基底型の場合は反復境界へ親の空白規則を渡します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">反復要素の間に使用する空白規則。</param>
    /// <returns>構成し直した反復、または派生型の解析を保つこのパーサー。</returns>
    internal override Parser<IEnumerable<T>> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(ZeroOrMoreParser<T>)
            ? repetition.WithWhiteSpaceBetweenItems(whiteSpace)
            : this;

    /// <summary>要素を繰り返し解析します。</summary>
    /// <exception cref="InvalidOperationException">親から継承した空白を除いて、要素が入力を消費せずに成功した場合にスローされます。</exception>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed)
        => repetition.TryParseCore(start, out next, out parsed);

    /// <inheritdoc/>
    internal override bool TryMatchCore(Cursol start, out Cursol next)
    {
        if (GetType() != typeof(ZeroOrMoreParser<T>))
        {
            return base.TryMatchCore(start, out next);
        }

        next = Match(parser, start, whiteSpace: false);
        return true;
    }

    /// <summary>子を繰り返し照合し、通常反復と空白のそれぞれの終了位置と進捗契約を保ちます。</summary>
    /// <param name="parser">反復する子。</param>
    /// <param name="start">反復の開始位置。</param>
    /// <param name="whiteSpace">true の場合は失敗位置を捨て、位置の変化で進捗を判定します。false の場合は失敗位置を返し、継承空白を除いた入力の進捗を判定します。</param>
    /// <returns>反復の終了位置。</returns>
    /// <exception cref="InvalidOperationException">子が進捗せずに成功した場合。</exception>
    static Cursol Match(Parser<T> parser, Cursol start, bool whiteSpace)
    {
        if (!parser.TryMatch(start, out var current))
        {
            return whiteSpace ? start : current;
        }

        return MatchAfterFirst(parser, start, current, whiteSpace);
    }

    /// <summary>初回の成功を確認し、残りを照合します。</summary>
    /// <param name="parser">反復する子。</param>
    /// <param name="start">初回照合の開始位置。</param>
    /// <param name="current">初回照合の成功位置。</param>
    /// <param name="whiteSpace">空白の進捗と失敗位置の契約を使う場合は true。</param>
    /// <returns>反復の終了位置。</returns>
    /// <exception cref="InvalidOperationException">子が必要な進捗をせず成功した場合。</exception>
    static Cursol MatchAfterFirst(Parser<T> parser, Cursol start, Cursol current, bool whiteSpace)
    {
        EnsureProgress(start, current, whiteSpace);
        if ((Parser)parser is ConditionalCharParser conditional
            && conditional.GetType() == typeof(ConditionalCharParser)
            && conditional.TrySkipMatchingCharacters(current, out current))
        {
            return current;
        }

        while (true)
        {
            if (!parser.TryMatch(current, out var childNext))
            {
                return whiteSpace ? current : childNext;
            }

            EnsureProgress(current, childNext, whiteSpace);
            current = childNext;
        }
    }

    /// <summary>空白と通常の反復それぞれの進捗契約を検査します。</summary>
    /// <param name="start">子を照合した開始位置。</param>
    /// <param name="next">子の成功位置。</param>
    /// <param name="whiteSpace">空白として位置の変化を検査する場合は true。</param>
    /// <exception cref="InvalidOperationException">子が必要な進捗をせず成功した場合。</exception>
    static void EnsureProgress(Cursol start, Cursol next, bool whiteSpace)
    {
        if (whiteSpace ? next.Index == start.Index : !next.HasInputProgressFrom(start))
        {
            throw new InvalidOperationException(whiteSpace
                ? "空白パーサーが入力を消費せず成功しました。"
                : "反復する要素パーサーが入力を消費せず成功しました。");
        }
    }
}
