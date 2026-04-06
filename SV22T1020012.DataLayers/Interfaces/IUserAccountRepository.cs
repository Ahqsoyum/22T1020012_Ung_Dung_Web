using SV22T1020012.Models.Security;

namespace SV22T1020012.DataLayers.Interfaces
{
    /// <summary>
    /// Giao diện định nghĩa các phép toán quản lý tài khoản người dùng
    /// </summary>
    public interface IUserAccountRepository
    {
        #region Khách hàng (Dành cho Shop)

        /// <summary>
        /// Xác thực tài khoản khách hàng
        /// </summary>
        Task<UserAccount?> AuthorizeAsync(string userName, string password);

        /// <summary>
        /// Đổi mật khẩu cho khách hàng
        /// </summary>
        Task<bool> ChangePasswordAsync(string userName, string password);

        /// <summary>
        /// Đăng ký tài khoản khách hàng mới
        /// </summary>
        Task<bool> RegisterAsync(UserAccount data, string password);

        /// <summary>
        /// Cập nhật thông tin cá nhân khách hàng
        /// </summary>
        Task<bool> UpdateInformationAsync(string userName, string customerName, string contactName, string phone, string email);

        /// <summary>
        /// Lấy thông tin khách hàng dựa trên Email
        /// </summary>
        Task<UserAccount?> GetByEmailAsync(string email);

        #endregion

        #region Nhân viên (Dành cho Admin)

        /// <summary>
        /// Xác thực tài khoản nhân viên (Dựa trên bảng Employees)
        /// </summary>
        Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string password);

        /// <summary>
        /// Đổi mật khẩu cho nhân viên
        /// </summary>
        Task<bool> ChangeEmployeePasswordAsync(string userName, string password);

        #endregion
    }
}