using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.HR;

namespace SV22T1020012.DataLayer.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Employees trong SQL Server
    /// sử dụng thư viện Dapper
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp EmployeeRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến cơ sở dữ liệu SQL Server</param>
        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Truy vấn danh sách nhân viên có phân trang và tìm kiếm
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả truy vấn dạng phân trang</returns>
        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Employee>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(*)
                                FROM Employees
                                WHERE (@SearchValue = ''
                                OR FullName LIKE '%' + @SearchValue + '%'
                                OR Email LIKE '%' + @SearchValue + '%'
                                OR Phone LIKE '%' + @SearchValue + '%')";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, input);

            if (result.RowCount == 0)
                return result;

            string dataSql;

            if (input.PageSize == 0)
            {
                dataSql = @"SELECT EmployeeID, FullName, BirthDate, Address,
                                   Phone, Email, Photo, IsWorking
                            FROM Employees
                            WHERE (@SearchValue = ''
                            OR FullName LIKE '%' + @SearchValue + '%'
                            OR Email LIKE '%' + @SearchValue + '%'
                            OR Phone LIKE '%' + @SearchValue + '%')
                            ORDER BY FullName";
            }
            else
            {
                dataSql = @"SELECT EmployeeID, FullName, BirthDate, Address,
                                   Phone, Email, Photo, IsWorking
                            FROM Employees
                            WHERE (@SearchValue = ''
                            OR FullName LIKE '%' + @SearchValue + '%'
                            OR Email LIKE '%' + @SearchValue + '%'
                            OR Phone LIKE '%' + @SearchValue + '%')
                            ORDER BY FullName
                            OFFSET @Offset ROWS
                            FETCH NEXT @PageSize ROWS ONLY";
            }

            var data = await connection.QueryAsync<Employee>(dataSql, input);
            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Lấy thông tin nhân viên theo mã
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>Đối tượng Employee nếu tồn tại, ngược lại trả về null</returns>
        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT EmployeeID, FullName, BirthDate, Address,
                                  Phone, Email, Photo, IsWorking
                           FROM Employees
                           WHERE EmployeeID = @id";

            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { id });
        }

        /// <summary>
        /// Thêm mới nhân viên vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin nhân viên cần thêm</param>
        /// <returns>Mã EmployeeID của bản ghi vừa thêm</returns>
        public async Task<int> AddAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Employees
                           (FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                           VALUES
                           (@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên
        /// </summary>
        /// <param name="data">Thông tin nhân viên cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Employees
                           SET FullName = @FullName,
                               BirthDate = @BirthDate,
                               Address = @Address,
                               Phone = @Phone,
                               Email = @Email,
                               Photo = @Photo,
                               IsWorking = @IsWorking
                           WHERE EmployeeID = @EmployeeID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa nhân viên theo mã
        /// </summary>
        /// <param name="id">Mã nhân viên cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Employees
                           WHERE EmployeeID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra nhân viên có đang được sử dụng trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>True nếu đang được sử dụng, ngược lại False</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Orders
                           WHERE EmployeeID = @id";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });
            return count > 0;
        }

        /// <summary>
        /// Kiểm tra email của nhân viên có hợp lệ (không trùng) hay không
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// id = 0: kiểm tra email khi thêm mới  
        /// id ≠ 0: kiểm tra email khi cập nhật nhân viên
        /// </param>
        /// <returns>True nếu email hợp lệ, False nếu email bị trùng</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql;

            if (id == 0)
            {
                sql = @"SELECT COUNT(*)
                        FROM Employees
                        WHERE Email = @email";
            }
            else
            {
                sql = @"SELECT COUNT(*)
                        FROM Employees
                        WHERE Email = @email AND EmployeeID <> @id";
            }

            int count = await connection.ExecuteScalarAsync<int>(sql, new { email, id });
            return count == 0;
        }
    }
}