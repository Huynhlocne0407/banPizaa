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

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VouchersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public VouchersController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ voucher trong hệ thống. (Đã FIX lỗi 500 Serialization)
        /// </summary>
        /// <returns>Danh sách voucher (chỉ các thuộc tính cơ bản).</returns>
        /// <response code ="200">Trả về danh sách voucher thành công</response>
        [HttpGet]
        public async Task<IActionResult> GetVouchers()
        {
            // 🔑 FIX: Sử dụng Projection (Select) để chỉ lấy các thuộc tính cần thiết.
            // Điều này ngăn chặn lỗi Circular Reference khi cố gắng serialize Voucher -> Orders.
            var vouchers = await _context.Vouchers
                .Select(v => new
                {
                    v.Id,
                    v.Code,
                    v.DiscountValue,
                    v.IsPercent,
                    v.IsActive,
                    v.ExpiredAt,
                    // Không include Orders
                })
                .ToListAsync();

            // Trả về danh sách đối tượng ẩn danh (với các thuộc tính cần thiết)
            return Ok(vouchers);
        }

        /// <summary>
        /// Lấy thông tin chi tiết voucher theo mã voucher.
        /// </summary>
        [HttpGet("{code}")]
        public async Task<IActionResult> GetVoucher(string code)
        {
            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == code);

            if (voucher == null)
            {
                return NotFound("Voucher not found");
            }

            // LƯU Ý: Nếu GetVoucher cũng trả về lỗi 500, bạn cũng cần Projection ở đây.
            // Nhưng thông thường, Find/FirstOrDefault không tự động tải Collections, nên nó có thể an toàn.
            return Ok(voucher);
        }

        // PUT: api/Vouchers/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutVoucher(int id, Voucher voucher)
        {
            if (id != voucher.Id)
            {
                return BadRequest();
            }

            _context.Entry(voucher).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VoucherExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        /// <summary>
        /// Tạo mới một voucher.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PostVoucher([FromBody] Voucher voucher)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _context.Vouchers.Add(voucher);
            await _context.SaveChangesAsync();

            // 🔑 FIX: Thường là CreatedAtAction(nameof(GetVoucher), ...)
            // Tuy nhiên, GetVoucher hiện tại dùng `code` làm route parameter.
            // Để đơn giản, ta dùng GetVoucher với ID, hoặc trả về mã 201
            return CreatedAtAction("GetVoucher", new { code = voucher.Code }, voucher);
        }

        /// <summary>
        /// Áp dụng voucher để tính toán số tiền được giảm.
        /// </summary>
        [HttpPost("apply")]
        public async Task<IActionResult> ApplyVoucher([FromBody] ApplyVoucherRequest request)
        {
            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == request.VoucherCode && v.IsActive);
            if (voucher == null)
            {
                return BadRequest("Voucher invalid");
            }

            if (voucher.ExpiredAt < DateTime.UtcNow)
            {
                return BadRequest("Voucher expired");
            }

            decimal discount = voucher.IsPercent ? request.OriginalTotal * (voucher.DiscountValue / 100) : voucher.DiscountValue;

            if (discount > request.OriginalTotal)
            {
                discount = request.OriginalTotal;
            }

            return Ok(new
            {
                DiscountAmount = discount,
                FinalTotal = request.OriginalTotal - discount
            });
        }

        // DELETE: api/Vouchers/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVoucher(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null)
            {
                return NotFound();
            }

            _context.Vouchers.Remove(voucher);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool VoucherExists(int id)
        {
            return _context.Vouchers.Any(e => e.Id == id);
        }
    }
}