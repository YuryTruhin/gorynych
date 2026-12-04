using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.TicketService
{
    public class TicketService : ITicketService
    {
        private AppDBContext _context;

        public TicketService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<Guid> CreateTicket(Guid currentUserId, Guid projectId, TicketRequest ticketData, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == projectId, ct);

            if (!projectExists)
                throw new NotFoundException("Проект не найден");

            var canCreate = await _context.Users
                .AnyAsync(u => u.Id == currentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (!canCreate)
                throw new UnauthorizedException("Только тестировщик или админ может создавать тикеты");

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
                MemberId = null,
                ProjectId = projectId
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

        public Task AcceptTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            throw new NotImplementedException();
        }

        public Task RejectTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            throw new NotImplementedException();
        }

        public async Task TakeTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            var ticket = await _context.Tickets
                .Where(t => t.id == ticketId)
                .Select(t => new { t.ProjectId, t.MemberId })
                .FirstOrDefaultAsync(ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var memberId = await _context.Members
                .Where(m => m.UserId == currentUserId && m.ProjectId == ticket.ProjectId)
                .Select(m => (Guid?)m.Id)
                .FirstOrDefaultAsync(ct);

            if (memberId == null)
                throw new UnauthorizedException("Вы не состоите в команде этого проекта");

            if (ticket.MemberId != null)
                throw new ExternalServiceException("Тикет уже занят");

            var updated = await _context.Tickets
                .Where(t => t.id == ticketId && t.MemberId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.MemberId, memberId), ct);

            if (updated == 0)
                throw new ExternalServiceException("Тикет уже занят");
        }

    }
}
