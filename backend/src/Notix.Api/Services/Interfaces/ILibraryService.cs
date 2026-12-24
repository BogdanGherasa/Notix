using Notix.Api.Models.Dtos.Library;
using Notix.Api.Models.Enums;
using Notix.Api.Services.Common;

namespace Notix.Api.Services.Interfaces;

public interface ILibraryService
{
    Task<List<LibraryItemResponse>> GetLibraryAsync(int buyerId);

    Task<DownloadFile> GetDownloadAsync(int materialId, int userId, UserRole? role, string? email);
}
