using VolleyballManager.Core.Models;

namespace VolleyballManager.Core.Data;

/// <summary>
/// Demo data created on first launch, so there is something to show right away.
/// To start again with an empty database, delete the volleyball.db file
/// (%LocalAppData%\VolleyballManager\volleyball.db).
/// </summary>
internal static class DemoData
{
    public static void Fill(AppDbContext db, DateTime now)
    {
        var tigers = new Team { Name = "Tigers" };
        var eagles = new Team { Name = "Eagles" };
        var sharks = new Team { Name = "Sharks" };
        var wolves = new Team { Name = "Wolves" };
        db.Teams.AddRange(tigers, eagles, sharks, wolves);
        db.SaveChanges(); // the teams get their Id here

        // M = male, F = female
        AddPlayers(db, tigers.Id, "Mart Tamm M", "Kadri Kask F", "Jaan Saar M", "Liis Mägi F", "Andres Pärn M", "Kristjan Lepp M", "Triin Rebane F");
        AddPlayers(db, eagles.Id, "Siim Kuusk M", "Maarja Ilves F", "Tõnis Oja M", "Kertu Koppel F", "Rasmus Org M", "Priit Sepp M");
        AddPlayers(db, sharks.Id, "Karl Luik M", "Helen Põld F", "Marko Vaher M", "Anu Raud F", "Ott Kivi M", "Indrek Laas M", "Eva Kuus F");
        // "Wolves" have only one woman, so they cannot be registered for a tournament (rule).
        AddPlayers(db, wolves.Id, "Taavi Must M", "Kaisa Hein F", "Rain Paju M", "Urmas Kõiv M", "Erik Uus M", "Peeter Lill M");
        AddPlayers(db, null, "Laura Sild F", "Mihkel Kangur M", "Grete Allik F");
        db.SaveChanges();

        // One injured player.
        var injured = db.Players.Single(p => p.Name == "Rasmus Org");
        injured.Status = PlayerStatus.Injured;

        // Training next Tuesday: 10 places, 11 players added -> 1 on the waitlist.
        DateTime nextTuesday = now.Date.AddDays(((int)DayOfWeek.Tuesday - (int)now.DayOfWeek + 7) % 7 + 7).AddHours(18);
        var training = new VolleyEvent
        {
            Type = EventType.Training,
            Title = "Tuesday training",
            StartsAt = nextTuesday,
            Location = "Kalev Sports Hall",
            MinParticipants = 6,
            MaxParticipants = 10
        };

        // An upcoming tournament: two teams are already registered.
        var futureTournament = new VolleyEvent
        {
            Type = EventType.Tournament,
            Title = "Winter Cup",
            StartsAt = now.Date.AddDays(21).AddHours(10),
            Location = "Kalev Sports Hall",
            MinParticipants = 3,
            MaxParticipants = 6
        };

        db.Events.AddRange(training, futureTournament);
        db.SaveChanges();

        var trainingPlayers = db.Players.ToList()
            .Where(p => p.Status == PlayerStatus.Active)
            .OrderBy(p => p.Id)
            .Take(11)
            .ToList();
        for (int i = 0; i < trainingPlayers.Count; i++)
        {
            db.Attendances.Add(new Attendance
            {
                EventId = training.Id,
                PlayerId = trainingPlayers[i].Id,
                State = i < training.MaxParticipants ? AttendanceState.Going : AttendanceState.Waitlist,
                AddedAt = now.AddHours(-30).AddMinutes(i * 7)
            });
        }

        db.Registrations.Add(new Registration { EventId = futureTournament.Id, TeamId = tigers.Id, RegisteredAt = now.AddDays(-2) });
        db.Registrations.Add(new Registration { EventId = futureTournament.Id, TeamId = sharks.Id, RegisteredAt = now.AddDays(-1) });
        db.SaveChanges();
    }

    private static void AddPlayers(AppDbContext db, int? teamId, params string[] namesWithGender)
    {
        int jersey = 1;
        foreach (string item in namesWithGender)
        {
            string name = item[..^2];
            var gender = item.EndsWith(" F") ? Gender.Female : Gender.Male;
            db.Players.Add(new Player
            {
                Name = name,
                Gender = gender,
                Status = PlayerStatus.Active,
                TeamId = teamId,
                JerseyNumber = teamId.HasValue ? jersey++ * 2 + 1 : null
            });
        }
    }
}
