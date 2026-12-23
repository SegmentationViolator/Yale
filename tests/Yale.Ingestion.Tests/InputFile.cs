namespace Yale.Ingestion.Tests;

internal sealed class InputFile : IDisposable
{
    public FileInfo Info { get; } = new FileInfo(Path.GetTempFileName());

    public InputFile(ReadOnlySpan<byte> bytes)
    {
        try
        {
            File.WriteAllBytes(Info.FullName, bytes);
        }
        catch
        {
            File.Delete(Info.FullName);
            throw;
        }
    }

    public void Dispose() => Info.Delete();
}
