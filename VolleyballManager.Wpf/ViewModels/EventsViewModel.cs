using System.Collections.ObjectModel;
using System.Globalization;
using VolleyballManager.Core.Models;
using VolleyballManager.Core.Rules;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>
/// "Events" tab. Left: create an event. Right: the event list and details:
/// the admin adds players to a training (with a waitlist)
/// and registers teams for a tournament.
/// </summary>
public class EventsViewModel : ViewModelBase
{
    private EventRow? _selectedEvent;

    // New event form
    private EventType _newType = EventType.Training;
    private string _newTitle = string.Empty;
    private DateTime? _newDate = DateTime.Today.AddDays(1);
    private string _newTime = "18:00";
    private string _newLocation = string.Empty;
    private string _newMin = "6";
    private string _newMax = "12";
    private string _newDuration = "90";

    // Training
    private AttendanceRow? _selectedAttendance;
    private PlayerRow? _selectedAvailablePlayer;

    // Tournament
    private RegistrationRow? _selectedRegistration;
    private TeamRow? _selectedAvailableTeam;

    public EventsViewModel(IVolleyballService service, IDialogService dialogs) : base(service, dialogs)
    {
        AddEventCommand = new RelayCommand(AddEvent);
        DeleteEventCommand = new RelayCommand(DeleteEvent);
        AddToTrainingCommand = new RelayCommand(AddToTraining);
        RemoveFromTrainingCommand = new RelayCommand(RemoveFromTraining);
        RegisterTeamCommand = new RelayCommand(RegisterTeam);
        UnregisterTeamCommand = new RelayCommand(UnregisterTeam);
    }

    public ObservableCollection<EventRow> Events { get; } = new();
    public ObservableCollection<AttendanceRow> Attendances { get; } = new();
    public ObservableCollection<PlayerRow> AvailablePlayers { get; } = new();
    public ObservableCollection<RegistrationRow> Registrations { get; } = new();
    public ObservableCollection<TeamRow> AvailableTeams { get; } = new();

    public EventType[] EventTypes { get; } = Enum.GetValues<EventType>();

    public RelayCommand AddEventCommand { get; }
    public RelayCommand DeleteEventCommand { get; }
    public RelayCommand AddToTrainingCommand { get; }
    public RelayCommand RemoveFromTrainingCommand { get; }
    public RelayCommand RegisterTeamCommand { get; }
    public RelayCommand UnregisterTeamCommand { get; }

    // ---------------- New event form ----------------

    public EventType NewType
    {
        get => _newType;
        set
        {
            if (!SetProperty(ref _newType, value)) return;

            // Fill in sensible defaults for the selected type.
            NewMin = value == EventType.Training ? "6" : "3";
            NewMax = value == EventType.Training ? "12" : "8";
            NewDuration = value == EventType.Training ? "90" : "480";
            if (value == EventType.Tournament && NewDate < DateTime.Today.AddDays(2))
            {
                NewDate = DateTime.Today.AddDays(7);
            }

            OnPropertyChanged(nameof(MinMaxLabel));
        }
    }

    public string MinMaxLabel => NewType == EventType.Training
        ? "Players (min / max places)"
        : "Teams (min / max)";

    public string NewTitle { get => _newTitle; set => SetProperty(ref _newTitle, value); }
    public DateTime? NewDate { get => _newDate; set => SetProperty(ref _newDate, value); }
    public string NewTime { get => _newTime; set => SetProperty(ref _newTime, value); }
    public string NewLocation { get => _newLocation; set => SetProperty(ref _newLocation, value); }
    public string NewMin { get => _newMin; set => SetProperty(ref _newMin, value); }
    public string NewMax { get => _newMax; set => SetProperty(ref _newMax, value); }
    public string NewDuration { get => _newDuration; set => SetProperty(ref _newDuration, value); }

    // ---------------- Selected event ----------------

