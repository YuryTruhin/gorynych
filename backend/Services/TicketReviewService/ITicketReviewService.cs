using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.TicketReviewService
{
    public interface ITicketReviewService
    {
        public Task<Guid> CreateReview(Guid currentUserId, Guid ticketId, TicketReviewData reviewData, CancellationToken ct);
        public Task<List<TicketReviewDTO>> GetReviewsByTicketIds(IEnumerable<Guid> ticketIds, CancellationToken ct = default);
        public Task<List<TicketReviewDTO>> GetReviewsByTickets(IEnumerable<TicketDetailDTO> tickets, CancellationToken ct = default);
        public Task UpdateReview(Guid currentUserId, Guid ticketId, TicketReviewData reviewData, CancellationToken ct = default);
    }
}
