using Gorinich.Data.Enums;

namespace Gorinich.DTO.Request
{
    public class TicketReviewData
    {
        public string Comment { get; set; } = string.Empty;
        public TicketStatus Decision { get; set; }

    }
}
