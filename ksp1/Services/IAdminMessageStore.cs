using ksp1.Models;

namespace ksp1.Services
{
    public interface IAdminMessageStore
    {
        Task<List<AdminMessage>> GetAllAsync();
        Task AddAsync(AdminMessage message);
        Task<bool> MarkReadAsync(string id);
        Task<bool> DeleteAsync(string id);
    }
}
