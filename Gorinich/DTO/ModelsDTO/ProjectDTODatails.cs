namespace Gorinich.DTO.ModelsDTO
{
    public class ProjectDTODatails
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Link { get; set; }
        public string LastCommit { get; set; }
        public List<MemberDTO> Members { get; set; }
        public List<TicketDetailDTO> Tickets { get; set; }
    }
}
