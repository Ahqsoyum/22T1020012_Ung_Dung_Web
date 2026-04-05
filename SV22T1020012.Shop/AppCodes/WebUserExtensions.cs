using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Text.Json;

namespace SV22T1020012.Shop
{
    /// <summary>
    /// Cấu trúc dữ liệu người dùng lưu trong Cookie/Principal
    /// </summary>
    public class WebUserData
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? Photo { get; set; }
        public List<string>? Roles { get; set; }

        /// <summary>
        /// Tạo Principal dựa trên thông tin người dùng để thực hiện SignIn
        /// </summary>
        public ClaimsPrincipal CreatePrincipal()
        {
            var claims = new List<Claim>
            {
                new Claim(nameof(UserId), UserId ?? ""),
                new Claim(nameof(UserName), UserName ?? ""),
                new Claim(nameof(DisplayName), DisplayName ?? ""),
                new Claim(nameof(Email), Email ?? ""),
                new Claim(nameof(Photo), Photo ?? "")
            };

            if (Roles != null)
            {
                foreach (var r in Roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, r));
                }
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }

    /// <summary>
    /// Các phương thức mở rộng cho User (ClaimsPrincipal) và Session
    /// </summary>
    public static class WebUserExtensions
    {
        #region ClaimsPrincipal Extensions (Authentication)

        /// <summary>
        /// Lấy thông tin người dùng đã đăng nhập từ Principal
        /// </summary>
        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
        {
            if (principal.Identity == null || !principal.Identity.IsAuthenticated)
                return null;

            return new WebUserData
            {
                UserId = principal.FindFirstValue(nameof(WebUserData.UserId)),
                UserName = principal.FindFirstValue(nameof(WebUserData.UserName)),
                DisplayName = principal.FindFirstValue(nameof(WebUserData.DisplayName)),
                Email = principal.FindFirstValue(nameof(WebUserData.Email)),
                Photo = principal.FindFirstValue(nameof(WebUserData.Photo))
            };
        }

        #endregion

        #region ISession Extensions (JSON Serialization for Cart)

        /// <summary>
        /// Lưu đối tượng vào Session dưới dạng chuỗi JSON
        /// </summary>
        public static void SetJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        /// <summary>
        /// Lấy đối tượng từ Session bằng cách giải mã chuỗi JSON
        /// </summary>
        public static T? GetJson<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }

        #endregion
    }
}