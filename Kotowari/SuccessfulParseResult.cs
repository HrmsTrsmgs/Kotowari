using Marimo.Kotowari.Core;

namespace Marimo.Kotowari;

/// <summary>成功時だけ解析値を保持します。</summary>
/// <param name="cursol">後続の解析の開始位置。</param>
/// <param name="parsed">子が返した成功値。null 許容型では null も成功値です。</param>
internal sealed class SuccessfulParseResult<T>(Cursol cursol, T parsed) : ParseResult<T>(cursol)
{
    /// <inheritdoc/>
    public override bool IsSuccess => true;

    /// <inheritdoc/>
    public override T Parsed { get; } = parsed;
}
