namespace Asm.Server.Help
{
    public class Img
    {
        public static async Task<string> UploadFileAsync(IFormFile file, int id, string folderName, IWebHostEnvironment env)
        {
            if (file == null || file.Length == 0)
                return null;

            var extension = Path.GetExtension(file.FileName);

            var fileName = $"{id}{extension}";

            var uploadPath = Path.Combine(env.WebRootPath, "images", folderName);

            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            var filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/images/{folderName}/{fileName}";
        }
    }
}
