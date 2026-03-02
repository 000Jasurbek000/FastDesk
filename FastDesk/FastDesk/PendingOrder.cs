using System;

namespace FastDesk
{
    public class PendingOrder
    {
        public int Id { get; set; }
        public long ChatId { get; set; }
        public string Phone { get; set; }

        public string CafeCode { get; set; } = "";

        // ✅ eski kodlar sinmasligi uchun alias
        public string CafeId
        {
            get => CafeCode;
            set => CafeCode = value ?? "";
        }

        public DateTime CreatedAt { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public string Code { get; set; } = "";

    }
}
