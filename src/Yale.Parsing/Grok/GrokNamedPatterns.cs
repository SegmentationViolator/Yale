using System.Collections.Immutable;

namespace Yale.Parsing.Grok;

internal static class GrokNamedPatterns
{
    public readonly struct NamedPattern(
        string pattern,
        ImmutableArray<(string Identifier, GrokType Type)> typeMap
    )
    {
        public string Pattern { get; } = pattern;
        public ImmutableArray<(string Identifier, GrokType Type)> TypeMap { get; } = typeMap;
    }

    private const string USERNAME = """[a-zA-Z0-9.\_-]+""";
    private const string EMAILLOCALPART = """[a-zA-Z0-9!#$%&'\*+\-/=?^\_\`{|}\~]{1,64}(?:\.[a-zA-Z0-9!#$%&'\*+\-/=?^\_\`{|}\~]{1,62}){0,63}""";
    private const string EMAILADDRESS = $$"""{{EMAILLOCALPART}}@{{HOSTNAME}}""";

    private const string BOOL = """\b(?i:true|false)\b""";
    private const string INT = """(?:[+-]?(?:[0-9]+))""";
    private const string BASE10NUM = """(?<![0-9.+-])(?>[+-]?(?:(?:[0-9]+(?:\.[0-9]+)?)|(?:\.[0-9]+)))""";
    private const string NUMBER = $$"""(?:{{BASE10NUM}})""";
    private const string BASE16NUM = """(?<![0-9A-Fa-f])(?:[+-]?(?:0x)?(?:[0-9A-Fa-f]+))""";
    private const string BASE16FLOAT = """\b(?<![0-9A-Fa-f.])(?:[+-]?(?:0x)?(?:(?:[0-9A-Fa-f]+(?:\.[0-9A-Fa-f]*)?)|(?:\.[0-9A-Fa-f]+)))\b""";

    private const string POSINT = """\b(?:[1-9][0-9]*)\b""";
    private const string NONNEGINT = """\b(?:[0-9]+)\b""";
    private const string WORD = """\b\w+\b""";
    private const string NOTSPACE = """\S+""";
    private const string SPACE = """\s*""";
    private const string DATA = """.*?""";
    private const string GREEDYDATA = """.*""";

    private const string QUOTEDSTRING = """(?>(?<!\\)(?>"(?>\\.|[^\\"]+)+"|""|(?>'(?>\\.|[^\\']+)+')|''|(?>`(?>\\.|[^\\`]+)+`)|``))""";
    private const string UUID = """[A-Fa-f0-9]{8}-(?:[A-Fa-f0-9]{4}-){3}[A-Fa-f0-9]{12}""";

    private const string URN = """urn:[0-9A-Za-z][0-9A-Za-z-]{0,31}:(?:%[0-9a-fA-F]{2}|[0-9A-Za-z()+,.:=@;$\_!\*'/?#-])+""";

    private const string MAC = $$"""(?:{{CISCOMAC}}|{{WINDOWSMAC}}|{{COMMONMAC}})""";
    private const string CISCOMAC = """(?:(?:[A-Fa-f0-9]{4}\.){2}[A-Fa-f0-9]{4})""";
    private const string WINDOWSMAC = """(?:(?:[A-Fa-f0-9]{2}-){5}[A-Fa-f0-9]{2})""";
    private const string COMMONMAC = """(?:(?:[A-Fa-f0-9]{2}:){5}[A-Fa-f0-9]{2})""";

    private const string IPV6 = """((([0-9A-Fa-f]{1,4}:){7}([0-9A-Fa-f]{1,4}|:))|(([0-9A-Fa-f]{1,4}:){6}(:[0-9A-Fa-f]{1,4}|((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3})|:))|(([0-9A-Fa-f]{1,4}:){5}(((:[0-9A-Fa-f]{1,4}){1,2})|:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3})|:))|(([0-9A-Fa-f]{1,4}:){4}(((:[0-9A-Fa-f]{1,4}){1,3})|((:[0-9A-Fa-f]{1,4})?:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}))|:))|(([0-9A-Fa-f]{1,4}:){3}(((:[0-9A-Fa-f]{1,4}){1,4})|((:[0-9A-Fa-f]{1,4}){0,2}:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}))|:))|(([0-9A-Fa-f]{1,4}:){2}(((:[0-9A-Fa-f]{1,4}){1,5})|((:[0-9A-Fa-f]{1,4}){0,3}:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}))|:))|(([0-9A-Fa-f]{1,4}:){1}(((:[0-9A-Fa-f]{1,4}){1,6})|((:[0-9A-Fa-f]{1,4}){0,4}:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2-4\d|1\d\d|[1-9]?\d)){3}))|:))|(:(((:[0-9A-Fa-f]{1,4}){1,7})|((:[0-9A-Fa-f]{1,4}){0,5}:((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}))|:)))(%.+)?""";

