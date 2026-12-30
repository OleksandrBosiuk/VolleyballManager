using VolleyballManager.Core.Resources;
using VolleyballManager.Core.Models;

namespace VolleyballManager.Wpf;

/// <summary>Display names for enum values (the database stores them as numbers).</summary>
public static class Texts
{
    public static string For(object? value) => value switch
    {
        Gender.Male => Strings.Enum_Male,
        Gender.Female => Strings.Enum_Female,
        PlayerStatus.Active => Strings.Enum_Active,
        PlayerStatus.Injured => Strings.Enum_Injured,
        EventType.Training => Strings.Enum_Training,
        EventType.Tournament => Strings.Enum_Tournament,
        AttendanceState.Going => Strings.Enum_Going,
        AttendanceState.Waitlist => Strings.Enum_Waitlist,
        null => string.Empty,
        _ => value.ToString() ?? string.Empty
    };
}
