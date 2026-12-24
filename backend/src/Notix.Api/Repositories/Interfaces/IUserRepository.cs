using Notix.Api.Models.Entities;

namespace Notix.Api.Repositories.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task<List<User>> GetAllOrderedAsync();
}
