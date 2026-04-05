using SV22T1020012.Models;

namespace SV22T1020012.DataLayers.Interfaces
{
    public interface ICartRepository
    {
        Task<bool> AddOrUpdateAsync(int customerId, int productId, int quantity);
        Task<int> GetCountAsync(int customerId);
        Task<List<CartItem>> ListAsync(int customerId);
        Task<bool> DeleteAsync(int customerId, int productId);
        Task<bool> ClearAsync(int customerId);
        Task<bool> UpdateQuantityAsync(int customerId, int productId, int quantity);
    }
}