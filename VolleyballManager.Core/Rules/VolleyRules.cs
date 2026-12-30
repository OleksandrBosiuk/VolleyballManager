using VolleyballManager.Core.Models;

namespace VolleyballManager.Core.Rules;

/// <summary>
/// All application rules in one place.
/// The methods only check and never save anything, so they are easy to test.
/// The error texts are shown to the user as they are.
/// </summary>
public static class VolleyRules
{
    public const int MaxNameLength = 50;
    public const int MinJerseyNumber = 1;
    public const int MaxJerseyNumber = 99;
    public const int MinPlayersForTournament = 6;
    public const int MinWomenForTournament = 2;
    public const int TournamentRegistrationClosesHoursBefore = 24;
    public const int MaxTrainingPlayers = 50;
    public const int MaxTournamentTeams = 16;
    public const int MinDurationMinutes = 15;
    public const int MaxDurationMinutes = 12 * 60;

    // ---------- Players ----------

    public static RuleResult ValidatePlayer(string name)
    {
        var result = new RuleResult();
        result.AddErrorIf(string.IsNullOrWhiteSpace(name), "Enter the player's name.");
        result.AddErrorIf(name != null && name.Trim().Length > MaxNameLength,
            $"The name is too long (max {MaxNameLength} characters).");
        return result;
    }

    // ---------- Teams ----------

    public static RuleResult ValidateTeamName(string name, IEnumerable<string> existingNames)
    {
        var result = new RuleResult();
        if (string.IsNullOrWhiteSpace(name))
        {
            result.Errors.Add("Enter the team name.");
            return result;
        }

        string trimmed = name.Trim();
        result.AddErrorIf(trimmed.Length > MaxNameLength,
            $"The name is too long (max {MaxNameLength} characters).");
        result.AddErrorIf(existingNames.Any(n => string.Equals(n.Trim(), trimmed, StringComparison.OrdinalIgnoreCase)),
            "A team with this name already exists.");
        return result;
    }

    public static RuleResult CanAddPlayerToTeam(Player player, int jerseyNumber, IEnumerable<int> takenNumbers)
    {
        var result = new RuleResult();
        result.AddErrorIf(player.TeamId != null,
            "The player is already in another team. Remove them from it first.");
        result.AddErrorIf(jerseyNumber < MinJerseyNumber || jerseyNumber > MaxJerseyNumber,
            $"The jersey number must be between {MinJerseyNumber} and {MaxJerseyNumber}.");
        result.AddErrorIf(takenNumbers.Contains(jerseyNumber),
            $"Number {jerseyNumber} is already taken in this team.");
        return result;
    }

    /// <summary>A team cannot be deleted while it is registered for an upcoming tournament.</summary>
    public static RuleResult CanDeleteTeam(IEnumerable<VolleyEvent> registeredEvents, DateTime now)
    {
        var future = registeredEvents.FirstOrDefault(e => e.StartsAt > now);
        return future == null
            ? RuleResult.Ok()
            : RuleResult.Fail($"The team is registered for the upcoming tournament \"{future.Title}\". Remove the registration before deleting.");
    }

    // ---------- Events ----------

    public static RuleResult ValidateEvent(EventType type, string title, string location,
        DateTime startsAt, int durationMinutes, int min, int max, DateTime now)
    {
        var result = new RuleResult();
        result.AddErrorIf(string.IsNullOrWhiteSpace(title), "Enter the event title.");
        result.AddErrorIf(string.IsNullOrWhiteSpace(location), "Enter the location.");
        result.AddErrorIf(startsAt <= now, "The event must be in the future.");
        result.AddErrorIf(durationMinutes < MinDurationMinutes || durationMinutes > MaxDurationMinutes,
            $"The duration must be between {MinDurationMinutes} minutes and {MaxDurationMinutes / 60} hours.");
        result.AddErrorIf(startsAt.AddMinutes(durationMinutes) > startsAt.Date.AddDays(1),
            "The event must end on the same day it starts.");
        result.AddErrorIf(min < 1, "The minimum must be at least 1.");
        result.AddErrorIf(max < min, "The maximum cannot be less than the minimum.");

        if (type == EventType.Tournament)
        {
            result.AddErrorIf(min < 2, "A tournament needs at least 2 teams.");
            result.AddErrorIf(max > MaxTournamentTeams, $"A tournament can have at most {MaxTournamentTeams} teams.");
            result.AddErrorIf(startsAt > now && startsAt < now.AddHours(TournamentRegistrationClosesHoursBefore),
                $"A tournament must start at least {TournamentRegistrationClosesHoursBefore} hours from now, so there is time to register teams.");
        }
        else
        {
            result.AddErrorIf(max > MaxTrainingPlayers, $"A training can have at most {MaxTrainingPlayers} players.");
        }

        return result;
    }

