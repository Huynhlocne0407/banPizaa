using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Asm.Server.Data;
using Asm.Server.Dtos.OrderDtos;
using Asm.Server.Models;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly AppDbContext _db;

        public OrderController(AppDbContext db)
        {
            _db = db;
        }

        // ================================================================
        // USER ENDPOINTS
        // ================================================================

        [Authorize(Roles = "User,Admin")] // Cho phép cả Admin xem đơn hàng cá nhân nếu cần
        [HttpGet("my-orders")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetMyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("Token không hợp lệ hoặc thiếu UserId.");

            var orders = await _db.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var orderDtos = orders.Select(o => MapToDto(o)).ToList();
            return Ok(orderDtos);
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] OrderCreateDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            // Xác thực UserId
            if (!Enum.TryParse(dto.PaymentMethod, true, out PaymentMethod paymentMethod))
            {
                return BadRequest($"Phương thức thanh toán '{dto.PaymentMethod}' không hợp lệ.");
            }
            // Kiểm tra sản phẩm trong đơn hàng
            var productIds = dto.OrderDetails.Select(d => d.ProductId).Distinct().ToList();
            var existingProducts = await _db.Products
                .Where(p => productIds.Contains(p.Id) && p.DeletedAt == null && p.IsAvailable)
                .ToListAsync();

            if (existingProducts.Count != productIds.Count)
            {
                return BadRequest("Một hoặc nhiều sản phẩm không tồn tại hoặc hết hàng.");
            }

            int? voucherIdToSave = null;
            // Kiểm tra voucher nếu có
            if (dto.VoucherId.HasValue && dto.VoucherId.Value > 0)
            {
                var voucher = await _db.Vouchers.FindAsync(dto.VoucherId.Value);
                if (voucher == null || !voucher.IsActive || voucher.ExpiredAt < DateTime.UtcNow)
                {
                    return BadRequest("Voucher không hợp lệ hoặc hết hạn.");
                }
                voucherIdToSave = dto.VoucherId;
            }
            // Tạo đơn hàng
            var order = new Order
            {
                UserId = userId,
                ShippingAddress = dto.ShippingAddress,
                PaymentMethod = paymentMethod,
                Status = OrderStatus.Pending,
                DiscountAmount = dto.DiscountAmount,
                TotalAmount = dto.TotalAmount,
                VoucherId = voucherIdToSave,
                CreatedAt = DateTime.UtcNow
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
            // Tạo chi tiết đơn hàng
            var orderDetails = dto.OrderDetails.Select(d => new OrderDetail
            {
                OrderId = order.Id,
                ProductId = d.ProductId,
                Quantity = d.Quantity,
                UnitPrice = d.UnitPrice
            }).ToList();

            _db.OrderDetails.AddRange(orderDetails);
            // Cập nhật lại danh sách chi tiết đơn hàng cho đối tượng order
            var cart = await _db.Carts.Include(c => c.CartDetails)
                .FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart != null)
            {
                _db.CartDetails.RemoveRange(cart.CartDetails);
            }

            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetMyOrders), new { }, MapToDto(order));
        }

        // ================================================================
        // ADMIN ENDPOINTS
        // ================================================================

        /// <summary>
        /// Lấy toàn bộ đơn hàng của tất cả người dùng (Admin)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetAllOrders()
        {
            var orders = await _db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new
                {
                    Order = MapToDto(o),
                    UserName = o.User != null ? o.User.FullName : "Khách ẩn danh"
                })
                .ToListAsync();

            return Ok(orders);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetOrderById(int id)
        {
            var order = await _db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound("Đơn hàng không tồn tại.");

            return Ok(new
            {
                Order = MapToDto(order),
                UserName = order.User != null ? order.User.FullName : "Khách ẩn danh"
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<ActionResult<OrderDto>> UpdateStatus(int id, [FromBody] OrderUpdateDto dto)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null) return NotFound("Đơn hàng không tồn tại.");

            order.Status = dto.Status;
            order.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Ok(MapToDto(order));
        }

        /// <summary>
        /// Xóa đơn hàng (Admin)
        /// </summary>
        // 🔑 CHỨC NĂNG MỚI: Cho phép Admin xóa đơn hàng
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _db.Orders
                .Include(o => o.OrderDetails) // Phải bao gồm chi tiết để xóa kèm
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound("Đơn hàng không tồn tại.");

            // 1. Xóa các chi tiết đơn hàng trước (Ràng buộc khóa ngoại)
            _db.OrderDetails.RemoveRange(order.OrderDetails);

            // 2. Xóa đơn hàng chính
            _db.Orders.Remove(order);

            await _db.SaveChangesAsync();
            return Ok(new { message = $"Đã xóa đơn hàng #{id} thành công." });
        }

        // ================================================================
        // HELPER METHOD
        // ================================================================

        private static OrderDto MapToDto(Order o)
        {
            return new OrderDto
            {
                Id = o.Id,
                UserId = o.UserId,
                ShippingAddress = o.ShippingAddress,
                Status = o.Status,
                DiscountAmount = o.DiscountAmount,
                TotalAmount = o.TotalAmount,
                PaymentMethod = o.PaymentMethod,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt,
                OrderDetails = o.OrderDetails?.Select(od => new OrderDetailDto
                {
                    Id = od.Id,
                    ProductId = od.ProductId,
                    ProductName = od.Product?.Name,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice
                }).ToList()
            };
        }
    }
}