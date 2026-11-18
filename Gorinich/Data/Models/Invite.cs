namespace Gorinich.Data.Models
{
    public class Invite
    {
        public Guid Id { get; set; }
        public string Message { get; set; }

        public Guid UserID { get; set; }
        public Guid MemberId { get; set; }

        public Member Member { get; set; }
        public User User { get; set; }
    }
}
