namespace Gorinich.DTO.Request
{
    public class SandCommitRequest
    {
        public string CommitId { get; set; }
        public List<Guid> Tickets { get; set; }
    }
}
