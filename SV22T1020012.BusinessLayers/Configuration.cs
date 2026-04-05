namespace SV22T1020012.BusinessLayers
{
    /// <summary>
    /// Lớp lưu giữ các thông tin cấu hình sử dụng trong Business Layer
    /// </summary>
    public static class Configuration
    {
        private static string _connectionString = "";

        /// <summary>
        /// Hàm có chức năng kowir tạo cấu hình co Business Layer
        /// Hàm này phải được gọi trước khi chạy ứng dụng
        /// </summary>
        /// <param name="connectionString"></param>
        public static void Initialize(string connectionString)
        {
            _connectionString = connectionString;
        }
        /// <summary>
        /// Lấy chuỗi tham số kết nối đến cơ sở dữ liệu
        /// (Configuration.ConnectionString)
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}
