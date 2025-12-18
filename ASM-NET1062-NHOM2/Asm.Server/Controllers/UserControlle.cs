using Asm.Server.Dtos;
using Asm.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Yêu cầu xác thực cho tất cả các endpoint trong controller
    public class UserController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;

        public UserController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        // --- Endpoints dành cho Admin ---

        /// <summary>
        /// Lấy danh sách tất cả người dùng (dành cho Admin).
        /// </summary>
        /// <returns>Trả về danh sách user kèm thông tin role và DeletedAt.</returns>
        /// <response code="200">Danh sách người dùng được trả về thành công.</response>
        /// <response code="403">Không có quyền thực hiện hành động này.</response>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userManager.Users
                .Where(u => u.DeletedAt == null)
                .OrderByDescending(u => u.CreateAt)
                .ToListAsync();

            var userDtos = users.Select(u => new UserDto(u)).ToList();
            return Ok(userDtos);
        }

        /// <summary>
        /// Lấy thông tin một user theo ID (dành cho Admin).
        /// </summary>
        /// <param name="id">ID của người dùng cần lấy.</param>
        /// <returns>Thông tin chi tiết của người dùng.</returns>
        /// <response code="200">Thông tin người dùng được trả về thành công.</response>
        /// <response code="404">User không tồn tại hoặc đã bị soft-delete.</response>
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.DeletedAt.HasValue)
                return NotFound("User not found or has been soft-deleted.");

            return Ok(new UserDto(user));
        }

        /// <summary>
        /// Tạo một người dùng mới (dành cho Admin).
        /// </summary>
        /// <param name="dto">Thông tin user cần tạo, bao gồm Email, Password, FullName, Role, Status.</param>
        /// <returns>Thông tin user vừa tạo.</returns>
        /// <response code="201">Người dùng được tạo thành công.</response>
        /// <response code="400">Email đã tồn tại hoặc dữ liệu gửi lên không hợp lệ.</response>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser([FromBody] UserCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null) return BadRequest("Email already exists.");

            var user = new AppUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                Address = dto.Address,
                PhoneNumber = dto.Phone,
                Status = dto.Status,
                CreateAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded) return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, dto.Role);

            return StatusCode(201, new UserDto(user));
        }

        /// <summary>
        /// Cập nhật thông tin của một người dùng (dành cho Admin).
        /// </summary>
        /// <param name="id">ID của người dùng cần cập nhật.</param>
        /// <param name="dto">Dữ liệu cập nhật: FullName, Address, PhoneNumber, Status.</param>
        /// <returns>Thông tin người dùng sau khi cập nhật.</returns>
        /// <response code="200">Cập nhật thành công.</response>
        /// <response code="404">User không tồn tại hoặc đã bị soft-delete.</response>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UserUpdateDto dto)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.DeletedAt.HasValue) return NotFound("User not found.");

            user.FullName = dto.FullName;
            user.Address = dto.Address;
            user.PhoneNumber = dto.PhoneNumber;
            user.Status = dto.Status;
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return Ok(new UserDto(user));
        }

        /// <summary>
        /// Xóa tạm thời một người dùng - Soft Delete (dành cho Admin).
        /// </summary>
        /// <param name="id">ID của người dùng cần soft-delete.</param>
        /// <returns>Thông báo soft-delete thành công.</returns>
        /// <response code="200">Soft-delete thành công.</response>
        /// <response code="400">Admin không thể xóa chính mình.</response>
        /// <response code="404">User không tồn tại hoặc đã bị xóa trước đó.</response>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SoftDeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.DeletedAt.HasValue) return NotFound("User not found or already deleted.");

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.Id == currentUserId) return BadRequest("Admin cannot soft-delete their own account.");

            user.DeletedAt = DateTime.UtcNow;
            user.Status = UserStatus.Inactive;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return Ok($"User {id} soft-deleted successfully.");
        }

        /// <summary>
        /// Khôi phục một user đã bị soft-delete (dành cho Admin).
        /// </summary>
        /// <param name="id">ID của user cần khôi phục.</param>
        /// <returns>Thông tin user sau khi khôi phục.</returns>
        /// <response code="200">Khôi phục thành công.</response>
        /// <response code="400">User chưa bị soft-delete.</response>
        /// <response code="404">User không tồn tại.</response>
        [HttpPost("{id}/restore")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RestoreUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound("User not found.");

            if (user.DeletedAt.HasValue)
            {
                user.DeletedAt = null;
                user.Status = UserStatus.Active;
                user.UpdatedAt = DateTime.UtcNow;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded) return BadRequest(result.Errors);

                return Ok(new UserDto(user));
            }

            return BadRequest("User is not soft-deleted.");
        }

        // --- Endpoints dành cho User/Admin ---

        /// <summary>
        /// Lấy thông tin profile của người dùng hiện tại.
        /// </summary>
        /// <returns>Thông tin user hiện tại.</returns>
        /// <response code="200">Lấy profile thành công.</response>
        /// <response code="401">User chưa đăng nhập hoặc token không hợp lệ.</response>
        /// <response code="404">User không tồn tại hoặc đã bị xóa.</response>
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized("User ID not found in token.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.DeletedAt.HasValue) return NotFound("User not found.");

            return Ok(new UserDto(user));
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân của người dùng hiện tại.
        /// </summary>
        /// <param name="dto">Dữ liệu cập nhật: FullName, Address, PhoneNumber.</param>
        /// <returns>Thông tin user sau khi cập nhật.</returns>
        /// <response code="200">Cập nhật profile thành công.</response>
        /// <response code="404">User không tồn tại hoặc đã bị xóa.</response>
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || user.DeletedAt.HasValue) return NotFound("User not found.");

            user.FullName = dto.FullName;
            user.Address = dto.Address;
            user.PhoneNumber = dto.PhoneNumber;
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return Ok(new UserDto(user));
        }
    }
}
