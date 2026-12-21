using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class ProjectReview
    {
        public Guid Id { get; set; }
        public ProjectStatus Desision {  get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatorName { get; set; }

        public Guid? UserId { get; set; }
        public Guid ProjectId { get; set; }

        public User? User { get; set; }
        public Project Project { get; set; }
    }
}
