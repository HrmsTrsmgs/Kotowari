using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>指定した回数の範囲で子を繰り返し、成功値を順に返します。</summary>
/// <typeparam name="T">反復して集める各成功値の型。</typeparam>
public class RepeatParser<T> : Parser<IEnumerable<T>>
{
    /// <summary>各回の成功値を返す子。成功するたびに入力位置が変わることを確認します。</summary>
    readonly Parser<T> parser;
    /// <summary>要素の成功後に適用する、親から継承した空白規則。</summary>
    readonly Func<Cursol, Cursol>? skipWhiteSpaceBetweenItems;
    /// <summary>上限に達した位置の後置空白を、この反復を直接包むパーサーに任せるかどうか。</summary>
    readonly bool skipTrailingAtLimit;
    /// <summary>子の失敗位置を採用して結果を返すために必要な成功回数。</summary>
    readonly int min;
    /// <summary>次の子を呼ばずに反復を終える回数。上限なしの場合は null。</summary>
    readonly int? max;

    /// <summary>反復する子と回数の範囲を指定します。</summary>
    /// <param name="parser">反復するパーサー。成功した場合は、親から継承した空白以外の入力を消費する必要があります。</param>
    /// <param name="min">成功に必要な最小回数。0以上を指定します。</param>
    /// <param name="max">成功を集める最大回数。最小回数以上、または上限なしを表す <see langword="null"/> を指定します。</param>
    /// <exception cref="ArgumentOutOfRangeException">最小回数が負、または最大回数が最小回数より小さい場合にスローされます。</exception>
    public RepeatParser(Parser<T> parser, int min, int? max)
        : this(parser, skipWhiteSpaceBetweenItems: null, min, max)
    {
    }

    /// <summary>親空白を子の間で読む処理を指定します。</summary>
    RepeatParser(
        Parser<T> parser,
        Func<Cursol, Cursol>? skipWhiteSpaceBetweenItems,
        int min,
        int? max,
        bool skipTrailingAtLimit = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(min);
        if (max < min)
        {
            throw new ArgumentOutOfRangeException(nameof(max), max, "最大回数は最小回数以上である必要があります。");
        }

        this.parser = parser;
        this.skipWhiteSpaceBetweenItems = skipWhiteSpaceBetweenItems;
        this.skipTrailingAtLimit = skipTrailingAtLimit;
        this.min = min;
        this.max = max;
    }

    /// <summary>子自身の後置空白を保ち、未設定なら親の規則を子の内部と要素間に適用します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">継承する親の空白規則。</param>
    /// <param name="skipTrailingAtLimit">回数上限での後置空白を外側に任せる場合は <see langword="true"/>。</param>
    /// <returns>要素の空白規則を設定した反復パーサー。</returns>
    internal RepeatParser<T> WithWhiteSpaceBetweenItems<TWhiteSpace>(
        Parser<TWhiteSpace> whiteSpace,
        bool skipTrailingAtLimit = false)
        => parser.HasTrailingWhiteSpace
            ? new(parser, skipWhiteSpaceBetweenItems: null, min, max)
            : new(
                parser.PrepareWhiteSpace(whiteSpace),
                current => ZeroOrMoreParser<TWhiteSpace>.MatchWhiteSpace(whiteSpace, current).CountInheritedWhiteSpaceFrom(current),
                min,
                max,
                skipTrailingAtLimit);

    /// <summary>基底型の場合は反復境界へ親の空白規則を渡します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">反復要素の間に使用する空白規則。</param>
    /// <returns>構成し直した反復、または派生型の解析を保つこのパーサー。</returns>
    internal override Parser<IEnumerable<T>> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => PrepareWhiteSpace(whiteSpace, skipTrailingAtLimit: false);

    /// <inheritdoc/>
    internal override Parser<IEnumerable<T>> PrepareWhiteSpaceBeforeTrailing<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => PrepareWhiteSpace(whiteSpace, skipTrailingAtLimit: true);

    /// <summary>派生型の解析を保ちながら、反復の要素に親の空白規則を渡します。</summary>
    Parser<IEnumerable<T>> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace, bool skipTrailingAtLimit)
        => GetType() == typeof(RepeatParser<T>)
            ? WithWhiteSpaceBetweenItems(whiteSpace, skipTrailingAtLimit)
            : this;

    /// <summary>
    /// 上限に達すると次の子を呼ばずに成功します。子が失敗した場合は、
    /// 最小回数に達していれば子のカーソルで成功し、達していなければ開始位置で失敗します。
    /// </summary>
    /// <exception cref="InvalidOperationException">親から継承した空白を除いて、子が入力を消費せずに成功した場合にスローされます。</exception>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed)
        => TryRepeat(start, out next, out parsed, materialize: true);

    /// <inheritdoc/>
    internal override bool TryMatchCore(Cursol start, out Cursol next)
        => GetType() == typeof(RepeatParser<T>)
            ? TryRepeat(start, out next, out _, materialize: false)
            : base.TryMatchCore(start, out next);

    /// <summary>通常の反復と同じ条件で要素を集め、親へ渡す場合にだけ独立した配列にします。</summary>
    /// <param name="start">反復の開始位置。</param>
    /// <param name="next">成功時は反復の終了位置、最低回数に満たないときは開始位置。</param>
    /// <param name="parsed">収集時の成功値列。読み捨て時は空の列で、失敗時は未取得です。</param>
    /// <param name="materialize">集めた値を結果の配列にする場合は true。</param>
    /// <returns>最低回数に到達した場合は true。</returns>
    /// <exception cref="InvalidOperationException">子が入力を消費せず成功した場合。</exception>
    bool TryRepeat(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed, bool materialize)
    {
        // 一つのバッファへ集める理由: Kotowari.Benchmarks/Results/2026-10-19-one-or-more-buffer.md。
        var scratch = new ParsedValueScratchBuffer<T>();
        var parseds = new ParsedValueBuffer<T>(scratch);
        try
        {
            var current = start;
            while (parseds.Count != max)
            {
                if (!parser.TryParseCore(current, out var childNext, out var childParsed))
                {
                    if (parseds.Count < min)
                    {
                        next = start;
                        parsed = default;
                        return false;
                    }

                    current = childNext;
                    break;
                }

                if (!childNext.HasInputProgressFrom(current))
                {
                    throw new InvalidOperationException("反復する要素パーサーが入力を消費せず成功しました。");
                }

                current = childNext;
                parseds.Add(childParsed);
                if (skipWhiteSpaceBetweenItems is not null && (!skipTrailingAtLimit || parseds.Count != max))
                {
                    current = skipWhiteSpaceBetweenItems(current);
                }
            }

            next = current;
            parsed = materialize ? parseds.ToArray() : [];
            return true;
        }
        finally
        {
            parseds.Dispose();
        }
    }
}
