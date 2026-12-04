using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.UserService
{
    public interface IUserService
    {
        public Task<List<UserDTO>> GetAllUsers(CancellationToken ct = default);
    }
}
