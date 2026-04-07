using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.Sales;
using System.Data;

namespace SV22T1020012.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu đối với đơn hàng và chi tiết đơn hàng
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối cơ sở dữ liệu
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server</param>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Truy vấn danh sách đơn hàng theo điều kiện tìm kiếm và phân trang
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string where = "WHERE 1=1 ";
            if (input.CustomerID > 0)
                where += "AND o.CustomerID = @CustomerID ";

            // Lọc theo trạng thái (Khác 0 là có chọn trạng thái cụ thể)
            if ((int)input.Status != 0)
                where += "AND o.Status = @Status ";

            // Lọc theo tên khách hàng hoặc điện thoại
            if (!string.IsNullOrWhiteSpace(input.SearchValue))
                where += "AND (c.CustomerName LIKE @SearchValue OR c.ContactName LIKE @SearchValue OR c.Phone LIKE @SearchValue) ";

            // --- BỔ SUNG: Lọc theo khoảng thời gian ---
            if (input.DateFrom.HasValue)
                where += "AND o.OrderTime >= @DateFrom ";
            if (input.DateTo.HasValue)
            {
                // Thêm 1 ngày và trừ 1 tick để lấy đến hết 23:59:59 của ngày kết thúc
                DateTime endTime = input.DateTo.Value.AddDays(1).AddTicks(-1);
                where += "AND o.OrderTime <= @DateToLimit ";
            }

            var parameters = new
            {
                CustomerID = input.CustomerID,
                Status = (int)input.Status,
                SearchValue = $"%{input.SearchValue}%",
                DateFrom = input.DateFrom,
                DateToLimit = input.DateTo.HasValue ? input.DateTo.Value.AddDays(1).AddTicks(-1) : (DateTime?)null,
                Offset = (input.Page - 1) * input.PageSize,
                PageSize = input.PageSize
            };

            // 1. Đếm tổng số dòng
            string countSql = $@"SELECT COUNT(*) FROM Orders o LEFT JOIN Customers c ON o.CustomerID = c.CustomerID {where}";
            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            // 2. Truy vấn dữ liệu
            string sql = $@"
        SELECT o.*, e.FullName AS EmployeeName, c.CustomerName, c.Phone as CustomerPhone
        FROM Orders o
        LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
        LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
        {where}
        ORDER BY o.OrderTime DESC 
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<OrderViewInfo>(sql, parameters);
            result.DataItems = data.ToList();
            return result;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT o.*,
                       e.FullName AS EmployeeName,
                       c.CustomerName,
                       c.ContactName AS CustomerContactName,
                       c.Email AS CustomerEmail,
                       c.Phone AS CustomerPhone,
                       c.Address AS CustomerAddress,
                       s.ShipperName,
                       s.Phone AS ShipperPhone
                FROM Orders o
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE o.OrderID = @OrderID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { OrderID = orderID });
        }

        /// <summary>
        /// Thêm mới một đơn hàng
        /// </summary>
        public async Task<int> AddAsync(Order data)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            // Chỉnh sửa SQL: Sử dụng SCOPE_IDENTITY() để lấy mã vừa sinh ra từ cột IDENTITY
            string sql = @"
        INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress,
                           EmployeeID, AcceptTime, ShipperID, ShippedTime, FinishedTime, Status)
        VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress,
               @EmployeeID, @AcceptTime, @ShipperID, @ShippedTime, @FinishedTime, @Status);
        
        SELECT SCOPE_IDENTITY();";

            // Thực thi và ép kiểu trả về thành int để đảm bảo lấy đúng ID mới nhất
            var result = await connection.ExecuteScalarAsync(sql, data);
            return Convert.ToInt32(result);
        }

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE Orders
                SET CustomerID = @CustomerID,
                    DeliveryProvince = @DeliveryProvince,
                    DeliveryAddress = @DeliveryAddress,
                    EmployeeID = @EmployeeID,
                    AcceptTime = @AcceptTime,
                    ShipperID = @ShipperID,
                    ShippedTime = @ShippedTime,
                    FinishedTime = @FinishedTime,
                    Status = @Status
                WHERE OrderID = @OrderID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa đơn hàng (xóa chi tiết trước, sau đó xóa đơn hàng)
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            await connection.ExecuteAsync(
                "DELETE FROM OrderDetails WHERE OrderID=@OrderID",
                new { OrderID = orderID });

            int rows = await connection.ExecuteAsync(
                "DELETE FROM Orders WHERE OrderID=@OrderID",
                new { OrderID = orderID });

            return rows > 0;
        }

        /// <summary>
        /// Lấy danh sách các mặt hàng thuộc một đơn hàng
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT d.*, p.ProductName, p.Unit, p.Photo
                FROM OrderDetails d
                JOIN Products p ON d.ProductID = p.ProductID
                WHERE d.OrderID = @OrderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một mặt hàng trong đơn hàng
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT d.*, p.ProductName, p.Unit, p.Photo
                FROM OrderDetails d
                JOIN Products p ON d.ProductID = p.ProductID
                WHERE d.OrderID=@OrderID AND d.ProductID=@ProductID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql,
                new { OrderID = orderID, ProductID = productID });
        }

        /// <summary>
        /// Thêm một mặt hàng vào đơn hàng
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                INSERT INTO OrderDetails(OrderID,ProductID,Quantity,SalePrice)
                VALUES(@OrderID,@ProductID,@Quantity,@SalePrice)";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của mặt hàng trong đơn hàng
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE OrderDetails
                SET Quantity=@Quantity,
                    SalePrice=@SalePrice
                WHERE OrderID=@OrderID AND ProductID=@ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi đơn hàng
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails
                           WHERE OrderID=@OrderID AND ProductID=@ProductID";

            int rows = await connection.ExecuteAsync(sql,
                new { OrderID = orderID, ProductID = productID });

            return rows > 0;
        }
    }
}