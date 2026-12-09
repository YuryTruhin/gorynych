using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.CodeService
{
    public interface ICodeService
    {
        public Task<Guid> CreateCode(Guid currentUser, CancellationToken ct = default);
        public Task<List<TesterCodeDTO>> GetAllCode(CancellationToken ct = default);
        public Task DeleteCode(Guid codeId, CancellationToken ct = default);
        public Task UseCode(Guid userId, CodeRequest codeId, CancellationToken ct = default);
    }
}
