using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>感嘆符の否定照合に大文字化を加え、組み合わせから派生型が呼ばれたことを観測する。</summary>
internal sealed class UpperCaseExpectCharParser() : ExpectCharParser(new CharParser('!'))
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>基底の否定照合が読んだ文字を大文字に変え、失敗した試行も回数に含める。</summary>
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
