using Gorinich.Data;
using Gorinich.Data.Enums;
using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.MemberService
{
    public interface IMemberService
    {
        public Task CreateMember(MemberRole role, Guid userId, Guid projectId, CancellationToken ct = default);
        public Task<List<MemberDTO>> GetMembers(Guid projectId, CancellationToken ct = default);
    }
}
