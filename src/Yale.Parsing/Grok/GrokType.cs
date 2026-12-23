using System.Globalization;
using System.Numerics;
using System.Text;

using PCRE;

namespace Yale.Parsing.Grok;

public enum GrokType
{
    Int,
    IntBase16,
    Long,
    LongBase16,

    Float,
    FloatBase16,
    Double,
    DoubleBase16,

    Boolean,

    DateUs,
    DateEu,

    DateTimeUs,
    DateTimeEu,
    DateTimeRfc822,
    DateTimeRfc2822,
    DateTimeOther,
    DateTimeEventLog,
    DateTimeHttp,
    DateTimeIso8601,
    DateTimeSyslog,

    Time
}

public static class GrokTypeExtensions
{
    private const string YearPart =
        @"(?<year>(?>[0-9]{2}){1,2})";

    private const string MonthPart =
        @"(?<month>0?[1-9]|1[0-2])";

    private const string MonthPart2 =
        @"(?<month>0[1-9]|1[0-2])";

    private const string MonthNamePart =
        @"(?<monthName>[A-Za-zäÄ]+)";

    private const string DayPart =
        @"(?<day>0[1-9]|[12][0-9]|3[01]|[1-9])";

    private const string WeekdayPart =
        @"(?<weekday>[A-Za-z]+)";

    private const string HourPart =
        @"(?<hour>2[0-3]|[01]?[0-9])";

    private const string MinutePart =
        @"(?<minute>[0-5][0-9])";

    private const string SecondPart =
        @"(?<second>[0-5]?[0-9]|60)(?:[:.,](?<fraction>[0-9]+))?";

    private const string TimePart =
        HourPart + ":" + MinutePart + ":" + SecondPart;

    private const string DateUsPart =
        MonthPart + "[/-]" + DayPart + "[/-]" + YearPart;

    private const string DateEuPart =
        DayPart + "[./-]" + MonthPart + "[./-]" + YearPart;

    private const string TimeZonePart =
        @"(?<zone>[APMCE][SD]T|UTC)";

    private const string IsoTimeZonePart =
        @"(?<zone>Z|(?<sign>[+-])(?<zoneHour>2[0-3]|[01]?[0-9]):?(?<zoneMinute>[0-5][0-9]))";

    private const string HttpTimeZonePart =
        @"(?<zone>(?<sign>[+-])(?<zoneHour>[0-9]{2})(?<zoneMinute>[0-9]{2}))";

    // Compiled temporal patterns

    private static readonly PcreRegexUtf8 DateUsRegex =
        CreateTemporalRegex(DateUsPart);

    private static readonly PcreRegexUtf8 DateEuRegex =
        CreateTemporalRegex(DateEuPart);

    private static readonly PcreRegexUtf8 DateTimeUsRegex =
        CreateTemporalRegex(DateUsPart + "[- ]" + TimePart);

    private static readonly PcreRegexUtf8 DateTimeEuRegex =
        CreateTemporalRegex(DateEuPart + "[- ]" + TimePart);

    private static readonly PcreRegexUtf8 DateTimeRfc822Regex =
        CreateTemporalRegex(
            WeekdayPart + " " +
            MonthNamePart + " " +
            DayPart + " " +
            YearPart + " " +
            TimePart + " " +
            TimeZonePart
        );

    private static readonly PcreRegexUtf8 DateTimeRfc2822Regex =
        CreateTemporalRegex(
            WeekdayPart + ", " +
            DayPart + " " +
            MonthNamePart + " " +
            YearPart + " " +
            TimePart + " " +
            IsoTimeZonePart
        );

    private static readonly PcreRegexUtf8 DateTimeOtherRegex =
        CreateTemporalRegex(
            WeekdayPart + " " +
            MonthNamePart + " " +
            DayPart + " " +
            TimePart + " " +
            TimeZonePart + " " +
            YearPart
        );

    private static readonly PcreRegexUtf8 DateTimeEventLogRegex =
        CreateTemporalRegex(
            YearPart +
            MonthPart2 +
            DayPart +
            HourPart +
            MinutePart +
            SecondPart
        );

    private static readonly PcreRegexUtf8 DateTimeHttpRegex =
        CreateTemporalRegex(
            DayPart + "/" +
            MonthNamePart + "/" +
            YearPart + ":" +
            TimePart + " " +
            HttpTimeZonePart
        );

    private static readonly PcreRegexUtf8 DateTimeIso8601Regex =
        CreateTemporalRegex(
            YearPart + "-" +
            MonthPart + "-" +
            DayPart + "[T ]" +
            HourPart + ":?" +
            MinutePart +
            "(?::?" + SecondPart + ")?" +
            "(?:" + IsoTimeZonePart + ")?"
        );