    public EventRow? SelectedEvent
    {
        get => _selectedEvent;
        set
        {
            if (SetProperty(ref _selectedEvent, value))
            {
                LoadDetails();
            }
        }
    }

    public bool HasSelectedEvent => SelectedEvent != null;
    public bool IsTrainingSelected => SelectedEvent?.Type == EventType.Training;
    public bool IsTournamentSelected => SelectedEvent?.Type == EventType.Tournament;

    public string DetailsTitle => SelectedEvent == null
        ? "Select an event to see its participants."
        : $"{Texts.For(SelectedEvent.Type)}: {SelectedEvent.Title}, {SelectedEvent.TimeText}, {SelectedEvent.Location}";

    /// <summary>Training summary: how many are going, how many are waiting, and whether there are enough players.</summary>
    public string TrainingSummary
    {
        get
        {
            if (!IsTrainingSelected || SelectedEvent == null) return string.Empty;

            int going = Attendances.Count(a => a.State == AttendanceState.Going);
            int waiting = Attendances.Count(a => a.State == AttendanceState.Waitlist);
            int missing = SelectedEvent.MinParticipants - going;

            string text = $"Going {going} / {SelectedEvent.MaxParticipants}, waiting {waiting}. ";
            return text + (missing > 0
                ? $"{missing} more player(s) needed for the training to take place (minimum {SelectedEvent.MinParticipants})."
                : "The training will take place.");
        }
    }

    public string TournamentSummary
    {
        get
        {
            if (!IsTournamentSelected || SelectedEvent == null) return string.Empty;

            return $"Registered {Registrations.Count} / {SelectedEvent.MaxParticipants} teams " +
                   $"(at least {SelectedEvent.MinParticipants} needed). " +
                   $"Registration closes {VolleyRules.RegistrationClosesAt(ToEvent(SelectedEvent)):dd.MM.yyyy HH:mm}.";
        }
    }

    // ---------------- Training ----------------

    public AttendanceRow? SelectedAttendance
    {
        get => _selectedAttendance;
        set => SetProperty(ref _selectedAttendance, value);
    }

    public PlayerRow? SelectedAvailablePlayer
    {
        get => _selectedAvailablePlayer;
        set => SetProperty(ref _selectedAvailablePlayer, value);
    }

    // ---------------- Tournament ----------------

    public RegistrationRow? SelectedRegistration
    {
        get => _selectedRegistration;
        set => SetProperty(ref _selectedRegistration, value);
    }

    public TeamRow? SelectedAvailableTeam
    {
        get => _selectedAvailableTeam;
        set => SetProperty(ref _selectedAvailableTeam, value);
    }

    // ---------------- Loading ----------------

    /// <summary>Reloads the list and selects one event (used when an event is opened from the calendar).</summary>
    public void SelectEvent(int eventId)
    {
        Refresh();
        SelectedEvent = Events.FirstOrDefault(e => e.Id == eventId);
    }

    public override void Refresh()
    {
        int? selectedId = SelectedEvent?.Id;
        Events.Clear();
        foreach (var ev in Service.GetEvents())
        {
            Events.Add(ev);
        }

        _selectedEvent = Events.FirstOrDefault(e => e.Id == selectedId);
        OnPropertyChanged(nameof(SelectedEvent));
        LoadDetails();
    }

