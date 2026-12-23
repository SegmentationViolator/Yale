using System.Collections.Immutable;

namespace Yale.Parsing;

using Grok;

public readonly struct LogEntry(
    ImmutableDictionary<string, GrokValue> fields,
    long offset,
    long length
)
{
    public ImmutableDictionary<string, GrokValue> Fields { get; } = fields;
    public long Offset { get; } = offset;
    public long Length { get; } = length;
}
