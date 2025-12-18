using Asm.Server.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Google.Apis.Auth;
using Asm.Server.Dtos;

namespace Asm.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IConfiguration _config;

        public AuthController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IConfiguration config)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
        }

        /// <summary>
        /// Đăng ký người dùng mới.
        /// </summary>
        /// <param name="dto">Chứa thông tin đăng ký: Email, Password, FullName, Address, Phone.</param>
        /// <returns>Trả về thông báo thành công và thông tin user vừa tạo.</returns>
        /// <response code="200">Người dùng được đăng ký thành công.</response>
        /// <response code="400">Dữ liệu gửi lên không hợp lệ hoặc email đã tồn tại.</response>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                return BadRequest("Email already exists.");

            var user = new AppUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                Address = dto.Address,
                PhoneNumber = dto.Phone,
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, "User");

            return Ok(new
            {
                message = "Register successfully",
                user = new
                {
                    user.Id,
                    user.Email,
                    user.FullName,
                    user.Address,
                    user.PhoneNumber
                }
            });
        }

        /// <summary>
        /// Đăng nhập người dùng bằng Email và Password.
        /// </summary>
        /// <param name="dto">Chứa thông tin đăng nhập: Email, Password.</param>
        /// <returns>Trả về JWT Token và thông tin user.</returns>
        /// <response code="200">Đăng nhập thành công, trả về token và user info.</response>
        /// <response code="401">Email hoặc mật khẩu không đúng.</response>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null) return Unauthorized("Invalid email or password.");

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
            if (!result.Succeeded) return Unauthorized("Invalid email or password.");

           
            var roles = await _userManager.GetRolesAsync(user);
          
            var role = roles.FirstOrDefault();

            var token = await GenerateJwtToken(user);

            return Ok(new
            {
                Token = token,
                User = new
                {
                    user.Id,
                    user.Email,
                    user.FullName,
                    Role = role
                }
            });
        }

        /// <summary>
        /// Đăng nhập người dùng bằng tài khoản Google.
        /// </summary>
        /// <param name="request">Chứa IdToken nhận từ client.</param>
        /// <returns>Trả về JWT Token và thông tin user.</returns>
        /// <response code="200">Đăng nhập Google thành công, trả về token và user info.</response>
        /// <response code="400">Token Google không hợp lệ.</response>
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDTO request)
        {
            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken);
            }
            catch
            {
                return BadRequest("Invalid Google token.");
            }

            var email = payload.Email;
            var fullName = payload.Name;

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    Address = ""
                };

                var result = await _userManager.CreateAsync(user);
                if (!result.Succeeded) return BadRequest(result.Errors);

                await _userManager.AddToRoleAsync(user, "User");
            }

            var token = await GenerateJwtToken(user);

            var roles = await _userManager.GetRolesAsync(user);
           
            var role = roles.FirstOrDefault();

            return Ok(new
            {
                Token = token,
                User = new
                {
                    user.Id,
                    user.Email,
                    user.FullName,
                    Role = role
                }
            });
        }

        /// <summary>
        /// Tạo JWT Token cho người dùng.
        /// </summary>
        /// <param name="user">Người dùng cần tạo token.</param>
        /// <returns>JWT Token dạng string.</returns>
        private async Task<string> GenerateJwtToken(AppUser user)
        {
            var jwtSettings = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("FullName", user.FullName ?? "")
            };

            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(jwtSettings["DurationInMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
