using System;
using System.Collections.Generic;
using System.Text;

using Xunit;

using Yale.Parsing.Grok;

namespace Yale.Parsing.Tests.Grok;

public sealed class GrokPatternTests
{
    // Materialize only when the test needs to inspect the whole sequence.
    private static List<GrokMatch> Collect(GrokPattern.GrokMatcher matcher, ReadOnlySpan<byte> input)
    {
        List<GrokMatch> matches = [];

        foreach (var match in matcher.Matches(input))
            matches.Add(match);

        return matches;
    }

    [Theory]
    [InlineData("%{")]
    [InlineData("%{WORD:}")]
    [InlineData("%{WORD:2nd}")]
    [InlineData("%{WORD:bad-name}")]
    [InlineData("%{INT:n:}")]
    [InlineData("%{INT:n:int")]
    [InlineData("%{INT:n:int:extra}")]
    public void Rejects_malformed_placeholders(string pattern)
    {
        Assert.Throws<GrokException>(() => new GrokPattern(pattern));
    }

    [Theory]
    [InlineData("%{UNKNOWN_PATTERN:value}")]
    [InlineData("%{INT:value:unknown}")]
    [InlineData("%{WORD:value:int}")]
    public void Rejects_unresolvable_placeholders_before_matching(string pattern)
    {
        Assert.Throws<GrokException>(() => new GrokPattern(pattern));
    }

    [Theory]
    [InlineData("%{INT:n:int} %{INT:n:long}")]
    [InlineData("%{WORD:n} %{WORD:n}")]
    [InlineData("(?<n>abc)%{INT:n:int}")]
    [InlineData("(?J)(?<n>a)|(?<n>b)")]
    public void Rejects_duplicate_field_names_even_when_pcre_allows_them(string pattern)
    {
        Assert.Throws<GrokException>(() => new GrokPattern(pattern));
    }

    [Fact]
    public void Preserves_the_underlying_error_for_invalid_regex_syntax()
    {
        var error = Assert.Throws<GrokException>(() => new GrokPattern("%{WORD:name}("));

        Assert.IsType<PCRE.PcrePatternException>(error.InnerException);
    }

    [Fact]
    public void Maps_named_groups_by_capture_index_even_after_an_unnamed_group()
    {
        var pattern = new GrokPattern(@"(id)=%{INT:_id2:int} (?<unit>ms)");
        using var matcher = pattern.CreateMatcher();

        Assert.Equal(2, pattern.IndexMap.Length);
        Assert.Contains(("_id2", 2), pattern.IndexMap);
        Assert.Contains(("unit", 3), pattern.IndexMap);
        Assert.Single(pattern.TypeMap);
        Assert.Equal(GrokType.Int, pattern.TypeMap["_id2"]);

        var match = Assert.Single(Collect(matcher, "id=42 ms"u8));
        Assert.Equal(2, match.Fields.Count);
        Assert.Equal(42, Assert.IsType<int>(match.Fields["_id2"].Value));
        Assert.Equal("ms", Assert.IsType<string>(match.Fields["unit"].Value));
    }

    [Fact]
    public void Selects_conversion_per_field_even_when_the_capture_text_is_identical()
    {
        var pattern = new GrokPattern("%{INT:raw} %{INT:count:int} %{BASE16NUM:address:long}");
        using var matcher = pattern.CreateMatcher();

        var match = Assert.Single(Collect(matcher, "10 10 10"u8));

        Assert.Equal("10", Assert.IsType<string>(match.Fields["raw"].Value));
        Assert.Equal(10, Assert.IsType<int>(match.Fields["count"].Value));
        Assert.Equal(16L, Assert.IsType<long>(match.Fields["address"].Value));
    }

    [Fact]
    public void Anonymous_placeholders_constrain_the_match_without_creating_fields()
    {
        using var matcher = new GrokPattern(@"^%{INT}%$").CreateMatcher();

        Assert.Empty(Collect(matcher, "x%"u8));
        var match = Assert.Single(Collect(matcher, "80%"u8));
        Assert.Empty(match.Fields);
        Assert.Equal(3L, match.Length);
    }

