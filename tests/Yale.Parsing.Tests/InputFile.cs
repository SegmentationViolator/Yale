using Yale.Ingestion;

namespace Yale.Parsing.Tests;

internal sealed class InputFile : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public Reader Reader { get; }

    public InputFile(ReadOnlySpan<byte> bytes)
    {
        try
        {
            File.WriteAllBytes(_path, bytes);
            Reader = new Reader(_path);
        }
        catch
        {
            File.Delete(_path);
            throw;
        }
    }

    public void Dispose()
    {
        Reader.Dispose();
        File.Delete(_path);
    }
}
