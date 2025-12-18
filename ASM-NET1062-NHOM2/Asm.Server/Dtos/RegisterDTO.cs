using System.ComponentModel.DataAnnotations;

namespace Asm.Server.Dtos
{
    public class RegisterDTO
    {
        [Required]
        public string FullName { get; set; }
        public string Address { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Password { get; set; }
        [Required, Compare("Password")]
        public string ConfirmPassword { get; set; }
    }
}
