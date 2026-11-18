namespace Gorinich.Data.Models
{
    public class Commit
    {
        public Guid Id  { get; set; }
        public string Link { get; set; }

        public Project Project {  get; set; }
        public Member Member { get; set; }
        public ICollection<Ticket> Tickets = new List<Ticket>();
    }
}
