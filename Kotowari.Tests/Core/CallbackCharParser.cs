using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>子を呼んだ位置を観測しながら、成功・失敗と進み幅を独立に指定するための文字パーサー。</summary>
/// <param name="parse">開始位置の文字とインデックスを受け取り、成否・返す文字・移動量を指定する関数。</param>
internal sealed class CallbackCharParser(Func<char, int, (bool IsSuccess, char Parsed, int Step)> parse) : Parser<char>
{
    /// <summary>指定した解析結果を返し、呼び出しごとの開始位置を記録します。</summary>
    /// <param name="positions">呼び出された順に開始位置を追加する記録先。</param>
    /// <param name="parse">入力文字ごとの成否、値、移動量を指定する関数。</param>
    internal static CallbackCharParser RecordPositions(
        List<int> positions,
        Func<char, (bool IsSuccess, char Parsed, int Step)> parse)
        => new((current, index) =>
        {
            positions.Add(index);
            return parse(current);
        });

    /// <summary>指定した解析結果を返し、呼び出し回数を記録します。</summary>
    /// <param name="parse">入力文字と一から数えた呼び出し回数ごとに、成否、値、移動量を指定する関数。</param>
    internal static (CallbackCharParser Parser, Func<int> CountCalls) RecordCallCount(
        Func<char, int, (bool IsSuccess, char Parsed, int Step)> parse)
    {
        var calls = 0;
        return (new((current, _) => parse(current, ++calls)), () => calls);
    }

    /// <summary>最初は指定値で無消費成功し、反復が停止しなければ二度目に別種の例外で打ち切ります。</summary>
    /// <param name="parsed">最初の呼び出しで返す成功値。</param>
    internal static CallbackCharParser SucceedWithoutConsumingOnce(char parsed)
        => RecordCallCount((_, attempt) =>
            attempt == 1
                ? (true, parsed, 0)
                : throw new NotSupportedException("反復が停止しませんでした")).Parser;

    /// <summary>指定位置で現在の設定に従って例外を投げ、それ以外では通常の解析結果を返します。</summary>
    /// <param name="throwAt">例外の設定を調べる、子の開始位置。</param>
    /// <param name="exception">伝播を調べる例外を返す関数。無効にしている間は null を返します。</param>
    /// <param name="parse">例外を投げない場合に、入力文字ごとの成否、値、移動量を指定する関数。</param>
    internal static CallbackCharParser ThrowAt(
        int throwAt,
        Func<Exception?> exception,
        Func<char, (bool IsSuccess, char Parsed, int Step)> parse)
        => new((current, index) =>
        {
            if (index == throwAt && exception() is { } configuredException)
            {
                throw configuredException;
            }

            return parse(current);
        });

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
