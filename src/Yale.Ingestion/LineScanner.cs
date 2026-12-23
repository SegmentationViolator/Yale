namespace Yale.Ingestion;

public sealed class LineScanner
{
    internal const int ChunkSize = 4 * 1024 * 1024;

    private long _scanOffset = 0;
    private long _lineStartOffset = 0;

    public int Scan(Reader reader, Lines lines, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));

        int oldCount = lines.Count;

        while (_scanOffset < reader.FileLength && lines.Count - oldCount < count)
        {
            reader.Read(
                _scanOffset,
                ChunkSize,
                bytes =>
                {
                    while (!bytes.IsEmpty && lines.Count - oldCount < count)
                    {
                        int newlineOffset = bytes.IndexOf((byte)'\n');

                        if (newlineOffset < 0)
                        {
                            _scanOffset += bytes.Length;
                            break;
                        }

                        int consumed = newlineOffset + 1;
                        long lineEnd = _scanOffset + consumed;

                        lines.Add(new LineReference(
                            _lineStartOffset,
                            lineEnd - _lineStartOffset
                        ));

                        _scanOffset += consumed;
                        _lineStartOffset = _scanOffset;
                        bytes = bytes[consumed..];
                    }
                }
            );
        }

        if (lines.Count - oldCount < count &&
            _scanOffset == reader.FileLength &&
            _lineStartOffset < reader.FileLength)
        {
            lines.Add(new LineReference(
                _lineStartOffset,
                reader.FileLength - _lineStartOffset));

            _lineStartOffset = reader.FileLength;
        }

        return lines.Count - oldCount;
    }
}