    [Fact]
    public void Reports_utf8_byte_ranges_and_preserves_earlier_captures()
    {
        using var matcher = new GrokPattern(@"<%{WORD:name}>").CreateMatcher();

        var matches = Collect(matcher, "π<é>🌍<two>"u8);

        Assert.Collection(matches,
            first =>
            {
                Assert.Equal(2L, first.Offset);
                Assert.Equal(4L, first.Length);
                Assert.Equal("é", Assert.IsType<string>(first.Fields["name"].Value));
            },
            second =>
            {
                Assert.Equal(10L, second.Offset);
                Assert.Equal(5L, second.Length);
                Assert.Equal("two", Assert.IsType<string>(second.Fields["name"].Value));
            });
    }

    [Fact]
    public void Distinguishes_an_empty_capture_from_an_absent_capture()
    {
        using var matcher = new GrokPattern(@"x(?:=(?<value>[a-z]*))?").CreateMatcher();

        var matches = Collect(matcher, "x=abc x= x"u8);

        Assert.Collection(matches,
            first => Assert.Equal("abc", Assert.IsType<string>(first.Fields["value"].Value)),
            second => Assert.Equal("", Assert.IsType<string>(second.Fields["value"].Value)),
            third => Assert.Empty(third.Fields));
    }

    [Theory]
    [InlineData("")]
    [InlineData("no digits")]
    public void Exhausts_the_enumerator_without_a_match(string input)
    {
        using var matcher = new GrokPattern("%{INT:n:int}").CreateMatcher();
        var iterator = matcher.Matches(Encoding.UTF8.GetBytes(input));

        Assert.False(iterator.MoveNext());
    }

    [Fact]
    public void Skips_empty_matches_before_converting_their_captures()
    {
        // Converting the digits in the lookahead would overflow Int32.
        using var matcher = new GrokPattern(@"(?=%{INT:n:int})|ok").CreateMatcher();

        var match = Assert.Single(Collect(matcher, "2147483648ok"u8));

        Assert.Equal(10L, match.Offset);
        Assert.Equal(2L, match.Length);
        Assert.Empty(match.Fields);
    }

    [Fact]
    public void Keeps_a_consuming_alternative_at_the_same_position_as_an_empty_match()
    {
        using var matcher = new GrokPattern(@"(?=a)|a").CreateMatcher();

        var match = Assert.Single(Collect(matcher, "a"u8));

        Assert.Equal(0L, match.Offset);
        Assert.Equal(1L, match.Length);
    }

    [Fact]
    public void Converts_a_field_only_when_iteration_reaches_its_match()
    {
        using var matcher = new GrokPattern("%{INT:n:int}").CreateMatcher();

        bool reachedSecond = false;

        // Keep the ref struct inside the synchronous delegate.
        Assert.Throws<OverflowException>(() =>
        {
            var iterator = matcher.Matches("7 2147483648"u8);
            Assert.True(iterator.MoveNext());
            Assert.Equal(7, Assert.IsType<int>(iterator.Current.Fields["n"].Value));
            reachedSecond = true;
            iterator.MoveNext();
        });

        Assert.True(reachedSecond);
    }

    [Fact]
    public void A_matcher_can_be_reused_after_an_early_break()
    {
        using var matcher = new GrokPattern("%{INT:n:int}").CreateMatcher();

        int seen = 0;

        foreach (var match in matcher.Matches("7 2147483648"u8))
        {
            Assert.Equal(7, Assert.IsType<int>(match.Fields["n"].Value));
            seen++;
            break;
        }

        Assert.Equal(1, seen);

        var next = Assert.Single(Collect(matcher, "12"u8));
        Assert.Equal(0L, next.Offset);
        Assert.Equal(12, Assert.IsType<int>(next.Fields["n"].Value));
    }

    [Fact]
    public void Matchers_from_one_pattern_can_advance_independently()
    {
        var pattern = new GrokPattern("%{INT:n:int}");
        using var left = pattern.CreateMatcher();
        using var right = pattern.CreateMatcher();

        var a = left.Matches("1 22"u8);
        var b = right.Matches("333 4"u8);

        Assert.True(a.MoveNext());
        Assert.True(b.MoveNext());
        Assert.Equal(1, Assert.IsType<int>(a.Current.Fields["n"].Value));
        Assert.Equal(333, Assert.IsType<int>(b.Current.Fields["n"].Value));

        Assert.True(a.MoveNext());
        Assert.True(b.MoveNext());
        Assert.Equal(22, Assert.IsType<int>(a.Current.Fields["n"].Value));
        Assert.Equal(4, Assert.IsType<int>(b.Current.Fields["n"].Value));
        Assert.False(a.MoveNext());
        Assert.False(b.MoveNext());
    }
}
