namespace Notix.Api.Storage;

public enum StorageFolder
{
    Pdf,
    Images
}

public interface IFileStorage
{
    Task<string> SaveAsync(byte[] content, StorageFolder folder, string extension);

    bool Exists(StorageFolder folder, string fileName);

    Stream OpenRead(StorageFolder folder, string fileName);

    void Delete(StorageFolder folder, string fileName);
}
