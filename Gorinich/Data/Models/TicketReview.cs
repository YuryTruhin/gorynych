using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class TicketReview
    {
        public Guid Id {  get; set; }
        public TicketStatus Desition {get; set;}
        public string Comment { get; set;}
        public DateTime ReviewedAt { get; set;}

        public Guid UserId { get; set;}
        public Guid ProjectId { get; set;}

        public User User { get; set;}
        public Project Project { get; set;} 
    }
}
