using System.Collections.Immutable;
using System.Text;
using PCRE;

namespace Yale.Parsing.Grok;

public sealed class GrokPattern
{
    private readonly PcreRegexUtf8 _pcreRegex;
    public ImmutableArray<(string, int)> IndexMap { get; }
    public ImmutableDictionary<string, GrokType> TypeMap { get; }

    public sealed class GrokMatcher : IDisposable
    {
        public GrokPattern Pattern { get; }
        public PcreMatchBuffer8Bit PcreMatchBuffer { get; }

        internal GrokMatcher(GrokPattern pattern)
        {
            Pattern = pattern;
            PcreMatchBuffer = pattern.MatchBuffer();
        }

        public MatchEnumerator Matches(ReadOnlySpan<byte> subject) =>
            new(this, subject);

        public void Dispose() => PcreMatchBuffer.Dispose();
    }

    public ref struct MatchEnumerator
    {
        private readonly GrokPattern _pattern;
        private PcreMatchBuffer8Bit.RefMatchEnumerator _enumerator;

        internal MatchEnumerator(
            GrokMatcher matcher,
            ReadOnlySpan<byte> subject
        )
        {
            _pattern = matcher.Pattern;
            _enumerator = matcher.PcreMatchBuffer
                .Matches(subject, 0, PcreMatchOptions.NoUtfCheck, null)
                .GetEnumerator();

            Current = default;
        }

        public GrokMatch Current { get; private set; }

        public readonly MatchEnumerator GetEnumerator() => this;

        public bool MoveNext()
        {
            while (_enumerator.MoveNext())
            {
                var match = _enumerator.Current;

                if (match.Index == match.EndIndex)
                    continue;

                var entry = ImmutableDictionary.CreateBuilder<string, GrokValue>();

                foreach (var (name, index) in _pattern.IndexMap)
                {
                    if (!match.TryGetGroup(index, out var group) || !group.Success)
                        continue;

                    GrokValue value;

                    if (_pattern.TypeMap.TryGetValue(name, out var type))
                        value = type.Parse(group.Value);
                    else
                        value = Encoding.UTF8.GetString(group.Value);

                    entry.Add(name, value);
                }

                Current = new GrokMatch(
                    entry.ToImmutable(),
                    match.Index,
                    match.Length
                );

                return true;
            }

            return false;
        }
    }

    private static ReadOnlySpan<char> ParseIdentifier(string pattern, scoped ref int offset)
    {
        if (offset >= pattern.Length)
            throw new GrokException($"expected an identifier at index {offset}");

        int start = offset;

        if (!char.IsLetter(pattern[offset]) && pattern[offset] != '_')
            throw new GrokException($"invalid identifier start character: '{pattern[offset]}'");

        do
            offset++;
        while (offset < pattern.Length && (char.IsLetterOrDigit(pattern[offset]) || pattern[offset] == '_'));

        return pattern.AsSpan()[start..offset];
    }

    public GrokPattern(string pattern)
    {
        int offset = 0;
        var pcrePattern = new StringBuilder(pattern.Length);
        var typeMap = new Dictionary<string, GrokType>();

        while (offset < pattern.Length)
        {
            if (offset + 1 >= pattern.Length || pattern[offset] != '%' || pattern[offset + 1] != '{')
            {
                pcrePattern.Append(pattern[offset++]);
                continue;
            }

            offset += 2;
            ReadOnlySpan<char> name = ParseIdentifier(pattern, ref offset);

            GrokNamedPatterns.NamedPattern namedPattern = GrokNamedPatterns.Get(name);
            var identifier = ReadOnlySpan<char>.Empty;

            if (offset < pattern.Length && pattern[offset] == ':')
            {
                offset++;
                identifier = ParseIdentifier(pattern, ref offset);

                if (offset < pattern.Length && pattern[offset] == ':')
                {
                    offset++;
                    ReadOnlySpan<char> type = ParseIdentifier(pattern, ref offset);

                    if (!typeMap.TryAdd(identifier.ToString(), GrokTypeExtensions.Get(type, name)))
                        throw new GrokException($"duplicate identifier: {identifier}");
                }
            }

            if (offset >= pattern.Length)
                throw new GrokException($"expected '}}' at index {offset}");

            if (pattern[offset] != '}')
                throw new GrokException($"expected '}}', found '{pattern[offset]}'");

            offset++;

            if (!identifier.IsEmpty)
                pcrePattern.Append("(?<")
                    .Append(identifier)
                    .Append('>')
                    .Append(namedPattern.Pattern)
                    .Append(')');
            else
                pcrePattern.Append("(?:")
                    .Append(namedPattern.Pattern)
                    .Append(')');

            foreach (var item in namedPattern.TypeMap)
            {
                try
                {
                    typeMap.Add(item.Identifier, item.Type);
                }
                catch (ArgumentException ex)
                {
                    throw new GrokException($"duplicate identifier: {item.Identifier}", ex);
                }
            }
        }

        try
        {
            _pcreRegex = new PcreRegexUtf8(
                pcrePattern.ToString(),
                PcreOptions.Compiled | PcreOptions.Ucp
            );
        }
        catch (PcrePatternException ex)
        {
            throw new GrokException("invalid regex pattern", ex);
        }

        PcrePatternInfo patternInfo = _pcreRegex.PatternInfo;
        IReadOnlyList<string> groupNames = patternInfo.GroupNames;
        var indexMap = new List<(string, int)>(groupNames.Count);

        foreach (var name in groupNames)
        {
            IReadOnlyList<int> indexes = patternInfo.GetGroupIndexesByName(name);

            if (indexes.Count > 1)
                throw new GrokException($"duplicate identifier: {name}");

            indexMap.Add((name, indexes[0]));
        }

        IndexMap = [.. indexMap];
        TypeMap = typeMap.ToImmutableDictionary();
    }

    public GrokMatcher CreateMatcher() =>
        new(this);

    private PcreMatchBuffer8Bit MatchBuffer() =>
        _pcreRegex.CreateMatchBuffer();
}
