using Gorinich.Data;
using Gorinich.Data.Enums;

namespace Gorinich.Services.MemberService
{
    public interface IMemberService
    {
        public Task<bool> CreateMember(MemberRole role, Guid userId, Guid projectId, CancellationToken ct = default);
    }
}
