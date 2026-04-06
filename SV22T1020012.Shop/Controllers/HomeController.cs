using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Common;

namespace SV22T1020012.Shop.Controllers
{
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index(string searchValue = "")
        {
            // Thiết lập tham số tìm kiếm: Lấy trang 1, 8 sản phẩm mỗi trang
            var input = new ProductSearchInput()
            {
                Page = 1,
                PageSize = 8,
                SearchValue = searchValue ?? ""
            };

            var result = await CatalogDataService.ListProductsAsync(input);

            // Truyền từ khóa tìm kiếm lại View để hiển thị nếu cần
            ViewBag.SearchValue = searchValue;

            return View(result.DataItems); // Trả về List<Product>
        }

        public IActionResult About()
        {
            ViewData["Title"] = "Giới thiệu";
            return View();
        }

        public IActionResult Contact()
        {
            ViewData["Title"] = "Liên hệ";
            return View();
        }
    }
}