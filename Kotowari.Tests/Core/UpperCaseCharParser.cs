using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>指定文字に一致した値を大文字にし、組み合わせが派生型の解析を呼ぶことを観測する。</summary>
/// <param name="character">照合する文字。既定値は a。</param>
internal sealed class UpperCaseCharParser(char character = 'a') : CharParser(character)
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>基底で照合した文字を大文字に変え、失敗した試行も回数に含める。</summary>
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