    private void LoadDetails()
    {
        Attendances.Clear();
        AvailablePlayers.Clear();
        Registrations.Clear();
        AvailableTeams.Clear();

        if (SelectedEvent != null && SelectedEvent.Type == EventType.Training)
        {
            var attendances = Service.GetAttendances(SelectedEvent.Id);
            attendances.ForEach(Attendances.Add);

            // Only healthy players who are not on this training yet can be picked.
            var alreadyAdded = attendances.Select(a => a.PlayerId).ToHashSet();
            Service.GetPlayers()
                .Where(p => p.Status == PlayerStatus.Active && !alreadyAdded.Contains(p.Id))
                .ToList()
                .ForEach(AvailablePlayers.Add);
        }
        else if (SelectedEvent != null)
        {
            var registrations = Service.GetRegistrations(SelectedEvent.Id);
            registrations.ForEach(Registrations.Add);

            var registered = registrations.Select(r => r.TeamId).ToHashSet();
            Service.GetTeams()
                .Where(t => !registered.Contains(t.Id))
                .ToList()
                .ForEach(AvailableTeams.Add);
        }

        OnPropertyChanged(nameof(HasSelectedEvent));
        OnPropertyChanged(nameof(IsTrainingSelected));
        OnPropertyChanged(nameof(IsTournamentSelected));
        OnPropertyChanged(nameof(DetailsTitle));
        OnPropertyChanged(nameof(TrainingSummary));
        OnPropertyChanged(nameof(TournamentSummary));
    }

    // ---------------- Actions ----------------

    private void AddEvent()
    {
        if (NewDate == null)
        {
            ShowError("Select a date.");
            return;
        }

        if (!TimeSpan.TryParseExact(NewTime.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out var time) || time.TotalHours >= 24)
        {
            ShowError("The time must be in HH:mm format, for example 18:30.");
            return;
        }

        if (!int.TryParse(NewDuration, out int duration))
        {
            ShowError("The duration must be a whole number of minutes, for example 90.");
            return;
        }

        if (!int.TryParse(NewMin, out int min) || !int.TryParse(NewMax, out int max))
        {
            ShowError("Min and max must be whole numbers.");
            return;
        }

        var startsAt = NewDate.Value.Date + time;
        if (Show(Service.AddEvent(NewType, NewTitle, startsAt, duration, NewLocation, min, max)))
        {
            string message = StatusMessage;
            NewTitle = string.Empty;
            NewLocation = string.Empty;
            Refresh();
            SelectedEvent = Events.LastOrDefault(e => e.StartsAt == startsAt) ?? SelectedEvent;
            StatusMessage = message;
        }
    }

    private void DeleteEvent()
    {
        if (SelectedEvent == null)
        {
            ShowError("Select the event to delete.");
            return;
        }

        if (!Dialogs.Confirm($"Delete the event \"{SelectedEvent.Title}\" with all its registrations and results?")) return;

        if (Show(Service.DeleteEvent(SelectedEvent.Id)))
        {
            string message = StatusMessage;
            SelectedEvent = null;
            Refresh();
            StatusMessage = message;
        }
    }

    private void AddToTraining()
    {
        if (SelectedEvent == null || SelectedAvailablePlayer == null)
        {
            ShowError("Select a player to add to the training.");
            return;
        }

        RunAndRefresh(Service.AddPlayerToTraining(SelectedEvent.Id, SelectedAvailablePlayer.Id));
    }

    private void RemoveFromTraining()
    {
        if (SelectedAttendance == null)
        {
            ShowError("Select the player to remove from the training.");
            return;
        }

        RunAndRefresh(Service.RemoveFromTraining(SelectedAttendance.Id));
    }

    private void RegisterTeam()
    {
        if (SelectedEvent == null || SelectedAvailableTeam == null)
        {
            ShowError("Select a team to register.");
            return;
        }

        RunAndRefresh(Service.RegisterTeam(SelectedEvent.Id, SelectedAvailableTeam.Id));
    }

    private void UnregisterTeam()
    {
        if (SelectedRegistration == null)
        {
            ShowError("Select the team to remove.");
            return;
        }

        RunAndRefresh(Service.UnregisterTeam(SelectedRegistration.Id));
    }

    private static VolleyEvent ToEvent(EventRow row) => new()
    {
        Id = row.Id,
        Type = row.Type,
        StartsAt = row.StartsAt
    };

    /// <summary>Show the result and, if it succeeded, reload the data.</summary>
    private void RunAndRefresh(RuleResult result)
    {
        if (Show(result))
        {
            string message = StatusMessage;
            Refresh();
            StatusMessage = message;
        }
    }
}
