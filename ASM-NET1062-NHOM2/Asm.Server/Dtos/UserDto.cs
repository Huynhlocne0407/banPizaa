using Asm.Server.Models;

namespace Asm.Server.Dtos
{
    public class UserDto
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string FullName { get; set; }
        public string Address { get; set; }
        public UserStatus Status { get; set; }
        public DateTime CreateAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        public UserDto(AppUser user)
        {
            Id = user.Id;
            UserName = user.UserName;
            Email = user.Email;
            PhoneNumber = user.PhoneNumber;
            FullName = user.FullName;
            Address = user.Address;
            Status = user.Status;
            CreateAt = user.CreateAt;
            UpdatedAt = user.UpdatedAt;
            DeletedAt = user.DeletedAt;
        }
    }
}
