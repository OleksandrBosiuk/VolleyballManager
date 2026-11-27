using System;

namespace VolleyballManager.Core.Models
{
    public class VolleyEvent
    {
        public int Id { get; set; }
        public EventType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime DateTime { get; set; }
        public string Location { get; set; } = string.Empty;
        public int MinParticipants { get; set; }
        public int MaxParticipants { get; set; }
    }
}