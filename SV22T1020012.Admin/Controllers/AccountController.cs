using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SV22T1020012.Admin;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Security;
using System.Threading.Tasks;

namespace SV22T1020012.Admin.Controllers
{
    // Các chức năng liên quan đến tài khoản
    [Authorize]
    public class AccountController : Controller
    {
        [HttpGet]
        // Đăng nhập
        [AllowAnonymous] 
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Nhập tên và mật khẩu");
                return View();
            }

            // Mã hóa mật khẩu người dùng nhập vào để so khớp với DB
            string hashedPassword = CryptHelper.HashMD5(password);

            // Sử dụng Repository để kiểm tra từ bảng Employees
            // Lưu ý: Bạn cần khởi tạo Repository này thông qua Business Layer hoặc gọi trực tiếp tùy cấu trúc dự án
            var userAccount = await UserAccountService.AuthorizeEmployeeAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại (Sai email hoặc mật khẩu)");
                return View();
            }

            // Chuẩn bị thông tin ghi vào Cookie
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').Select(r => r.Trim()).ToList()
            };

            var principal = userData.CreatePrincipal();

            // Cookie admin có thời hạn 7 ngày theo Program.cs của bạn
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        // Đăng xuất
        public async Task<IActionResult> LogoutAsync()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        // Đổi mật khẩu
        // Action này dùng để hiển thị giao diện khi bạn bấm vào menu
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // Action này dùng để xử lý khi người dùng nhấn nút "Đổi mật khẩu"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
        {
            if (!ModelState.IsValid)
                return View(input);

            // Lấy tên đăng nhập từ User Identity (Cookie)
            string userName = User.GetUserData()?.UserName ?? "";

            // Gọi Service xử lý logic
            bool result = await UserAccountService.ChangeEmployeePasswordAsync(userName, input.OldPassword, input.NewPassword);

            if (result)
            {
                // Trả về thông báo thành công
                ViewBag.Message = "Đổi mật khẩu thành công!";
                return View();
            }
            else
            {
                // Sử dụng key rỗng "" để thông báo lỗi này được đưa thẳng lên ValidationSummary (khung đỏ)
                ModelState.AddModelError("", "Mật khẩu cũ không chính xác!");
                return View(input);
            }
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
