namespace Asm.Server.Models
{
    public class Voucher
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;   // Mã giảm giá
        public decimal DiscountValue { get; set; }         // Số tiền/%
        public bool IsPercent { get; set; }                // true = %, false = tiền

        public bool IsActive { get; set; } = true;
        public DateTime ExpiredAt { get; set; }

        // Quan hệ 1-n
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
