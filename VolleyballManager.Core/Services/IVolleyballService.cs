using VolleyballManager.Core.Models;
using VolleyballManager.Core.Rules;

namespace VolleyballManager.Core.Services;

/// <summary>
/// Everything the UI can do with the data.
/// The implementation is in the Data folder (SqliteVolleyballService).
/// Every method that changes something checks the rules first (VolleyRules)
/// and returns a RuleResult with errors or a success message.
/// </summary>
public interface IVolleyballService
{
    /// <summary>Creates the database on first launch and fills it with demo data.</summary>
    void Initialize();

    // Players
    List<PlayerRow> GetPlayers();
    RuleResult AddPlayer(string name, Gender gender, PlayerStatus status);
    RuleResult UpdatePlayer(int playerId, string name, Gender gender, PlayerStatus status);
    RuleResult DeletePlayer(int playerId);

    // Teams
    List<TeamRow> GetTeams();
    RuleResult AddTeam(string name);
    RuleResult DeleteTeam(int teamId);
    List<PlayerRow> GetTeamPlayers(int teamId);
    List<PlayerRow> GetPlayersWithoutTeam();
    RuleResult AddPlayerToTeam(int teamId, int playerId, int jerseyNumber);
    RuleResult RemovePlayerFromTeam(int playerId);

    // Events
    List<EventRow> GetEvents();
    RuleResult AddEvent(EventType type, string title, DateTime startsAt, int durationMinutes, string location, int min, int max);
    RuleResult DeleteEvent(int eventId);

    // Trainings
    List<AttendanceRow> GetAttendances(int eventId);
    RuleResult AddPlayerToTraining(int eventId, int playerId);
    RuleResult RemoveFromTraining(int attendanceId);

    // Tournaments
    List<RegistrationRow> GetRegistrations(int eventId);
    RuleResult RegisterTeam(int eventId, int teamId);
    RuleResult UnregisterTeam(int registrationId);
}
