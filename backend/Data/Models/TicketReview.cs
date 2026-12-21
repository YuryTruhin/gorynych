using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class TicketReview
    {
        public Guid Id {  get; set; }
        public TicketStatus Desition {get; set;}
        public string Comment { get; set;}
        public DateTime CreatedAt { get; set;}
        public string CreatorName { get; set; }

        public Guid? UserId { get; set;}
        public Guid TicketId { get; set;}

        public User? User { get; set;}
        public Ticket Ticket { get; set;} 
    }
}
