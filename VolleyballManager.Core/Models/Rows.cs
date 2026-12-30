namespace VolleyballManager.Core.Models;

// "Rows" for the UI tables: data from several database tables combined.

public class PlayerRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public PlayerStatus Status { get; set; }
    public int? TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public int? JerseyNumber { get; set; }
}

public class TeamRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PlayerCount { get; set; }
    public int WomenCount { get; set; }
    public int InjuredCount { get; set; }
}

public class EventRow
{
    public int Id { get; set; }
    public EventType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Location { get; set; } = string.Empty;
    public int MinParticipants { get; set; }
    public int MaxParticipants { get; set; }
    public int ParticipantCount { get; set; }

    public DateTime EndsAt => StartsAt.AddMinutes(DurationMinutes);
    public bool IsFull => ParticipantCount >= MaxParticipants;
    public string ParticipantsText => $"{ParticipantCount} / {MaxParticipants}";

    /// <summary>For example "05.01.2027 18:00–19:30".</summary>
    public string TimeText => $"{StartsAt:dd.MM.yyyy HH:mm}–{EndsAt:HH:mm}";
}

public class AttendanceRow
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public AttendanceState State { get; set; }
    public DateTime AddedAt { get; set; }
}

public class RegistrationRow
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public int PlayerCount { get; set; }
    public int WomenCount { get; set; }
}
