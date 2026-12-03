using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.IviteService
{
    public interface IInviteService
    {
        Task AcceptInvite(Guid currentUserId, Guid inviteId, CancellationToken ct = default);

        Task RejectInvite(Guid currentUserId, Guid inviteId, CancellationToken ct = default);

        Task CreateInvite(Guid inviterUserId, Guid userId, Guid projectId, CancellationToken ct = default);

        Task<List<InviteDTO>> GetAllInvites(Guid userId, CancellationToken ct = default);
    }
}