// The MIT License
// Copyright (c) 2014 Ian Wold
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
// The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>比較用サンプルの文字列エスケープとインデントをまとめる。</summary>
static class JsonTextExtensions
{
    /// <summary>JSON出力に使う文字列に対する書式操作。</summary>
    extension(string self)
    {
        /// <summary>引用符や制御文字のほか、参照元と同様にスラッシュもエスケープする。</summary>
        internal string ToJsonString() =>
            string.Concat(from character in self
                          select character switch
                          {
                              '/' => "\\/",
                              '\\' => "\\\\",
                              '\b' => "\\b",
                              '\f' => "\\f",
                              '\n' => "\\n",
                              '\r' => "\\r",
                              '\t' => "\\t",
                              '"' => "\\\"",
                              _ => character.ToString()
                          });

        /// <summary>改行で区切った各行の先頭にタブを付ける。CRLFのCRはそのまま残す。</summary>
        internal string Tabify() =>
            string.Concat(from line in self.Split('\n') select $"\t{line}\n")[..^1];
    }
}
