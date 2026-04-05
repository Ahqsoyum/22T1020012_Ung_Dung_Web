using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV22T1020012.Models.Sales
{
        public class CheckoutInput
        {
            public string ReceiverName { get; set; } = "";
            public string ReceiverPhone { get; set; } = "";
            public string DeliveryProvince { get; set; } = "";
            public string DeliveryAddress { get; set; } = "";
            // Danh sách các ID sản phẩm được chọn từ checkbox
            public List<int> SelectedProductIds { get; set; } = new List<int>();
        }
}
