using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.TicketService
{
    public interface ITicketService
    {
        public Task<Guid> CreateTicket(Guid currentUserId, Guid projectId, Guid commitId, TicketRequest ticketData, CancellationToken ct);
        public Task<List<TicketDetailDTO>> GetTickets(Guid currentUserId, Guid projectId, CancellationToken ct);
        public Task DeleteTicket(Guid currentUserId, Guid ticketId, CancellationToken ct);
        public Task AcceptTicket(Guid currentUserId, Guid ticketId, string comment, CancellationToken ct);
        public Task RejectTicket(Guid currentUserId, Guid ticketId, string comment, CancellationToken ct);
        public Task TakeTicket(Guid currentUserId, Guid ticketId, CancellationToken ct);
        public Task PassTicket(Guid currentUserId, Guid ticketId, CancellationToken ct);
        public Task<(Stream Stream, string FileName, string ContentType)> GetAttachment(Guid currentUserId, Guid attachmentId, CancellationToken ct);
    }
}
