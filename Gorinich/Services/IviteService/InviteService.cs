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

        public Task<bool> AcceptInvite(Guid inviteId, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> CreateInvite(Guid memberId,Guid userId, Guid projectId, CancellationToken ct = default)
        {
            var project = await _context.Projects.AnyAsync(p => p.Id == projectId);
            if (project == null)
            {
                throw new NotFoundException("Проект не найден");
            }

            var member = await _context.Members.FirstOrDefaultAsync(m => m.UserId == memberId);
            if (member == null)
            {
                throw new NotFoundException($"{userId} Пользователь не найден");
            }

            if (!(member.Role == MemberRole.Capitan))
            {
                throw new ForbiddenException("Вы не капитан команды");
            }


            var invite = new Invite
            {
                Id = Guid.NewGuid(),
                Message = "Приглашение в проект",
                MemberId = member.Id,
                UserId = userId,
                Status = InviteStatus.PANDING
            };

            _context.Invites.Add(invite);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<InviteDTO>> GetAllInvites(Guid userId, CancellationToken ct = default)
        {


            return await _context.Invites.Select(i => new InviteDTO
            {
                Id = i.Id.ToString(),
                Message = i.Message,
                Status = i.Status.ToString()
            })
                .ToListAsync();
        }

        public Task<bool> RejectInvite(Guid inviteId, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}
