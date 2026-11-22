using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Member
    {
        public Guid Id { get; set; }
        public  MemberRole Role { get; set; }
        public DateTime JoinedAt { get; set; }

        public Guid UserId { get; set; }
        public Guid ProjectId { get; set; }

        public User User { get; set; }
        public Project Project { get; set; }

    }
}
