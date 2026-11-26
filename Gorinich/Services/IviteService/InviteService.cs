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

        public async Task<bool> CreateInvite(Guid userId, Guid projectId, CancellationToken ct = default)
        {
            var project = await _context.Projects.AnyAsync(p => p.Id == projectId);
            if (project == null)
            {
                throw new NotFoundException("");
            }

            Member member = await _context.Members.FirstOrDefaultAsync(m => m.UserId == userId);
            if (!(member.Role == MemberRole.Capitan))
            {
                throw new ForbiddenException("");
            }


            var invite = new Invite
            {
                Id = Guid.NewGuid(),
                Message = "Приглашение в проект",
                MemberId = member.Id,
                UserId = userId,
            };

            await _context.Invites.AddAsync(invite);
            await _context.SaveChangesAsync();
            return true;
        }

        public Task<bool> RejectInvite(Guid inviteId, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}
