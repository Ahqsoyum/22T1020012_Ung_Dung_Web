using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.Partner;

namespace SV22T1020012.DataLayer.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Suppliers trong SQL Server
    /// sử dụng thư viện Dapper
    /// </summary>
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp SupplierRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối tới SQL Server</param>
        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Truy vấn danh sách nhà cung cấp có phân trang và tìm kiếm
        /// </summary>
        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Supplier>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            // Đếm tổng số bản ghi
            string countSql = @"SELECT COUNT(*)
                                FROM Suppliers
                                WHERE (@SearchValue = '' 
                                OR SupplierName LIKE '%' + @SearchValue + '%'
                                OR ContactName LIKE '%' + @SearchValue + '%')";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new { input.SearchValue }
            );

            if (result.RowCount == 0)
            {
                result.DataItems = new List<Supplier>();
                return result;
            }

            string dataSql;

            if (input.PageSize == 0)
            {
                dataSql = @"SELECT *
                            FROM Suppliers
                            WHERE (@SearchValue = '' 
                            OR SupplierName LIKE '%' + @SearchValue + '%'
                            OR ContactName LIKE '%' + @SearchValue + '%')
                            ORDER BY SupplierName";
            }
            else
            {
                dataSql = @"SELECT *
                            FROM Suppliers
                            WHERE (@SearchValue = '' 
                            OR SupplierName LIKE '%' + @SearchValue + '%'
                            OR ContactName LIKE '%' + @SearchValue + '%')
                            ORDER BY SupplierName
                            OFFSET @Offset ROWS
                            FETCH NEXT @PageSize ROWS ONLY";
            }

            var param = new
            {
                SearchValue = input.SearchValue,
                PageSize = input.PageSize,
                Offset = (input.Page - 1) * input.PageSize
            };

            var data = await connection.QueryAsync<Supplier>(dataSql, param);
            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Lấy thông tin một nhà cung cấp theo mã
        /// </summary>
        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM Suppliers
                           WHERE SupplierID = @id";

            return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id });
        }

        /// <summary>
        /// Thêm một nhà cung cấp mới
        /// </summary>
        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Suppliers
                           (SupplierName, ContactName, Province, Address, Phone, Email)
                           VALUES
                           (@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin nhà cung cấp
        /// </summary>
        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Suppliers
                           SET SupplierName = @SupplierName,
                               ContactName = @ContactName,
                               Province = @Province,
                               Address = @Address,
                               Phone = @Phone,
                               Email = @Email
                           WHERE SupplierID = @SupplierID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa nhà cung cấp
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Suppliers
                           WHERE SupplierID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra nhà cung cấp có đang được sử dụng hay không
        /// </summary>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Products
                           WHERE SupplierID = @id";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });
            return count > 0;
        }
    }
}