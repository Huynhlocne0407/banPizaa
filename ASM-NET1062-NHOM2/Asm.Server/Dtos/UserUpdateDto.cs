using Asm.Server.Models;

namespace Asm.Server.Dtos
{
    public class UserUpdateDto
    {
        public string FullName { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public UserStatus Status { get; set; }
    }
}
