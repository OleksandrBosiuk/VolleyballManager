using VolleyballManager.Core.Models;

namespace VolleyballManager.Wpf;

/// <summary>Display names for enum values (the database stores them as numbers).</summary>
public static class Texts
{
    public static string For(object? value) => value switch
    {
        Gender.Male => "Male",
        Gender.Female => "Female",
        PlayerStatus.Active => "Active",
        PlayerStatus.Injured => "Injured",
        EventType.Training => "Training",
        EventType.Tournament => "Tournament",
        AttendanceState.Going => "Going",
        AttendanceState.Waitlist => "On waitlist",
        null => string.Empty,
        _ => value.ToString() ?? string.Empty
    };
}
