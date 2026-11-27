namespace VolleyballManager.Core.Models
{
    public class Player
    {
        public int Id { get; set; }
        public int? TeamId { get; set; }
        public string Name { get; set; } = string.Empty;
        public Gender Gender { get; set; }
        public int JerseyNumber { get; set; }
        public PlayerStatus Status { get; set; }
    }
}
