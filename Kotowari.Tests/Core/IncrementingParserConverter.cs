using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>基底の文字変換が返した整数を一つ増やし、組み合わせが外部派生型を呼んだことを観測する。</summary>
internal sealed class IncrementingParserConverter() : ParserConverter<char, int>(new CharParser('a'), it => it)
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>基底の成功値だけを一つ増やし、失敗を含めた試行回数を記録する。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, out int parsed)
    {
        呼び出し回数++;
        if (!base.TryParseCore(start, out next, out parsed))
        {
            return false;
        }

        parsed++;
        return true;
    }
}
