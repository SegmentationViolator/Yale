using System.Buffers;
using System.Text;

using Yale.Ingestion;

namespace Yale.Parsing;

using Grok;

public sealed class LogParser(string pattern)
{
    internal const int ChunkSize = 4 * 1024 * 1024;

    public GrokPattern Pattern { get; } = new GrokPattern(pattern);
    private long _offset = 0;

    private static ReadOnlySpan<byte> TrimInvalidUtf8Tail(ReadOnlySpan<byte> input)
    {
        while (!input.IsEmpty)
        {
            OperationStatus status =
                Rune.DecodeLastFromUtf8(input, out _, out int bytesConsumed);

            if (status == OperationStatus.Done)
                break;

            input = input[..^bytesConsumed];
        }

        return input;
    }

    public List<LogEntry> Parse(Reader reader)
    {
        if (_offset == reader.FileLength)
            return [];

        List<LogEntry> entries = [];
        int length = ChunkSize;
        bool eof;

        var matcher = Pattern.CreateMatcher();

        do
        {
            int bytesRead = 0;
            entries.Clear();

            reader.Read(
                _offset,
                length,
                bytes =>
                {
                    bytesRead = bytes.Length;

                    foreach (var match in matcher.Matches(TrimInvalidUtf8Tail(bytes)))
                    {
                        entries.Add(new LogEntry(match.Fields, _offset + match.Offset, match.Length));
                    }
                }
            );

            eof = _offset + bytesRead == reader.FileLength;

            if (eof || entries.Count > 1)
                break;

            length = checked(length * 2);
        }
        while (true);

        matcher.Dispose();

        if (eof)
        {
            _offset = reader.FileLength;
        }
        else
        {
            entries.RemoveAt(entries.Count - 1);
            _offset = entries[^1].Offset + entries[^1].Length;
        }

        return entries;
    }
}
