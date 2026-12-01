using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>a と b の選択結果を大文字化し、組み合わせから派生型が呼ばれたことを観測する。</summary>
internal sealed class UpperCaseOrParser() : OrParser<char>(new CharParser('a'), new CharParser('b'))
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>最初に一致した候補の文字を大文字に変え、失敗した試行も回数に含める。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
    {
        呼び出し回数++;
        if (!base.TryParseCore(start, out next, out parsed))
        {
            return false;
        }

        parsed = char.ToUpper(parsed);
        return true;
    }
}
