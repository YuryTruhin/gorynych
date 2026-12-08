using Gorinich.DTO.Request;

namespace Gorinich.Services.TicketReviewService
{
    public interface ITicketReviewService
    {
        Task<Guid> CreateReview(Guid currentUserId, Guid ticketId, TicketReviewData reviewData, CancellationToken ct);
    }
}
