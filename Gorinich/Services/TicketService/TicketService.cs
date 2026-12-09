using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.TicketReviewService;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.TicketService
{
    public class TicketService : ITicketService
    {
        private AppDBContext _context;
        private ITicketReviewService _ticketReviewService;

        public TicketService(AppDBContext context, ITicketReviewService ticketReviewService)
        {
            _context = context;
            _ticketReviewService = ticketReviewService;
        }

        public async Task<Guid> CreateTicket(Guid currentUserId, Guid projectId, Guid commitId, TicketRequest ticketData, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == projectId, ct);

            if (!projectExists)
                throw new NotFoundException("Проект не найден");

            var commit = await _context.Commits
                .FirstOrDefaultAsync(c => c.Id == commitId && c.ProjectId == projectId, ct);

            if (commit == null)
                throw new NotFoundException("Коммит не найден в этом проекте");

            var creator = await GetReviewer(currentUserId, "Только тестировщик или админ может создавать тикеты", ct);

            if (ticketData.Deadline <= DateTime.UtcNow)
                throw new ExternalServiceException("Дедлайн должен быть в будущем");

            if (string.IsNullOrWhiteSpace(ticketData.Description))
                ticketData.Description = "";

            if (string.IsNullOrEmpty(ticketData.Justification))
                ticketData.Justification = "";

            var ticket = new Ticket
            {
                id = Guid.NewGuid(),
                status = TicketStatus.Pending,
                Description = ticketData.Description.Trim(),
                Justification = ticketData.Justification.Trim(),
                Priopity = ticketData.Priority,
                Deadline = ticketData.Deadline,
                GitId = commit.GitId,
                MemberId = null,
                ProjectId = projectId,
                CommitId = commitId,
                UserId = creator.Id,
                CreatorName = creator.Name
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync(ct);

            return ticket.id;
        }

        public async Task<List<TicketDetailDTO>> GetTickets(Guid currentUserId, Guid projectId, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == projectId, ct);

            if (!projectExists)
                throw new NotFoundException("Проект не найден");

            var hasAccess = await _context.Users
                .Where(u => u.Id == currentUserId)
                .AnyAsync(u =>
                    u.Role == UserRole.ADMIN ||
                    u.Role == UserRole.TESTER ||
                    _context.Members.Any(m => m.UserId == u.Id && m.ProjectId == projectId),
                    ct);

            if (!hasAccess)
                throw new UnauthorizedException("У вас нет доступа к этому проекту");

            var tickets = await _context.Tickets
                .Where(t => t.ProjectId == projectId)
                .OrderByDescending(t => t.Priopity)
                .ThenBy(t => t.Deadline)
                .Select(t => new TicketDetailDTO
                {
                    Id = t.id.ToString(),
                    DeadLine = t.Deadline,
                    WorkerName = t.Member.User.Name,
                    Description = t.Description,
                    Reason = t.Justification,
                    Priority = t.Priopity,
                    Status = t.status.ToString(),
                    Attachments = t.Attachments
                        .Select(a => new AttachedDTO())
                        .ToList()
                })
                .ToListAsync(ct);

            return tickets;
        }

        public async Task DeleteTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.id == ticketId, ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var canDelete = await _context.Users.AnyAsync(u => u.Id == currentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (!canDelete)
                throw new UnauthorizedException("Только тестировщик или админ может удалять тикеты");

            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync(ct);
        }

        public async Task AcceptTicket(Guid currentUserId, Guid ticketId, string comment, CancellationToken ct)
        {
            var resuest = new TicketReviewData
            {
                Comment = comment,
                Decision = TicketStatus.Accepted
            };

            await _ticketReviewService.CreateReview(currentUserId, ticketId, resuest, ct);
        }

        public async Task RejectTicket(Guid currentUserId, Guid ticketId, string comment, CancellationToken ct)
        {
            var resuest = new TicketReviewData
            {
                Comment = comment,
                Decision = TicketStatus.Rejected
            };

            await _ticketReviewService.CreateReview(currentUserId, ticketId, resuest, ct);
        }

        public async Task TakeTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            var ticket = await _context.Tickets
                .Where(t => t.id == ticketId)
                .Select(t => new { t.ProjectId, t.MemberId, t.status })
                .FirstOrDefaultAsync(ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var memberId = await _context.Members
                .Where(m => m.UserId == currentUserId && m.ProjectId == ticket.ProjectId)
                .Select(m => (Guid?)m.Id)
                .FirstOrDefaultAsync(ct);

            if (memberId == null)
                throw new UnauthorizedException("Вы не состоите в команде этого проекта");

            if (ticket.status == TicketStatus.Accepted)
                throw new ExternalServiceException("Тикет уже закрыт");

            if (ticket.MemberId != null)
                throw new ExternalServiceException("Тикет уже занят");

            var updated = await _context.Tickets
                .Where(t => t.id == ticketId && t.MemberId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.MemberId, memberId), ct);

            if (updated == 0)
                throw new ExternalServiceException("Тикет уже занят");
        }

        private async Task ReviewTicket(Guid currentUserId, Guid ticketId, TicketStatus decision, CancellationToken ct)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.id == ticketId, ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var reviewer = await GetReviewer(currentUserId, "Только тестировщик или админ может проверять тикеты", ct);

            if (ticket.status != TicketStatus.Chek)
                throw new ExternalServiceException("Тикет не находится на проверке");

            ticket.status = decision;

            _context.TicketReviews.Add(new TicketReview
            {
                Id = Guid.NewGuid(),
                TicketId = ticket.id,
                Desition = decision,
                Comment = "",
                CreatedAt = DateTime.UtcNow,
                UserId = reviewer.Id,
                CreatorName = reviewer.Name
            });

            await _context.SaveChangesAsync(ct);
        }

        private async Task<User> GetReviewer(Guid userId, string errorMessage, CancellationToken ct)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId &&
                           (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (user == null)
                throw new UnauthorizedException(errorMessage);

            return user;
        }
    }
}