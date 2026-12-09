using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.CodeService
{
    public interface ICodeService
    {
        public Task<Guid> CreateCode(Guid currentUser, CancellationToken ct = default);
        public Task<List<TesterCodeDTO>> GetAllCode(CancellationToken ct = default);
        public Task DeleteCode(Guid codeId, CancellationToken ct = default);
        public Task UseCode(Guid userId, Guid codeId, CancellationToken ct = default);
    }
}
