using System.Collections.Immutable;

namespace Yale.Parsing.Grok;

public readonly struct GrokMatch(
    ImmutableDictionary<string, GrokValue> fields,
    int offset,
    int length
)
{
    public ImmutableDictionary<string, GrokValue> Fields { get; } = fields;
    public int Offset { get; } = offset;
    public int Length { get; } = length;
}
