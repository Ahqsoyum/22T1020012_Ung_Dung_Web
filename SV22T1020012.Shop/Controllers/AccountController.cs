using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Security;

namespace SV22T1020012.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login() => View();

        /// <summary>
        /// Xử lý đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginInput input)
        {
            if (!ModelState.IsValid) return View(input);

            var userAccount = await UserAccountService.AuthorizeAsync(input.Username, CryptHelper.HashMD5(input.Password));

            if (userAccount == null)
            {
                ModelState.AddModelError("Password", "Email hoặc mật khẩu không chính xác.");
                return View(input);
            }

            // Thiết lập Claims (Lưu thông tin vào Cookie)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, userAccount.UserName),
                new Claim("UserId", userAccount.UserId),
                new Claim("DisplayName", userAccount.DisplayName),
                new Claim("Photo", userAccount.Photo ?? "nophoto.png"),
                new Claim(ClaimTypes.Role, userAccount.RoleNames)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Giao diện đăng ký
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register() => View(new RegisterInput());

        /// <summary>
        /// Xử lý đăng ký
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterInput input)
        {
            if (!ModelState.IsValid) return View(input);

            string hashedPwd = CryptHelper.HashMD5(input.Password);
            bool result = await UserAccountService.RegisterAsync(input, hashedPwd);

            if (result) return RedirectToAction("Login");

            ModelState.AddModelError("Username", "Email hoặc Số điện thoại này đã được sử dụng.");
            return View(input);
        }

        /// <summary>
        /// Giao diện thay đổi thông tin cá nhân
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangeInformation()
        {
            string userName = User.Identity?.Name ?? "";
            // Sử dụng hàm GetByEmailAsync mới để lấy thông tin khách hàng (không cần mật khẩu)
            // Lưu ý: Bạn cần khai báo hàm này trong UserAccountService tương ứng với Repo
            var user = await UserAccountService.GetByEmailAsync(userName);

            var model = new ChangeInformationInput()
            {
                CurrentEmail = userName,
                CustomerName = user?.DisplayName ?? "",
                ContactName = user?.DisplayName ?? "", // Giả định dùng chung tên nếu chưa tách
                Phone = user?.UserId ?? ""
            };
            return View(model);
        }

        /// <summary>
        /// Xử lý thay đổi thông tin cá nhân
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeInformation(ChangeInformationInput input)
        {
            if (!ModelState.IsValid) return View(input);

            // 1. Gọi Service thực hiện cập nhật (Service đã xử lý logic giữ lại dữ liệu cũ nếu input trống)
            bool result = await UserAccountService.UpdateInformationAsync(input);

            if (result)
            {
                // 2. Lấy lại thông tin mới nhất từ Database sau khi Update
                string emailToQuery = string.IsNullOrWhiteSpace(input.NewEmail) ? input.CurrentEmail : input.NewEmail;
                var user = await UserAccountService.GetByEmailAsync(emailToQuery);

                if (user != null)
                {
                    // 3. Cập nhật lại Claims để Header hiển thị đúng CustomerName mới ngay lập tức
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.UserName),
                        new Claim("UserId", user.UserId),
                        new Claim("DisplayName", user.DisplayName), // Đây là CustomerName mới
                        new Claim("Photo", user.Photo ?? "nophoto.png"),
                        new Claim(ClaimTypes.Role, user.RoleNames)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    // Thực hiện ghi đè Cookie xác thực hiện tại
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity));
                }

                ViewBag.Message = "Cập nhật thông tin thành công!";

                // Cập nhật lại CurrentEmail trong model để hiển thị đúng trên Form sau khi đổi Email
                input.CurrentEmail = emailToQuery;
                input.NewEmail = ""; // Xóa ô email mới sau khi đổi xong

                return View(input);
            }

            ModelState.AddModelError("", "Lỗi cập nhật hoặc Email mới đã tồn tại trong hệ thống.");
            return View(input);
        }

        [HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordInput());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
        {
            if (!ModelState.IsValid) return View(input);

            string userName = User.Identity?.Name ?? "";
            var user = await UserAccountService.AuthorizeAsync(userName, CryptHelper.HashMD5(input.OldPassword));

            if (user == null)
            {
                ModelState.AddModelError("OldPassword", "Mật khẩu hiện tại không chính xác.");
                return View(input);
            }

            bool result = await UserAccountService.ChangePasswordAsync(userName, CryptHelper.HashMD5(input.NewPassword));
            if (result)
            {
                ViewBag.Message = "Đổi mật khẩu thành công!";
                return View(new ChangePasswordInput());
            }

            ModelState.AddModelError("", "Có lỗi xảy ra. Vui lòng thử lại.");
            return View(input);
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied() => View();
    }
}