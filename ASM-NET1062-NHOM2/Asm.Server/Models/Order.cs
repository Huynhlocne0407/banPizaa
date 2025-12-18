using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Asm.Server.Models
{
    public class Order
    {
		public int Id { get; set; }
		public string ShippingAddress { get; set; }
		public OrderStatus Status { get; set; }
		public decimal DiscountAmount { get; set; }
		public decimal TotalAmount { get; set; }
		public PaymentMethod PaymentMethod { get; set; }
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
		public DateTime? UpdatedAt { get; set; }

		public string UserId { get; set; }
		[ForeignKey(nameof(UserId))]
		public AppUser? User { get; set; }

		public int? VoucherId { get; set; }
		[ForeignKey(nameof(VoucherId))]
		public Voucher? Voucher { get; set; }

		public ICollection<OrderDetail>? OrderDetails { get; set; }
	}

    public enum OrderStatus
    {
        Pending = 0,
        Processing = 1,
        Completed = 2,
        Cancelled = 3
    }

    public enum PaymentMethod
    {
        COD = 0,
        Paypal = 1,
        CreditCard = 2
    }
}
