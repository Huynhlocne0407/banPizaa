using Asm.Server.Models;

namespace Asm.Server.Dtos.OrderDtos
{
    public class OrderDetailDto
    {

        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int OrderId { get; set; }
    }
}
