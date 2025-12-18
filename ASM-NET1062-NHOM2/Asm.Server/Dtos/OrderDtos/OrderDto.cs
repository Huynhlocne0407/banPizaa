using Asm.Server.Models;

namespace Asm.Server.Dtos.OrderDtos
{
    public class OrderDto
    {
        public int Id { get; set; }
        public string ShippingAddress { get; set; }
        public OrderStatus Status { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Thêm UserId để biết đơn của ai
        public string UserId { get; set; } = string.Empty;

        // Thêm danh sách chi tiết đơn hàng
        public List<OrderDetailDto>? OrderDetails { get; set; }
    }
}
