namespace Gorinich.DTO.ModelsDTO
{
    public class TicketDetailDTO
    {
        public string Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime DeadLine {  get; set; }
        public string WorkerName {  get; set; }
        public string Description { get; set; }
        public string Reason { get; set; }
        public int Priority { get; set; }
        public string Status { get; set; }
        public List<AttachedDTO> Attachments { get; set; }
    }
}
