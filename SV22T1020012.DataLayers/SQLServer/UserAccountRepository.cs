using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Security;

namespace SV22T1020012.DataLayers.SQLServer
{
    public class UserAccountRepository : IUserAccountRepository
    {
        #region Khách hàng (Shop)
        private readonly string _connectionString;
        public UserAccountRepository(string connectionString) => _connectionString = connectionString;

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT CustomerID as UserId,
                                  Email as UserName, 
                                  CustomerName as DisplayName, 
                                  Phone, 
                                  Email as Email,
                                  N'customer' as RoleNames,
                                  N'nophoto.png' as Photo
                           FROM Customers 
                           WHERE Email = @userName AND Password = @password AND IsLocked = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        public async Task<UserAccount?> GetByEmailAsync(string email)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT Email as UserName, 
                                  CustomerName as DisplayName, 
                                  Phone as UserId, 
                                  Email as Email,
                                  N'customer' as RoleNames,
                                  N'nophoto.png' as Photo
                           FROM Customers 
                           WHERE Email = @email";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { email });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE Customers SET Password = @password WHERE Email = @userName";
            int rows = await connection.ExecuteAsync(sql, new { userName, password });
            return rows > 0;
        }

        public async Task<bool> RegisterAsync(UserAccount data, string password)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                string sql = @"INSERT INTO Customers (CustomerName, ContactName, Phone, Email, Password, IsLocked)
                               VALUES (@DisplayName, @DisplayName, @Phone, @Email, @Password, 0)";

                int rows = await connection.ExecuteAsync(sql, new
                {
                    data.DisplayName,
                    data.Email,
                    Phone = data.UserId,
                    Password = password
                });
                return rows > 0;
            }
            catch (SqlException ex)
            {
                // Lỗi trùng khóa (Email đã tồn tại)
                if (ex.Number == 2627 || ex.Number == 2601) return false;
                throw;
            }
        }

        public async Task<bool> UpdateInformationAsync(string userName, string customerName, string contactName, string phone, string email)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Customers 
                           SET CustomerName = @customerName, 
                               ContactName = @contactName,
                               Phone = @phone, 
                               Email = @email
                           WHERE Email = @userName";

            int rows = await connection.ExecuteAsync(sql, new
            {
                userName,
                customerName,
                contactName,
                phone,
                email
            });
            return rows > 0;
        }
        #endregion

        #region Nhân viên (Admin)
        /// <summary>
        /// Đăng nhập dành cho nhân viên hệ thống
        /// </summary>
        public async Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT EmployeeID as UserId,
                                  Email as UserName, 
                                  FullName as DisplayName, 
                                  Email as Email,
                                  RoleNames,
                                  Photo
                           FROM Employees 
                           WHERE Email = @userName AND Password = @password AND IsWorking = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        /// <summary>
        /// Đổi mật khẩu dành cho nhân viên
        /// </summary>
        public async Task<bool> ChangeEmployeePasswordAsync(string userName, string newPassword)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE Employees SET Password = @newPassword WHERE Email = @userName";
            int rows = await connection.ExecuteAsync(sql, new { userName, newPassword });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra mật khẩu cũ có đúng hay không
        /// </summary>
        public async Task<bool> CheckOldPasswordAsync(string userName, string oldPassword)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT COUNT(*) FROM Employees WHERE Email = @userName AND Password = @oldPassword";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { userName, oldPassword });
            return count > 1;
        }
        #endregion
    }
}