    private const string IPV4 = """(?<![0-9])(?:(?:[0-1]?[0-9]{1,2}|2[0-4][0-9]|25[0-5])[.](?:[0-1]?[0-9]{1,2}|2[0-4][0-9]|25[0-5])[.](?:[0-1]?[0-9]{1,2}|2[0-4][0-9]|25[0-5])[.](?:[0-1]?[0-9]{1,2}|2[0-4][0-9]|25[0-5]))(?![0-9])""";

    private const string IP = $$"""(?:{{IPV6}}|{{IPV4}})""";
    private const string HOSTNAME = """\b(?:[0-9A-Za-z][0-9A-Za-z-]{0,62})(?:\.(?:[0-9A-Za-z][0-9A-Za-z-]{0,62}))*(\.?|\b)""";
    private const string IPORHOST = $$"""(?:{{IP}}|{{HOSTNAME}})""";
    private const string HOSTPORT = $$"""{{IPORHOST}}:{{POSINT}}""";

    private const string PATH = $$"""(?:{{UNIXPATH}}|{{WINPATH}})""";
    private const string UNIXPATH = """(/[[:alnum:]\_%!$@:.,+\~-]*)+""";
    private const string TTY = """(?:/dev/(pts|tty([pq])?)(\w+)?/?(?:[0-9]+))""";
    private const string WINPATH = """(?>[A-Za-z]+:|\\)(?:\\[^\\?*]*)+""";

    private const string URIPROTO = """[A-Za-z]([A-Za-z0-9+\-.]+)+""";
    private const string URIHOST = $$"""{{IPORHOST}}(?::{{POSINT}})?""";
    private const string URIPATH = """(?:/[A-Za-z0-9$.+!*'(){},~:;=@#%&_\-]*)+""";
    private const string URIQUERY = """[A-Za-z0-9$.+!*'|(){},~@#%&/=:;_?\-\[\]<>]*""";
    private const string URIPARAM = $$"""\?{{URIQUERY}}""";
    private const string URIPATHPARAM = $$"""{{URIPATH}}(?:\?{{URIQUERY}})?""";
    private const string URI = $$"""{{URIPROTO}}://(?:{{USERNAME}}(?::[^@]*)?@)?(?:{{URIHOST}})?(?:{{URIPATH}}(?:\?{{URIQUERY}})?)?""";

    private const string MONTH = """\b(?:[Jj]an(?:uary|uar)?|[Ff]eb(?:ruary|ruar)?|[Mm](?:a|ä)?r(?:ch|z)?|[Aa]pr(?:il)?|[Mm]a(?:y|i)?|[Jj]un(?:e|i)?|[Jj]ul(?:y|i)?|[Aa]ug(?:ust)?|[Ss]ep(?:tember)?|[Oo](?:c|k)?t(?:ober)?|[Nn]ov(?:ember)?|[Dd]e(?:c|z)(?:ember)?)\b""";
    private const string MONTHNUM = """(?:0?[1-9]|1[0-2])""";
    private const string MONTHNUM2 = """(?:0[1-9]|1[0-2])""";
    private const string MONTHDAY = """(?:(?:0[1-9])|(?:[12][0-9])|(?:3[01])|[1-9])""";

    private const string DAY = """(?:Mon(?:day)?|Tue(?:sday)?|Wed(?:nesday)?|Thu(?:rsday)?|Fri(?:day)?|Sat(?:urday)?|Sun(?:day)?)""";

