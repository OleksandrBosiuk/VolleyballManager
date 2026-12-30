namespace VolleyballManager.Core.Models;

// Database entity classes. Each class = one SQLite table.

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public PlayerStatus Status { get; set; }

    /// <summary>The player's team (null = no team).</summary>
    public int? TeamId { get; set; }

    /// <summary>Jersey number, unique within the team.</summary>
    public int? JerseyNumber { get; set; }
}

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class VolleyEvent
{
    public int Id { get; set; }
    public EventType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }

    /// <summary>How long the event lasts, in minutes (shown as a block in the calendar).</summary>
    public int DurationMinutes { get; set; } = 90;

    public string Location { get; set; } = string.Empty;

    /// <summary>Training: minimum players. Tournament: minimum teams.</summary>
    public int MinParticipants { get; set; }

    /// <summary>Training: places in the hall. Tournament: maximum teams.</summary>
    public int MaxParticipants { get; set; }
}

/// <summary>A player added to a training by the admin.</summary>
public class Attendance
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public int PlayerId { get; set; }
    public AttendanceState State { get; set; }
    public DateTime AddedAt { get; set; }
}

/// <summary>A team's registration for a tournament.</summary>
public class Registration
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public int TeamId { get; set; }
    public DateTime RegisteredAt { get; set; }
}
