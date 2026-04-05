using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models;

namespace SV22T1020012.DataLayers.SQLServer
{
    public class CartRepository : ICartRepository // Sửa lỗi CS0266 tại đây
    {
        private readonly string _connectionString;
        public CartRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<bool> AddOrUpdateAsync(int customerId, int productId, int quantity)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                var sql = @"IF EXISTS (SELECT 1 FROM Cart WHERE CustomerID = @customerId AND ProductID = @productId)
                            BEGIN
                                UPDATE Cart SET Quantity = Quantity + @quantity 
                                WHERE CustomerID = @customerId AND ProductID = @productId
                            END
                            ELSE
                            BEGIN
                                INSERT INTO Cart(CustomerID, ProductID, Quantity) 
                                VALUES(@customerId, @productId, @quantity)
                            END";
                return await connection.ExecuteAsync(sql, new { customerId, productId, quantity }) > 0;
            }
        }

        public async Task<int> GetCountAsync(int customerId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                return await connection.ExecuteScalarAsync<int>(
                    "SELECT ISNULL(SUM(Quantity), 0) FROM Cart WHERE CustomerID = @customerId",
                    new { customerId });
            }
        }

        public async Task<List<CartItem>> ListAsync(int customerId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                var sql = @"SELECT c.*, p.ProductName, p.Photo, p.Price 
                            FROM Cart c JOIN Products p ON c.ProductID = p.ProductID 
                            WHERE c.CustomerID = @customerId";
                return (await connection.QueryAsync<CartItem>(sql, new { customerId })).ToList();
            }
        }

        public async Task<bool> DeleteAsync(int customerId, int productId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                return await connection.ExecuteAsync(
                    "DELETE FROM Cart WHERE CustomerID = @customerId AND ProductID = @productId",
                    new { customerId, productId }) > 0;
            }
        }

        public async Task<bool> ClearAsync(int customerId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                return await connection.ExecuteAsync(
                    "DELETE FROM Cart WHERE CustomerID = @customerId",
                    new { customerId }) > 0;
            }
        }
        public async Task<bool> UpdateQuantityAsync(int customerId, int productId, int quantity)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                var sql = @"UPDATE Cart 
                    SET Quantity = @quantity 
                    WHERE CustomerID = @customerId AND ProductID = @productId";
                return await connection.ExecuteAsync(sql, new { customerId, productId, quantity }) > 0;
            }
        }
    }
}