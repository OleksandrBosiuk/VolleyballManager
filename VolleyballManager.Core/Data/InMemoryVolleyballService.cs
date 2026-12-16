using VolleyballManager.Core.Models;
using VolleyballManager.Core.Rules;
using VolleyballManager.Core.Services;

namespace VolleyballManager.Core.Data;

/// <summary>
/// All data operations. Each method that changes something first checks the rules
/// (VolleyRules) and returns a RuleResult with errors or a success message.
/// For now the data is kept in memory (InMemoryStore); a later step moves it
/// to a local SQLite database without changing this logic much.
/// </summary>
public class InMemoryVolleyballService : IVolleyballService
{
    private readonly InMemoryStore _db = new();
    private readonly Func<DateTime> _now;

    public InMemoryVolleyballService(Func<DateTime>? clock = null)
    {
        _now = clock ?? (() => DateTime.Now);
    }

    public void Initialize()
    {
        if (!_db.Teams.Any() && !_db.Players.Any() && !_db.Events.Any())
        {
            DemoData.Fill(_db, _now());
        }
    }

    // ================= Players =================

    public List<PlayerRow> GetPlayers()
    {
        var db = _db;
        var teamNames = db.Teams.ToList().ToDictionary(t => t.Id, t => t.Name);
        return db.Players.ToList()
            .OrderBy(p => p.Name)
            .Select(p => ToRow(p, teamNames))
            .ToList();
    }

    public RuleResult AddPlayer(string name, Gender gender, PlayerStatus status)
    {
        var check = VolleyRules.ValidatePlayer(name);
        if (!check.IsValid) return check;

        var db = _db;
        db.Players.Add(new Player { Name = name.Trim(), Gender = gender, Status = status });
        return RuleResult.Ok($"Player \"{name.Trim()}\" added.");
    }

    public RuleResult UpdatePlayer(int playerId, string name, Gender gender, PlayerStatus status)
    {
        var check = VolleyRules.ValidatePlayer(name);
        if (!check.IsValid) return check;

        var db = _db;
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail("Player not found.");

        player.Name = name.Trim();
        player.Gender = gender;
        player.Status = status;

        // An injured player is removed from all upcoming trainings.
        string extra = string.Empty;
        if (status == PlayerStatus.Injured)
        {
            int removed = RemoveFromFutureTrainings(db, playerId);
            if (removed > 0) extra = $" Removed from {removed} upcoming training(s).";
        }

        return RuleResult.Ok($"Player \"{player.Name}\" saved.{extra}");
    }

    public RuleResult DeletePlayer(int playerId)
    {
        var db = _db;
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail("Player not found.");

        RemoveFromFutureTrainings(db, playerId);
        db.Attendances.RemoveRange(db.Attendances.Where(a => a.PlayerId == playerId).ToList());
        db.Players.Remove(player);
        return RuleResult.Ok($"Player \"{player.Name}\" deleted.");
    }

    // ================= Teams =================

    public List<TeamRow> GetTeams()
    {
        var db = _db;
        var players = db.Players.ToList();
        return db.Teams.ToList()
            .OrderBy(t => t.Name)
            .Select(t =>
            {
                var members = players.Where(p => p.TeamId == t.Id).ToList();
                return new TeamRow
                {
                    Id = t.Id,
                    Name = t.Name,
                    PlayerCount = members.Count,
                    WomenCount = members.Count(p => p.Gender == Gender.Female),
                    InjuredCount = members.Count(p => p.Status == PlayerStatus.Injured)
                };
            })
            .ToList();
    }

    public RuleResult AddTeam(string name)
    {
        var db = _db;
        var existing = db.Teams.Select(t => t.Name).ToList();
        var check = VolleyRules.ValidateTeamName(name, existing);
        if (!check.IsValid) return check;

        db.Teams.Add(new Team { Name = name.Trim() });
        return RuleResult.Ok($"Team \"{name.Trim()}\" created.");
    }

    public RuleResult DeleteTeam(int teamId)
    {
        var db = _db;
        var team = db.Teams.Find(teamId);
        if (team == null) return RuleResult.Fail("Team not found.");

        var eventIds = db.Registrations.Where(r => r.TeamId == teamId).Select(r => r.EventId).ToList();
        var registeredEvents = db.Events.ToList().Where(e => eventIds.Contains(e.Id));
        var check = VolleyRules.CanDeleteTeam(registeredEvents, _now());
        if (!check.IsValid) return check;

        // Players stay, but without a team or jersey number.
        foreach (var player in db.Players.Where(p => p.TeamId == teamId).ToList())
        {
            player.TeamId = null;
            player.JerseyNumber = null;
        }

        db.Registrations.RemoveRange(db.Registrations.Where(r => r.TeamId == teamId).ToList());
        db.Teams.Remove(team);
        return RuleResult.Ok($"Team \"{team.Name}\" deleted.");
    }

