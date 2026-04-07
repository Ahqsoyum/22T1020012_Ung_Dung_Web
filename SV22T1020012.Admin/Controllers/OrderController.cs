using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020012.Admin;
using SV22T1020012.Admin.AppCodes;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Sales;
using SV22T1020012.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020505.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    public class OrderController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchProductToSale";
        private const string ORDER_SEARCH = "OrderSearchInput"; // Clean Code

        /// <summary>
        /// Nhập đầu vào tìm kiếm, hiển thị kết quả tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả kết quả
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// Giao diện các chức năng hỗ trợ cho nghiệp vụ tạo đơn hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Lập đơn hàng";
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3
                };
            }
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        // =========================================================================
        // HÀM MỚI THÊM: TÌM KIẾM KHÁCH HÀNG BẰNG AJAX
        // =========================================================================
        public async Task<IActionResult> SearchCustomer(string searchValue = "")
        {
            try
            {
                // Khởi tạo đối tượng đầu vào theo đúng cấu trúc của PaginationSearchInput
                var input = new PaginationSearchInput
                {
                    Page = 1,
                    PageSize = 9999, // Lấy số lượng lớn để đổ vào dropdown
                    SearchValue = searchValue ?? ""
                };

                // Gọi hàm bất đồng bộ với từ khóa await
                var result = await PartnerDataService.ListCustomerAsync(input);

                // PagedResult thường có thuộc tính Data (hoặc Items) chứa danh sách kết quả. 
                // Trả về thẳng danh sách này để giao diện (như Select2/Dropdown) dễ dàng đọc.
                // Bạn có thể thay đổi 'result.Data' thành thuộc tính tương ứng trong class PagedResult của bạn.
                return Json(result.DataItems);
            }
            catch
            {
                return Json(new object[] { }); // Trả về mảng rỗng nếu có lỗi
            }
        }
        // =========================================================================

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm mặt hàng vào giỏ
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));

            if (price < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không hợp lệ"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng hiện đã ngưng bán"));

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Hiển thị thông tin chi tiết của một đơn hàng
        /// </summary> 
        public async Task<IActionResult> Detail(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng trong giỏ hàng
        /// </summary>
        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item); // PartialView Không dùng Layout
        }

        public async Task<IActionResult> UpdateCartItem(int productID, int quantity)
        {
            if (productID <= 0)
                return Json(new ApiResult(0, "ProductID không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải > 0"));

            if (quantity > 100)
                return Json(new ApiResult(0, "Số lượng quá lớn"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Sản phẩm không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng đã ngưng bán"));

            try
            {
                decimal salePrice = product.Price; // lấy từ DB
                ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
                return Json(new ApiResult(1, ""));
            }
            catch
            {
                return Json(new ApiResult(0, "Lỗi hệ thống"));
            }
        }

        /// <summary>
        /// Xóa mặt hàng ra khỏi giỏ hàng hoặc đơn hàng
        /// </summary>
        public IActionResult DeleteCartItem(int productId = 0)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1, ""));
            }

            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1, ""));
            }
            return PartialView();
        }

        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống, không lập được đơn hàng"));

            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành"));

            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            if (customerID != 0)
            {
                var customer = await PartnerDataService.GetCustomerAsync(customerID);
                if (customer == null)
                    return Json(new ApiResult(0, "Khách hàng không tồn tại"));
            }

            try
            {
                var order = new Order()
                {
                    CustomerID = customerID == 0 ? null : customerID,
                    DeliveryProvince = province,
                    DeliveryAddress = address
                };

                int orderID = await SalesDataService.AddOrderAsync(order);

                if (orderID <= 0)
                    return Json(new ApiResult(0, "Không tạo được đơn hàng"));

                foreach (var item in cart)
                {
                    item.OrderID = orderID;
                    await SalesDataService.AddDetailAsync(item);
                }

                ShoppingCartService.ClearCart();
                return Json(new ApiResult(orderID, ""));
            }
            catch
            {
                return Json(new ApiResult(0, "Lỗi hệ thống"));
            }
        }

        // =========================================================================
        // CÁC CHỨC NĂNG XỬ LÝ TRẠNG THÁI ĐƠN HÀNG (GET VÀ POST)
        // =========================================================================

        /// <summary>
        /// Giao diện Duyệt chấp nhận đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Accept(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý duyệt đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Accept(int id, IFormCollection form)
        {
            // TODO: Thay thế ID bằng mã nhân viên đang đăng nhập thực tế
            int employeeID = 1;

            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Giao diện chọn người giao hàng
        /// </summary>
        [HttpGet]
        public IActionResult Shipping(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý chuyển giao hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID <= 0)
            {
                return Json(new ApiResult(0, "Vui lòng chọn người giao hàng"));
            }

            await SalesDataService.ShipOrderAsync(id, shipperID);
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Giao diện Hoàn tất đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Finish(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý Hoàn tất đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Finish(int id, IFormCollection form)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Giao diện Từ chối đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Reject(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý Từ chối đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Reject(int id, IFormCollection form)
        {
            // TODO: Thay thế ID bằng mã nhân viên đang đăng nhập thực tế
            int employeeID = 1;

            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Giao diện Hủy đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Cancel(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý Hủy đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Cancel(int id, IFormCollection form)
        {
            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Giao diện Xóa đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Delete(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Xử lý Xóa đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id, IFormCollection form)
        {
            await SalesDataService.DeleteOrderAsync(id);
            return RedirectToAction("Index"); // Xóa xong phải về Index vì đơn hàng không còn để xem Detail
        }

        // =========================================================================
        // CÁC CHỨC NĂNG SỬA/XÓA CHI TIẾT ĐƠN HÀNG (MẶT HÀNG TRONG ĐƠN)
        // =========================================================================

        /// <summary>
        /// Giao diện cập nhật thông tin chi tiết đơn hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> EditDetail(int id = 0, int productId = 0)
        {
            var model = await SalesDataService.GetDetailAsync(id, productId);
            if (model == null)
                return RedirectToAction("Index");

            return PartialView(model);
        }

        /// <summary>
        /// Xử lý cập nhật chi tiết đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateDetail(int orderId, int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));

            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            OrderDetail data = new OrderDetail()
            {
                OrderID = orderId,
                ProductID = productId,
                Quantity = quantity,
                SalePrice = salePrice
            };

            await SalesDataService.UpdateDetailAsync(data);
            return RedirectToAction("Detail", new { id = orderId });
        }

        /// <summary>
        /// Giao diện xóa chi tiết đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult DeleteDetail(int id = 0, int productId = 0)
        {
            ViewBag.OrderID = id;
            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xử lý xóa chi tiết đơn hàng
        /// </summary>
        [HttpPost]
        [ActionName("DeleteDetail")]
        public async Task<IActionResult> DeleteDetailConfirm(int orderId, int productId)
        {
            await SalesDataService.DeleteDetailAsync(orderId, productId);
            return RedirectToAction("Detail", new { id = orderId });
        }
    }
}