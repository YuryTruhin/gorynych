using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.IviteService
{
    public interface IInviteService
    {
        public Task<bool> CreateInvite(Guid memberId, Guid userId, Guid projectId, CancellationToken ct = default);
        public Task<bool> AcceptInvite(Guid inviteId, CancellationToken ct = default);
        public Task<bool> RejectInvite(Guid inviteId, CancellationToken ct = default);
        public Task<List<InviteDTO>> GetAllInvites( Guid userId, CancellationToken ct = default);
    }
}
