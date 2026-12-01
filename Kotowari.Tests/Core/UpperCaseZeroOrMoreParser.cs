using Marimo.Kotowari.Core;
using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>a の零回以上の反復結果を大文字化し、組み合わせから派生型が呼ばれたことを観測する。</summary>
internal sealed class UpperCaseZeroOrMoreParser() : ZeroOrMoreParser<char>(new CharParser('a'))
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>基底が収集した文字を順に大文字に変え、呼び出し回数を記録する。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<char> parsed)
    {
        呼び出し回数++;
        if (!base.TryParseCore(start, out next, out parsed))
        {
            return false;
        }

        parsed = parsed.Select(char.ToUpper);
        return true;
    }
}
