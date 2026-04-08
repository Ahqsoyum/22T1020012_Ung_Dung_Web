using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Common;
using System.Globalization;

namespace SV22T1020012.Admin.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Nạp dữ liệu cho các dropdownlist (Loại hàng, Nhà cung cấp)
        /// </summary>
        private async Task LoadData()
        {
            ViewBag.Categories = (await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput() { PageSize = -1 })).DataItems;
            ViewBag.Suppliers = (await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput() { PageSize = -1 })).DataItems;
        }

        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH) ?? new ProductSearchInput()
            {
                Page = 1,
                PageSize = ApplicationContext.PageSize,
                SearchValue = string.Empty,
                CategoryID = 0,
                SupplierID = 0
            };
            await LoadData();
            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng mới";
            await LoadData();
            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true,
                Photo = "nophoto.png"
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            // Lấy thêm danh sách ảnh và thuộc tính để hiển thị ở các bảng bên dưới
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            await LoadData();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Save(Product data, string PriceStr, IFormFile? uploadPhoto)
        {
            // Xử lý chuyển đổi giá tiền
            if (decimal.TryParse(PriceStr, NumberStyles.Any, new CultureInfo("vi-VN"), out decimal price))
                data.Price = price;

            // Kiểm tra lỗi đầu vào cơ bản
            if (string.IsNullOrWhiteSpace(data.ProductName)) ModelState.AddModelError(nameof(data.ProductName), "Tên không được trống");
            if (data.CategoryID <= 0) ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

            // NẾU CÓ LỖI (BỎ TRỐNG HOẶC DỮ LIỆU SAI)
            if (!ModelState.IsValid)
            {
                // 1. Cấp lại Title cho giao diện dựa vào việc đang thêm mới hay cập nhật
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng mới" : "Cập nhật thông tin mặt hàng";

                // 2. Nếu là giao diện cập nhật (ProductID > 0), phải load lại danh sách ảnh và thuộc tính 
                // để 2 bảng bên dưới (ListPhotos, ListAttributes) không bị lỗi hiển thị
                if (data.ProductID > 0)
                {
                    ViewBag.Photos = await CatalogDataService.ListPhotosAsync(data.ProductID);
                    ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);
                }

                // 3. Load lại Dropdown Loại hàng và Nhà cung cấp
                await LoadData();

                return View("Edit", data);
            }

            // Xử lý ảnh đại diện
            if (uploadPhoto != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create)) await uploadPhoto.CopyToAsync(stream);
                data.Photo = fileName;
            }

            if (data.ProductID == 0) await CatalogDataService.AddProductAsync(data);
            else await CatalogDataService.UpdateProductAsync(data);

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            // Trường hợp người dùng xác nhận xóa (Gửi POST từ Form)
            if (Request.Method == "POST")
            {
                // Thực hiện xóa ảnh vật lý trên server nếu cần (tùy chọn)
                var product = await CatalogDataService.GetProductAsync(id);
                if (product != null && product.Photo != "product.png")
                {
                    string path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", product.Photo);
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }

                // Xóa trong Database
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            // Trường hợp hiển thị trang xác nhận xóa (GET)
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            // Kiểm tra xem sản phẩm có đang liên kết với đơn hàng nào không
            // Sử dụng hàm IsUsedProductAsync mà bạn đã có trong Service
            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);

            return View(model);
        }

        // ======================== QUẢN LÝ ẢNH ========================
        public async Task<IActionResult> Photo(int id, string method, long photoId = 0)
        {
            switch (method)
            {
                case "add":
                    ViewBag.Title = "Bổ sung ảnh cho mặt hàng";
                    // Chỉ định rõ View "EditPhoto" thay vì để mặc định tìm "Photo"
                    return View("EditPhoto", new ProductPhoto { ProductID = id, DisplayOrder = 1, IsHidden = false });
                case "edit":
                    ViewBag.Title = "Cập nhật ảnh của mặt hàng";
                    var photo = await CatalogDataService.GetPhotoAsync(photoId);
                    if (photo == null) return RedirectToAction("Edit", new { id });
                    return View("EditPhoto", photo); // Chỉ định rõ View "EditPhoto"
                case "delete":
                    if (Request.Method == "GET")
                    {
                        var model = await CatalogDataService.GetPhotoAsync(photoId);
                        if (model == null) return RedirectToAction("Edit", new { id });

                        // Cần chỉ định rõ tên View là "DeletePhoto"
                        return View("DeletePhoto", model);
                    }
                    // Khi bấm nút "Xác nhận xóa" trên View, Form sẽ gửi POST vào đây
                    await CatalogDataService.DeletePhotoAsync(photoId);
                    return RedirectToAction("Edit", new { id });
                default:
                    return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            // 1. Kiểm tra dữ liệu
            if (string.IsNullOrWhiteSpace(data.Description))
                ModelState.AddModelError(nameof(data.Description), "Vui lòng nhập mô tả ảnh");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PhotoID == 0 ? "Bổ sung ảnh" : "Cập nhật ảnh";
                return View("EditPhoto", data);
            }

            // 2. Xử lý file ảnh nếu có upload mới
            if (uploadPhoto != null)
            {
                string fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                string path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            // 3. Lưu vào DB
            if (data.PhotoID == 0) await CatalogDataService.AddPhotoAsync(data);
            else await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        // ======================== QUẢN LÝ THUỘC TÍNH ========================
        public async Task<IActionResult> Attribute(int id, string method, long attributeId = 0)
        {
            switch (method)
            {
                case "add":
                    ViewBag.Title = "Bổ sung thuộc tính cho mặt hàng";
                    return View("EditAttribute", new ProductAttribute { ProductID = id, DisplayOrder = 1 });
                case "edit":
                    ViewBag.Title = "Cập nhật thuộc tính của mặt hàng";
                    var attr = await CatalogDataService.GetAttributeAsync(attributeId);
                    if (attr == null) return RedirectToAction("Edit", new { id });
                    return View("EditAttribute", attr); // Chỉ định rõ View "EditAttribute"
                case "delete":
                    if (Request.Method == "GET")
                    {
                        var model = await CatalogDataService.GetAttributeAsync(attributeId);
                        if (model == null) return RedirectToAction("Edit", new { id });
                        return View("DeleteAttribute", model); // Chỉ định rõ tên View
                    }
                    await CatalogDataService.DeleteAttributeAsync(attributeId);
                    return RedirectToAction("Edit", new { id });
                default:
                    return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            // 1. Kiểm tra dữ liệu
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";
                return View("EditAttribute", data);
            }

            // 2. Lưu vào DB
            if (data.AttributeID == 0) await CatalogDataService.AddAttributeAsync(data);
            else await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }
    }
}