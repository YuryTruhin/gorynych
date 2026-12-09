using Gorinich.Data.Enums;

namespace Gorinich.DTO.ModelsDTO
{
    public class TesterCodeDTO
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public CodeStatus Status { get; set; }
    }
}
