using Gorinich.Data;
using Gorinich.DTO.ModelsDTO;

namespace Gorinich.DTO.Request
{
    public class CreateProjectRequest
    {
        public string Name { get; set; }
        public string Link { get; set; }
        public string Language { get; set; }
        public string InitialCommitId { get; set; }

        public List<Guid> Users { get; set; }
    }
}
