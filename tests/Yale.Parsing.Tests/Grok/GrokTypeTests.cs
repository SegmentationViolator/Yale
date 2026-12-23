using System;
using System.Text;

using Xunit;

using Yale.Parsing.Grok;

namespace Yale.Parsing.Tests.Grok;

public sealed class GrokTypeTests
{
    private static T Parse<T>(GrokType type, string input) =>
        Assert.IsType<T>(type.Parse(Encoding.UTF8.GetBytes(input)).Value);

    [Theory]
    [InlineData("int", "INT", GrokType.Int)]
    [InlineData("int", "BASE16NUM", GrokType.IntBase16)]
    [InlineData("long", "INT", GrokType.Long)]
    [InlineData("long", "BASE16NUM", GrokType.LongBase16)]
    [InlineData("float", "NUMBER", GrokType.Float)]
    [InlineData("float", "BASE16FLOAT", GrokType.FloatBase16)]
    [InlineData("double", "NUMBER", GrokType.Double)]
    [InlineData("double", "BASE16FLOAT", GrokType.DoubleBase16)]
    [InlineData("boolean", "BOOLEAN", GrokType.Boolean)]
    [InlineData("date", "DATE_US", GrokType.DateUs)]
    [InlineData("date", "DATE_EU", GrokType.DateEu)]
    [InlineData("datetime", "DATESTAMP_US", GrokType.DateTimeUs)]
    [InlineData("datetime", "DATESTAMP_EU", GrokType.DateTimeEu)]
    [InlineData("datetime", "DATESTAMP_RFC822", GrokType.DateTimeRfc822)]
    [InlineData("datetime", "DATESTAMP_RFC2822", GrokType.DateTimeRfc2822)]
    [InlineData("datetime", "DATESTAMP_OTHER", GrokType.DateTimeOther)]
    [InlineData("datetime", "DATESTAMP_EVENTLOG", GrokType.DateTimeEventLog)]
    [InlineData("datetime", "HTTPDATE", GrokType.DateTimeHttp)]
    [InlineData("datetime", "TIMESTAMP_ISO8601", GrokType.DateTimeIso8601)]
    [InlineData("datetime", "SYSLOGTIMESTAMP", GrokType.DateTimeSyslog)]
    [InlineData("time", "TIME", GrokType.Time)]
    public void Resolves_the_requested_type_and_pattern(
        string type, string pattern, GrokType expected)
    {
        Assert.Equal(expected, GrokTypeExtensions.Get(type, pattern));
    }

    [Theory]
    [InlineData("decimal", "NUMBER")]
    [InlineData("int", "BASE16FLOAT")]
    [InlineData("boolean", "WORD")]
    [InlineData("date", "DATE")]
    [InlineData("datetime", "DATESTAMP")]
    public void Rejects_unknown_types_and_incompatible_patterns(string type, string pattern)
    {
        Assert.Throws<GrokException>(() => GrokTypeExtensions.Get(type, pattern));
    }

