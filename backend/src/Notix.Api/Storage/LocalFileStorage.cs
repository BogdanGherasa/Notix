using Microsoft.Extensions.Options;
using Notix.Api.Configuration;

namespace Notix.Api.Storage;

public class LocalFileStorage : IFileStorage
{
    private static readonly string[] AllowedExtensions = { ".pdf", ".jpg" };

    private readonly string root;

    public LocalFileStorage(IOptions<StorageOptions> options)
    {
        this.root = options.Value.Root;
    }

    public async Task<string> SaveAsync(byte[] content, StorageFolder folder, string extension)
    {
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException("Extension " + extension + " cannot be stored.", nameof(extension));
        }

        string fileName = Guid.NewGuid().ToString("N") + extension;
        string folderPath = GetFolderPath(folder);

        Directory.CreateDirectory(folderPath);
        await File.WriteAllBytesAsync(Path.Combine(folderPath, fileName), content);

        return fileName;
    }

    public bool Exists(StorageFolder folder, string fileName)
    {
        if (!IsStoredFileName(fileName))
        {
            return false;
        }

        return File.Exists(Path.Combine(GetFolderPath(folder), fileName));
    }

    public Stream OpenRead(StorageFolder folder, string fileName)
    {
        string path = GetFilePath(folder, fileName);
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void Delete(StorageFolder folder, string fileName)
    {
        string path = GetFilePath(folder, fileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string GetFilePath(StorageFolder folder, string fileName)
    {
        if (!IsStoredFileName(fileName))
        {
            throw new ArgumentException("Invalid stored file name.", nameof(fileName));
        }

        return Path.Combine(GetFolderPath(folder), fileName);
    }

    private string GetFolderPath(StorageFolder folder)
    {
        if (folder == StorageFolder.Pdf)
        {
            return Path.Combine(root, "pdf");
        }

        return Path.Combine(root, "images");
    }

    private static bool IsStoredFileName(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(extension))
        {
            return false;
        }

        string name = Path.GetFileNameWithoutExtension(fileName);
        bool isGuid = Guid.TryParseExact(name, "N", out Guid _);
        return isGuid && fileName == name + extension;
    }
}