    private const string YEAR = """(?>\d\d){1,2}""";
    private const string HOUR = """(?:2[0123]|[01]?[0-9])""";
    private const string MINUTE = """(?:[0-5][0-9])""";
    private const string SECOND = """(?:(?:[0-5]?[0-9]|60)(?:[:.,][0-9]+)?)""";
    private const string TIME = $$"""(?!<[0-9]){{HOUR}}:{{MINUTE}}(?::{{SECOND}})(?![0-9])""";

    private const string DATE_US = $$"""{{MONTHNUM}}[/-]{{MONTHDAY}}[/-]{{YEAR}}""";
    private const string DATE_EU = $$"""{{MONTHDAY}}[./-]{{MONTHNUM}}[./-]{{YEAR}}""";
    private const string ISO8601_TIMEZONE = $$"""(?:Z|[+-]{{HOUR}}(?::?{{MINUTE}}))""";

    private const string TIMESTAMP_ISO8601 = $$"""{{YEAR}}-{{MONTHNUM}}-{{MONTHDAY}}[T ]{{HOUR}}:?{{MINUTE}}(?::?{{SECOND}})?{{ISO8601_TIMEZONE}}?""";
    private const string DATESTAMP_US = $$"""(?:{{DATE_US}})[- ]{{TIME}}""";
    private const string DATESTAMP_EU = $$"""(?:{{DATE_EU}})[- ]{{TIME}}""";
    private const string TZ = """(?:[APMCE][SD]T|UTC)""";

    private const string DATESTAMP_RFC822 = $$"""{{DAY}} {{MONTH}} {{MONTHDAY}} {{YEAR}} {{TIME}} {{TZ}}""";
    private const string DATESTAMP_RFC2822 = $$"""{{DAY}}, {{MONTHDAY}} {{MONTH}} {{YEAR}} {{TIME}} {{ISO8601_TIMEZONE}}""";
    private const string DATESTAMP_OTHER = $$"""{{DAY}} {{MONTH}} {{MONTHDAY}} {{TIME}} {{TZ}} {{YEAR}}""";
    private const string DATESTAMP_EVENTLOG = $$"""{{YEAR}}{{MONTHNUM2}}{{MONTHDAY}}{{HOUR}}{{MINUTE}}{{SECOND}}""";

    private const string SYSLOGTIMESTAMP = $$"""{{MONTH}} +{{MONTHDAY}} {{TIME}}""";
    private const string PROG = """[\x21-\x5a\x5c\x5e-\x7e]+""";
    private const string SYSLOGPROG = $$"""(?<process>{{PROG}})(?:\[(?<pid>{{POSINT}})\])?""";
    private const string SYSLOGHOST = IPORHOST;
    private const string SYSLOGFACILITY = $$"""<(?<facility>{{NONNEGINT}}).(?<priority>{{NONNEGINT}})>""";
    private const string HTTPDATE = $$"""{{MONTHDAY}}/{{MONTH}}/{{YEAR}}:{{TIME}} {{INT}}""";

    private const string SYSLOGBASE = $$"""(?<timestamp>{{SYSLOGTIMESTAMP}}) (?:{{SYSLOGFACILITY}} )?(?<logsource>{{SYSLOGHOST}}) {{SYSLOGPROG}}:""";

    private const string LOGLEVEL = """([Aa]lert|ALERT|[Tt]race|TRACE|[Dd]ebug|DEBUG|[Nn]otice|NOTICE|[Ii]nfo?(?:rmation)?|INFO?(?:RMATION)?|[Ww]arn?(?:ing)?|WARN?(?:ING)?|[Ee]rr?(?:or)?|ERR?(?:OR)?|[Cc]rit?(?:ical)?|CRIT?(?:ICAL)?|[Ff]atal|FATAL|[Ss]evere|SEVERE|EMERG(?:ENCY)?|[Ee]merg(?:ency)?)""";

