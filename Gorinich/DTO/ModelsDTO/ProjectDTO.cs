using Gorinich.Data.Enums;
using Gorinich.Data.Models;

namespace Gorinich.DTO.ModelsDTO
{
    public class ProjectDTO
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Language { get; set; }
        public string Status { get; set; }
        public string Link { get; set; }
        public string LastCommit { get; set; }
        public int TiketCount { get; set; }
       

    }
}
