using Asm.Server.Data;
using Asm.Server.Dtos.OrderDtos;
using Asm.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderDetailController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrderDetailController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy toàn bộ OrderDetail (Admin Only)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<OrderDetailDto>>> GetOrderDetails()
        {
            var list = await _context.OrderDetails
                .Select(od => MapToDto(od))
                .ToListAsync();

            return Ok(list);
        }

        /// <summary>
        /// Lấy OrderDetail theo Id (Admin Only)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderDetailDto>> GetOrderDetail(int id)
        {
            var od = await _context.OrderDetails.FindAsync(id);
            if (od == null)
                return NotFound("Chi tiết đơn hàng không tồn tại.");

            return Ok(MapToDto(od));
        }

        /// <summary>
        /// Lấy tất cả OrderDetail theo OrderId (Admin hoặc User sở hữu)
        /// </summary>
        [Authorize]
        [HttpGet("by-order/{orderId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IEnumerable<OrderDetailDto>>> GetDetailsByOrderId(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                return NotFound($"Không tìm thấy đơn hàng với Id: {orderId}");
            }

            // Kiểm tra quyền truy cập (User chỉ được xem đơn hàng của mình)
            if (User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (order.UserId != userId)
                {
                    return Forbid("Bạn không có quyền truy cập chi tiết của đơn hàng này.");
                }
            }

            // 🔑 FIX: Thêm Include(od => od.Product) để tải tên và loại sản phẩm
            var list = await _context.OrderDetails
                .Include(od => od.Product)
                .Where(od => od.OrderId == orderId)
                .Select(od => MapToDto(od))
                .ToListAsync();

            if (!list.Any())
                return NotFound("Đơn hàng này không có chi tiết.");

            return Ok(list);
        }

        /// <summary>
        /// Tạo mới một OrderDetail (Admin Only)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderDetailDto>> CreateDetail(OrderDetailDto dto)
        {
            // Kiểm tra tồn tại OrderId
            var orderExists = await _context.Orders.AnyAsync(o => o.Id == dto.OrderId);
            if (!orderExists)
                return NotFound($"OrderId {dto.OrderId} không tồn tại.");

            // Kiểm tra tồn tại ProductId
            var productExists = await _context.Products.AnyAsync(p => p.Id == dto.ProductId);
            if (!productExists)
                return NotFound($"ProductId {dto.ProductId} không tồn tại.");

            // Kiểm tra nếu chi tiết đã tồn tại (ngăn tạo trùng lặp)
            var existingDetail = await _context.OrderDetails
                .FirstOrDefaultAsync(od => od.OrderId == dto.OrderId && od.ProductId == dto.ProductId);

            if (existingDetail != null)
            {
                return BadRequest("Chi tiết sản phẩm đã tồn tại trong đơn hàng. Vui lòng sử dụng PUT để cập nhật.");
            }

            var detail = new OrderDetail
            {
                OrderId = dto.OrderId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                UnitPrice = dto.UnitPrice
            };

            _context.OrderDetails.Add(detail);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrderDetail), new { id = detail.Id }, MapToDto(detail));
        }

        /// <summary>
        /// Cập nhật một OrderDetail theo Id (Admin Only)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrderDetailDto>> UpdateDetail(int id, OrderDetailDto dto)
        {
            if (id != dto.Id)
            {
                return BadRequest("ID trong URL và ID trong body không khớp.");
            }

            var od = await _context.OrderDetails.FindAsync(id);
            if (od == null)
                return NotFound("Chi tiết đơn hàng không tồn tại.");

            // Cập nhật các trường có thể thay đổi
            od.Quantity = dto.Quantity;
            od.UnitPrice = dto.UnitPrice;

            // Không thay đổi OrderId/ProductId

            await _context.SaveChangesAsync();
            return Ok(MapToDto(od));
        }

        /// <summary>
        /// Xóa OrderDetail theo Id (Admin Only)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteDetail(int id)
        {
            var od = await _context.OrderDetails.FindAsync(id);
            if (od == null) return NotFound("Chi tiết đơn hàng không tồn tại.");

            _context.OrderDetails.Remove(od);
            await _context.SaveChangesAsync();

            return NoContent();
        }

/// <summary>
        /// Phương thức hỗ trợ ánh xạ từ OrderDetail Model sang OrderDetailDto
        /// </summary>
        private static OrderDetailDto MapToDto(OrderDetail od)
        {
            // 🔑 FIX: Ánh xạ tên sản phẩm (Product phải được Include)
            return new OrderDetailDto
            {
                Id = od.Id,
                ProductId = od.ProductId,
                Quantity = od.Quantity,
                UnitPrice = od.UnitPrice,
                OrderId = od.OrderId,
                
                // ⚠️ Giả định OrderDetailDto có trường ProductName để hiển thị tên
                ProductName = od.Product != null ? od.Product.Name : "Không rõ tên",
                // Tùy chọn: Thêm ProductType nếu DTO cho phép
                // ProductType = od.Product is Food ? "Món ăn" : "Combo" 
            };
        }
    }
}