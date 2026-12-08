using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Commit
    {
        public Guid Id  { get; set; }
        public string Link { get; set; }
        public string GitId { get; set; }
        public CommitStatus Status { get; set; }
        public string CreatorName { get; set; }
        public Guid ProjectId { get; set; }
        public Guid? MemberId { get; set; }


        public Project Project {  get; set; }
        public Member? Member { get; set; }

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
