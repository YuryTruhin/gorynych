namespace Gorinich.DTO.Request
{
    public class TicketRequest
    {
        public string Description { get; set; }
        public string? Justification { get; set; }
        public int Priority { get; set; }
        public DateTime Deadline { get; set; }
        public List<IFormFile>? Files { get; set; }
    }
}