    [Fact]
    public void Rejects_an_undefined_enum_value()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "type", () => { ((GrokType)(-1)).Parse("1"u8); });
    }

    [Theory]
    [InlineData(GrokType.Int, "+10", 10)]
    [InlineData(GrokType.IntBase16, "10", 16)]
    [InlineData(GrokType.IntBase16, "-0x80000000", int.MinValue)]
    [InlineData(GrokType.Long, "2147483648", 2147483648L)]
    [InlineData(GrokType.LongBase16, "+0x7fffffffffffffff", long.MaxValue)]
    [InlineData(GrokType.LongBase16, "-8000000000000000", long.MinValue)]
    [InlineData(GrokType.Float, "-.25", -0.25f)]
    [InlineData(GrokType.Double, "16777217.5", 16777217.5d)]
    [InlineData(GrokType.FloatBase16, "0xA.f", 10.9375f)]
    [InlineData(GrokType.DoubleBase16, "-0x1.8", -1.5d)]
    [InlineData(GrokType.Boolean, "TrUe", true)]
    [InlineData(GrokType.Boolean, "FALSE", false)]
    public void Preserves_the_requested_scalar_type_and_value(
        GrokType type, string input, object expected)
    {
        object actual = type.Parse(Encoding.UTF8.GetBytes(input)).Value;
        Assert.Equal(expected.GetType(), actual.GetType());
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(GrokType.Int, "2147483648")]
    [InlineData(GrokType.Long, "-9223372036854775809")]
    [InlineData(GrokType.IntBase16, "80000000")]
    [InlineData(GrokType.LongBase16, "8000000000000000")]
    [InlineData(GrokType.LongBase16, "-8000000000000001")]
    public void Rejects_integer_overflow(GrokType type, string input)
    {
        Assert.Throws<OverflowException>(() => type.Parse(Encoding.UTF8.GetBytes(input)));
    }

    [Theory]
    [InlineData(GrokType.Float, 39)]
    [InlineData(GrokType.Double, 309)]
    [InlineData(GrokType.FloatBase16, 32)]
    [InlineData(GrokType.DoubleBase16, 256)]
    public void Rejects_floating_point_overflow(GrokType type, int zeros)
    {
        byte[] input = Encoding.ASCII.GetBytes("1" + new string('0', zeros));
        Assert.Throws<OverflowException>(() => type.Parse(input));
    }

    // At 1.0f the spacing is 2^-23. The first and third values are exact ties.
    [Theory]
    [InlineData("1.000001", 0x3F800000)]
    [InlineData("1.0000010000000001", 0x3F800001)]
    [InlineData("1.000003", 0x3F800002)]
    [InlineData("-0.0", int.MinValue)]
    public void Rounds_hex_to_binary32_once_and_preserves_signed_zero(string input, int bits)
    {
        float actual = Parse<float>(GrokType.FloatBase16, input);
        Assert.Equal(bits, BitConverter.SingleToInt32Bits(actual));
    }

    [Fact]
    public void Includes_the_fraction_before_rounding_a_large_hex_integer()
    {
        // 2^53 + 1.5 rounds up. Rounding the integer part first would lose the low bit.
        double actual = Parse<double>(GrokType.DoubleBase16, "20000000000001.8");
        Assert.Equal(9007199254740994d, actual);
    }

    [Theory]
    [InlineData("2", 0L)]
    [InlineData("3", 1L)]
    [InlineData("4", 1L)]
    public void Rounds_at_the_smallest_binary64_subnormal(string lastDigit, long bits)
    {
        // The 269th hexadecimal fractional position has weight 2^-1076.
        string input = "0." + new string('0', 268) + lastDigit;
        double actual = Parse<double>(GrokType.DoubleBase16, input);
        Assert.Equal(bits, BitConverter.DoubleToInt64Bits(actual));
    }

    [Theory]
    [InlineData(GrokType.DateUs, 3, 4)]
    [InlineData(GrokType.DateEu, 4, 3)]
    public void Uses_the_selected_date_order_for_ambiguous_input(GrokType type, int month, int day)
    {
        Assert.Equal(new DateOnly(2024, month, day), Parse<DateOnly>(type, "03/04/2024"));
    }

    [Theory]
    [InlineData(GrokType.DateTimeUs, "2/29/2024 07:08:09")]
    [InlineData(GrokType.DateTimeEu, "29.2.2024-7:08:9")]
    [InlineData(GrokType.DateTimeEventLog, "20240229070809")]
    [InlineData(GrokType.DateTimeIso8601, "2024-02-29T07:08:09")]
    public void Keeps_unzoned_wall_time_unspecified(GrokType type, string input)
    {
        var actual = Parse<DateTime>(type, input);

        Assert.Equal(new DateTime(2024, 2, 29, 7, 8, 9), actual);
        Assert.Equal(DateTimeKind.Unspecified, actual.Kind);
    }

    [Theory]
    [InlineData(GrokType.DateTimeRfc822, "Thu Feb 29 2024 07:08:09 PST", -480)]
    [InlineData(GrokType.DateTimeOther, "Thursday February 29 07:08:09 PDT 2024", -420)]
    [InlineData(GrokType.DateTimeRfc2822, "Thu, 29 Feb 2024 07:08:09 +05:30", 330)]
    [InlineData(GrokType.DateTimeHttp, "29/Feb/2024:07:08:09 -0330", -210)]
    [InlineData(GrokType.DateTimeIso8601, "2024-02-29T07:08:09Z", 0)]
    [InlineData(GrokType.DateTimeIso8601, "2024-02-29T070809+1400", 840)]
    public void Preserves_both_wall_time_and_offset(GrokType type, string input, int offsetMinutes)
    {
        var actual = Parse<DateTimeOffset>(type, input);

        Assert.Equal(new DateTime(2024, 2, 29, 7, 8, 9), actual.DateTime);
        Assert.Equal(TimeSpan.FromMinutes(offsetMinutes), actual.Offset);
    }

    [Fact]
    public void Iso_timestamp_without_seconds_defaults_to_the_start_of_the_minute()
    {
        var actual = Parse<DateTimeOffset>(GrokType.DateTimeIso8601, "2024-02-29T07:08Z");
        Assert.Equal(new DateTimeOffset(2024, 2, 29, 7, 8, 0, TimeSpan.Zero), actual);
    }

    [Theory]
    [InlineData("Feb 29 07:08:09", 2, 29)]
    [InlineData("März  5 07:08:09", 3, 5)]
    public void Syslog_preserves_a_yearless_calendar_date(string input, byte month, byte day)
    {
        var actual = Parse<PartialDateTime>(GrokType.DateTimeSyslog, input);
        Assert.Equal(new PartialDateTime(month, day, new TimeOnly(7, 8, 9)), actual);
    }

    [Theory]
    [InlineData("0:00:0.1", 1000000L)]
    [InlineData("00:00:00,0000001", 1L)]
    [InlineData("00:00:00:123456700", 1234567L)]
    [InlineData("23:59:59.9999999", TimeSpan.TicksPerDay - 1)]
    public void Scales_fractional_seconds_to_ticks(string input, long ticks)
    {
        Assert.Equal(ticks, Parse<TimeOnly>(GrokType.Time, input).Ticks);
    }

    [Theory]
    [InlineData(GrokType.DateEu, "29/02/2023")]
    [InlineData(GrokType.DateUs, "02/29/24")]
    [InlineData(GrokType.DateTimeSyslog, "Feb 30 12:00:00")]
    [InlineData(GrokType.DateTimeRfc822, "Fri Feb 29 2024 07:08:09 UTC")]
    [InlineData(GrokType.DateTimeIso8601, "2024-02-29T07:08:09+14:01")]
    [InlineData(GrokType.DateTimeHttp, "29/Feb/2024:07:08:09 +0060")]
    [InlineData(GrokType.Time, "23:59:60")]
    [InlineData(GrokType.Time, "00:00:00.00000001")]
    public void Rejects_invalid_or_unrepresentable_temporal_values(GrokType type, string input)
    {
        Assert.Throws<FormatException>(() => type.Parse(Encoding.UTF8.GetBytes(input)));
    }
}
