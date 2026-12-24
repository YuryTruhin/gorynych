using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.IviteService
{
    public class InviteService : IInviteService
    {
        private readonly AppDBContext _context;

        public InviteService(AppDBContext context)
        {
            _context = context;
        }

        public async Task AcceptInvite(Guid currentUserId, Guid inviteId, CancellationToken ct = default)
        {
            var (invite, projectId) = await GetPendingInviteAsync(currentUserId, inviteId, ct);

            var alreadyMember = await _context.Members
                .AnyAsync(m => m.UserId == currentUserId && m.ProjectId == projectId, ct);
            if (alreadyMember)
            {
                throw new BadRequestException("Вы уже участник этого проекта");
            }

            invite.Status = InviteStatus.ACCEPTED;

            await _context.Members.AddAsync(new Member
            {
                Id = Guid.NewGuid(),
                Role = MemberRole.Member,
                JoinedAt = DateTime.UtcNow,
                UserId = currentUserId,
                ProjectId = projectId,
            }, ct);

            await _context.SaveChangesAsync(ct);
        }

        public async Task RejectInvite(Guid currentUserId, Guid inviteId, CancellationToken ct = default)
        {
            var (invite, _) = await GetPendingInviteAsync(currentUserId, inviteId, ct);

            invite.Status = InviteStatus.REJECTED;
            await _context.SaveChangesAsync(ct);
        }

        public async Task CreateInvite(Guid inviterUserId, Guid userId, Guid projectId, CancellationToken ct = default)
        {
            if (!await _context.Projects.AnyAsync(p => p.Id == projectId, ct))
            {
                throw new NotFoundException("Проект не найден");
            }

            var inviter = await _context.Members.FirstOrDefaultAsync(m => m.UserId == inviterUserId && m.ProjectId == projectId, ct);

            if (inviter == null)
            {
                throw new ForbiddenException("Вы не участник этого проекта");
            }

            if (inviter.Role != MemberRole.Capitan)
            {
                throw new ForbiddenException("Вы не капитан команды");
            }

            if (userId == inviterUserId)
            {
                throw new BadRequestException("Нельзя пригласить самого себя");
            }

            var invitedUser = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => new { u.Role })
                .FirstOrDefaultAsync(ct);
            
            if (invitedUser == null)
                throw new NotFoundException($"Пользователь {userId} не найден");
            
            if (invitedUser.Role == Gorinich.Data.UserRole.ADMIN)
                throw new BadRequestException("Администратора нельзя пригласить в проект");

            if (await _context.Members.AnyAsync(m => m.UserId == userId && m.ProjectId == projectId, ct))
            {
                throw new BadRequestException($"Пользователь {userId} уже участник проекта");
            }

            var hasPendingInvite = await _context.Invites.AnyAsync(i =>
                i.UserId == userId
                && i.Status == InviteStatus.PANDING
                && i.Member.ProjectId == projectId, ct);

            if (hasPendingInvite)
            {
                throw new BadRequestException($"Пользователь {userId} уже приглашён в проект");
            }

            await _context.Invites.AddAsync(new Invite
            {
                Id = Guid.NewGuid(),
                Message = "Приглашение в проект",
                MemberId = inviter.Id,
                UserId = userId,
                Status = InviteStatus.PANDING
            }, ct);

            await _context.SaveChangesAsync(ct);
        }

        public async Task<List<InviteDTO>> GetAllInvites(Guid userId, CancellationToken ct = default)
        {
            return await _context.Invites
                .AsNoTracking()
                .Where(i => i.UserId == userId)
                .Select(i => new InviteDTO
                {
                    Id = i.Id.ToString(),
                    Message = i.Message,
                    Status = i.Status.ToString()
                })
                .ToListAsync(ct);
        }

        private async Task<(Invite Invite, Guid ProjectId)> GetPendingInviteAsync(
            Guid currentUserId, Guid inviteId, CancellationToken ct)
        {
            var invite = await _context.Invites
                .Include(i => i.Member)
                .FirstOrDefaultAsync(i => i.Id == inviteId, ct);

            if (invite == null || invite.UserId != currentUserId)
            {
                throw new NotFoundException("Приглашение не найдено");
            }

            if (invite.Status != InviteStatus.PANDING)
            {
                throw new BadRequestException("Приглашение уже обработано");
            }

            return (invite, invite.Member.ProjectId);
        }
    }
}
