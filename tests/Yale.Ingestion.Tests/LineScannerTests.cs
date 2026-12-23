using System.Text;

namespace Yale.Ingestion.Tests;

public class LineScannerTests
{
    private static void AssertLines(Lines lines, params long[] expectedLengths)
    {
        Assert.Equal(expectedLengths.Length, lines.Count);

        long offset = 0;
        for (int i = 0; i < expectedLengths.Length; i++)
        {
            long length = expectedLengths[i];
            Assert.Equal(new LineReference(offset, length), lines[i]);
            offset += length;
        }
    }

    [Theory]
    [InlineData("", new long[] { })]
    [InlineData("x", new long[] { 1 })]
    [InlineData("\n", new long[] { 1 })]
    [InlineData("a\nbc", new long[] { 2, 2 })]
    [InlineData("\na\n\nbc\n", new long[] { 1, 2, 1, 3 })]
    [InlineData("é\r\n€\rZ", new long[] { 4, 5 })]
    public void Scans_line_references(string content, long[] expectedLengths)
    {
        using var tempFile = new InputFile(Encoding.UTF8.GetBytes(content));
        using var reader = new Reader(tempFile.Info.FullName);
        var scanner = new LineScanner();
        var lines = new Lines();

        Assert.Equal(expectedLengths.Length, scanner.Scan(reader, lines, int.MaxValue));
        AssertLines(lines, expectedLengths);

        Assert.Equal(0, scanner.Scan(reader, lines, 1));
        AssertLines(lines, expectedLengths);
    }

    [Fact]
    public void Resumes_scanning_and_returns_only_newly_added_lines()
    {
        using var tempFile = new InputFile("a\nbc\nd\nef\nxyz"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        var scanner = new LineScanner();
        var lines = new Lines();

        Assert.Equal(0, scanner.Scan(reader, lines, 0));
        AssertLines(lines);

        Assert.Equal(2, scanner.Scan(reader, lines, 2));
        AssertLines(lines, 2, 3);

        Assert.Equal(0, scanner.Scan(reader, lines, 0));
        AssertLines(lines, 2, 3);

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, 3, 2);

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, 3, 2, 3);

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, 3, 2, 3, 3);

        Assert.Equal(0, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, 3, 2, 3, 3);
    }

    [Fact]
    public void Rejects_negative_count_without_changing_scan_state()
    {
        using var tempFile = new InputFile("a\nbc"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        var scanner = new LineScanner();
        var lines = new Lines();

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2);

        Assert.Throws<ArgumentOutOfRangeException>(
            "count",
            () => { scanner.Scan(reader, lines, -1); }
        );
        AssertLines(lines, 2);

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, 2);

        Assert.Throws<ArgumentOutOfRangeException>(
            "count",
            () => { scanner.Scan(reader, lines, -1); }
        );
        AssertLines(lines, 2, 2);
    }

    [Theory]
    [InlineData(LineScanner.ChunkSize - 1)]
    [InlineData(LineScanner.ChunkSize)]
    public void Scans_lines_ending_at_either_side_of_chunk_boundary(int newlineOffset)
    {
        // A short line, a long line ending at the boundary, then two more lines.
        byte[] content = new byte[newlineOffset + 4];
        Array.Fill(content, (byte)'x');
        content[0] = (byte)'p';
        content[1] = (byte)'\n';
        content[newlineOffset] = (byte)'\n';
        content[newlineOffset + 1] = (byte)'z';
        content[newlineOffset + 2] = (byte)'\n';
        content[newlineOffset + 3] = (byte)'q';

        using var tempFile = new InputFile(content);
        using var reader = new Reader(tempFile.Info.FullName);
        var scanner = new LineScanner();
        var lines = new Lines();
        long longLineLength = newlineOffset - 1L;

        Assert.Equal(2, scanner.Scan(reader, lines, 2));
        AssertLines(lines, 2, longLineLength);

        Assert.Equal(2, scanner.Scan(reader, lines, 3));
        AssertLines(lines, 2, longLineLength, 2, 1);

        Assert.Equal(0, scanner.Scan(reader, lines, 1));
        AssertLines(lines, 2, longLineLength, 2, 1);
    }

    [Theory]
    [InlineData(LineScanner.ChunkSize)]
    [InlineData(2 * LineScanner.ChunkSize + 1)]
    public void Scans_unterminated_line_across_full_chunks(int length)
    {
        byte[] content = new byte[length];
        Array.Fill(content, (byte)'x');
        using var tempFile = new InputFile(content);
        using var reader = new Reader(tempFile.Info.FullName);
        var scanner = new LineScanner();
        var lines = new Lines();

        Assert.Equal(1, scanner.Scan(reader, lines, 1));
        AssertLines(lines, length);

        Assert.Equal(0, scanner.Scan(reader, lines, 1));
        AssertLines(lines, length);
    }
}