    public List<PlayerRow> GetTeamPlayers(int teamId)
    {
        var db = _db;
        var teamNames = db.Teams.ToList().ToDictionary(t => t.Id, t => t.Name);
        return db.Players.Where(p => p.TeamId == teamId).ToList()
            .OrderBy(p => p.JerseyNumber)
            .Select(p => ToRow(p, teamNames))
            .ToList();
    }

    public List<PlayerRow> GetPlayersWithoutTeam()
    {
        var db = _db;
        var empty = new Dictionary<int, string>();
        return db.Players.Where(p => p.TeamId == null).ToList()
            .OrderBy(p => p.Name)
            .Select(p => ToRow(p, empty))
            .ToList();
    }

    public RuleResult AddPlayerToTeam(int teamId, int playerId, int jerseyNumber)
    {
        var db = _db;
        var team = db.Teams.Find(teamId);
        var player = db.Players.Find(playerId);
        if (team == null || player == null) return RuleResult.Fail("Select a team and a player.");

        var taken = db.Players
            .Where(p => p.TeamId == teamId && p.JerseyNumber != null)
            .Select(p => p.JerseyNumber!.Value)
            .ToList();

        var check = VolleyRules.CanAddPlayerToTeam(player, jerseyNumber, taken);
        if (!check.IsValid) return check;

        player.TeamId = teamId;
        player.JerseyNumber = jerseyNumber;
        return RuleResult.Ok($"{player.Name} (no. {jerseyNumber}) added to team \"{team.Name}\".");
    }

    public RuleResult RemovePlayerFromTeam(int playerId)
    {
        var db = _db;
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail("Player not found.");

        player.TeamId = null;
        player.JerseyNumber = null;
        return RuleResult.Ok($"{player.Name} removed from the team.");
    }

    // ================= Events =================

