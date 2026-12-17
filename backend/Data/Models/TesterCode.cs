using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class TesterCode
    {
        public Guid Id { get; set; }
        public CodeStatus Status { get; set; }
        public string Code { get; set; }
        public Guid UserId { get; set; }

        public User User { get; set; }
    }
}
