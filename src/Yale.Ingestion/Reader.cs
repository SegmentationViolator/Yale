using System.IO.MemoryMappedFiles;

namespace Yale.Ingestion;

public sealed class Reader : IDisposable
{
    public string Path { get; }
    public long FileLength { get; }

    private readonly MemoryMappedFile? _mapping;
    private readonly MemoryMappedViewAccessor? _view;
    private bool _disposed;

    public delegate void ReadOnlySpanAction(ReadOnlySpan<byte> bytes);

    public Reader(string path)
    {
        var fileInfo = new FileInfo(path);
        Path = fileInfo.FullName;
        FileLength = fileInfo.Length;

        if (FileLength > 0)
        {
            _mapping = MemoryMappedFile.CreateFromFile(
                path,
                FileMode.Open,
                null,
                0,
                MemoryMappedFileAccess.Read
            );

            _view = _mapping.CreateViewAccessor(
                0,
                0,
                MemoryMappedFileAccess.Read
            );
        }
    }

    public void Read(long offset, int length, ReadOnlySpanAction action)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (offset < 0 || offset > FileLength)
            throw new ArgumentOutOfRangeException(nameof(offset));

        ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));

        if (length == 0 || offset == FileLength || _mapping is null)
        {
            action([]);
            return;
        }

        int availableLength = (int)Math.Min(FileLength - offset, length);

        var handle = _view!.SafeMemoryMappedViewHandle;

        unsafe
        {
            byte* pointer = null;

            try
            {
                handle.AcquirePointer(ref pointer);
                pointer += _view!.PointerOffset + offset;

                action(new ReadOnlySpan<byte>(pointer, availableLength));
            }
            finally
            {
                if (pointer != null)
                    handle.ReleasePointer();
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _view?.Dispose();
        _mapping?.Dispose();
    }
}
