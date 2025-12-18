namespace Asm.Server.Dtos.ComboDTOs
{
    public class CreateComboDto
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public List<int> SelectedFoods { get; set; } = new();

        public IFormFile? ImageFile { get; set; }
    }
}
