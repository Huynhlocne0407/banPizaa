using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Asm.Server.Data;
using Asm.Server.Models;
using Asm.Server.Dtos;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace Asm.Server.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    // [Authorize] 
    public class CartsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CartsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy gio hàng của người dùng theo userId.
        /// </summary>
        /// <param name="userId">ID Người dùng</param>
        /// <returns>Thông tin giỏ hàng.</returns>
        /// <response code="200">Trả về giỏ hàng</response>
        /// <response code="404">Giỏ hàng trống hoặc không tồn tại</response>
        [HttpGet("user/{UserId}")]
        public async Task<IActionResult> GetCart(string userId)
        {
            var cart = await _context.Carts.Include(c => c.CartDetails).ThenInclude(cd => cd.Product).FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
            {
                return NotFound("Your cart is empty");
            }

            return Ok(cart);
        }


        /// <summary>
        /// Cập nhật số lượng của một sản phẩm trong giỏ hàng.
        /// </summary>
        /// <param name="detailId">ID chi tiết giỏ hàng</param>
        /// <param name="quantity">Số lượng mới</param>
        /// <returns>Thông báo</returns>
        /// <response code="200">Cập nhật thành công</response>
        /// <response code="404">không tìm thấy chi tiết giỏ hàng</response>
        [HttpPut("update/{detailId}")]
        public async Task<IActionResult> UpdateQuantity(int detailId, int quantity)
        {
            if (quantity < 1)
                return BadRequest("Quantity must be at least 1");

            // Load CartDetail kèm Cart
            var detail = await _context.CartDetails
                .Include(cd => cd.Cart)  // 🔑 include Cart
                .FirstOrDefaultAsync(cd => cd.Id == detailId);

            if (detail == null)
                return NotFound("Cart detail not found");

            detail.Quantity = quantity;
            await _context.SaveChangesAsync();

            // Trả về cart mới nhất
            var cart = await _context.Carts
         .Include(c => c.CartDetails)
         .ThenInclude(cd => cd.Product)
         .FirstOrDefaultAsync(c => c.Id == detail.CartId); // dùng detail.CartId thay vì detail.Cart.UserId

            return Ok(cart);
        }


        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddToCart(AddToCartRequestDto request)
        {
            // 1. Kiểm tra UserId cần thiết cho logic
            if (string.IsNullOrEmpty(request.UserId))
            {
                // Nếu không có UserId, không thể tạo hoặc tìm giỏ hàng
                return BadRequest("UserId là bắt buộc.");
            }

            var cart = await _context.Carts.Include(c => c.CartDetails).FirstOrDefaultAsync(c => c.UserId == request.UserId);

            if (cart == null)
            {
                // Tạo giỏ hàng mới nếu chưa có
                cart = new Cart
                {
                    UserId = request.UserId,
                    CreatedAt = DateTime.UtcNow,
                    CartDetails = new List<CartDetail>()
                };

                _context.Carts.Add(cart);
                
            }
            // Kiểm tra 
            var existingItem = cart.CartDetails.FirstOrDefault(cd => cd.ProductId == request.ProductId);

            if (existingItem != null)
            {
                // Tăng số lượng nếu sản phẩm đã tồn tại
                existingItem.Quantity += request.Quantity;
            }
            else
            {
                // Thêm mới chi tiết giỏ hàng
                cart.CartDetails.Add(new CartDetail
                {
                    ProductId = request.ProductId,
                    Quantity = request.Quantity
                });
            }
            // Lưu tất cả thay đổi (tạo Cart, thêm CartDetail, hoặc cập nhật Quantity)
            await _context.SaveChangesAsync();
            return Ok("Added to cart!");
        }

        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng.
        /// </summary>
        /// <param name="detailId">ID chi tiết giỏ hàng.</param>
        /// <returns>Thông báo</returns>
        /// <response code="200">Xóa thành công</response>
        /// <response code="404">Không tìm thấy sản phẩm</response>
        [HttpDelete("remove/{detailId}")]
        public async Task<IActionResult> RemoveItem(int detailId, [FromQuery] string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return BadRequest("userId là bắt buộc");

            var detail = await _context.CartDetails
                .Include(cd => cd.Cart)
                .FirstOrDefaultAsync(cd => cd.Id == detailId && cd.Cart.UserId == userId);

            if (detail == null)
                return NotFound("Item not found");

            _context.CartDetails.Remove(detail);
            await _context.SaveChangesAsync();

            var cart = await _context.Carts
                .Include(c => c.CartDetails)
                .ThenInclude(cd => cd.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            return Ok(cart);
        }


        /// <summary>
        /// Xóa toàn bộ giỏ hàng của người dùng.
        /// </summary>
        /// <param name="userId">ID người dùng</param>
        /// <response code="200">Xóa thành công</response>
        /// <response code="404">Không tìm thấy giỏ hàng</response>
        [HttpDelete("clear/{UserId}")]
        public async Task<IActionResult> ClearCart(string userId)
        {
            var cart = await _context.Carts.Include(c=> c.CartDetails).FirstOrDefaultAsync(c => c.UserId == userId);
            
            if (cart == null)
            {
                return NotFound("Cart not found.");
            }

            _context.CartDetails.RemoveRange(cart.CartDetails);
            await _context.SaveChangesAsync();

            return Ok("Cart cleared!");
        }
    }
}
