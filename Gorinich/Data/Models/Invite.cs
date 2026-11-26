using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Invite
    {
        public Guid Id { get; set; }
        public string Message { get; set; }
        public InviteStatus Status { get; set; }

        public Guid UserId { get; set; }
        public Guid MemberId { get; set; }

        public Member Member { get; set; }
        public User User { get; set; }
    }
}
