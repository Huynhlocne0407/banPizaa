namespace Asm.Server.Dtos
{
	public class ReviewUpdateDto
	{
		public int Rating { get; set; }
		public string Comment { get; set; } = string.Empty;
	}
}