    /// <summary>When registration closes: 24 h before a tournament starts, or when a training starts.</summary>
    public static DateTime RegistrationClosesAt(VolleyEvent ev) =>
        ev.Type == EventType.Tournament
            ? ev.StartsAt.AddHours(-TournamentRegistrationClosesHoursBefore)
            : ev.StartsAt;

    // ---------- Trainings ----------

    public static RuleResult CanAddPlayerToTraining(Player player, VolleyEvent ev,
        IEnumerable<Attendance> existing, DateTime now)
    {
        var result = new RuleResult();
        if (ev.Type != EventType.Training)
        {
            result.Errors.Add("Only teams can be registered for a tournament, not individual players.");
            return result;
        }

        result.AddErrorIf(now >= RegistrationClosesAt(ev), "The training has already started, players can no longer be added.");
        result.AddErrorIf(player.Status == PlayerStatus.Injured, "An injured player cannot be added to a training.");
        result.AddErrorIf(existing.Any(a => a.PlayerId == player.Id), "The player is already on this training.");
        return result;
    }

    /// <summary>Going if there is a free place, otherwise the waitlist.</summary>
    public static AttendanceState ChooseAttendanceState(VolleyEvent ev, IEnumerable<Attendance> existing) =>
        existing.Count(a => a.State == AttendanceState.Going) < ev.MaxParticipants
            ? AttendanceState.Going
            : AttendanceState.Waitlist;

    /// <summary>Who on the waitlist gets the freed place first (or null).</summary>
    public static Attendance? FindNextFromWaitlist(IEnumerable<Attendance> remaining, int capacity)
    {
        var list = remaining.ToList();
        if (list.Count(a => a.State == AttendanceState.Going) >= capacity)
        {
            return null;
        }

        return list
            .Where(a => a.State == AttendanceState.Waitlist)
            .OrderBy(a => a.AddedAt)
            .ThenBy(a => a.Id)
            .FirstOrDefault();
    }

    // ---------- Tournaments ----------

    public static RuleResult CanRegisterTeam(Team team, IEnumerable<Player> teamPlayers, VolleyEvent ev,
        IEnumerable<Registration> existing, DateTime now)
    {
        var result = new RuleResult();
        if (ev.Type != EventType.Tournament)
        {
            result.Errors.Add("Only players can be added to a training, not teams.");
            return result;
        }

        var registrations = existing.ToList();
        DateTime closesAt = RegistrationClosesAt(ev);
        result.AddErrorIf(now >= closesAt, $"Registration closed on {closesAt:dd.MM.yyyy HH:mm}.");
        result.AddErrorIf(registrations.Any(r => r.TeamId == team.Id), "The team is already registered.");
        result.AddErrorIf(registrations.Count >= ev.MaxParticipants,
            $"The tournament is full (max {ev.MaxParticipants} teams).");

        // Injured players do not count.
        var healthy = teamPlayers.Where(p => p.Status == PlayerStatus.Active).ToList();
        int women = healthy.Count(p => p.Gender == Gender.Female);
        result.AddErrorIf(healthy.Count < MinPlayersForTournament,
            $"The team needs at least {MinPlayersForTournament} healthy players (currently {healthy.Count}).");
        result.AddErrorIf(women < MinWomenForTournament,
            $"The team needs at least {MinWomenForTournament} healthy female players (currently {women}).");
        return result;
    }
}
