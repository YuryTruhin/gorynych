using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.TicketReviewService
{
    public class TicketReviewService : ITicketReviewService
    {
        private readonly AppDBContext _context;

        public TicketReviewService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<Guid> CreateReview(Guid currentUserId, Guid ticketId, TicketReviewData reviewData, CancellationToken ct)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.id == ticketId, ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var reviewer = await _context.Users.FirstOrDefaultAsync(u => u.Id == currentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (reviewer == null)
                throw new UnauthorizedException("Только тестировщик или админ может проверять тикеты");

            if (reviewData.Decision != TicketStatus.Accepted && reviewData.Decision != TicketStatus.Rejected)
                throw new ExternalServiceException("Решение должно быть Accepted или Rejected");

            var comment = reviewData.Comment?.Trim() ?? "";

            if (reviewData.Decision == TicketStatus.Rejected && comment.Length == 0)
                throw new ExternalServiceException("При отклонении нужен комментарий");

            if (ticket.status != TicketStatus.Chek)
                throw new ExternalServiceException("Тикет не находится на проверке");

            var review = new TicketReview
            {
                Id = Guid.NewGuid(),
                TicketId = ticket.id,
                Desition = reviewData.Decision,
                Comment = comment,
                CreatedAt = DateTime.UtcNow,
                UserId = reviewer.Id,
                CreatorName = reviewer.Name
            };

            ticket.status = reviewData.Decision;
            _context.TicketReviews.Add(review);

            await _context.SaveChangesAsync(ct);

            return review.Id;
        }
    }
}
