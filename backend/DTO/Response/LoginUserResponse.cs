using Gorinich.DTO.ModelsDTO;

namespace Gorinich.DTO.Response
{
    public class LoginUserResponse
    {
        public string Tocken { get; set; }
        public string RefreshToken { get; set; }
        public UserDTO User { get; set; }
    }
}
