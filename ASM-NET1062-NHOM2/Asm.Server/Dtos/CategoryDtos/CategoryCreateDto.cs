namespace Asm.Server.Dtos.CategoryDtos
{
    public class CategoryCreateDto
    {
        public string Name { get; set; } = string.Empty;    // Tên danh mục
        public string? Description { get; set; }            // Mô tả danh mục (tùy chọn)
    }
}
