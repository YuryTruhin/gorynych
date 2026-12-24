using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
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

            var existingReview = await _context.TicketReviews
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync(r => r.TicketId == ticketId, ct);

            if (existingReview != null && existingReview.UserId != reviewer.Id)
                throw new UnauthorizedException("Нельзя изменить решение другого проверяющего");

            if (existingReview != null)
            {
                await UpdateReview(currentUserId, ticketId, reviewData, ct);
                return existingReview.Id;
            }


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
            
            await UpdateCommitStatus(ticket.CommitId, ct);

            return review.Id;
        }

        public async Task<List<TicketReviewDTO>> GetReviewsByTicketIds(IEnumerable<Guid> ticketIds, CancellationToken ct = default)
        {
            if (ticketIds == null)
                return new List<TicketReviewDTO>();

            var idList = ticketIds.Distinct().ToList();
            if (idList.Count == 0)
                return new List<TicketReviewDTO>();

            return await _context.TicketReviews
                .AsNoTracking()
                .Where(r => idList.Contains(r.TicketId))
                .Select(r => new TicketReviewDTO
                {
                    TicketId = r.TicketId,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync(ct);
        }


        public async Task<List<TicketReviewDTO>> GetReviewsByTickets(IEnumerable<TicketDetailDTO> tickets, CancellationToken ct = default)
        {
            if (tickets == null)
                return new List<TicketReviewDTO>();

            var ticketGuids = tickets
                .Where(t => !string.IsNullOrWhiteSpace(t.Id) && Guid.TryParse(t.Id, out _))
                .Select(t => Guid.Parse(t.Id))
                .Distinct()
                .ToList();

            return await GetReviewsByTicketIds(ticketGuids, ct);
        }

        public async Task UpdateReview(Guid currentUserId, Guid ticketId, TicketReviewData reviewData, CancellationToken ct = default)
        {
            var comment = reviewData.Comment?.Trim() ?? "";

            if (reviewData.Decision != TicketStatus.Accepted && reviewData.Decision != TicketStatus.Rejected)
                throw new ExternalServiceException("Решение должно быть Accepted или Rejected");

            if (reviewData.Decision == TicketStatus.Rejected && comment.Length == 0)
                throw new ExternalServiceException("При отклонении нужен комментарий");

            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.id == ticketId, ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var reviewer = await _context.Users.FirstOrDefaultAsync(u => u.Id == currentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);
            if (reviewer == null)
                throw new UnauthorizedException("Только тестировщик или админ может проверять тикеты");

            var review = await _context.TicketReviews
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync(r => r.TicketId == ticketId, ct);

            if (review == null)
                throw new NotFoundException("Ревью для данного тикета не найдено");

            if (review.UserId != reviewer.Id && reviewer.Role != UserRole.ADMIN)
                throw new UnauthorizedException("Изменить ревью может только его автор или администратор");

            review.Desition = reviewData.Decision;
            review.Comment = comment;

            ticket.status = reviewData.Decision;

            await _context.SaveChangesAsync(ct);

            await UpdateCommitStatus(ticket.CommitId, ct);
        }
        private async Task UpdateCommitStatus(Guid commitId, CancellationToken ct)
        {
            var hasTicketsOnReview = await _context.Tickets
                .AnyAsync(t => t.CommitId == commitId && t.status == TicketStatus.Chek, ct);
        
            if (!hasTicketsOnReview)
            {
                await _context.Commits
                    .Where(c => c.Id == commitId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommitStatus.Checked), ct);
            }
        }
    }
}
