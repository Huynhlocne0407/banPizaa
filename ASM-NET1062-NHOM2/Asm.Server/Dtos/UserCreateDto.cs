using Asm.Server.Models;
using System.ComponentModel.DataAnnotations;

namespace Asm.Server.Dtos
{
    public class UserCreateDto
    {
        [Required]
        public string FullName { get; set; }
        public string Address { get; set; }

        public string Email { get; set; }
        public string Phone { get; set; }
        public string Password { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Pending;
        public string Role { get; set; } = "User"; // Role mặc định
    }
}
