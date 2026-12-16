namespace VolleyballManager.Core.Models;

public enum Gender
{
    Male,
    Female
}

public enum PlayerStatus
{
    Active,
    Injured
}

public enum EventType
{
    Training,
    Tournament
}

/// <summary>Training attendance state: going or on the waitlist.</summary>
public enum AttendanceState
{
    Going,
    Waitlist
}
