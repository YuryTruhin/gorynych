using Gorinich.Data.Enums;

namespace Gorinich.Data
{
    public class User
    {
        public Guid Id { get; set; }

        public string Name { get; set; }
        public string Login { get; set; }

        public string Email { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Nothing;

        public UserRole Role { get; set; }

        public string PasswordHash { get; set; }
    }
}