    private static readonly PcreRegexUtf8 DateTimeSyslogRegex =
        CreateTemporalRegex(
            MonthNamePart + " +" +
            DayPart + " " +
            TimePart
        );

    private static readonly PcreRegexUtf8 TimeRegex =
        CreateTemporalRegex(TimePart);

    public static GrokType Get(ReadOnlySpan<char> type, ReadOnlySpan<char> name) => type switch
    {
        "int" => name switch
        {
            "INT" or
            "POSINT" or
            "NONNEGINT" or
            "MONTHNUM" or
            "MONTHNUM2" or
            "MONTHDAY" or
            "YEAR" or
            "HOUR" or
            "MINUTE" => GrokType.Int,
            "BASE16NUM" => GrokType.IntBase16,
            _ => throw new GrokException($"unsupported Grok type 'int' for pattern '{name}'")
        },
        "long" => name switch
        {
            "INT" or
            "POSINT" or
            "NONNEGINT" or
            "MONTHNUM" or
            "MONTHNUM2" or
            "MONTHDAY" or
            "YEAR" or
            "HOUR" or
            "MINUTE" => GrokType.Long,
            "BASE16NUM" => GrokType.LongBase16,
            _ => throw new GrokException($"unsupported Grok type 'long' for pattern '{name}'")
        },
        "float" => name switch
        {
            "BASE10NUM" or
            "NUMBER" => GrokType.Float,
            "BASE16FLOAT" => GrokType.FloatBase16,
            _ => throw new GrokException($"unsupported Grok type 'float' for pattern '{name}'")
        },
        "double" => name switch
        {
            "BASE10NUM" or
            "NUMBER" => GrokType.Double,
            "BASE16FLOAT" => GrokType.DoubleBase16,
            _ => throw new GrokException($"unsupported Grok type 'double' for pattern '{name}'")
        },
        "boolean" => name switch
        {
            "BOOLEAN" => GrokType.Boolean,
            _ => throw new GrokException($"unsupported Grok type 'boolean' for pattern '{name}'")
        },
        "date" => name switch
        {
            "DATE_US" => GrokType.DateUs,
            "DATE_EU" => GrokType.DateEu,
            _ => throw new GrokException($"unsupported Grok type 'date' for pattern '{name}'")
        },
        "datetime" => name switch
        {
            "DATESTAMP_US" => GrokType.DateTimeUs,
            "DATESTAMP_EU" => GrokType.DateTimeEu,
            "DATESTAMP_RFC822" => GrokType.DateTimeRfc822,
            "DATESTAMP_RFC2822" => GrokType.DateTimeRfc2822,
            "DATESTAMP_OTHER" => GrokType.DateTimeOther,
            "DATESTAMP_EVENTLOG" => GrokType.DateTimeEventLog,
            "HTTPDATE" => GrokType.DateTimeHttp,
            "TIMESTAMP_ISO8601" => GrokType.DateTimeIso8601,
            "SYSLOGTIMESTAMP" => GrokType.DateTimeSyslog,
            _ => throw new GrokException($"unsupported Grok type 'datetime' for pattern '{name}'")
        },
        "time" => name switch
        {
            "TIME" => GrokType.Time,
            _ => throw new GrokException($"unsupported Grok type 'time' for pattern '{name}'")
        },
        _ => throw new GrokException($"unknown Grok type: {type}")
    };

