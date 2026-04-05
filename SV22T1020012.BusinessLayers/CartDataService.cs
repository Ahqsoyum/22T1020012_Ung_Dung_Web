using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.DataLayers.SQLServer;
using SV22T1020012.Models;

namespace SV22T1020012.BusinessLayers
{
    public static class CartDataService
    {
        private static readonly ICartRepository cartDB;

        static CartDataService()
        {
            cartDB = new CartRepository(Configuration.ConnectionString);
        }

        public static async Task<bool> AddToCartAsync(int customerId, int productId, int quantity)
        {
            return await cartDB.AddOrUpdateAsync(customerId, productId, quantity);
        }

        public static async Task<int> GetCartCountAsync(int customerId)
        {
            return await cartDB.GetCountAsync(customerId);
        }

        public static async Task<List<CartItem>> GetCartListAsync(int customerId)
        {
            return await cartDB.ListAsync(customerId);
        }

        public static async Task<bool> RemoveFromCartAsync(int customerId, int productId)
        {
            return await cartDB.DeleteAsync(customerId, productId);
        }

        public static async Task<bool> ClearCartAsync(int customerId)
        {
            return await cartDB.ClearAsync(customerId);
        }

        public static async Task<bool> UpdateQuantityAsync(int customerId, int productId, int quantity)
        {
            return await cartDB.UpdateQuantityAsync(customerId, productId, quantity);
        }
    }
}