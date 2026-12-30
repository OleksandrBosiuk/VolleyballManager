using VolleyballManager.Core.Resources;
using Microsoft.EntityFrameworkCore;
using VolleyballManager.Core.Models;
using VolleyballManager.Core.Rules;
using VolleyballManager.Core.Services;

namespace VolleyballManager.Core.Data;

/// <summary>
/// All data operations, stored in a local SQLite database.
/// Each method opens the database, checks the rules (VolleyRules),
/// saves the changes and closes the database again.
/// There is little data, so tables are read whole (ToList) and
/// filtering and sorting happen in memory: simpler and easier to follow.
/// </summary>
public class SqliteVolleyballService : IVolleyballService
{
    /// <summary>
    /// Version of the database structure. Increase it whenever a table or column changes:
    /// a database file from an older version is then deleted and created again
    /// (EnsureCreated does not update an existing file).
    /// </summary>
    private const int SchemaVersion = 2; // 2: events got DurationMinutes

    private readonly string _dbPath;
    private readonly Func<DateTime> _now;

    public SqliteVolleyballService(string dbPath, Func<DateTime>? clock = null)
    {
        _dbPath = dbPath;
        _now = clock ?? (() => DateTime.Now);
    }

    private AppDbContext Open() => new(_dbPath);

    /// <summary>Creates the database file on first launch and fills an empty database with demo data.</summary>
    public void Initialize()
    {
        using var db = Open();

        if (ReadSchemaVersion(db) != SchemaVersion)
        {
            // The file was made by an older version of the app (other tables or columns).
            db.Database.EnsureDeleted();
        }

        if (db.Database.EnsureCreated())
        {
            // PRAGMA cannot take SQL parameters; SchemaVersion is a constant from the code, not user input.
#pragma warning disable EF1003
            db.Database.ExecuteSqlRaw("PRAGMA user_version = " + SchemaVersion);
#pragma warning restore EF1003
        }

        if (!db.Teams.Any() && !db.Players.Any() && !db.Events.Any())
        {
            DemoData.Fill(db, _now());
        }
    }

