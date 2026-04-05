using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.Sales;
using SV22T1020012.Shop;

namespace SV22T1020012.Shop.Controllers
{
    public class CartController : Controller
    {
        /// <summary>
        /// Trang hiển thị danh sách giỏ hàng và form đặt hàng
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            int customerId = int.Parse(userData.UserId);

            // 1. Lấy danh sách hàng trong giỏ từ bảng Cart
            var cartList = await CartDataService.GetCartListAsync(customerId);

            // 2. Lấy danh sách tỉnh thành (cho dropdown địa chỉ)
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            // 3. Lấy danh sách đơn vị vận chuyển từ PartnerDataService
            // Tạo input để lấy toàn bộ danh sách (không lọc, PageSize lớn để lấy hết)
            var shipperInput = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 0, // Giả định PageSize = 0 sẽ lấy tất cả trong DataLayer của bạn
                SearchValue = ""
            };
            var shipperResult = await PartnerDataService.ListShippersAsync(shipperInput);
            ViewBag.Shippers = shipperResult.DataItems;

            return View(cartList);
        }

        /// <summary>
        /// Xử lý thêm sản phẩm hoặc thay đổi số lượng (Cộng dồn)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            try
            {
                var userData = User.GetUserData();
                if (userData == null || string.IsNullOrEmpty(userData.UserId))
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để thực hiện!" });
                }

                if (quantity < 1) quantity = 1;

                int customerId = int.Parse(userData.UserId);
                bool result = await CartDataService.AddToCartAsync(customerId, id, quantity);

                if (result)
                {
                    int totalCount = await CartDataService.GetCartCountAsync(customerId);
                    return Json(new { success = true, count = totalCount });
                }

                return Json(new { success = false, message = "Lỗi khi cập nhật giỏ hàng." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Xử lý ĐẶT HÀNG: Chuyển dữ liệu từ Cart sang Orders
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Checkout(string ReceiverName, string ReceiverPhone,
                                                 string DeliveryProvince, string DeliveryAddress,
                                                 int ShipperID, List<int> selectedProductIds)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");
            int customerId = int.Parse(userData.UserId);

            // 1. Kiểm tra đầu vào
            if (selectedProductIds == null || !selectedProductIds.Any())
            {
                TempData["ErrorMessage"] = "Vui lòng chọn sản phẩm cần đặt.";
                return RedirectToAction("Index");
            }

            if (ShipperID <= 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn đơn vị vận chuyển.";
                return RedirectToAction("Index");
            }

            // 2. Lấy giỏ hàng và lọc món được chọn
            var fullCart = await CartDataService.GetCartListAsync(customerId);
            var checkoutItems = fullCart.Where(x => selectedProductIds.Contains(x.ProductID)).ToList();

            if (!checkoutItems.Any()) return RedirectToAction("Index");

            // 3. Tạo Đơn hàng
            var order = new Order()
            {
                CustomerID = customerId,
                OrderTime = DateTime.Now,
                DeliveryProvince = DeliveryProvince,
                DeliveryAddress = $"{ReceiverName} ({ReceiverPhone}) - {DeliveryAddress}",
                Status = OrderStatusEnum.New,
                EmployeeID = null,
                ShipperID = ShipperID
            };

            // 4. Lưu vào CSDL
            int orderId = await SalesDataService.AddOrderAsync(order);

            if (orderId > 0)
            {
                foreach (var item in checkoutItems)
                {
                    await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderId,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.Price
                    });

                    // 5. Xóa khỏi giỏ hàng
                    await CartDataService.RemoveFromCartAsync(customerId, item.ProductID);
                }

                TempData["SuccessMessage"] = "Đặt hàng thành công!";
                return RedirectToAction("Index", "Order");
            }

            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại.";
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Cập nhật số lượng mới (Tuyệt đối)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateQuantityAbsolute(int id, int quantity)
        {
            var userData = User.GetUserData();
            if (userData == null) return Json(new { success = false });

            int customerId = int.Parse(userData.UserId);

            if (quantity < 1) quantity = 1;
            if (quantity > 999) quantity = 999;

            bool result = await CartDataService.UpdateQuantityAsync(customerId, id, quantity);
            int totalCount = await CartDataService.GetCartCountAsync(customerId);

            return Json(new { success = result, count = totalCount });
        }

        /// <summary>
        /// Xóa 1 sản phẩm khỏi giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Remove(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return Json(new { success = false });

            int customerId = int.Parse(userData.UserId);
            bool result = await CartDataService.RemoveFromCartAsync(customerId, id);
            return Json(new { success = result });
        }

        /// <summary>
        /// Xóa sạch giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Clear()
        {
            var userData = User.GetUserData();
            if (userData == null) return Json(new { success = false });

            int customerId = int.Parse(userData.UserId);
            bool result = await CartDataService.ClearCartAsync(customerId);
            return Json(new { success = result });
        }

        /// <summary>
        /// Lấy tổng số lượng để cập nhật Header
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrEmpty(userData.UserId))
                return Json(new { count = 0 });

            int customerId = int.Parse(userData.UserId);
            int totalCount = await CartDataService.GetCartCountAsync(customerId);
            return Json(new { count = totalCount });
        }
    }
}