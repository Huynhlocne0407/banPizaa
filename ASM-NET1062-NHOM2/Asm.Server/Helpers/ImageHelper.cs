// Asm.Server.Helpers/ImageHelper.cs (Mã đã sửa)

namespace Asm.Server.Helpers
{
    static public class ImageHelper
    {
        public static async Task<string?> UploadImageAsync(IWebHostEnvironment env, IFormFile? file, string folderName)
        {
            if (file == null) return null;

            var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType))
                throw new ArgumentException("Chỉ chấp nhận file ảnh (jpg, png, gif, webp).");

            // 🔑 FIX NGUYÊN NHÂN LỖI: Kiểm tra WebRootPath có bị null không
            // Nếu WebRootPath bị null (thường xảy ra khi không có wwwroot hoặc lỗi cấu hình), sử dụng ContentRootPath
            string rootPath = env.WebRootPath ?? env.ContentRootPath;

            // Đường dẫn đến thư mục lưu trữ (ví dụ: C:\...\Asm.Server\wwwroot\uploads\foods)
            // Thay đổi cấu trúc folderName để đảm bảo Path.Combine không gặp lỗi
            var uploadFolder = Path.Combine(rootPath, "uploads", folderName);

            if (!Directory.Exists(uploadFolder))
                Directory.CreateDirectory(uploadFolder);

            string fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            string filePath = Path.Combine(uploadFolder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            // Trả về đường dẫn tương đối (ví dụ: /uploads/foods/abc.webp)
            return $"/uploads/{folderName}/{fileName}";
        }
    }
}