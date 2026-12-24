namespace Gorinich.DTO.ModelsDTO
{
    public class CommitDTO
    {
        public Guid Id { get; set; }
        public string GitId { get; set; }
        public string ProjectName { get; set; }
        public int TicketsCount { get; set; }
        public string Status { get; set; }
    }
}
