using System;
using System.IO;
using System.Text;

using Xunit;

namespace Yale.Parsing.Tests;

public sealed class LogParserTests
{
    private const int Chunk = LogParser.ChunkSize;

    [Theory]
    [InlineData("")]
    [InlineData("unmatched text")]
    public void Returns_no_entries_when_the_file_contains_no_records(string text)
    {
        using var file = new InputFile(Encoding.UTF8.GetBytes(text));
        var parser = new LogParser(@"@\d+");

        Assert.Empty(parser.Parse(file.Reader));
        Assert.Empty(parser.Parse(file.Reader));
    }

    [Fact]
    public void Returns_a_single_multiline_record_once_with_utf8_byte_coordinates()
    {
        // Both the unmatched prefix and the record contain multibyte characters.
        using var file = new InputFile("é [ERROR] π\r\n  at foo()\nend trailing"u8);
        var parser = new LogParser(@"\[%{WORD:level}\][\s\S]*?end");

        var entry = Assert.Single(parser.Parse(file.Reader));

        Assert.Equal("é "u8.Length, entry.Offset);
        Assert.Equal("[ERROR] π\r\n  at foo()\nend"u8.Length, entry.Length);
        Assert.True(entry.Fields.ContainsKey("level"));
        Assert.Empty(parser.Parse(file.Reader));
    }

    [Fact]
    public void Ignores_zero_width_matches_without_losing_the_following_record()
    {
        using var file = new InputFile("!@42!"u8);
        var parser = new LogParser(@"(?=!)|@\d+");

        var entry = Assert.Single(parser.Parse(file.Reader));

        Assert.Equal(1L, entry.Offset);
        Assert.Equal(3L, entry.Length);
        Assert.Empty(parser.Parse(file.Reader));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Expands_past_a_sparse_window_without_repeating_earlier_matches(bool hasFirst)
    {
        byte[] bytes = Padding(Chunk + 1);
        if (hasFirst)
            bytes[0] = (byte)'@';
        bytes[Chunk] = (byte)'@';

        using var file = new InputFile(bytes);
        var parser = new LogParser("@");

        var entries = parser.Parse(file.Reader);

        Assert.Equal(hasFirst ? 2 : 1, entries.Count);
        if (hasFirst)
            Assert.Equal(0L, entries[0].Offset);
        Assert.Equal(Chunk, entries[^1].Offset);
        Assert.Equal(1L, entries[^1].Length);
        Assert.Empty(parser.Parse(file.Reader));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Defers_a_partial_record_and_recovers_the_split_utf8_character(int bytesBeforeBoundary)
    {
        // Place the boundary inside a four-byte rune in a greedy match.
        ReadOnlySpan<byte> record = "@x🌍y"u8;
        int start = Chunk - bytesBeforeBoundary - "@x"u8.Length;
        byte[] bytes = Padding(start + record.Length + 1);
        "@a;"u8.CopyTo(bytes);
        record.CopyTo(bytes.AsSpan(start));
        bytes[^1] = (byte)';';

        using var file = new InputFile(bytes);
        var parser = new LogParser("@[^;]+");

        var first = Assert.Single(parser.Parse(file.Reader));
        Assert.Equal(0L, first.Offset);
        Assert.Equal(2L, first.Length);

        var second = Assert.Single(parser.Parse(file.Reader));
        Assert.Equal(start, second.Offset);
        Assert.Equal(record.Length, second.Length);
        Assert.Empty(parser.Parse(file.Reader));
    }

    [Fact]
    public void Resumes_at_the_absolute_end_of_the_last_committed_record()
    {
        // First window [0, C) commits byte 0. Second window [1, C + 1)
        // commits byte C - 1. The final window must start at C, not C + 1.
        byte[] bytes = Padding(Chunk + 2);
        bytes[0] = bytes[Chunk - 1] = bytes[Chunk] = (byte)'@';

        using var file = new InputFile(bytes);
        var parser = new LogParser("@");

        var first = Assert.Single(parser.Parse(file.Reader));
        Assert.Equal(0L, first.Offset);

        var second = Assert.Single(parser.Parse(file.Reader));
        Assert.Equal(Chunk - 1L, second.Offset);

        var third = Assert.Single(parser.Parse(file.Reader));
        Assert.Equal(Chunk, third.Offset);
        Assert.Equal(1L, third.Length);
        Assert.Empty(parser.Parse(file.Reader));
    }

    private static byte[] Padding(int length)
    {
        byte[] bytes = new byte[length];
        Array.Fill(bytes, (byte)' ');
        return bytes;
    }
}
