using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>子を呼んだ位置を観測しながら、成功・失敗と進み幅を独立に指定するための文字パーサー。</summary>
/// <param name="parse">開始位置の文字とインデックスを受け取り、成否・返す文字・移動量を指定する関数。</param>
internal sealed class CallbackCharParser(Func<char, int, (bool IsSuccess, char Parsed, int Step)> parse) : Parser<char>
{
    /// <summary>コールバックが指定した成否、値、移動量を子の解析結果として返す。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
    {
        var (isSuccess, value, step) = parse(start.Current, start.Index);
        next = start.GoFoward(step);
        parsed = value;
        return isSuccess;
    }
}
