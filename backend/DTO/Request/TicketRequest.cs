using System.ComponentModel.DataAnnotations;
namespace Gorinich.DTO.Request
{
    public class TicketRequest
    {
        [StringLength(500)]
        public string Description { get; set; }
        [StringLength(500)]
        public string? Justification { get; set; }
        [Range(0, int.MaxValue)]
        public int Priority { get; set; }
        public DateTime Deadline { get; set; }
        public List<IFormFile>? Files { get; set; }
    }
}
