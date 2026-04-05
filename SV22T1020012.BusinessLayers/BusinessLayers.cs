using SV22T1020012.DataLayers;
using SV22T1020012.DataLayers.Interfaces;
using SV22T1020012.DataLayers.SQLServer;
using SV22T1020012.Models.Security;

namespace SV22T1020012.BusinessLayers
{
    public static class UserAccountService
    {
        private static readonly IUserAccountRepository userAccountDB;

        static UserAccountService()
        {
            userAccountDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
            => await userAccountDB.AuthorizeAsync(userName, password);

        public static async Task<bool> ChangePasswordAsync(string userName, string password)
            => await userAccountDB.ChangePasswordAsync(userName, password);

        public static async Task<UserAccount?> GetByEmailAsync(string email)
            => await userAccountDB.GetByEmailAsync(email);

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
        /// Logic xử lý cập nhật thông tin: Nếu trường nào để trống thì lấy lại dữ liệu cũ từ DB
        /// </summary>
        public static async Task<bool> UpdateInformationAsync(ChangeInformationInput input)
        {
            // 1. Lấy thông tin hiện tại từ Database
            var currentUser = await userAccountDB.GetByEmailAsync(input.CurrentEmail);
            if (currentUser == null) return false;

            // 2. Kiểm tra và giữ lại giá trị cũ nếu input mới để trống (null hoặc whitespace)
            string finalEmail = string.IsNullOrWhiteSpace(input.NewEmail) ? input.CurrentEmail : input.NewEmail;
            string finalCustomerName = string.IsNullOrWhiteSpace(input.CustomerName) ? currentUser.DisplayName : input.CustomerName;
            string finalPhone = string.IsNullOrWhiteSpace(input.Phone) ? currentUser.UserId : input.Phone;

            // ContactName thường mặc định theo CustomerName nếu không nhập riêng
            string finalContactName = string.IsNullOrWhiteSpace(input.ContactName) ? finalCustomerName : input.ContactName;

            // 3. Thực hiện cập nhật xuống DB
            return await userAccountDB.UpdateInformationAsync(input.CurrentEmail, finalCustomerName, finalContactName, finalPhone, finalEmail);
        }
    }
}