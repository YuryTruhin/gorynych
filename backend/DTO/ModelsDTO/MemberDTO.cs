using Gorinich.Data.Enums;

namespace Gorinich.DTO.ModelsDTO
{
    public class MemberDTO
    {
        public string Role { get; set; }
        public DateTime JoinedAt { get; set; }
        public Guid ProjectId {  get; set; }

        public string Name { get; set; }
    }
}
