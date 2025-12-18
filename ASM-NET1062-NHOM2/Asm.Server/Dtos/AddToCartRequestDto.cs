namespace Asm.Server.Dtos
{
    public class AddToCartRequestDto
    {
        public string UserId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
