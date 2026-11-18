using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Member
    {
        public  MemberRole Role { get; set; }
        public DateTime JoinedAt { get; set; }

        public Guid UserID { get; set; }
        public Guid ProjectId { get; set; }

        public User User { get; set; }
        public Project Project { get; set; }

    }
}
