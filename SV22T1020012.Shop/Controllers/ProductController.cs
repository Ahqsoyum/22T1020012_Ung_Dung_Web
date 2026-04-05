using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Common;
using SV22T1020012.Shop;
using SV22T1020012.Models.Catalog;

// Ép kiểu rõ ràng để tránh lỗi nhập nhằng (Ambiguous)
using CommonInput = SV22T1020012.Models.Catalog.ProductSearchInput;

public class ProductController : Controller
{
    private const string PRODUCT_SEARCH = "ProductSearchInput";

    /// <summary>
    /// Giao diện chính của trang sản phẩm
    /// </summary>
    public async Task<IActionResult> Index() // Thêm async Task ở đây
    {
        // Lấy danh sách loại hàng cho Filter Sidebar
        var categoryResult = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
        {
            Page = 1,
            PageSize = -1 // Thường quy ước -1 để lấy tất cả không phân trang
        });

        // Truyền DataItems sang View (Index.cshtml sẽ dùng foreach qua cái này)
        ViewBag.Categories = categoryResult.DataItems;

        var input = ApplicationContext.GetSessionData<CommonInput>(PRODUCT_SEARCH);
        if (input == null)
        {
            input = new CommonInput()
            {
                Page = 1,
                PageSize = 12,
                SearchValue = "",
                CategoryID = 0
            };
        }
        return View(input);
    }

    /// <summary>
    /// Hàm xử lý AJAX tìm kiếm và phân trang
    /// Trả về PartialView (thường là Search.cshtml)
    /// </summary>
    public async Task<IActionResult> Search(CommonInput input)
    {
        // THÊM DÒNG NÀY: Ép buộc chỉ lấy những mặt hàng đang kinh doanh
        input.IsSellingOnly = true;

        // Thực hiện truy vấn dữ liệu từ Business Layer
        var result = await CatalogDataService.ListProductsAsync(input);

        // Lưu lại trạng thái tìm kiếm vào Session
        ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

        return View(result); // Đảm bảo bạn có file Search.cshtml nhận model là PagedResult<Product>
    }

    /// <summary>
    /// Xem chi tiết sản phẩm
    /// </summary>
    public async Task<IActionResult> Detail(int id)
    {
        // 1. Gọi Business Layer để lấy thông tin sản phẩm
        var product = await CatalogDataService.GetProductAsync(id);

        // 2. Nếu không tìm thấy sản phẩm, quay lại trang danh sách
        if (product == null || product.IsSelling == false)
        {
            return RedirectToAction("Index");
        }

        // 3. (Tùy chọn) Lấy thêm ảnh và thuộc tính sản phẩm nếu muốn hiển thị chi tiết hơn
        ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
        ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

        return View(product);
    }
}