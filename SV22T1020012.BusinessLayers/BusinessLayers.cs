using SV22T1020012.Admin;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.DataLayers.SQLServer;
using SV22T1020012.Models.Security;

namespace SV22T1020012.BusinessLayers
{
    /// <summary>
    /// Các dịch vụ xử lý logic liên quan đến tài khoản (Khách hàng và Nhân viên)
    /// </summary>
    public static class UserAccountService
    {
        private static readonly IUserAccountRepository userAccountDB;

        static UserAccountService()
        {
            userAccountDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        #region Business Logic cho Khách hàng

        /// <summary>
        /// Xác thực khách hàng đăng nhập
        /// </summary>
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
            => await userAccountDB.AuthorizeAsync(userName, password);

        /// <summary>
        /// Thay đổi mật khẩu khách hàng
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string userName, string password)
            => await userAccountDB.ChangePasswordAsync(userName, password);

        /// <summary>
        /// Lấy thông tin khách hàng theo email
        /// </summary>
        public static async Task<UserAccount?> GetByEmailAsync(string email)
            => await userAccountDB.GetByEmailAsync(email);

        /// <summary>
        /// Đăng ký tài khoản cho khách hàng mới
        /// </summary>
        public static async Task<bool> RegisterAsync(RegisterInput input, string hashedPwd)
        {
            var userAccount = new UserAccount()
            {
                UserName = input.Username.Trim(),
                DisplayName = input.DisplayName.Trim(),
                Email = input.Username.Trim(),
                UserId = input.Phone.Trim(),
                Photo = "nophoto.png",
                RoleNames = "customer"
            };

            return await userAccountDB.RegisterAsync(userAccount, hashedPwd);
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng: Giữ lại giá trị cũ nếu dữ liệu mới để trống
        /// </summary>
        public static async Task<bool> UpdateInformationAsync(ChangeInformationInput input)
        {
            var currentUser = await userAccountDB.GetByEmailAsync(input.CurrentEmail);
            if (currentUser == null) return false;

            string finalEmail = string.IsNullOrWhiteSpace(input.NewEmail) ? input.CurrentEmail : input.NewEmail;
            string finalCustomerName = string.IsNullOrWhiteSpace(input.CustomerName) ? currentUser.DisplayName : input.CustomerName;
            string finalPhone = string.IsNullOrWhiteSpace(input.Phone) ? currentUser.UserId : input.Phone;
            string finalContactName = string.IsNullOrWhiteSpace(input.ContactName) ? finalCustomerName : input.ContactName;

            return await userAccountDB.UpdateInformationAsync(input.CurrentEmail, finalCustomerName, finalContactName, finalPhone, finalEmail);
        }

        #endregion

        #region Business Logic cho Nhân viên (Admin)

        /// <summary>
        /// Xác thực nhân viên đăng nhập
        /// </summary>
        public static async Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string password)
            => await userAccountDB.AuthorizeEmployeeAsync(userName, password);

        /// <summary>
        /// Thay đổi mật khẩu cho nhân viên
        /// </summary>
        public static async Task<bool> ChangeEmployeePasswordAsync(string userName, string oldPassword, string newPassword)
        {
            // 1. Mã hóa mật khẩu cũ để kiểm tra
            string hashedOld = CryptHelperBusiness.HashMD5(oldPassword);

            // 2. Kiểm tra mật khẩu cũ có khớp trong DB không
            // (Bạn có thể thêm hàm CheckOldPassword vào Repository hoặc dùng AuthorizeEmployeeAsync)
            var check = await userAccountDB.AuthorizeEmployeeAsync(userName, hashedOld);
            if (check == null) return false; // Mật khẩu cũ sai

            // 3. Nếu đúng thì mã hóa mật khẩu mới và cập nhật
            string hashedNew = CryptHelperBusiness.HashMD5(newPassword);
            return await userAccountDB.ChangeEmployeePasswordAsync(userName, hashedNew);
        }

        #endregion
    }
}