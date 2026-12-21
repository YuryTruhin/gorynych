using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Ticket
    {
        public Guid id { get; set; }
        public TicketStatus status { get; set; }
        public DateTime Deadline { get; set; }
        public string Description { get; set; }
        public string Justification { get; set; }
        public int Priopity { get; set; }   
        public Guid? MemberId {  get; set; }
        public string CreatorName { get; set; }
        public string GitId { get; set; }

        public Guid CommitId { get; set; }
        public Guid ProjectId { get; set; }
        public Guid? UserId {  get; set; }

        public ICollection<Attechment> Attachments { get; set; } = new List<Attechment>();
        public Project Project { get; set; }
        public Commit Commit { get; set; }
        public User? User { get; set; }
        public Member? Member { get; set; }
    }
}
