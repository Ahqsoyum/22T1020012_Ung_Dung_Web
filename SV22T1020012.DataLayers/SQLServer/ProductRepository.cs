using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Common;
using System.Data;

namespace SV22T1020012.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho mặt hàng (Product), thuộc tính và ảnh của mặt hàng trên SQL Server.
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách mặt hàng có hỗ trợ Sắp xếp (SortOrder)
        /// </summary>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            var result = new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                string searchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%";

                var parameters = new
                {
                    searchValue,
                    categoryID = input.CategoryID,
                    supplierID = input.SupplierID,
                    minPrice = input.MinPrice,
                    maxPrice = input.MaxPrice,
                    sortOrder = input.SortOrder ?? "", // Nhận tham số sắp xếp
                    isSellingOnly = input.IsSellingOnly,
                    offset = (input.Page - 1) * input.PageSize,
                    pageSize = input.PageSize
                };

                // 1. Câu lệnh đếm tổng số dòng
                string countSql = @"SELECT COUNT(*) 
                        FROM Products 
                        WHERE (@searchValue = '' OR ProductName LIKE @searchValue)
                          AND (@categoryID = 0 OR CategoryID = @categoryID)
                          AND (@supplierID = 0 OR SupplierID = @supplierID)
                          AND (Price >= @minPrice)
                          AND (@maxPrice <= 0 OR Price <= @maxPrice)
                          AND (@isSellingOnly = 0 OR IsSelling = 1)";

                result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

                // 2. Câu lệnh lấy dữ liệu có xử lý ORDER BY động
                // Sử dụng CASE WHEN trong ORDER BY để xử lý SortOrder từ client gửi lên
                string listSql = @"SELECT * FROM Products 
                   WHERE (@searchValue = '' OR ProductName LIKE @searchValue)
                     AND (@categoryID = 0 OR CategoryID = @categoryID)
                     AND (@supplierID = 0 OR SupplierID = @supplierID)
                     AND (Price >= @minPrice)
                     AND (@maxPrice <= 0 OR Price <= @maxPrice) -- Logic này ổn nếu @maxPrice nhận đúng số
                     AND (@isSellingOnly = 0 OR IsSelling = 1)
                       ORDER BY 
                         CASE WHEN @sortOrder = 'price_asc' THEN Price END ASC,
                         CASE WHEN @sortOrder = 'price_desc' THEN Price END DESC,
                         CASE WHEN @sortOrder = '' THEN ProductID END DESC
                       OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";

                var list = await connection.QueryAsync<Product>(listSql, parameters);
                result.DataItems = list.ToList();
            }

            return result;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM Products WHERE ProductID = @productID";
                return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
            }
        }

        public async Task<int> AddAsync(Product data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO Products(ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                               VALUES(@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                               SELECT SCOPE_IDENTITY();";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE Products 
                               SET ProductName = @ProductName,
                                   ProductDescription = @ProductDescription,
                                   SupplierID = @SupplierID,
                                   CategoryID = @CategoryID,
                                   Unit = @Unit,
                                   Price = @Price,
                                   Photo = @Photo,
                                   IsSelling = @IsSelling
                               WHERE ProductID = @ProductID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                // Thiết lập kết nối
                await connection.OpenAsync();

                // Sử dụng Transaction để đảm bảo tính toàn vẹn: 
                // Hoặc là xóa hết, hoặc là không xóa gì nếu có lỗi xảy ra.
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Xóa các thuộc tính liên quan
                        string deleteAttributesSql = "DELETE FROM ProductAttributes WHERE ProductID = @productID";
                        await connection.ExecuteAsync(deleteAttributesSql, new { productID }, transaction);

                        // 2. Xóa các ảnh liên quan
                        string deletePhotosSql = "DELETE FROM ProductPhotos WHERE ProductID = @productID";
                        await connection.ExecuteAsync(deletePhotosSql, new { productID }, transaction);

                        // 3. Cuối cùng mới xóa mặt hàng chính
                        string deleteProductSql = "DELETE FROM Products WHERE ProductID = @productID";
                        int rowsAffected = await connection.ExecuteAsync(deleteProductSql, new { productID }, transaction);

                        // Xác nhận hoàn tất mọi thao tác
                        transaction.Commit();

                        return rowsAffected > 0;
                    }
                    catch (Exception)
                    {
                        // Nếu có bất kỳ lỗi nào (ví dụ đang có đơn hàng), hủy bỏ các lệnh xóa trên
                        transaction.Rollback();
                        throw; // Đẩy lỗi ra ngoài để Controller xử lý hiển thị trang lỗi
                    }
                }
            }
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM OrderDetails WHERE ProductID = @productID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { productID });
            }
        }

        // --- PHẦN XỬ LÝ THUỘC TÍNH (ATTRIBUTES) ---

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder";
                var list = await connection.QueryAsync<ProductAttribute>(sql, new { productID });
                return list.ToList();
            }
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID";
                return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
            }
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                               VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                               SELECT SCOPE_IDENTITY();";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE ProductAttributes 
                               SET AttributeName = @AttributeName, 
                                   AttributeValue = @AttributeValue, 
                                   DisplayOrder = @DisplayOrder
                               WHERE AttributeID = @AttributeID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "DELETE FROM ProductAttributes WHERE AttributeID = @attributeID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { attributeID });
                return rowsAffected > 0;
            }
        }

        // --- PHẦN XỬ LÝ ẢNH (PHOTOS) ---

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder";
                var list = await connection.QueryAsync<ProductPhoto>(sql, new { productID });
                return list.ToList();
            }
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE PhotoID = @photoID";
                return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
            }
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                               VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                               SELECT SCOPE_IDENTITY();";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE ProductPhotos 
                               SET Photo = @Photo, 
                                   Description = @Description, 
                                   DisplayOrder = @DisplayOrder, 
                                   IsHidden = @IsHidden
                               WHERE PhotoID = @PhotoID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "DELETE FROM ProductPhotos WHERE PhotoID = @photoID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { photoID });
                return rowsAffected > 0;
            }
        }
    }
}