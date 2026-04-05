using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020012.Admin;
using SV22T1020012.Admin.AppCodes;
using SV22T1020012.BusinessLayers;
using SV22T1020012.Models.Catalog;
using SV22T1020012.Models.Sales;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace SV22T1020505.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    public class OrderController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchProductToSale";
        /// <summary>
        /// Nhập đầu vào tìm kiếm và hiển thị kết quả tím kiếm đơn hàng
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Tên của biến dùng để lưu điều kiện tìm kiếm khách hàng trong Session
        /// </summary>
        private const string ORDER_SEARCH = "OrderSearchInput"; // Clean Code
        /// <summary>
        /// Nhập đầu vào tìm kiếm, hiển thị kết quả tìm kiếm
        /// </summary>
        /// <returns></returns>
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
        /// <returns></returns>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input); //Sesion
            return View(result);
        }
        /// <summary>
        /// Giao diện các chức năng hỗ trợ cho nghiệp vụ tạo đơn hàng mới
        /// </summary>
        /// <returns></returns>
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

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="productID"></param>
        /// <param name="quantity"></param>
        /// <param name="price"></param>
        /// <returns></returns>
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
                return Json(new ApiResult(0, "Măt hàng hiện đã ngưng bán"));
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
        /// Hiển thị thông tin chi tiết của một đơn hàng và điều hướng đến các chức năng xử lý trên đơn hàng
        /// </summary> 
        /// <param name="id">Mã đơn hàng cần xem và xử lý</param>
        /// <returns></returns>
        public IActionResult Detail(int id)
        {
            return View();
        }


        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng trong giỏ hàng
        /// </summary>
        /// <param name="productId">Mã hàng</param>
        /// <returns></returns>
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
                decimal salePrice = product.Price; // lấy từ DB, không dùng client ==> Không tin những gì người dùng nhập vào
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
        /// <param name="id">0: Xóa khỏi Giỏ hàng, khác 0: Xóa khỏi đơn hàng có mã id</param>
        /// <param name="productId">Mã mặt hàng</param>
        /// <returns></returns>
        public IActionResult DeleteCartItem(int productId = 0)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1, ""));
            }

            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item); // PartialView Không dùng Layout
        }
        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        /// <returns></returns>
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
            // Kiểm tra giỏ hàng
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống, không lập được đơn hàng"));

            // Validate dữ liệu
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
                // Tạo đơn hàng
                var order = new Order()
                {
                    CustomerID = customerID == 0 ? null : customerID,
                    DeliveryProvince = province,
                    DeliveryAddress = address
                };

                int orderID = await SalesDataService.AddOrderAsync(order);

                if (orderID <= 0)
                    return Json(new ApiResult(0, "Không tạo được đơn hàng"));

                // Thêm chi tiết
                foreach (var item in cart)
                {
                    item.OrderID = orderID;
                    await SalesDataService.AddDetailAsync(item);
                }

                // Xóa giỏ hàng
                ShoppingCartService.ClearCart();

                return Json(new ApiResult(orderID, ""));
            }
            catch
            {
                return Json(new ApiResult(0, "Lỗi hệ thống"));
            }
        }
        /// <summary>
        /// Duyệt chấp nhận đơn hàng
        /// </summary>
        /// /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Accept(int id)
        {
            return PartialView();
        }
        /// <summary>
        /// Chuyển đơn hàng cho người giao hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Shipping(int id)
        {
            return PartialView();
        }
        /// <summary>
        /// Ghi nhận đơn hàng kết thúc thành công
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Finish(int id)
        {
            return PartialView();
        }
        /// <summary>
        /// Từ chối đơn hàng (không duyệt)
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Reject(int id)
        {
            return PartialView();
        }
        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Cancel(int id)
        {
            return View();
        }
        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Delete(int id)
        {
            return PartialView();
        }
    }
}
