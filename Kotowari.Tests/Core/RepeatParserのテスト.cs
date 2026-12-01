using FluentAssertions;
using Marimo.Kotowari.Core;
using System.Collections.Generic;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

public class RepeatParserのテスト
{
    [Fact]
    public void 固定三回で成功値を順に返し四回目を呼ばず残りを後続に渡します()
    {
        var 呼び出し位置 = new List<int>();
        var parser = new CallbackCharParser((current, index) =>
        {
            呼び出し位置.Add(index);
            return (char.IsLetter(current), current, 1);
        });
        var tested = new RepeatParser<char>(parser, min: 3, max: 3);

        var result = tested.Parse(new Cursol("abcd!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c');
        呼び出し位置.Should().Equal(0, 1, 2);
        new CharParser('d').Parse(result.Cursol).IsSuccess.Should().BeTrue();
    }
}
