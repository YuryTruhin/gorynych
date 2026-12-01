namespace Gorinich.DTO.ModelsDTO
{
    public class CommitDTO
    {
        public Guid Id { get; set; }
        public string GitId { get; set; }

        public string Link { get; set; }
        public List<TicketDetailDTO> TicketDetails { get; set; }
        public string ProjectName { get; set; }

        
    }
}