    private static readonly NamedPattern Username = new(USERNAME, []);
    private static readonly NamedPattern EmailLocalPart = new(EMAILLOCALPART, []);
    private static readonly NamedPattern EmailAddress = new(EMAILADDRESS, []);
    private static readonly NamedPattern Int = new(INT, []);
    private static readonly NamedPattern Base10Num = new(BASE10NUM, []);
    private static readonly NamedPattern Number = new(NUMBER, []);
    private static readonly NamedPattern Base16Num = new(BASE16NUM, []);
    private static readonly NamedPattern Base16Float = new(BASE16FLOAT, []);
    private static readonly NamedPattern PosInt = new(POSINT, []);
    private static readonly NamedPattern NonNegInt = new(NONNEGINT, []);
    private static readonly NamedPattern Bool = new(BOOL, []);
    private static readonly NamedPattern Word = new(WORD, []);
    private static readonly NamedPattern NotSpace = new(NOTSPACE, []);
    private static readonly NamedPattern Space = new(SPACE, []);
    private static readonly NamedPattern Data = new(DATA, []);
    private static readonly NamedPattern GreedyData = new(GREEDYDATA, []);
    private static readonly NamedPattern QuotedString = new(QUOTEDSTRING, []);
    private static readonly NamedPattern Uuid = new(UUID, []);
    private static readonly NamedPattern Urn = new(URN, []);
    private static readonly NamedPattern Mac = new(MAC, []);
    private static readonly NamedPattern CiscoMac = new(CISCOMAC, []);
    private static readonly NamedPattern WindowsMac = new(WINDOWSMAC, []);
    private static readonly NamedPattern CommonMac = new(COMMONMAC, []);
    private static readonly NamedPattern Ipv6 = new(IPV6, []);
    private static readonly NamedPattern Ipv4 = new(IPV4, []);
    private static readonly NamedPattern Ip = new(IP, []);
    private static readonly NamedPattern Hostname = new(HOSTNAME, []);
    private static readonly NamedPattern IpOrHost = new(IPORHOST, []);
    private static readonly NamedPattern HostPort = new(HOSTPORT, []);
    private static readonly NamedPattern Path = new(PATH, []);
    private static readonly NamedPattern UnixPath = new(UNIXPATH, []);
    private static readonly NamedPattern Tty = new(TTY, []);
    private static readonly NamedPattern WinPath = new(WINPATH, []);
    private static readonly NamedPattern UriProto = new(URIPROTO, []);
    private static readonly NamedPattern UriHost = new(URIHOST, []);
    private static readonly NamedPattern UriPath = new(URIPATH, []);
    private static readonly NamedPattern UriQuery = new(URIQUERY, []);
    private static readonly NamedPattern UriParam = new(URIPARAM, []);
    private static readonly NamedPattern UriPathParam = new(URIPATHPARAM, []);
    private static readonly NamedPattern Uri = new(URI, []);
    private static readonly NamedPattern Month = new(MONTH, []);
    private static readonly NamedPattern MonthNum = new(MONTHNUM, []);
    private static readonly NamedPattern MonthNum2 = new(MONTHNUM2, []);
    private static readonly NamedPattern MonthDay = new(MONTHDAY, []);
    private static readonly NamedPattern Day = new(DAY, []);
    private static readonly NamedPattern Year = new(YEAR, []);
    private static readonly NamedPattern Hour = new(HOUR, []);
    private static readonly NamedPattern Minute = new(MINUTE, []);
    private static readonly NamedPattern Second = new(SECOND, []);
    private static readonly NamedPattern Time = new(TIME, []);
    private static readonly NamedPattern DateUs = new(DATE_US, []);
    private static readonly NamedPattern DateEu = new(DATE_EU, []);
    private static readonly NamedPattern Iso8601TimeZone = new(ISO8601_TIMEZONE, []);
    private static readonly NamedPattern TimestampIso8601 = new(TIMESTAMP_ISO8601, []);
    private static readonly NamedPattern DateStampUs = new(DATESTAMP_US, []);
    private static readonly NamedPattern DateStampEu = new(DATESTAMP_EU, []);
    private static readonly NamedPattern Tz = new(TZ, []);
    private static readonly NamedPattern DateStampRfc822 = new(DATESTAMP_RFC822, []);
    private static readonly NamedPattern DateStampRfc2822 = new(DATESTAMP_RFC2822, []);
    private static readonly NamedPattern DateStampOther = new(DATESTAMP_OTHER, []);
    private static readonly NamedPattern DateStampEventLog = new(DATESTAMP_EVENTLOG, []);
    private static readonly NamedPattern SyslogTimestamp = new(SYSLOGTIMESTAMP, []);
    private static readonly NamedPattern Prog = new(PROG, []);