    public List<EventRow> GetEvents()
    {
        var db = _db;
        var attendances = db.Attendances.ToList();
        var registrations = db.Registrations.ToList();

        return db.Events.ToList()
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventRow
            {
                Id = e.Id,
                Type = e.Type,
                Title = e.Title,
                StartsAt = e.StartsAt,
                Location = e.Location,
                MinParticipants = e.MinParticipants,
                MaxParticipants = e.MaxParticipants,
                ParticipantCount = e.Type == EventType.Training
                    ? attendances.Count(a => a.EventId == e.Id && a.State == AttendanceState.Going)
                    : registrations.Count(r => r.EventId == e.Id)
            })
            .ToList();
    }

    public RuleResult AddEvent(EventType type, string title, DateTime startsAt, string location, int min, int max)
    {
        var check = VolleyRules.ValidateEvent(type, title, location, startsAt, min, max, _now());
        if (!check.IsValid) return check;

        var db = _db;
        db.Events.Add(new VolleyEvent
        {
            Type = type,
            Title = title.Trim(),
            StartsAt = startsAt,
            Location = location.Trim(),
            MinParticipants = min,
            MaxParticipants = max
        });
        return RuleResult.Ok($"Event \"{title.Trim()}\" created.");
    }

    public RuleResult DeleteEvent(int eventId)
    {
        var db = _db;
        var ev = db.Events.Find(eventId);
        if (ev == null) return RuleResult.Fail("Event not found.");

        db.Attendances.RemoveRange(db.Attendances.Where(a => a.EventId == eventId).ToList());
        db.Registrations.RemoveRange(db.Registrations.Where(r => r.EventId == eventId).ToList());
        db.Events.Remove(ev);
        return RuleResult.Ok($"Event \"{ev.Title}\" deleted.");
    }

    // ================= Trainings =================

    public List<AttendanceRow> GetAttendances(int eventId)
    {
        var db = _db;
        var names = db.Players.ToList().ToDictionary(p => p.Id, p => p.Name);
        return db.Attendances.Where(a => a.EventId == eventId).ToList()
            .OrderBy(a => a.State)          // going first, then waitlist
            .ThenBy(a => a.AddedAt)
            .ThenBy(a => a.Id)
            .Select(a => new AttendanceRow
            {
                Id = a.Id,
                PlayerId = a.PlayerId,
                PlayerName = names.GetValueOrDefault(a.PlayerId, "?"),
                State = a.State,
                AddedAt = a.AddedAt
            })
            .ToList();
    }

    public RuleResult AddPlayerToTraining(int eventId, int playerId)
    {
        var db = _db;
        var ev = db.Events.Find(eventId);
        var player = db.Players.Find(playerId);
        if (ev == null || player == null) return RuleResult.Fail("Select a training and a player.");

        var existing = db.Attendances.Where(a => a.EventId == eventId).ToList();
        var check = VolleyRules.CanAddPlayerToTraining(player, ev, existing, _now());
        if (!check.IsValid) return check;

        var state = VolleyRules.ChooseAttendanceState(ev, existing);
        db.Attendances.Add(new Attendance
        {
            EventId = eventId,
            PlayerId = playerId,
            State = state,
            AddedAt = _now()
        });

        return state == AttendanceState.Going
            ? RuleResult.Ok($"{player.Name} added to the training.")
            : RuleResult.Ok($"The training is full, {player.Name} was added to the waitlist.");
    }

    public RuleResult RemoveFromTraining(int attendanceId)
    {
        var db = _db;
        var attendance = db.Attendances.Find(attendanceId);
        if (attendance == null) return RuleResult.Fail("Registration not found.");

        var ev = db.Events.Find(attendance.EventId)!;
        db.Attendances.Remove(attendance);

        var remaining = db.Attendances
            .Where(a => a.EventId == attendance.EventId && a.Id != attendanceId)
            .ToList();
        string message = "Player removed from the training.";

        // A place was freed: the first player on the waitlist moves up automatically.
        var next = VolleyRules.FindNextFromWaitlist(remaining, ev.MaxParticipants);
        if (next != null)
        {
            next.State = AttendanceState.Going;
            var promoted = db.Players.Find(next.PlayerId);
            message += $" {promoted?.Name} moved up from the waitlist.";
        }

        return RuleResult.Ok(message);
    }

    /// <summary>Removes the player from upcoming trainings and moves the waitlist up. Returns how many trainings were affected.</summary>
    private int RemoveFromFutureTrainings(InMemoryStore db, int playerId)
    {
        DateTime now = _now();
        var futureTrainings = db.Events.ToList()
            .Where(e => e.Type == EventType.Training && e.StartsAt > now)
            .ToList();

        int removed = 0;
        foreach (var ev in futureTrainings)
        {
            var all = db.Attendances.Where(a => a.EventId == ev.Id).ToList();
            var mine = all.FirstOrDefault(a => a.PlayerId == playerId);
            if (mine == null) continue;

            db.Attendances.Remove(mine);
            removed++;

            var next = VolleyRules.FindNextFromWaitlist(all.Where(a => a.Id != mine.Id), ev.MaxParticipants);
            if (next != null) next.State = AttendanceState.Going;
        }

        return removed;
    }

    // ================= Tournaments =================

    public List<RegistrationRow> GetRegistrations(int eventId)
    {
        var db = _db;
        var teams = db.Teams.ToList().ToDictionary(t => t.Id);
        var players = db.Players.ToList();

        return db.Registrations.Where(r => r.EventId == eventId).ToList()
            .Where(r => teams.ContainsKey(r.TeamId))
            .Select(r => new RegistrationRow
            {
                Id = r.Id,
                TeamId = r.TeamId,
                TeamName = teams[r.TeamId].Name,
                PlayerCount = players.Count(p => p.TeamId == r.TeamId),
                WomenCount = players.Count(p => p.TeamId == r.TeamId && p.Gender == Gender.Female)
            })
            .OrderBy(r => r.TeamName)
            .ToList();
    }

    public RuleResult RegisterTeam(int eventId, int teamId)
    {
        var db = _db;
        var ev = db.Events.Find(eventId);
        var team = db.Teams.Find(teamId);
        if (ev == null || team == null) return RuleResult.Fail("Select a tournament and a team.");

        var players = db.Players.Where(p => p.TeamId == teamId).ToList();
        var existing = db.Registrations.Where(r => r.EventId == eventId).ToList();
        var check = VolleyRules.CanRegisterTeam(team, players, ev, existing, _now());
        if (!check.IsValid) return check;

        db.Registrations.Add(new Registration { EventId = eventId, TeamId = teamId, RegisteredAt = _now() });
        return RuleResult.Ok($"Team \"{team.Name}\" registered.");
    }

    public RuleResult UnregisterTeam(int registrationId)
    {
        var db = _db;
        var registration = db.Registrations.Find(registrationId);
        if (registration == null) return RuleResult.Fail("Registration not found.");

        db.Registrations.Remove(registration);
        return RuleResult.Ok("Team removed from the tournament.");
    }

    // ================= Helpers =================

    private static PlayerRow ToRow(Player p, Dictionary<int, string> teamNames) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Gender = p.Gender,
        Status = p.Status,
        TeamId = p.TeamId,
        TeamName = p.TeamId.HasValue ? teamNames.GetValueOrDefault(p.TeamId.Value, string.Empty) : string.Empty,
        JerseyNumber = p.JerseyNumber
    };
}
