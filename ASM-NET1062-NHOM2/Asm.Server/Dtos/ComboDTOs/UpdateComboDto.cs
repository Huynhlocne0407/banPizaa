namespace Asm.Server.Dtos.ComboDTOs
{
    public class UpdateComboDto
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public List<int> SelectedFoods { get; set;}
        public string? Description { get; set; }
        public IFormFile? ImageFile { get; set; }
    }
}
    