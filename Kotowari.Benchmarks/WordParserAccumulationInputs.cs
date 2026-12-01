namespace Marimo.Kotowari.Benchmarks;

/// <summary>文字の収集方式を同じ語・入力・期待結果で比較するためのデータを組み立てる。</summary>
internal static class WordParserAccumulationInputs
{
    /// <summary>ケースの語を決め、成功、先頭不一致、末尾不一致のいずれかの入力を作る。</summary>
    /// <param name="case">語ごとに成功・先頭不一致・末尾不一致が並ぶ定義済みのケース。</param>
    /// <returns>照合する語、後続のコンマを含む入力、期待する成否。</returns>
    internal static (string Word, string Text, bool Succeeds) Get(WordParserAccumulationCase @case)
    {
        var word = @case switch
        {
            <= WordParserAccumulationCase.False5LastFailure => "false",
            <= WordParserAccumulationCase.True4LastFailure => "true",
            <= WordParserAccumulationCase.Long32LastFailure => new string('a', 31) + "z",
            <= WordParserAccumulationCase.Long128LastFailure => new string('a', 127) + "z",
            _ => throw new ArgumentOutOfRangeException(nameof(@case))
        };
        return ((int)@case % 3) switch
        {
            0 => (word, word + ",", true),
            1 => (word, "!" + word[1..] + ",", false),
            _ => (word, word[..^1] + "!,", false)
        };
    }
}
