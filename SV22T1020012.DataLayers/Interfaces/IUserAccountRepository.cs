using SV22T1020012.Models.Security;

namespace SV22T1020012.DataLayers.Interfaces
{
    public interface IUserAccountRepository
    {
        Task<UserAccount?> AuthorizeAsync(string userName, string password);

        Task<bool> ChangePasswordAsync(string userName, string password);

        Task<bool> RegisterAsync(UserAccount data, string password);

        // Hàm này dùng để thực thi lệnh UPDATE vào DB
        Task<bool> UpdateInformationAsync(string userName, string customerName, string contactName, string phone, string email);

        // SỬA TẠI ĐÂY: Trả về UserAccount để BusinessLayer có dữ liệu so sánh
        Task<UserAccount?> GetByEmailAsync(string email);
    }
}