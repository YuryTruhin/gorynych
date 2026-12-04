using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Project
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public ProgrammingLanguage Language { get; set; }
        public ProjectStatus Status { get; set; }
        public string Link { get; set; }
        public string LastCommit { get; set; }

        public ICollection<Commit> Commits { get; set; } = new List<Commit>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();


    }
}
