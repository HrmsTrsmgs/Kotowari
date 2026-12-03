namespace Marimo.Kotowari.Benchmarks;

/// <summary>文字の収集方式を同じ語・入力・期待結果で比較するためのデータを組み立てる。</summary>
internal static class WordParserAccumulationInputs
{
    /// <summary>5文字での照合に使う短い語。</summary>
    const string FalseWord = "false";
    /// <summary>4文字での照合に使う短い語。</summary>
    const string TrueWord = "true";
    /// <summary>32文字での照合に使う、末尾がzの語。</summary>
    static readonly string Long32 = new string('a', 31) + "z";
    /// <summary>128文字での照合に使う、末尾がzの語。</summary>
    static readonly string Long128 = new string('a', 127) + "z";

    /// <summary>ケースの語を決め、成功、先頭不一致、末尾不一致のいずれかの入力を作る。</summary>
    /// <param name="case">照合する語と成否を指定するケース。</param>
    /// <returns>照合する語、後続のコンマを含む入力、期待する成否。</returns>
    internal static (string Word, string Text, bool Succeeds) Get(WordParserAccumulationCase @case)
    {
        var (word, candidate, succeeds) =
            @case switch
            {
                WordParserAccumulationCase.False5Success => Success(FalseWord),
                WordParserAccumulationCase.False5FirstFailure => FirstFailure(FalseWord),
                WordParserAccumulationCase.False5LastFailure => LastFailure(FalseWord),
                WordParserAccumulationCase.True4Success => Success(TrueWord),
                WordParserAccumulationCase.True4FirstFailure => FirstFailure(TrueWord),
                WordParserAccumulationCase.True4LastFailure => LastFailure(TrueWord),
                WordParserAccumulationCase.Long32Success => Success(Long32),
                WordParserAccumulationCase.Long32FirstFailure => FirstFailure(Long32),
                WordParserAccumulationCase.Long32LastFailure => LastFailure(Long32),
                WordParserAccumulationCase.Long128Success => Success(Long128),
                WordParserAccumulationCase.Long128FirstFailure => FirstFailure(Long128),
                WordParserAccumulationCase.Long128LastFailure => LastFailure(Long128),
                _ => throw new ArgumentOutOfRangeException(nameof(@case))
            };
        return (word, candidate + ",", succeeds);
    }

    /// <summary>照合する語と同じ文字列を入力に使う。</summary>
    static (string Word, string Candidate, bool Succeeds) Success(string word)
        => (word, word, true);

    /// <summary>入力の先頭文字で照合を失敗させる。</summary>
    static (string Word, string Candidate, bool Succeeds) FirstFailure(string word)
        => (word, "!" + word[1..], false);

    /// <summary>入力の末尾文字で照合を失敗させる。</summary>
    static (string Word, string Candidate, bool Succeeds) LastFailure(string word)
        => (word, word[..^1] + "!", false);
}
