using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization; // Cần thiết
using Asm.Server.Data;
using Asm.Server.Models;
using Asm.Server.Help; // Giả định Img.UploadFileAsync nằm ở đây
using Asm.Server.Dtos.ComboDTOs;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ComboesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostingEnvironment;


        public ComboesController(AppDbContext context, IWebHostEnvironment hostingEnvironment)
        {
            _context = context;
            _hostingEnvironment = hostingEnvironment;
        }

        // =====================================================================
        // ADMIN ENDPOINTS
        // =====================================================================

        /// <summary>
        /// Lấy danh sách tất cả combo (dành cho Admin).
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            // Lấy tất cả, bao gồm cả các combo đã xóa mềm (DeletedAt != null)
            var combos = await _context.Combos.ToListAsync();
            return Ok(combos);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một combo theo ID.
        /// </summary>
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDetails(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var combo = await _context.Combos
            .Include(c => c.ComboFoods)
            .ThenInclude(cf => cf.Food)
            .FirstOrDefaultAsync(c => c.Id == id);

            if (combo == null)
            {
                return NotFound("Combo not found.");
            }

            return Ok(combo);
        }

        /// <summary>
        /// Tạo mới một combo (Tính giá Combo tự động: Tổng giá lẻ - 11%).
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromForm] CreateComboDto createComboDto)
        {
            // 🔑 BƯỚC 1: KIỂM TRA VÀ TÍNH TỔNG GIÁ BÁN LẺ (Dùng DTO cũ: List<int> SelectedFoods)
            var foodIds = createComboDto.SelectedFoods.Distinct().ToList();

            // Lấy tất cả món ăn đang hoạt động và giá của chúng
            var foods = await _context.Foods
                .Where(f => foodIds.Contains(f.Id) && f.DeletedAt == null)
                .Select(f => new { f.Id, f.Price })
                .ToListAsync();

            if (foods.Count != foodIds.Count)
            {
                return BadRequest("Một hoặc nhiều Food ID trong Combo không hợp lệ hoặc đã bị xóa.");
            }

            // Tính Tổng giá bán lẻ (Retail Value - RV)
            // Vì DTO cũ không có Quantity, ta mặc định Quantity = 1 cho mỗi món ăn.
            var retailValue = foods.Sum(f => f.Price);

            // Áp dụng giảm giá 11% (Giá Combo = RV * 0.89)
            var comboPrice = retailValue * 0.89M;

            // Tạo Combo
            var combo = new Combo
            {
                Name = createComboDto.Name,
                // Dùng giá đã tính toán và làm tròn
                Price = Math.Round(comboPrice, 0, MidpointRounding.AwayFromZero),
                Description = createComboDto.Description,
            };

            _context.Combos.Add(combo);
            await _context.SaveChangesAsync();

            // Xử lý Image Upload
            if (createComboDto.ImageFile != null && createComboDto.ImageFile.Length > 0)
            {
                combo.ImageUrl = await Img.UploadFileAsync(createComboDto.ImageFile, combo.Id, "comboes", _hostingEnvironment);
                _context.Combos.Update(combo);
            }

            // 🔑 BƯỚC 2: TẠO ComboFood (Lặp qua List<int> foodIds)
            foreach (int foodId in foodIds)
            {
                _context.ComboFoods.Add(new ComboFood
                {
                    ComboId = combo.Id,
                    FoodId = foodId,
                    Quantity = 1, // Mặc định Quantity = 1
                });
            }

            await _context.SaveChangesAsync(); // Lưu lần 2

            return Ok(new { message = "Combo created successfully", combo });
        }

        /// <summary>
        /// Cập nhật combo theo ID (Tính giá Combo tự động: Tổng giá lẻ - 11%).
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromForm] UpdateComboDto updateComboDto)
        {
            var existingCombo = await _context.Combos
                .Include(c => c.ComboFoods)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (existingCombo == null)
                return NotFound("Combo not found.");

            // 🔑 BƯỚC 1: KIỂM TRA VÀ TÍNH TỔNG GIÁ BÁN LẺ (Dùng DTO cũ: List<int> SelectedFoods)
            var foodIds = updateComboDto.SelectedFoods.Distinct().ToList();

            // Lấy tất cả món ăn đang hoạt động và giá của chúng
            var foods = await _context.Foods
                .Where(f => foodIds.Contains(f.Id) && f.DeletedAt == null)
                .Select(f => new { f.Id, f.Price })
                .ToListAsync();

            if (foods.Count != foodIds.Count)
            {
                return BadRequest("Một hoặc nhiều Food ID trong danh sách cập nhật không hợp lệ hoặc đã bị xóa.");
            }

            // Tính Tổng giá bán lẻ (Retail Value - RV)
            // Vì DTO cũ không có Quantity, ta mặc định Quantity = 1 cho mỗi món ăn.
            var retailValue = foods.Sum(f => f.Price);

            // Áp dụng giảm giá 11% (Giá Combo = RV * 0.89)
            var comboPrice = retailValue * 0.89M;

            // 1. Cập nhật thông tin cơ bản
            existingCombo.Name = updateComboDto.Name;
            // SỬ DỤNG GIÁ ĐÃ TÍNH TOÁN VÀ LÀM TRÒN
            existingCombo.Price = Math.Round(comboPrice, 0, MidpointRounding.AwayFromZero);
            existingCombo.Description = updateComboDto.Description;

            // 2. Xử lý Upload ảnh (giữ nguyên)
            if (updateComboDto.ImageFile != null && updateComboDto.ImageFile.Length > 0)
            {
                existingCombo.ImageUrl = await Img.UploadFileAsync(
                    updateComboDto.ImageFile, id, "comboes", _hostingEnvironment
                );
            }

            // 3. Xóa ComboFoods cũ
            _context.ComboFoods.RemoveRange(existingCombo.ComboFoods);

            // 🔑 BƯỚC 4: TẠO ComboFood MỚI (Lặp qua List<int> foodIds)
            foreach (int foodId in foodIds)
            {
                _context.ComboFoods.Add(new ComboFood
                {
                    ComboId = id,
                    FoodId = foodId,
                    Quantity = 1 // Mặc định Quantity = 1
                });
            }

            existingCombo.UpdatedAt = DateTime.UtcNow;

            // 5. Lưu lại
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"DB Update Error: {ex.InnerException?.Message}");
                return StatusCode(500, "Lỗi DB khi lưu cập nhật. Kiểm tra Foreign Key hoặc dữ liệu đầu vào.");
            }

            return Ok(new
            {
                message = "Combo updated successfully",
                combo = existingCombo
            });
        }


        /// <summary>
        /// Xóa combo theo ID (Soft delete).
        /// </summary>
        /// <summary>
        /// Xóa combo theo ID (Soft delete).
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var combo = await _context.Combos.FindAsync(id);

            if (combo == null)
            {
                return NotFound("Combo not found.");
            }

            combo.DeletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok("Combo deleted");
        }

        /// <summary>
        /// Khôi phục combo (đặt DeletedAt = null).
        /// </summary>
        [HttpPost("restore/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Restore(int id)
        {
            var combo = await _context.Combos.FindAsync(id);
            if (combo == null)
                return NotFound("Combo not found.");

            if (combo.DeletedAt == null)
                return BadRequest("Combo is already active.");

            combo.DeletedAt = null;
            await _context.SaveChangesAsync();
            return Ok("Combo restored.");
        }

        /// <summary>
        /// Lấy danh sách tất cả combo đang hoạt động (chưa bị xóa).
        /// </summary>
        [HttpGet("active")]
        public async Task<IActionResult> GetAllActive()
        {
            var combos = await _context.Combos
                .Where(c => c.DeletedAt == null).Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.Price,
                    c.Description,
                    c.ImageUrl
                }).ToListAsync();

            return Ok(combos);
        }
    }
}