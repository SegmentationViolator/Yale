using Unio;

namespace Yale.Parsing.Grok;

public readonly record struct PartialDateTime(
    byte Month,
    byte Day,
    TimeOnly Time
);

[GenerateUnio]
public partial class GrokValue : UnioBase<
    int,
    long,
    double,
    float,
    bool,
    string,
    DateOnly,
    TimeOnly,
    DateTime,
    DateTimeOffset,
    PartialDateTime
>;
