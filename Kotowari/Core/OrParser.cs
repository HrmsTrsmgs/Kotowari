using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>候補を指定順に同じ開始位置から試し、最初の成功を返します。全候補が失敗すれば開始位置で失敗します。</summary>
/// <param name="parsers">順に試す候補。渡した配列の要素の差し替えは、その後の解析にも反映されます。</param>
/// <typeparam name="T">各候補に共通する成功値の型。</typeparam>
public class OrParser<T>(params Parser<T>[] parsers) : Parser<T>
{
    /// <summary>最初の成功で打ち切るため、呼び出し側が指定した優先順のまま保持する候補。</summary>
    Parser<T>[] Parsers { get; } = parsers;

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out T parsed)
    {
        foreach (var parser in Parsers)
        {
            if (parser.TryParseCore(start, out next, out parsed))
            {
                return true;
            }
        }
        next = start;
        parsed = default;
        return false;
    }
}
