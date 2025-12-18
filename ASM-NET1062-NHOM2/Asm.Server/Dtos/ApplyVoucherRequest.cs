namespace Asm.Server.Dtos
{
    public class ApplyVoucherRequest
    {
        public string VoucherCode { get; set; }
        public decimal OriginalTotal { get; set; }
    }
}
