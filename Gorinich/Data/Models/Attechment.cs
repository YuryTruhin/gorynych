using Gorinich.Data.Enums;

namespace Gorinich.Data.Models
{
    public class Attechment
    {
        public Guid Id {  get; set; }
        public string Name { get; set; }
        public ContentType Type { get; set; }
        public string StorageKey { get; set; }
        public int SizeByte { get; set; }

        public Guid TicketId { get; set; }

        public Ticket Ticket { get; set; }

    }
}
