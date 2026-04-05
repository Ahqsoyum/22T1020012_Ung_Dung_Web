using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Common;
using SV22T1020012.Models.Sales;
using SV22T1020012.Shop;

namespace SV22T1020012.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const int PAGE_SIZE = 10;

        /// <summary>
        /// Danh sách lịch sử đơn hàng của tôi
        /// </summary>
        public async Task<IActionResult> Index(int page = 1, int status = 0, string searchValue = "")
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            int currentCustomerId = int.Parse(userData.UserId);

            var input = new OrderSearchInput()
            {
                Page = page,
                PageSize = PAGE_SIZE,
                Status = (OrderStatusEnum)status,
                SearchValue = searchValue,
                CustomerID = currentCustomerId // Lọc theo khách hàng đang đăng nhập    
            };

            var result = await SalesDataService.ListOrdersAsync(input);

            ViewBag.CurrentStatus = status;
            ViewBag.SearchValue = searchValue;

            return View(result);
        }

        /// <summary>
        /// Xem chi tiết một đơn hàng (bao gồm danh sách mặt hàng)
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");
            int currentCustomerId = int.Parse(userData.UserId);

            // 1. Lấy thông tin đơn hàng
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            // Kiểm tra bảo mật
            if (order.CustomerID != currentCustomerId) return Forbid();

            // 2. LẤY LẠI STT (CustomerOrderNumber)
            // Truy vấn lại danh sách đơn hàng của khách hàng này để tìm STT đúng của đơn hàng id
            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 1000, // Lấy toàn bộ để đảm bảo tìm thấy vị trí đúng
                Status = 0,   // Tất cả trạng thái
                SearchValue = "",
                CustomerID = currentCustomerId
            };
            var allOrders = await SalesDataService.ListOrdersAsync(input);

            // Tìm đơn hàng này trong danh sách để lấy CustomerOrderNumber
            var orderInList = allOrders.DataItems.FirstOrDefault(x => x.OrderID == id);
            if (orderInList != null)
            {
                order.CustomerOrderNumber = orderInList.CustomerOrderNumber;
            }

            // 3. Lấy chi tiết mặt hàng
            var details = await SalesDataService.ListDetailsAsync(id);

            ViewBag.Order = order;
            return View(details);
        }

        /// <summary>
        /// Khách hàng tự hủy đơn hàng khi trạng thái là Mới (New)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Json(new { success = false, message = "Đơn hàng không tồn tại." });

            // Kiểm tra quyền sở hữu
            var userData = User.GetUserData();
            if (order.CustomerID.ToString() != userData.UserId)
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này." });

            // Chỉ cho phép hủy khi trạng thái là New (giá trị 1)
            if (order.Status == OrderStatusEnum.New)
            {
                bool result = await SalesDataService.CancelOrderAsync(id);
                if (result) return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không thể hủy đơn hàng ở trạng thái này." });
        }
    }
}