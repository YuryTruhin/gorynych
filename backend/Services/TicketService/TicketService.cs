using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.FileStorage;
using Gorinich.Services.TicketReviewService;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.TicketService
{
    public class TicketService : ITicketService
    {
        private const int MaxFiles = 5;
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".webp"
        };

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".webp",
            ".pdf", ".txt", ".log", ".json", ".zip"
        };

        private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

        private AppDBContext _context;
        private ITicketReviewService _ticketReviewService;
        private IFileStorage _storage;

        public TicketService(AppDBContext context, ITicketReviewService ticketReviewService, IFileStorage storage)
        {
            _context = context;
            _ticketReviewService = ticketReviewService;
            _storage = storage;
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

            var files = ticketData.Files ?? new List<IFormFile>();
            ValidateFiles(files);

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

            var savedKeys = new List<string>();

            try
            {
                foreach (var file in files)
                {
                    var key = await _storage.SaveAsync(file, ct);
                    savedKeys.Add(key);

                    var extension = Path.GetExtension(file.FileName);

                    ticket.Attachments.Add(new Attechment
                    {
                        Id = Guid.NewGuid(),
                        Name = Path.GetFileName(file.FileName),
                        Type = ImageExtensions.Contains(extension) ? ContentType.Photo : ContentType.Text,
                        StorageKey = key,
                        SizeByte = (int)file.Length,
                        TicketId = ticket.id
                    });
                }

                _context.Tickets.Add(ticket);
                await _context.SaveChangesAsync(ct);
            }
            catch
            {
                foreach (var key in savedKeys)
                    _storage.Delete(key);

                throw;
            }

            return ticket.id;
        }

        public async Task<List<TicketDetailDTO>> GetTickets(Guid currentUserId, Guid projectId, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == projectId, ct);

            if (!projectExists)
                throw new NotFoundException("Проект не найден");

            await EnsureProjectAccess(currentUserId, projectId, ct);

            var tickets = await _context.Tickets
                .Where(t => t.ProjectId == projectId)
                .OrderByDescending(t => t.Priopity)
                .ThenBy(t => t.Deadline)
                .Select(t => new TicketDetailDTO
                {
                    Id = t.id.ToString(),
                    DeadLine = t.Deadline,
                    WorkerName = t.Member != null ? t.Member.User.Name : null,
                    Description = t.Description,
                    Reason = t.Justification,
                    Priority = t.Priopity,
                    Status = t.status.ToString(),
                    Attachments = t.Attachments
                        .Select(a => new AttachedDTO
                        {
                            Id = a.Id.ToString(),
                            Name = a.Name,
                            Type = a.Type.ToString(),
                            SizeByte = a.SizeByte
                        })
                        .ToList()
                })
                .ToListAsync(ct);

            return tickets;
        }

        public async Task<(Stream Stream, string FileName, string ContentType)> GetAttachment(Guid currentUserId, Guid attachmentId, CancellationToken ct)
        {
            var attachment = await _context.Attechments
                .Where(a => a.Id == attachmentId)
                .Select(a => new
                {
                    a.Name,
                    a.StorageKey,
                    ProjectId = a.Ticket.ProjectId
                })
                .FirstOrDefaultAsync(ct);

            if (attachment == null)
                throw new NotFoundException("Вложение не найдено");

            await EnsureProjectAccess(currentUserId, attachment.ProjectId, ct);

            if (!ContentTypeProvider.TryGetContentType(attachment.Name, out var contentType))
                contentType = "application/octet-stream";

            Stream stream;
            try
            {
                stream = _storage.OpenRead(attachment.StorageKey);
            }
            catch (FileNotFoundException)
            {
                throw new NotFoundException("Файл вложения не найден в хранилище");
            }

            return (stream, attachment.Name, contentType);
        }

        public async Task DeleteTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Attachments)
                .FirstOrDefaultAsync(t => t.id == ticketId, ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            var canDelete = await _context.Users.AnyAsync(u => u.Id == currentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (!canDelete)
                throw new UnauthorizedException("Только тестировщик или админ может удалять тикеты");

            var keys = ticket.Attachments.Select(a => a.StorageKey).ToList();

            _context.Tickets.Remove(ticket); 
            await _context.SaveChangesAsync(ct);

            foreach (var key in keys)
                _storage.Delete(key);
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
            await EnsureExecutor(currentUserId, ticketId, ct);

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

            if (ticket.status != TicketStatus.Pending)
                throw new ExternalServiceException("Взять можно только ожидающий тикет");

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

        private async Task EnsureProjectAccess(Guid userId, Guid projectId, CancellationToken ct)
        {
            var hasAccess = await _context.Users
                .Where(u => u.Id == userId)
                .AnyAsync(u =>
                    u.Role == UserRole.ADMIN ||
                    u.Role == UserRole.TESTER ||
                    _context.Members.Any(m => m.UserId == u.Id && m.ProjectId == projectId),
                    ct);

            if (!hasAccess)
                throw new UnauthorizedException("У вас нет доступа к этому проекту");
        }

        private static void ValidateFiles(List<IFormFile> files)
        {
            if (files.Count > MaxFiles)
                throw new ExternalServiceException($"Можно прикрепить не более {MaxFiles} файлов");

            foreach (var file in files)
            {
                if (file.Length == 0)
                    throw new ExternalServiceException($"Файл «{file.FileName}» пустой");

                if (file.Length > MaxFileSizeBytes)
                    throw new ExternalServiceException($"Файл «{file.FileName}» больше {MaxFileSizeBytes / 1024 / 1024} МБ");

                var extension = Path.GetExtension(file.FileName);

                if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                    throw new ExternalServiceException($"Тип файла «{file.FileName}» не поддерживается");
            }
        }

        private async Task EnsureExecutor(Guid userId, Guid ticketId, CancellationToken ct)
        {
            var access = await _context.Tickets
                .Where(t => t.id == ticketId)
                .Select(t => new
                {
                    t.ProjectId,
                    Role = _context.Users.Where(u => u.Id == userId).Select(u => (Gorinich.Data.UserRole?)u.Role).FirstOrDefault(),
                    MemberRole = _context.Members.Where(m => m.UserId == userId && m.ProjectId == t.ProjectId)
                        .Select(m => (MemberRole?)m.Role).FirstOrDefault(),
                    AssignedUserId = t.Member != null ? (Guid?)t.Member.UserId : null
                })
                .FirstOrDefaultAsync(ct);

            if (access == null)
                throw new NotFoundException("Тикет не найден");

            if (access.Role != Gorinich.Data.UserRole.EXECUTOR && access.Role != Gorinich.Data.UserRole.TESTER && access.Role != Gorinich.Data.UserRole.ADMIN || access.MemberRole == null)
                throw new UnauthorizedException("Взять или освободить тикет может только участник проекта с ролью исполнителя");

            if (access.AssignedUserId != null && access.AssignedUserId != userId)
                throw new UnauthorizedException("Нельзя изменять назначение чужого тикета");
        }

        public async Task PassTicket(Guid currentUserId, Guid ticketId, CancellationToken ct)
        {
            await EnsureExecutor(currentUserId, ticketId, ct);

            var ticket = await _context.Tickets
                .Where(t => t.id == ticketId)
                .Select(t => new
                {
                    t.status,
                    t.MemberId,
                    AssignedUserId = t.Member != null ? (Guid?)t.Member.UserId : null
                })
                .FirstOrDefaultAsync(ct);

            if (ticket == null)
                throw new NotFoundException("Тикет не найден");

            if (ticket.MemberId == null)
                throw new ExternalServiceException("Тикет никем не взят");

            if (ticket.AssignedUserId != currentUserId)
                throw new UnauthorizedException("Вы не можете отказаться от чужого тикета");

            if (ticket.status == TicketStatus.Accepted)
                throw new ExternalServiceException("Нельзя отказаться от уже принятого тикета");

            var updated = await _context.Tickets
                .Where(t => t.id == ticketId && t.MemberId == ticket.MemberId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.MemberId, (Guid?)null), ct);

            if (updated == 0)
                throw new ExternalServiceException("Не удалось отказаться от тикета");
        }
    }
}
