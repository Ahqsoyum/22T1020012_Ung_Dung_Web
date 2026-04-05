using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.Partner;

namespace SV22T1020012.DataLayer.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Customers trong SQL Server
    /// sử dụng thư viện Dapper
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp CustomerRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối tới SQL Server</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Truy vấn danh sách khách hàng có phân trang và tìm kiếm
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả truy vấn dạng phân trang</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Customer>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(*)
                                FROM Customers
                                WHERE (@SearchValue = ''
                                OR CustomerName LIKE '%' + @SearchValue + '%'
                                OR ContactName LIKE '%' + @SearchValue + '%'
                                OR Email LIKE '%' + @SearchValue + '%')";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, input);

            if (result.RowCount == 0)
                return result;

            string dataSql;

            if (input.PageSize == 0)
            {
                dataSql = @"SELECT CustomerID, CustomerName, ContactName, Province,
                                   Address, Phone, Email, IsLocked
                            FROM Customers
                            WHERE (@SearchValue = ''
                            OR CustomerName LIKE '%' + @SearchValue + '%'
                            OR ContactName LIKE '%' + @SearchValue + '%'
                            OR Email LIKE '%' + @SearchValue + '%')
                            ORDER BY CustomerName";
            }
            else
            {
                dataSql = @"SELECT CustomerID, CustomerName, ContactName, Province,
                                   Address, Phone, Email, IsLocked
                            FROM Customers
                            WHERE (@SearchValue = ''
                            OR CustomerName LIKE '%' + @SearchValue + '%'
                            OR ContactName LIKE '%' + @SearchValue + '%'
                            OR Email LIKE '%' + @SearchValue + '%')
                            ORDER BY CustomerName
                            OFFSET @Offset ROWS
                            FETCH NEXT @PageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Customer>(dataSql, input);
            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Lấy thông tin khách hàng theo mã
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Đối tượng Customer nếu tồn tại, ngược lại null</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CustomerID, CustomerName, ContactName, Province,
                                  Address, Phone, Email, IsLocked
                           FROM Customers
                           WHERE CustomerID = @id";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        /// <summary>
        /// Thêm mới khách hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin khách hàng cần thêm</param>
        /// <returns>Mã CustomerID của khách hàng vừa thêm</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Customers
                           (CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                           VALUES
                           (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        /// <param name="data">Thông tin khách hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Customers
                           SET CustomerName = @CustomerName,
                               ContactName = @ContactName,
                               Province = @Province,
                               Address = @Address,
                               Phone = @Phone,
                               Email = @Email,
                               IsLocked = @IsLocked
                           WHERE CustomerID = @CustomerID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa khách hàng theo mã
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Customers
                           WHERE CustomerID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được sử dụng trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>True nếu đang được sử dụng, ngược lại False</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Orders
                           WHERE CustomerID = @id";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });
            return count > 0;
        }

        /// <summary>
        /// Kiểm tra email có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// id = 0: kiểm tra cho khách hàng mới  
        /// id ≠ 0: kiểm tra cho khách hàng đang cập nhật
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql;

            if (id == 0)
            {
                sql = @"SELECT COUNT(*)
                        FROM Customers
                        WHERE Email = @email";
            }
            else
            {
                sql = @"SELECT COUNT(*)
                        FROM Customers
                        WHERE Email = @email AND CustomerID <> @id";
            }

            int count = await connection.ExecuteScalarAsync<int>(sql, new { email, id });
            return count == 0;
        }
    }
}