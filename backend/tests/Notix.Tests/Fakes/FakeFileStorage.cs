using Notix.Api.Storage;

namespace Notix.Tests.Fakes;

public class FakeFileStorage : IFileStorage
{
    private readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();

    public int FileCount
    {
        get { return files.Count; }
    }

    public Task<string> SaveAsync(byte[] content, StorageFolder folder, string extension)
    {
        string fileName = Guid.NewGuid().ToString("N") + extension;
        files[folder + "/" + fileName] = content;
        return Task.FromResult(fileName);
    }

    public bool Exists(StorageFolder folder, string fileName)
    {
        return files.ContainsKey(folder + "/" + fileName);
    }

    public Stream OpenRead(StorageFolder folder, string fileName)
    {
        return new MemoryStream(files[folder + "/" + fileName]);
    }

    public void Delete(StorageFolder folder, string fileName)
    {
        files.Remove(folder + "/" + fileName);
    }
}