    /// <summary>Reads the structure version saved in the database file (0 for a new or old file).</summary>
    private static int ReadSchemaVersion(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version";
            return Convert.ToInt32(command.ExecuteScalar());
        }
        finally
        {
            connection.Close();
        }
    }

    // ================= Players =================

    public List<PlayerRow> GetPlayers()
    {
        using var db = Open();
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

        using var db = Open();
        db.Players.Add(new Player { Name = name.Trim(), Gender = gender, Status = status });
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_PlayerAdded, name.Trim()));
    }

    public RuleResult UpdatePlayer(int playerId, string name, Gender gender, PlayerStatus status)
    {
        var check = VolleyRules.ValidatePlayer(name);
        if (!check.IsValid) return check;

        using var db = Open();
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail(Strings.Error_PlayerNotFound);

        player.Name = name.Trim();
        player.Gender = gender;
        player.Status = status;

        // An injured player is removed from all upcoming trainings.
        string extra = string.Empty;
        if (status == PlayerStatus.Injured)
        {
            int removed = RemoveFromFutureTrainings(db, playerId);
            if (removed > 0) extra = string.Format(Strings.Msg_RemovedFromTrainings, removed);
        }

        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_PlayerSaved, player.Name, extra));
    }

    public RuleResult DeletePlayer(int playerId)
    {
        using var db = Open();
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail(Strings.Error_PlayerNotFound);

        RemoveFromFutureTrainings(db, playerId);
        db.Attendances.RemoveRange(db.Attendances.Where(a => a.PlayerId == playerId).ToList());
        db.Players.Remove(player);
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_PlayerDeleted, player.Name));
    }

    // ================= Teams =================

    public List<TeamRow> GetTeams()
    {
        using var db = Open();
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
        using var db = Open();
        var existing = db.Teams.Select(t => t.Name).ToList();
        var check = VolleyRules.ValidateTeamName(name, existing);
        if (!check.IsValid) return check;

        db.Teams.Add(new Team { Name = name.Trim() });
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_TeamCreated, name.Trim()));
    }

    public RuleResult DeleteTeam(int teamId)
    {
        using var db = Open();
        var team = db.Teams.Find(teamId);
        if (team == null) return RuleResult.Fail(Strings.Error_TeamNotFound);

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
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_TeamDeleted, team.Name));
    }

    public List<PlayerRow> GetTeamPlayers(int teamId)
    {
        using var db = Open();
        var teamNames = db.Teams.ToList().ToDictionary(t => t.Id, t => t.Name);
        return db.Players.Where(p => p.TeamId == teamId).ToList()
            .OrderBy(p => p.JerseyNumber)
            .Select(p => ToRow(p, teamNames))
            .ToList();
    }

    public List<PlayerRow> GetPlayersWithoutTeam()
    {
        using var db = Open();
        var empty = new Dictionary<int, string>();
        return db.Players.Where(p => p.TeamId == null).ToList()
            .OrderBy(p => p.Name)
            .Select(p => ToRow(p, empty))
            .ToList();
    }

    public RuleResult AddPlayerToTeam(int teamId, int playerId, int jerseyNumber)
    {
        using var db = Open();
        var team = db.Teams.Find(teamId);
        var player = db.Players.Find(playerId);
        if (team == null || player == null) return RuleResult.Fail(Strings.Error_SelectTeamAndPlayer);

        var taken = db.Players
            .Where(p => p.TeamId == teamId && p.JerseyNumber != null)
            .Select(p => p.JerseyNumber!.Value)
            .ToList();

        var check = VolleyRules.CanAddPlayerToTeam(player, jerseyNumber, taken);
        if (!check.IsValid) return check;

        player.TeamId = teamId;
        player.JerseyNumber = jerseyNumber;
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_AddedToTeam, player.Name, jerseyNumber, team.Name));
    }

    public RuleResult RemovePlayerFromTeam(int playerId)
    {
        using var db = Open();
        var player = db.Players.Find(playerId);
        if (player == null) return RuleResult.Fail(Strings.Error_PlayerNotFound);

        player.TeamId = null;
        player.JerseyNumber = null;
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_RemovedFromTeam, player.Name));
    }

    // ================= Events =================

    public List<EventRow> GetEvents()
    {
        using var db = Open();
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
                DurationMinutes = e.DurationMinutes,
                Location = e.Location,
                MinParticipants = e.MinParticipants,
                MaxParticipants = e.MaxParticipants,
                ParticipantCount = e.Type == EventType.Training
                    ? attendances.Count(a => a.EventId == e.Id && a.State == AttendanceState.Going)
                    : registrations.Count(r => r.EventId == e.Id)
            })
            .ToList();
    }

    public RuleResult AddEvent(EventType type, string title, DateTime startsAt, int durationMinutes, string location, int min, int max)
    {
        var check = VolleyRules.ValidateEvent(type, title, location, startsAt, durationMinutes, min, max, _now());
        if (!check.IsValid) return check;

        using var db = Open();
        db.Events.Add(new VolleyEvent
        {
            Type = type,
            Title = title.Trim(),
            StartsAt = startsAt,
            DurationMinutes = durationMinutes,
            Location = location.Trim(),
            MinParticipants = min,
            MaxParticipants = max
        });
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_EventCreated, title.Trim()));
    }

    public RuleResult DeleteEvent(int eventId)
    {
        using var db = Open();
        var ev = db.Events.Find(eventId);
        if (ev == null) return RuleResult.Fail(Strings.Error_EventNotFound);

        db.Attendances.RemoveRange(db.Attendances.Where(a => a.EventId == eventId).ToList());
        db.Registrations.RemoveRange(db.Registrations.Where(r => r.EventId == eventId).ToList());
        db.Events.Remove(ev);
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_EventDeleted, ev.Title));
    }

    // ================= Trainings =================

    public List<AttendanceRow> GetAttendances(int eventId)
    {
        using var db = Open();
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
        using var db = Open();
        var ev = db.Events.Find(eventId);
        var player = db.Players.Find(playerId);
        if (ev == null || player == null) return RuleResult.Fail(Strings.Error_SelectTrainingAndPlayer);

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

        db.SaveChanges();
        return state == AttendanceState.Going
            ? RuleResult.Ok(string.Format(Strings.Msg_AddedToTraining, player.Name))
            : RuleResult.Ok(string.Format(Strings.Msg_AddedToWaitlist, player.Name));
    }

    public RuleResult RemoveFromTraining(int attendanceId)
    {
        using var db = Open();
        var attendance = db.Attendances.Find(attendanceId);
        if (attendance == null) return RuleResult.Fail(Strings.Error_RegistrationNotFound);

        var ev = db.Events.Find(attendance.EventId)!;
        db.Attendances.Remove(attendance);

        var remaining = db.Attendances
            .Where(a => a.EventId == attendance.EventId && a.Id != attendanceId)
            .ToList();
        string message = Strings.Msg_PlayerRemovedFromTraining;

        // A place was freed: the first player on the waitlist moves up automatically.
        var next = VolleyRules.FindNextFromWaitlist(remaining, ev.MaxParticipants);
        if (next != null)
        {
            next.State = AttendanceState.Going;
            var promoted = db.Players.Find(next.PlayerId);
            message += string.Format(Strings.Msg_MovedUpFromWaitlist, promoted?.Name);
        }

        db.SaveChanges();
        return RuleResult.Ok(message);
    }

    /// <summary>Removes the player from upcoming trainings and moves the waitlist up. Returns how many trainings were affected.</summary>
    private int RemoveFromFutureTrainings(AppDbContext db, int playerId)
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
        using var db = Open();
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
        using var db = Open();
        var ev = db.Events.Find(eventId);
        var team = db.Teams.Find(teamId);
        if (ev == null || team == null) return RuleResult.Fail(Strings.Error_SelectTournamentAndTeam);

        var players = db.Players.Where(p => p.TeamId == teamId).ToList();
        var existing = db.Registrations.Where(r => r.EventId == eventId).ToList();
        var check = VolleyRules.CanRegisterTeam(team, players, ev, existing, _now());
        if (!check.IsValid) return check;

        db.Registrations.Add(new Registration { EventId = eventId, TeamId = teamId, RegisteredAt = _now() });
        db.SaveChanges();
        return RuleResult.Ok(string.Format(Strings.Msg_TeamRegistered, team.Name));
    }

    public RuleResult UnregisterTeam(int registrationId)
    {
        using var db = Open();
        var registration = db.Registrations.Find(registrationId);
        if (registration == null) return RuleResult.Fail(Strings.Error_RegistrationNotFound);

        db.Registrations.Remove(registration);
        db.SaveChanges();
        return RuleResult.Ok(Strings.Msg_TeamRemovedFromTournament);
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
