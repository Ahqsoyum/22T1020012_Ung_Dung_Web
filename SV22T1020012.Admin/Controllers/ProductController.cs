using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Common;

namespace SV22T1020012.Admin.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng liên quan đến mặt hàng
    /// </summary>
    public class ProductController : Controller
    {
        //private const int PAGESIZE = 7; // Hard Code chỉ phù hợp cho test khi code chứ nó không tối ưu khi giao cho khách hàng
        /// <summary>
        /// Tên của biến dùng để lưu điều kiện tìm kiếm khách hàng trong Session
        /// </summary>
        private const string PRODUCT_SEARCH = "ProductSearchInput"; // Clean Code
        /// <summary>
        /// Nhập đầu vào tìm kiếm, hiển thị kết quả tìm kiếm
        /// </summary>
        /// <returns></returns>3
        public async Task<IActionResult> Index()
        {
            // 1. Lấy session cũ
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = string.Empty,
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            ViewBag.Categories = (await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput())).DataItems;
            ViewBag.Suppliers = (await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput())).DataItems;
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả kết quả
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Tìm kiếm và trả kết quả
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            // Khi người dùng nhấn nút tìm kiếm hoặc chuyển trang:
            // 1. Thực hiện truy vấn (Tầng DAO của bạn phải xử lý WHERE Price BETWEEN MinPrice AND MaxPrice)
            var result = await CatalogDataService.ListProductsAsync(input);

            // 2. Lưu lại "trạng thái" mới nhất vào Session (Bao gồm cả khoảng giá người dùng vừa nhập)
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            return PartialView(result);
        }

        public IActionResult Detail(int id)
        {
            return View();
        }

        /// <summary>
        /// Bổ sung mặt hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung sản phẩm mới";
            return View("Edit");
        }
        /// <summary>
        ///  Cập nhật mặt hàng và các dữ liệu liên quan ( thuộc tính, ảnh )
        /// </summary>
        /// <param name="id">Mã mặt hàng cần cập nhật</param>
        /// <returns></returns>
        public IActionResult Edit(int id)
        {
            ViewBag.Title = "Cập nhật sản phẩm mới";
            return View();
        }
        /// <summary>
        /// Xóa mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xóa</param>
        /// <returns></returns>
        public IActionResult Delete(int id)
        {
            return View();
        }
        /// <summary>
        /// Hiển thị danh sách thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần lấy thuộc tính</param>
        /// <returns></returns>
        public IActionResult ListAttributes(int id)
        {
            return View();
        }
        /// <summary>
        /// Bổ sung thuộc tính cho mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần bổ sung thuộc tính</param>
        /// <returns></returns>
        public IActionResult CreateAttribute(int id)
        {
            ViewBag.Title = "Bổ sung thuộc tính mới";
            return View("EditAttribute");
        }
        /// <summary>
        /// Cập nhật thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có thuộc tính cần cập nhật</param>
        /// <param name="attributeId">Mã thuộc tính cần cập nhật</param>
        /// <returns></returns>
        public IActionResult EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật thuộc tính mới";
            return View();
        }
        /// <summary>
        /// Xóa 1 thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có thuộc tính cần xóa</param>
        /// <param name="attributeId">Mã thuộc tính cần xóa</param>
        /// <returns></returns>
        public IActionResult DeleteAttribute(int id, long attributeId)
        {
            return RedirectToAction("Edit", new {id});
        }
        /// <summary>
        /// Hiển thị danh sách của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần lấy danh sách ảnh</param>
        /// <returns></returns>
        public IActionResult ListPhotos(int id)
        {
            return View();
        }
        /// <summary>
        /// Bổ sung ảnh cho mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần bổ sung ảnh</param>
        /// <returns></returns>
        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung ảnh mới";
            return View("EditPhoto");
        }
        /// <summary>
        /// Cập nhật ảnh của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có ảnh cần cập nhật</param>
        /// <param name="photoId">Mã ảnh cần cập nhật</param>
        /// <returns></returns>
        public IActionResult EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật ảnh mới";
            return View();
        }
        /// <summary>
        /// Xóa ảnh của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có ảnh cần xóa</param>
        /// <param name="photoId">Mã của ảnh cần xóa</param>
        /// <returns></returns>
        public IActionResult DeletePhoto(int id, long photoId)
        {
            return RedirectToAction("Edit", new {id});
        }
    }
}
