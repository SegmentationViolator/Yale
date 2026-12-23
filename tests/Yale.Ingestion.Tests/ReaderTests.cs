using System.Text;

namespace Yale.Ingestion.Tests;

public class ReaderTests
{
    private static byte[] Read(Reader reader, long offset, int length)
    {
        byte[]? result = null;
        int calls = 0;

        reader.Read(offset, length, bytes =>
        {
            calls++;
            result = bytes.ToArray();
        });

        Assert.Equal(1, calls);
        Assert.NotNull(result);

        return result;
    }

    [Theory]
    [InlineData(0, 1, "a")]
    [InlineData(0, 2, "ab")]
    [InlineData(2, 2, "cd")]
    [InlineData(0, 6, "abcdef")]
    [InlineData(4, 2, "ef")]
    [InlineData(5, 1, "f")]
    [InlineData(4, 20, "ef")]
    [InlineData(0, 20, "abcdef")]
    public void Reads_requested_range_and_clamps_at_end(long offset, int length, string expected)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Equal(Encoding.UTF8.GetBytes(expected), Read(reader, offset, length));
    }

    [Theory]
    [InlineData(6, 1)]
    [InlineData(6, 20)]
    public void Returns_empty_when_offset_is_at_end(long offset, int length)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Empty(Read(reader, offset, length));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    public void Returns_empty_when_length_is_zero(long offset)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Empty(Read(reader, offset, 0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void Returns_empty_when_file_is_empty(int length)
    {
        using var tempFile = new InputFile(""u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Empty(Read(reader, 0, length));
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(long.MinValue, 1)]
    [InlineData(7, 1)]
    [InlineData(long.MaxValue, 1)]
    [InlineData(-1, 0)]
    [InlineData(7, 0)]
    public void Rejects_offsets_outside_file_bounds(long offset, int length)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);

        Assert.Throws<ArgumentOutOfRangeException>(
            nameof(offset),
            () => reader.Read(offset, length, _ => Assert.Fail("Callback invoked for invalid read."))
        );
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(0, int.MinValue)]
    [InlineData(6, -1)]
    public void Throws_when_length_is_negative(long offset, int length)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Throws<ArgumentOutOfRangeException>(
            nameof(length),
            () => reader.Read(offset, length, _ => Assert.Fail("Callback invoked for invalid read."))
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Rejects_positive_offset_in_empty_file(int length)
    {
        using var tempFile = new InputFile(""u8);
        using var reader = new Reader(tempFile.Info.FullName);

        Assert.Throws<ArgumentOutOfRangeException>(
            "offset",
            () => reader.Read(1, length, _ => Assert.Fail("Callback invoked for invalid read."))
        );
    }

    [Theory]
    [InlineData(0, "abcdef")]
    [InlineData(1, "bcdef")]
    [InlineData(5, "f")]
    [InlineData(6, "")]
    public void Clamps_large_requested_length(long offset, string expected)
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Equal(Encoding.UTF8.GetBytes(expected), Read(reader, offset, int.MaxValue));
    }

    [Fact]
    public void Interprets_offsets_and_lengths_as_bytes()
    {
        using var tempFile = new InputFile("Aé€B"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        byte[] expected = [0xA9, 0xE2, 0x82];
        Assert.Equal(expected, Read(reader, 2, 3));
    }

    [Fact]
    public void Supports_independent_reads()
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);

        Assert.Equal("cde"u8.ToArray(), Read(reader, 2, 3));
        Assert.Equal("abc"u8.ToArray(), Read(reader, 0, 3));
        Assert.Equal("cde"u8.ToArray(), Read(reader, 2, 3));
        Assert.Empty(Read(reader, 6, 1));
        Assert.Equal("bc"u8.ToArray(), Read(reader, 1, 2));
    }

    [Fact]
    public void Supports_reads_after_invalid_arguments()
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.Read(-1, 2, _ => Assert.Fail("Callback invoked for invalid read.")));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.Read(0, -1, _ => Assert.Fail("Callback invoked for invalid read.")));
        Assert.Equal("cd"u8.ToArray(), Read(reader, 2, 2));
    }

    [Fact]
    public void Propagates_callback_exception_and_remains_usable()
    {
        using var tempFile = new InputFile("abcdef"u8);
        using var reader = new Reader(tempFile.Info.FullName);

        var expected = new InvalidOperationException();

        var actual = Assert.Throws<InvalidOperationException>(
            () => reader.Read(0, 2, _ => throw expected)
        );

        Assert.Same(expected, actual);
        Assert.Equal("ab"u8.ToArray(), Read(reader, 0, 2));
    }

    [Fact]
    public void Throws_when_reading_after_disposal()
    {
        using var tempFile = new InputFile("abcdef"u8);
        var reader = new Reader(tempFile.Info.FullName);
        reader.Dispose();
        Assert.Throws<ObjectDisposedException>(() => reader.Read(0, 2, _ => Assert.Fail("Callback invoked for invalid read.")));
    }

    [Fact]
    public void Dispose_is_idempotent()
    {
        using var tempFile = new InputFile("abcdef"u8);
        var reader = new Reader(tempFile.Info.FullName);

        reader.Dispose();
        reader.Dispose();
    }
}
