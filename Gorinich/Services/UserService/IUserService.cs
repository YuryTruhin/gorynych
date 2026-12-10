using Gorinich.Data;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.UserService
{
    public interface IUserService
    {
        Task<List<UserDTO>> GetAllUsers(CancellationToken ct = default);
        Task<UserDTO> GetUser(Guid id, CancellationToken ct = default);
        Task<UserDTO> UpdateUser(Guid id, ChangeUserInfo request, CancellationToken ct = default);
        Task ChangeUserRole(Guid userId, UserRole role, CancellationToken ct = default);
        Task DeleteUser(Guid id, CancellationToken ct = default);
        Task<List<UserDTO>> GetWaitingUser(CancellationToken ct = default);
        Task AproveUserApplication(Guid userid, CancellationToken ct = default);
        Task CanceUserApplication(Guid userid, CancellationToken ct = default);
        
    }
}