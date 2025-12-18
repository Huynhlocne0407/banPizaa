using Asm.Server.Data;
using Asm.Server.Dtos.FoodDtos;
using Asm.Server.Helpers;
using Asm.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims; // Giữ lại nếu cần, dù không dùng trực tiếp trong class này

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FoodsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public FoodsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: api/Foods
        /// <summary>
        /// Danh sách tất cả món (Dành cho Admin).
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<FoodDto>>> GetAll()
        {
            var foods = await _context.Foods
                .Include(f => f.Category)
                .Select(f => new FoodDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Description = f.Description,
                    Price = f.Price,
                    ImageUrl = f.ImageUrl,
                    IsAvailable = f.IsAvailable,
                    CategoryId = f.CategoryId,
                    CategoryName = f.Category != null ? f.Category.Name : null,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt,
                    DeletedAt = f.DeletedAt
                }).ToListAsync();

            return Ok(foods);
        }

        // GET: api/Foods/active
        /// <summary>
        /// Lấy danh sách các món chưa bị xóa (DeletedAt == null)
        /// </summary>
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<FoodDto>>> GetActive()
        {
            // Lấy các món chưa bị xóa
            var foods = await _context.Foods
                .Include(f => f.Category)
                .Where(f => f.DeletedAt == null)
                .Select(f => new FoodDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Description = f.Description,
                    Price = f.Price,
                    ImageUrl = f.ImageUrl,
                    IsAvailable = f.IsAvailable,
                    CategoryId = f.CategoryId,
                    CategoryName = f.Category != null ? f.Category.Name : null,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                }).ToListAsync();

            return Ok(foods);
        }

        // 🔑 PHƯƠNG THỨC GET CHI TIẾT SẢN PHẨM (TRẢ VỀ 1 OBJECT)
        /// <summary>
        /// Lấy chi tiết món ăn theo ID (không bao gồm món đã xóa)
        /// </summary>
        [HttpGet("{id}")]
        // Đã sửa tên để thống nhất cho CreatedAtAction
        public async Task<ActionResult<FoodDto>> GetFood(int id)
        {
            var food = await _context.Foods
                .Include(f => f.Category)
                .Where(f => f.Id == id && f.DeletedAt == null)
                .Select(f => new FoodDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Price = f.Price,
                    Description = f.Description,
                    ImageUrl = f.ImageUrl,
                    IsAvailable = f.IsAvailable,
                    CategoryId = f.CategoryId,
                    CategoryName = f.Category != null ? f.Category.Name : null,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (food == null)
                return NotFound();

            return Ok(food);
        }

        /// <summary>
        /// Tạo món ăn mới (Admin)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<FoodDto>> Post([FromForm] FoodCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            // kiểm tra category tồn tại
            bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists) return BadRequest($"Category with ID {dto.CategoryId} does not exist.");

            if (dto.FImageFile != null && dto.FImageFile.Length > 0)
            {
                dto.ImageUrl = await ImageHelper.UploadImageAsync(
                    env: _env,
                    file: dto.FImageFile,
                    folderName: "foods"
                   );
            }
            // Tạo food mới
            var food = new Food
            {
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                ImageUrl = dto.ImageUrl,
                IsAvailable = dto.IsAvailable,
                CategoryId = dto.CategoryId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Foods.Add(food);
            await _context.SaveChangesAsync();
            await _context.Entry(food).Reference(f => f.Category).LoadAsync();
            // trả về dto
            var createdFoodDto = new FoodDto
            {
                Id = food.Id,
                Name = food.Name,
                Description = food.Description,
                Price = food.Price,
                ImageUrl = food.ImageUrl,
                IsAvailable = food.IsAvailable,
                CategoryId = food.CategoryId,
                CategoryName = food.Category != null ? food.Category.Name : null,
                CreatedAt = food.CreatedAt,
                UpdatedAt = food.UpdatedAt
            };

            // 🔑 FIX LỖI: Gọi phương thức GetFood
            return CreatedAtAction(nameof(GetFood), new { id = food.Id }, createdFoodDto);
        }


        // PUT api/Foods/5
        /// <summary>
        /// Cap nhat mon (Admin)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Put(int id, [FromForm] FoodUpdateDto dto)
        { 
            
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var food = await _context.Foods.FindAsync(id);
            if (food == null) return NotFound();
            bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists) return BadRequest($"Category with ID {dto.CategoryId} does not exist.");

            // 1. Xử lý File Upload (Ảnh mới)
            if (dto.FImageFile != null && dto.FImageFile.Length > 0)
            {
                food.ImageUrl = await ImageHelper.UploadImageAsync(
                     env: _env,
                     file: dto.FImageFile,
                     folderName: "foods"
                    );
            }
            // 2. Nếu không có file mới, cập nhật ImageUrl từ DTO (Giữ lại ảnh cũ)
            else
            {
                food.ImageUrl = dto.ImageUrl;
            }

            // 3. Cập nhật các trường dữ liệu text
            food.Name = dto.Name;
            food.Description = dto.Description;
            food.Price = dto.Price;
            food.IsAvailable = dto.IsAvailable;
            food.CategoryId = dto.CategoryId;
            food.UpdatedAt = DateTime.UtcNow;

            _context.Foods.Update(food);
            await _context.SaveChangesAsync();

            return NoContent();
        }


        // DELETE api/Foods/5
        /// <summary>
        /// Xoa mon (Soft Delete)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var food = await _context.Foods.FindAsync(id);
            if (food == null)
            {
                return NotFound();
            }
            food.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return NoContent();
        }


        /// <summary>
        /// Kho phuc mon
        /// </summary>
        [HttpPost("restore/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Restore(int id)
        {
            var food = await _context.Foods.FindAsync(id);
            if (food == null)
                return NotFound();

            food.DeletedAt = null;
            await _context.SaveChangesAsync();
            return Ok();
        }

        // PHƯƠNG THỨC GetFoodsForUser
        [HttpGet("user")]
        public async Task<ActionResult<IEnumerable<FoodDto>>> GetFoodsForUser()
        {
            var foods = await _context.Foods
                .Include(f => f.Category)
                .Where(f => f.DeletedAt == null)
                .Select(f => new FoodDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Price = f.Price,
                    Description = f.Description,
                    ImageUrl = f.ImageUrl,
                    IsAvailable = f.IsAvailable,
                    CategoryId = f.CategoryId,
                    CategoryName = f.Category != null ? f.Category.Name : null,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .ToListAsync();

            return Ok(foods);
        }

        // PHƯƠNG THỨC GetFoodsForAdmin
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<FoodDto>>> GetFoodsForAdmin()
        {
            var foods = await _context.Foods
                .Include(f => f.Category)
                .Select(f => new FoodDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Price = f.Price,
                    Description = f.Description,
                    ImageUrl = f.ImageUrl,
                    IsAvailable = f.IsAvailable,
                    CategoryId = f.CategoryId,
                    CategoryName = f.Category != null ? f.Category.Name : null,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt,
                    DeletedAt = f.DeletedAt
                })
                .ToListAsync();

            return Ok(foods);
        }
    }
}