    public static GrokValue Parse(this GrokType type, ReadOnlySpan<byte> subject) => type switch
    {
        GrokType.Int => ParseInt(subject),
        GrokType.IntBase16 => checked((int)ParseLongBase16(subject)),
        GrokType.Long => ParseLong(subject),
        GrokType.LongBase16 => ParseLongBase16(subject),

        GrokType.Float => ParseFloat(subject),
        GrokType.FloatBase16 => ParseFloatBase16(subject),
        GrokType.Double => ParseDouble(subject),
        GrokType.DoubleBase16 => ParseDoubleBase16(subject),

        GrokType.Boolean => ParseBool(subject),

        GrokType.DateUs => ParseDateUs(subject),
        GrokType.DateEu => ParseDateEu(subject),

        GrokType.DateTimeUs => ParseDateTimeUs(subject),
        GrokType.DateTimeEu => ParseDateTimeEu(subject),
        GrokType.DateTimeRfc822 => ParseDateTimeRfc822(subject),
        GrokType.DateTimeRfc2822 => ParseDateTimeRfc2822(subject),
        GrokType.DateTimeOther => ParseDateTimeOther(subject),
        GrokType.DateTimeEventLog => ParseDateTimeEventLog(subject),
        GrokType.DateTimeHttp => ParseDateTimeHttp(subject),
        GrokType.DateTimeIso8601 => ParseDateTimeIso8601(subject),
        GrokType.DateTimeSyslog => ParseDateTimeSyslog(subject),

        GrokType.Time => ParseTime(subject),

        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static int ParseInt(ReadOnlySpan<byte> subject) =>
        int.Parse(
            subject,
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture
        );

    private static long ParseLong(ReadOnlySpan<byte> subject) =>
        long.Parse(
            subject,
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture
        );

    private static long ParseLongBase16(ReadOnlySpan<byte> subject)
    {
        subject = StripBase16Prefix(subject, out bool negative);

        ulong magnitude = ulong.Parse(
            subject,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture
        );

        if (!negative)
            return checked((long)magnitude);

        if (magnitude == (1UL << 63))
            return long.MinValue;

        return -checked((long)magnitude);
    }

    private static ReadOnlySpan<byte> StripBase16Prefix(
        ReadOnlySpan<byte> subject,
        out bool negative
    )
    {
        negative = subject[0] == (byte)'-';

        if (subject[0] is (byte)'+' or (byte)'-')
            subject = subject[1..];

        if (subject.StartsWith("0x"u8))
            subject = subject[2..];

        return subject;
    }

    private static float ParseFloat(ReadOnlySpan<byte> subject)
    {
        float value = float.Parse(
            subject,
            NumberStyles.Float,
            CultureInfo.InvariantCulture
        );

        if (!float.IsFinite(value))
            throw new OverflowException("Expected a finite float.");

        return value;
    }

    private static float ParseFloatBase16(ReadOnlySpan<byte> subject) =>
        (float)ParseBase16FloatingPoint(subject, 24, -126, 127);

    private static double ParseDouble(ReadOnlySpan<byte> subject)
    {
        double value = double.Parse(
            subject,
            NumberStyles.Float,
            CultureInfo.InvariantCulture
        );

        if (!double.IsFinite(value))
            throw new OverflowException("Expected a finite double.");

        return value;
    }

    private static double ParseDoubleBase16(ReadOnlySpan<byte> subject) =>
        ParseBase16FloatingPoint(subject, 53, -1022, 1023);

    private static double ParseBase16FloatingPoint(
        ReadOnlySpan<byte> subject,
        int precision,
        int minExponent,
        int maxExponent
    )
    {
        subject = StripBase16Prefix(subject, out bool negative);

        BigInteger magnitude = BigInteger.Zero;

        bool fractional = false;
        bool hasDigits = false;
        long fractionalBits = 0;

        foreach (byte digit in subject)
        {
            if (digit == (byte)'.')
            {
                if (fractional)
                    throw new FormatException("Multiple radix points.");

                fractional = true;
                continue;
            }

            magnitude = (magnitude << 4) | HexDigit(digit);
            hasDigits = true;

            if (fractional)
                fractionalBits += 4;
        }

        if (!hasDigits)
            throw new FormatException("Missing hexadecimal digits.");

        if (magnitude.IsZero)
            return negative ? -0.0 : 0.0;

        long exponent = magnitude.GetBitLength() - 1 - fractionalBits;

        if (exponent > maxExponent)
            throw new OverflowException();

        long quantum = Math.Max(
            exponent - precision + 1,
            minExponent - precision + 1
        );

        long shift = fractionalBits + quantum;

        BigInteger rounded;

        if (shift <= 0)
        {
            rounded = magnitude << checked((int)-shift);
        }
        else if (shift > magnitude.GetBitLength())
        {
            rounded = BigInteger.Zero;
        }
        else
        {
            int bits = checked((int)shift);

            rounded = magnitude >> bits;

            BigInteger remainder = magnitude - (rounded << bits);
            BigInteger halfway = BigInteger.One << (bits - 1);

            if (remainder > halfway ||
                (remainder == halfway && !rounded.IsEven))
            {
                rounded++;
            }
        }

        if (rounded.GetBitLength() - 1 + quantum > maxExponent)
            throw new OverflowException();

        double value = Math.ScaleB(
            (double)rounded,
            checked((int)quantum)
        );

        return negative ? -value : value;
    }

    private static int HexDigit(byte digit) => digit switch
    {
        >= (byte)'0' and <= (byte)'9' => digit - '0',
        >= (byte)'a' and <= (byte)'f' => digit - 'a' + 10,
        >= (byte)'A' and <= (byte)'F' => digit - 'A' + 10,
        _ => throw new FormatException("Invalid hexadecimal digit.")
    };

    private static bool ParseBool(ReadOnlySpan<byte> subject)
    {
        if (Ascii.EqualsIgnoreCase(subject, "true"u8))
        {
            return true;
        }

        if (Ascii.EqualsIgnoreCase(subject, "false"u8))
        {
            return false;
        }

        throw new FormatException($"invalid bool value: '{Encoding.UTF8.GetString(subject)}'");
    }

    private static DateOnly ParseDateUs(ReadOnlySpan<byte> subject) =>
        ReadDate(MatchTemporal(DateUsRegex, subject));

    private static DateOnly ParseDateEu(ReadOnlySpan<byte> subject) =>
        ReadDate(MatchTemporal(DateEuRegex, subject));

    private static DateTime ParseDateTimeUs(ReadOnlySpan<byte> subject) =>
        ReadDateTime(MatchTemporal(DateTimeUsRegex, subject));

    private static DateTime ParseDateTimeEu(ReadOnlySpan<byte> subject) =>
        ReadDateTime(MatchTemporal(DateTimeEuRegex, subject));

    private static DateTimeOffset ParseDateTimeRfc822(
        ReadOnlySpan<byte> subject
    ) =>
        ReadDateTimeOffset(MatchTemporal(DateTimeRfc822Regex, subject));

    private static DateTimeOffset ParseDateTimeRfc2822(
        ReadOnlySpan<byte> subject
    ) =>
        ReadDateTimeOffset(MatchTemporal(DateTimeRfc2822Regex, subject));

    private static DateTimeOffset ParseDateTimeOther(
        ReadOnlySpan<byte> subject
    ) =>
        ReadDateTimeOffset(MatchTemporal(DateTimeOtherRegex, subject));

    private static DateTime ParseDateTimeEventLog(
        ReadOnlySpan<byte> subject
    ) =>
        ReadDateTime(MatchTemporal(DateTimeEventLogRegex, subject));

    private static DateTimeOffset ParseDateTimeHttp(
        ReadOnlySpan<byte> subject
    ) =>
        ReadDateTimeOffset(MatchTemporal(DateTimeHttpRegex, subject));

    private static GrokValue ParseDateTimeIso8601(
        ReadOnlySpan<byte> subject
    )
    {
        var match = MatchTemporal(DateTimeIso8601Regex, subject);

        if (match.Groups["zone"].Success)
            return ReadDateTimeOffset(match);

        return ReadDateTime(match);
    }

    private static PartialDateTime ParseDateTimeSyslog(
        ReadOnlySpan<byte> subject
    )
    {
        var match = MatchTemporal(DateTimeSyslogRegex, subject);

        int month = ReadMonth(match);
        int day = ReadComponent(match, "day");

        if (day < 1 || day > DateTime.DaysInMonth(2000, month))
            throw new FormatException("Invalid calendar date.");

        return new PartialDateTime(
            (byte)month,
            (byte)day,
            ReadTime(match)
        );
    }

    private static TimeOnly ParseTime(ReadOnlySpan<byte> subject) =>
        ReadTime(MatchTemporal(TimeRegex, subject));

    private static PcreRegexUtf8 CreateTemporalRegex(string pattern) =>
        new(
            @"\A(?:" + pattern + @")\z",
            PcreOptions.Compiled
        );

    private static PcreRefMatch8Bit MatchTemporal(
        PcreRegexUtf8 regex,
        ReadOnlySpan<byte> subject
    )
    {
        var match = regex.Match(subject);

        if (!match.Success)
            throw new FormatException("Invalid temporal value.");

        return match;
    }

    private static int ReadComponent(PcreRefMatch8Bit match, string name) =>
        int.Parse(
            match[name].Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture
        );

    private static DateOnly ReadDate(PcreRefMatch8Bit match)
    {
        if (match.Groups["year"].Length != 4)
            throw new FormatException("Ambiguous two-digit year.");

        int year = ReadComponent(match, "year");
        int month = ReadMonth(match);
        int day = ReadComponent(match, "day");

        try
        {
            return new DateOnly(year, month, day);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new FormatException("Invalid calendar date.", exception);
        }
    }

    private static int ReadMonth(PcreRefMatch8Bit match) =>
        match.Groups["monthName"].Success
            ? ParseMonthName(match.Groups["monthName"].Value)
            : ReadComponent(match, "month");

    private static int ParseMonthName(ReadOnlySpan<byte> subject)
    {
        Span<char> buffer = stackalloc char[9];
        Span<char> month = buffer[..Encoding.UTF8.GetChars(subject, buffer)];

        month[0] = char.ToLowerInvariant(month[0]);

        return month switch
        {
            "jan" or "january" or "januar" => 1,

            "feb" or "february" or "februar" => 2,

            "mr" or "mrch" or "mrz" or
            "mar" or "march" or "marz" or
            "mär" or "märch" or "märz" => 3,

            "apr" or "april" => 4,

            "may" or "mai" => 5,

            "jun" or "june" or "juni" => 6,

            "jul" or "july" or "juli" => 7,

            "aug" or "august" => 8,

            "sep" or "september" => 9,

            "ot" or "otober" or
            "oct" or "october" or
            "okt" or "oktober" => 10,

            "nov" or "november" => 11,

            "dec" or "december" or
            "dez" or "dezember" => 12,

            _ => throw new FormatException("Invalid month name.")
        };
    }

    private static TimeOnly ReadTime(PcreRefMatch8Bit match)
    {
        int hour = ReadComponent(match, "hour");
        int minute = ReadComponent(match, "minute");

        int second = match.Groups["second"].Success
            ? ReadComponent(match, "second")
            : 0;

        if (second == 60)
            throw new FormatException("Leap seconds are unsupported.");

        long fraction = ParseFraction(
            match.Groups["fraction"].Value
        );

        long ticks =
            hour * TimeSpan.TicksPerHour +
            minute * TimeSpan.TicksPerMinute +
            second * TimeSpan.TicksPerSecond +
            fraction;

        return new TimeOnly(ticks);
    }

    private static long ParseFraction(ReadOnlySpan<byte> subject)
    {
        long ticks = 0;

        for (int i = 0; i < subject.Length; i++)
        {
            int digit = subject[i] - '0';

            if (i < 7)
                ticks = ticks * 10 + digit;
            else if (digit != 0)
                throw new FormatException(
                    "Fractional second exceeds supported precision."
                );
        }

        for (int i = subject.Length; i < 7; i++)
            ticks *= 10;

        return ticks;
    }

    private static DateTime ReadDateTime(PcreRefMatch8Bit match)
    {
        var date = ReadDate(match);
        var time = ReadTime(match);

        var weekday = match.Groups["weekday"];

        if (weekday.Success &&
            ParseWeekday(weekday.Value) != date.DayOfWeek)
        {
            throw new FormatException("Incorrect weekday.");
        }

        return date.ToDateTime(time, DateTimeKind.Unspecified);
    }

    private static DayOfWeek ParseWeekday(ReadOnlySpan<byte> subject) =>
        subject[..3] switch
        {
            var day when day.SequenceEqual("Mon"u8) => DayOfWeek.Monday,
            var day when day.SequenceEqual("Tue"u8) => DayOfWeek.Tuesday,
            var day when day.SequenceEqual("Wed"u8) => DayOfWeek.Wednesday,
            var day when day.SequenceEqual("Thu"u8) => DayOfWeek.Thursday,
            var day when day.SequenceEqual("Fri"u8) => DayOfWeek.Friday,
            var day when day.SequenceEqual("Sat"u8) => DayOfWeek.Saturday,
            var day when day.SequenceEqual("Sun"u8) => DayOfWeek.Sunday,
            _ => throw new FormatException("Invalid weekday.")
        };

    private static DateTimeOffset ReadDateTimeOffset(PcreRefMatch8Bit match)
    {
        try
        {
            return new DateTimeOffset(
                ReadDateTime(match),
                ReadTimeZone(match)
            );
        }
        catch (ArgumentException exception)
        {
            throw new FormatException("Invalid datetime offset.", exception);
        }
    }

    private static TimeSpan ReadTimeZone(PcreRefMatch8Bit match)
    {
        ReadOnlySpan<byte> zone = match.Groups["zone"].Value;

        if (zone[0] is (byte)'+' or (byte)'-')
        {
            int hours = ReadComponent(match, "zoneHour");
            int minutes = ReadComponent(match, "zoneMinute");

            if (minutes > 59 ||
                hours > 14 ||
                (hours == 14 && minutes != 0))
            {
                throw new FormatException("Invalid UTC offset.");
            }

            var offset = new TimeSpan(hours, minutes, 0);

            return zone[0] == (byte)'-' ? -offset : offset;
        }

        if (zone[0] is (byte)'Z' or (byte)'U')
            return TimeSpan.Zero;

        int standardHours = zone[0] switch
        {
            (byte)'A' => -4,
            (byte)'E' => -5,
            (byte)'C' => -6,
            (byte)'M' => -7,
            (byte)'P' => -8,
            _ => throw new FormatException("Unknown timezone.")
        };

        if (zone[1] == (byte)'D')
            standardHours++;

        return TimeSpan.FromHours(standardHours);
    }
}
