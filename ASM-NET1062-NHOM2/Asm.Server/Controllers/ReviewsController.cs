using Asm.Server.Data;
using Asm.Server.Dtos;
using Asm.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReviewsController(AppDbContext context)
        {
            _context = context;
        }

		// GET: api/Reviews
		/// <summary>
		/// Lấy danh sách tất cả các đánh giá.
		/// </summary>
		/// <returns>
		/// Danh sách các đánh giá, bao gồm thông tin người dùng và thời gian tạo.
		/// </returns>
		/// <response code="200">Trả về danh sách đánh giá</response>
		[HttpGet]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviews()
        {
            var reviews = await _context.Reviews.Include(r => r.User).Select(r => new ReviewDto(r)).ToListAsync();
			return Ok(reviews);
        }

		// GET: api/Reviews/5
		/// <summary>
		/// Lấy chi tiết một đánh giá theo ID.
		/// </summary>
		/// <param name="id">ID của đánh giá cần lấy</param>
		/// <returns>Chi tiết đánh giá tương ứng với ID.</returns>
		/// <response code="200">Trả về thông tin đánh giá</response>
		/// <response code="404">Không tìm thấy đánh giá</response>
		[HttpGet("{id}")]
        public async Task<ActionResult<ReviewDto>> GetReview(int id)
        {
            var existingReview = await _context.Reviews.FindAsync(id);

            if (existingReview == null)
            {
                return NotFound();
            }

            return Ok(new ReviewDto(existingReview));
        }

		/// <summary>
		/// Lấy danh sách đánh giá theo sản phẩm.
		/// </summary>
		/// <param name="productId">ID sản phẩm cần lấy danh sách đánh giá</param>
		/// <returns>Danh sách các đánh giá thuộc sản phẩm.</returns>
		/// <response code="200">Trả về danh sách đánh giá</response>
		[HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsByProduct(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductId == productId && r.DeletedAt == null)
                .Select(r => new ReviewDto(r))
				.ToListAsync();
            return Ok(reviews);
		}

		/// <summary>
		/// Lấy danh sách đánh giá của một người dùng.
		/// </summary>
		/// <param name="userId">ID người dùng cần lấy đánh giá</param>
		/// <returns>Danh sách các đánh giá mà người dùng đã tạo.</returns>
		/// <response code="200">Trả về danh sách đánh giá</response>
		[HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsByUser(string userId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.UserId == userId && r.DeletedAt == null)
                .Select(r => new ReviewDto(r))
				.ToListAsync();
            return Ok(reviews);
		}

		// PUT: api/Reviews/5
		/// <summary>
		/// Cập nhật nội dung của một đánh giá.
		/// </summary>
		/// <param name="id">ID của đánh giá cần cập nhật</param>
		/// <param name="review">Dữ liệu mới để cập nhật đánh giá</param>
		/// <returns>Trả về đánh giá sau khi cập nhật.</returns>
		/// <response code="200">Cập nhật thành công và trả về dữ liệu mới</response>
		/// <response code="400">Không thể cập nhật vì đánh giá đã bị xóa</response>
		/// <response code="404">Không tìm thấy đánh giá</response>
		[HttpPut("{id}")]
        public async Task<IActionResult> PutReview(int id, ReviewUpdateDto review)
        {
            var existingReview = await _context.Reviews.FindAsync(id);
            if (existingReview == null)
                return NotFound();

            if (existingReview.DeletedAt != null)
                return BadRequest("Cannot update a deleted review.");

            existingReview.Rating = review.Rating;
            existingReview.Comment = review.Comment;
            existingReview.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ReviewExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return Ok ( new ReviewDto(existingReview));
        }
        // PUT: api/Reviews/restore/5
        [HttpPut("restore/{id}")]
        public async Task<IActionResult> RestoreReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
                return NotFound("Không tìm thấy đánh giá.");

            if (review.DeletedAt == null)
                return BadRequest("Đánh giá chưa bị xóa — không thể khôi phục.");

            review.DeletedAt = null;
            review.UpdatedAt = DateTime.UtcNow;

            _context.Reviews.Update(review);
            await _context.SaveChangesAsync();

            return Ok(new ReviewDto(review));
        }


        // POST: api/Reviews
        /// <summary>
        /// Tạo một đánh giá mới.
        /// </summary>
        /// <param name="review">Thông tin đánh giá mới</param>
        /// <returns>Đánh giá vừa tạo</returns>
        /// <response code="201">Đã tạo thành công</response>
        [HttpPost]
        [Authorize] // Bắt buộc phải xác thực
        public async Task<ActionResult<ReviewDto>> PostReview(ReviewCreateDto review)
        {
            // 🔑 FIX QUAN TRỌNG: Lấy UserId từ JWT Token (Claims)
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(currentUserId))
            {
                // Lỗi này xảy ra nếu [Authorize] không hoạt động hoặc token bị thiếu User ID
                return Unauthorized("User ID không tìm thấy trong token. Vui lòng đăng nhập lại.");
            }

            // 1. Kiểm tra ràng buộc FOREIGN KEY: ProductId
            var productExists = await _context.Foods.AnyAsync(f => f.Id == review.ProductId);
            if (!productExists)
            {
                return NotFound($"Product ID '{review.ProductId}' không tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var newReview = new Review
            {
                ProductId = review.ProductId,
                // 🔑 GÁN UserId LẤY TỪ TOKEN (Đảm bảo tính chính xác và bảo mật)
                UserId = currentUserId,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = DateTime.UtcNow
            };

            // DỪNG KIỂM TRA userExists vì currentUserId đã được xác thực qua JWT.

            _context.Reviews.Add(newReview);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"Database Save Error during Review Post: {ex.InnerException?.Message}");
                // Lỗi 500 nếu xảy ra vẫn được thông báo
                return StatusCode(500, "Lỗi Server: Không thể hoàn tất lưu trữ. Vui lòng kiểm tra log DB.");
            }

            // Đảm bảo thông tin User được nạp để tạo ReviewDto trả về
            await _context.Entry(newReview).Reference(r => r.User).LoadAsync();

            var reviewDto = new ReviewDto(newReview);

            return CreatedAtAction("GetReview", new { id = newReview.Id }, reviewDto);
        }

        // DELETE: api/Reviews/5
        /// <summary>
        /// Xóa một đánh giá theo ID.
        /// </summary>
        /// <remarks>
        /// Hành động này chỉ đánh dấu đánh giá là đã bị xóa (soft delete),
        /// không xóa hoàn toàn khỏi cơ sở dữ liệu.
        /// </remarks>
        /// <param name="id">ID của đánh giá cần xóa</param>
        /// <returns>Không có nội dung.</returns>
        /// <response code="204">Xóa thành công</response>
        /// <response code="404">Không tìm thấy đánh giá</response>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }

			review.DeletedAt = DateTime.UtcNow;
            review.UpdatedAt = DateTime.UtcNow;

            _context.Reviews.Update(review);
			await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ReviewExists(int id)
        {
            return _context.Reviews.Any(e => e.Id == id);
        }
	}
}