    private static readonly NamedPattern SyslogProg = new(
        SYSLOGPROG,
        [("pid", GrokType.Int)]
    );

    private static readonly NamedPattern SyslogHost = new(SYSLOGHOST, []);

    private static readonly NamedPattern SyslogFacility = new(
        SYSLOGFACILITY,
        [("facility", GrokType.Int), ("priority", GrokType.Int)]
    );

    private static readonly NamedPattern HttpDate = new(HTTPDATE, []);

    private static readonly NamedPattern SyslogBase = new(
        SYSLOGBASE,
        [("facility", GrokType.Int), ("priority", GrokType.Int), ("pid", GrokType.Int)]
    );

    private static readonly NamedPattern LogLevel = new(LOGLEVEL, []);

    public static NamedPattern Get(ReadOnlySpan<char> name) => name switch
    {
        "USERNAME" or "USER" => Username,
        "EMAILLOCALPART" => EmailLocalPart,
        "EMAILADDRESS" => EmailAddress,
        "INT" => Int,
        "BASE10NUM" => Base10Num,
        "NUMBER" => Number,
        "BASE16NUM" => Base16Num,
        "BASE16FLOAT" => Base16Float,
        "POSINT" => PosInt,
        "NONNEGINT" => NonNegInt,
        "BOOl" => Bool,
        "WORD" => Word,
        "NOTSPACE" => NotSpace,
        "SPACE" => Space,
        "DATA" => Data,
        "GREEDYDATA" => GreedyData,
        "QUOTEDSTRING" or "QS" => QuotedString,
        "UUID" => Uuid,
        "URN" => Urn,
        "MAC" => Mac,
        "CISCOMAC" => CiscoMac,
        "WINDOWSMAC" => WindowsMac,
        "COMMONMAC" => CommonMac,
        "IPV6" => Ipv6,
        "IPV4" => Ipv4,
        "IP" => Ip,
        "HOSTNAME" => Hostname,
        "IPORHOST" => IpOrHost,
        "HOSTPORT" => HostPort,
        "PATH" => Path,
        "UNIXPATH" => UnixPath,
        "TTY" => Tty,
        "WINPATH" => WinPath,
        "URIPROTO" => UriProto,
        "URIHOST" => UriHost,
        "URIPATH" => UriPath,
        "URIQUERY" => UriQuery,
        "URIPARAM" => UriParam,
        "URIPATHPARAM" => UriPathParam,
        "URI" => Uri,
        "MONTH" => Month,
        "MONTHNUM" => MonthNum,
        "MONTHNUM2" => MonthNum2,
        "MONTHDAY" => MonthDay,
        "DAY" => Day,
        "YEAR" => Year,
        "HOUR" => Hour,
        "MINUTE" => Minute,
        "SECOND" => Second,
        "TIME" => Time,
        "DATE_US" => DateUs,
        "DATE_EU" => DateEu,
        "ISO8601_TIMEZONE" => Iso8601TimeZone,
        "ISO8601_SECOND" => Second,
        "TIMESTAMP_ISO8601" => TimestampIso8601,
        "DATESTAMP_US" => DateStampUs,
        "DATESTAMP_EU" => DateStampEu,
        "TZ" => Tz,
        "DATESTAMP_RFC822" => DateStampRfc822,
        "DATESTAMP_RFC2822" => DateStampRfc2822,
        "DATESTAMP_OTHER" => DateStampOther,
        "DATESTAMP_EVENTLOG" => DateStampEventLog,
        "SYSLOGTIMESTAMP" => SyslogTimestamp,
        "PROG" => Prog,
        "SYSLOGPROG" => SyslogProg,
        "SYSLOGHOST" => SyslogHost,
        "SYSLOGFACILITY" => SyslogFacility,
        "HTTPDATE" => HttpDate,
        "SYSLOGBASE" => SyslogBase,
        "LOGLEVEL" => LogLevel,
        _ => throw new GrokException($"unknown grok pattern: '{name}'"),
    };
}
