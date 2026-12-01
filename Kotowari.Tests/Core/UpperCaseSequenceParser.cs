using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>a に続く b を読み、二文字とも大文字にする派生シーケンスの呼び出しを観測する。</summary>
internal sealed class UpperCaseSequenceParser() : SequenceParser<char, char>(new CharParser('a'), new CharParser('b'))
{
    /// <summary>失敗した試行も含め、派生型の解析処理が実際に呼ばれた回数。</summary>
    public int 呼び出し回数 { get; private set; }

    /// <summary>基底が読んだ二文字をともに大文字にし、失敗した試行も回数に含める。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, out (char, char) parsed)
    {
        呼び出し回数++;
        if (!base.TryParseCore(start, out next, out parsed))
        {
            return false;
        }

        parsed = (char.ToUpper(parsed.Item1), char.ToUpper(parsed.Item2));
        return true;
    }
}
