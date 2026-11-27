namespace Yale.Ingestion.Tests;

internal sealed class TempFile : IDisposable
{
    public FileInfo Info { get; } = new FileInfo(System.IO.Path.GetTempFileName());

    public TempFile(ReadOnlySpan<byte> bytes) => File.WriteAllBytes(this.Info.FullName, bytes);

    public void Dispose() => this.Info.Delete();
}
