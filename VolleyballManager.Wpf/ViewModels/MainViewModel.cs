using VolleyballManager.Core.Resources;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>
/// Main window: four tabs and counters in the header.
/// A tab reloads its data when you switch to it, so changes made on one tab
/// (for example a new player) are visible on the others.
/// </summary>
public class MainViewModel : ObservableObject
{
    private readonly IVolleyballService _service;
    private int _selectedTabIndex;
    private int _playerCount;
    private int _teamCount;
    private int _upcomingEventCount;
    private LanguageOption _selectedLanguage;

    public MainViewModel(IVolleyballService service, IDialogService dialogs)
    {
        _service = service;
        Players = new PlayersViewModel(service, dialogs);
        Teams = new TeamsViewModel(service, dialogs);
        Events = new EventsViewModel(service, dialogs);
        Calendar = new CalendarViewModel(service, dialogs);

        // Clicking an event in the calendar opens it on the Events tab.
        Calendar.EventOpened += OpenEvent;

        Players.DataChanged += RefreshCounters;
        Teams.DataChanged += RefreshCounters;
        Events.DataChanged += RefreshCounters;

        string current = Strings.Culture?.TwoLetterISOLanguageName ?? LanguageSettings.Available[0].Code;
        _selectedLanguage = Languages.FirstOrDefault(l => l.Code == current) ?? Languages[0];

        Players.Refresh();
        RefreshCounters();
    }

    public PlayersViewModel Players { get; }
    public TeamsViewModel Teams { get; }
    public EventsViewModel Events { get; }
    public CalendarViewModel Calendar { get; }

    /// <summary>Languages in the header's language picker.</summary>
    public IReadOnlyList<LanguageOption> Languages => LanguageSettings.Available;

    /// <summary>Raised with the language code when the admin picks another language.</summary>
    public event Action<string>? LanguageChanged;

    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value == null || !SetProperty(ref _selectedLanguage, value)) return;
            LanguageChanged?.Invoke(value.Code);
        }
    }

    public int PlayerCount { get => _playerCount; private set => SetProperty(ref _playerCount, value); }
    public int TeamCount { get => _teamCount; private set => SetProperty(ref _teamCount, value); }
    public int UpcomingEventCount { get => _upcomingEventCount; private set => SetProperty(ref _upcomingEventCount, value); }

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (!SetProperty(ref _selectedTabIndex, value)) return;

            ViewModelBase tab = value switch
            {
                1 => Teams,
                2 => Events,
                3 => Calendar,
                _ => Players
            };
            tab.ErrorMessage = string.Empty;
            tab.StatusMessage = string.Empty;
            tab.Refresh();
        }
    }

    private void OpenEvent(int eventId)
    {
        SelectedTabIndex = 2;
        Events.SelectEvent(eventId);
    }

    private void RefreshCounters()
    {
        PlayerCount = _service.GetPlayers().Count;
        TeamCount = _service.GetTeams().Count;
        UpcomingEventCount = _service.GetEvents().Count(e => e.StartsAt > DateTime.Now);
    }
}
