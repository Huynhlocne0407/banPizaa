namespace Asm.Server.Dtos.CategoryDtos
{
    public class CategoryDto
    {
        public int Id { get; set; }                         // ID danh mục
        public string Name { get; set; } = string.Empty;    // Tên danh mục
        public string? Description { get; set; }            // Mô tả
        public DateTime CreatedAt { get; set; }             // Thời gian tạo
        public DateTime? UpdatedAt { get; set; }            // Thời gian cập nhật
    }
}
