using SV22T1020012.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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

            if(string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) { 
                ModelState.AddModelError("Error", "Nhập tên và mật khẩu");
                return View();
            }

            string hasedPassword = CryptHelper.HashMD5(password);

            //TODO: Lấy thông tin tài khoản dựa vào ten đăng nhập
            //var userAccount = await SecuriDataService.AuthenticateEmployeeAsync(username, hasedPassword); <- Giả lập tạm về làm thêm

            //Giả lập tạm (bỏ và thay bởi lệnh phía trên )
            var userAccount = new UserAccount()
            {
                UserId = "1",
                UserName = username,
                DisplayName = "Nguyen Van A",
                Email = username,
                Photo = "nophoto.png",
                RoleNames = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}" //"admin,sales"
            };
            if (userAccount == null) 
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại");
                return View();
            }

            //Thông tin đăng nhập hợp lệ

            //Chuẩn bị thông tin mà sẽ ghi lên "giấy chứng nhận"
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').ToList()
            };

            //Tạo ra giấy chứng nhận (ClaimPrincipal)
            var principal = userData.CreatePrincipal();

            //Trao giấy chứng nhận cho phía Client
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
        public IActionResult ChangePassword()
        {
            return View();
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
