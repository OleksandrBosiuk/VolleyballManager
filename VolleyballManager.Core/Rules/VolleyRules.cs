using VolleyballManager.Core.Resources;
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
        result.AddErrorIf(string.IsNullOrWhiteSpace(name), Strings.Rule_EnterPlayerName);
        result.AddErrorIf(name != null && name.Trim().Length > MaxNameLength,
            string.Format(Strings.Rule_NameTooLong, MaxNameLength));
        return result;
    }

    // ---------- Teams ----------

    public static RuleResult ValidateTeamName(string name, IEnumerable<string> existingNames)
    {
        var result = new RuleResult();
        if (string.IsNullOrWhiteSpace(name))
        {
            result.Errors.Add(Strings.Rule_EnterTeamName);
            return result;
        }

        string trimmed = name.Trim();
        result.AddErrorIf(trimmed.Length > MaxNameLength,
            string.Format(Strings.Rule_NameTooLong, MaxNameLength));
        result.AddErrorIf(existingNames.Any(n => string.Equals(n.Trim(), trimmed, StringComparison.OrdinalIgnoreCase)),
            Strings.Rule_TeamNameExists);
        return result;
    }

    public static RuleResult CanAddPlayerToTeam(Player player, int jerseyNumber, IEnumerable<int> takenNumbers)
    {
        var result = new RuleResult();
        result.AddErrorIf(player.TeamId != null,
            Strings.Rule_PlayerInOtherTeam);
        result.AddErrorIf(jerseyNumber < MinJerseyNumber || jerseyNumber > MaxJerseyNumber,
            string.Format(Strings.Rule_JerseyRange, MinJerseyNumber, MaxJerseyNumber));
        result.AddErrorIf(takenNumbers.Contains(jerseyNumber),
            string.Format(Strings.Rule_JerseyTaken, jerseyNumber));
        return result;
    }

    /// <summary>A team cannot be deleted while it is registered for an upcoming tournament.</summary>
    public static RuleResult CanDeleteTeam(IEnumerable<VolleyEvent> registeredEvents, DateTime now)
    {
        var future = registeredEvents.FirstOrDefault(e => e.StartsAt > now);
        return future == null
            ? RuleResult.Ok()
            : RuleResult.Fail(string.Format(Strings.Rule_TeamInUpcomingTournament, future.Title));
    }

    // ---------- Events ----------

    public static RuleResult ValidateEvent(EventType type, string title, string location,
        DateTime startsAt, int durationMinutes, int min, int max, DateTime now)
    {
        var result = new RuleResult();
        result.AddErrorIf(string.IsNullOrWhiteSpace(title), Strings.Rule_EnterEventTitle);
        result.AddErrorIf(string.IsNullOrWhiteSpace(location), Strings.Rule_EnterLocation);
        result.AddErrorIf(startsAt <= now, Strings.Rule_EventInFuture);
        result.AddErrorIf(durationMinutes < MinDurationMinutes || durationMinutes > MaxDurationMinutes,
            string.Format(Strings.Rule_DurationRange, MinDurationMinutes, MaxDurationMinutes / 60));
        result.AddErrorIf(startsAt.AddMinutes(durationMinutes) > startsAt.Date.AddDays(1),
            Strings.Rule_EventSameDay);
        result.AddErrorIf(min < 1, Strings.Rule_MinAtLeastOne);
        result.AddErrorIf(max < min, Strings.Rule_MaxLessThanMin);

        if (type == EventType.Tournament)
        {
            result.AddErrorIf(min < 2, Strings.Rule_TournamentMinTwoTeams);
            result.AddErrorIf(max > MaxTournamentTeams, string.Format(Strings.Rule_TournamentMaxTeams, MaxTournamentTeams));
            result.AddErrorIf(startsAt > now && startsAt < now.AddHours(TournamentRegistrationClosesHoursBefore),
                string.Format(Strings.Rule_TournamentStartsLater, TournamentRegistrationClosesHoursBefore));
        }
        else
        {
            result.AddErrorIf(max > MaxTrainingPlayers, string.Format(Strings.Rule_TrainingMaxPlayers, MaxTrainingPlayers));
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
            result.Errors.Add(Strings.Rule_TournamentOnlyTeams);
            return result;
        }

        result.AddErrorIf(now >= RegistrationClosesAt(ev), Strings.Rule_TrainingStarted);
        result.AddErrorIf(player.Status == PlayerStatus.Injured, Strings.Rule_InjuredCannotTrain);
        result.AddErrorIf(existing.Any(a => a.PlayerId == player.Id), Strings.Rule_PlayerAlreadyOnTraining);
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
            result.Errors.Add(Strings.Rule_TrainingOnlyPlayers);
            return result;
        }

        var registrations = existing.ToList();
        DateTime closesAt = RegistrationClosesAt(ev);
        result.AddErrorIf(now >= closesAt, string.Format(Strings.Rule_RegistrationClosed, closesAt));
        result.AddErrorIf(registrations.Any(r => r.TeamId == team.Id), Strings.Rule_TeamAlreadyRegistered);
        result.AddErrorIf(registrations.Count >= ev.MaxParticipants,
            string.Format(Strings.Rule_TournamentFull, ev.MaxParticipants));

        // Injured players do not count.
        var healthy = teamPlayers.Where(p => p.Status == PlayerStatus.Active).ToList();
        int women = healthy.Count(p => p.Gender == Gender.Female);
        result.AddErrorIf(healthy.Count < MinPlayersForTournament,
            string.Format(Strings.Rule_TeamMinHealthy, MinPlayersForTournament, healthy.Count));
        result.AddErrorIf(women < MinWomenForTournament,
            string.Format(Strings.Rule_TeamMinWomen, MinWomenForTournament, women));
        return result;
    }
}
