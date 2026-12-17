namespace Gorinich.DTO.ModelsDTO
{
    public class TicketReviewDTO
    {
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid TicketId { get; set; }
    }
}
