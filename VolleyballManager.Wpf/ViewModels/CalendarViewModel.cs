using VolleyballManager.Core.Resources;
using System.Collections.ObjectModel;
using VolleyballManager.Core.Models;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>
/// "Calendar" tab: one week, Monday to Sunday, with every event as a block at its time.
/// The admin moves between weeks with the arrows, "Today" or the date picker,
/// and clicking a block opens the event on the "Events" tab.
/// </summary>
public class CalendarViewModel : ViewModelBase
{
    /// <summary>Height of one hour in the calendar, in pixels.</summary>
    public const double HourHeight = 48;

    private const int DefaultFirstHour = 8;
    private const int DefaultLastHour = 22;

    private readonly Func<DateTime> _now;
    private List<EventRow> _events = new();
    private DateTime _weekStart;
    private int _firstHour = DefaultFirstHour;
    private int _lastHour = DefaultLastHour;

    public CalendarViewModel(IVolleyballService service, IDialogService dialogs, Func<DateTime>? clock = null)
        : base(service, dialogs)
    {
        _now = clock ?? (() => DateTime.Now);
        _weekStart = CalendarLayout.StartOfWeek(_now());

        PreviousWeekCommand = new RelayCommand(() => WeekStart = WeekStart.AddDays(-7));
        NextWeekCommand = new RelayCommand(() => WeekStart = WeekStart.AddDays(7));
        TodayCommand = new RelayCommand(() => WeekStart = CalendarLayout.StartOfWeek(_now()));
        OpenEventCommand = new RelayCommand(OpenEvent);
    }

    /// <summary>Raised when the admin clicks an event; the main window switches to the Events tab.</summary>
    public event Action<int>? EventOpened;

    public ObservableCollection<CalendarDayViewModel> Days { get; } = new();
    public ObservableCollection<CalendarHourViewModel> Hours { get; } = new();

    public RelayCommand PreviousWeekCommand { get; }
    public RelayCommand NextWeekCommand { get; }
    public RelayCommand TodayCommand { get; }
    public RelayCommand OpenEventCommand { get; }

    /// <summary>Monday of the week that is shown.</summary>
    public DateTime WeekStart
    {
        get => _weekStart;
        set
        {
            if (!SetProperty(ref _weekStart, CalendarLayout.StartOfWeek(value))) return;

            OnPropertyChanged(nameof(SelectedDate));
            BuildWeek();
        }
    }

    /// <summary>Date in the date picker: choosing any day shows its week.</summary>
    public DateTime? SelectedDate
    {
        get => WeekStart;
        set
        {
            if (value.HasValue) WeekStart = value.Value;
        }
    }

    public string WeekTitle =>
        string.Format(Strings.Calendar_WeekTitle, CalendarLayout.WeekNumber(WeekStart), WeekStart, WeekStart.AddDays(6));

    public string WeekSummary
    {
        get
        {
            int trainings = Days.Sum(d => d.Blocks.Count(b => b.Type == EventType.Training));
            int tournaments = Days.Sum(d => d.Blocks.Count(b => b.Type == EventType.Tournament));
            return trainings + tournaments == 0
                ? Strings.Calendar_NoEvents
                : string.Format(Strings.Calendar_WeekSummary, trainings, tournaments);
        }
    }

    /// <summary>Total height of the hour grid, in pixels.</summary>
    public double GridHeight => (_lastHour - _firstHour) * HourHeight;

    public override void Refresh()
    {
        _events = Service.GetEvents();
        BuildWeek();
    }

    /// <summary>Builds the seven day columns and the hour labels for the current week.</summary>
    private void BuildWeek()
    {
        var blocks = CalendarLayout.ForWeek(_events, WeekStart);
        DateTime now = _now();

        // Usually 08:00–22:00, but wider when an event of this week starts earlier or ends later.
        _firstHour = Math.Min(DefaultFirstHour, blocks.Count == 0 ? DefaultFirstHour : blocks.Min(b => b.Event.StartsAt.Hour));
        _lastHour = Math.Max(DefaultLastHour, blocks.Count == 0 ? DefaultLastHour : blocks.Max(b => EndHour(b.Event)));

        Hours.Clear();
        for (int hour = _firstHour; hour < _lastHour; hour++)
        {
            Hours.Add(new CalendarHourViewModel($"{hour:00}:00", HourHeight));
        }

        Days.Clear();
        for (int i = 0; i < 7; i++)
        {
            DateTime date = WeekStart.AddDays(i);
            var day = new CalendarDayViewModel(date, date == now.Date);

            foreach (var block in blocks.Where(b => b.DayIndex == i))
            {
                day.Blocks.Add(new CalendarBlockViewModel(block, _firstHour, HourHeight, now));
            }

            if (day.IsToday && now.Hour >= _firstHour && now.Hour < _lastHour)
            {
                day.NowLineTop = (now - date.AddHours(_firstHour)).TotalHours * HourHeight;
            }

            Days.Add(day);
        }

        OnPropertyChanged(nameof(WeekTitle));
        OnPropertyChanged(nameof(WeekSummary));
        OnPropertyChanged(nameof(GridHeight));
    }

    private static int EndHour(EventRow ev)
    {
        // An event that ends at midnight ends at hour 24 of its own day.
        if (ev.EndsAt.Date > ev.StartsAt.Date) return 24;
        return ev.EndsAt.Minute > 0 ? ev.EndsAt.Hour + 1 : ev.EndsAt.Hour;
    }

    private void OpenEvent(object? parameter)
    {
        if (parameter is CalendarBlockViewModel block)
        {
            EventOpened?.Invoke(block.EventId);
        }
    }
}

/// <summary>One column of the week: a date and its events.</summary>
public class CalendarDayViewModel
{
    public CalendarDayViewModel(DateTime date, bool isToday)
    {
        Date = date;
        IsToday = isToday;
    }

    public DateTime Date { get; }
    public bool IsToday { get; }
    public string DayName => Date.ToString("dddd", Strings.Culture ?? System.Globalization.CultureInfo.CurrentUICulture);
    public string DateText => Date.ToString("dd.MM");
    public ObservableCollection<CalendarBlockViewModel> Blocks { get; } = new();

    /// <summary>Position of the red "now" line, or -1 when it is not shown on this day.</summary>
    public double NowLineTop { get; set; } = -1;
    public bool ShowNowLine => NowLineTop >= 0;
}

/// <summary>An hour label on the left side of the calendar.</summary>
public class CalendarHourViewModel
{
    public CalendarHourViewModel(string text, double height)
    {
        Text = text;
        Height = height;
    }

    public string Text { get; }
    public double Height { get; }
}

/// <summary>One event block in a day column, with its position in pixels and fractions of the column.</summary>
public class CalendarBlockViewModel
{
    private const double MinHeight = 24;

    public CalendarBlockViewModel(CalendarBlock block, int firstHour, double hourHeight, DateTime now)
    {
        var ev = block.Event;
        EventId = ev.Id;
        Type = ev.Type;
        Title = ev.Title;
        Location = ev.Location;
        TimeText = $"{ev.StartsAt:HH:mm}–{ev.EndsAt:HH:mm}";
        ParticipantsText = ev.Type == EventType.Training
            ? string.Format(Strings.Calendar_PlayersCount, ev.ParticipantCount, ev.MaxParticipants)
            : string.Format(Strings.Calendar_TeamsCount, ev.ParticipantCount, ev.MaxParticipants);
        IsFull = ev.IsFull;
        IsPast = ev.EndsAt < now;

        DateTime dayStart = ev.StartsAt.Date.AddHours(firstHour);
        Top = (ev.StartsAt - dayStart).TotalHours * hourHeight;
        Height = Math.Max(MinHeight, ev.DurationMinutes / 60.0 * hourHeight);
        LeftFraction = (double)block.Column / block.ColumnCount;
        WidthFraction = 1.0 / block.ColumnCount;

        ToolTip = $"{Title}\n{ev.TimeText}\n{Location}\n{ParticipantsText}" + (IsFull ? Strings.Calendar_FullSuffix : string.Empty);
    }

    public int EventId { get; }
    public EventType Type { get; }
    public string Title { get; }
    public string Location { get; }
    public string TimeText { get; }
    public string ParticipantsText { get; }
    public bool IsFull { get; }
    public bool IsPast { get; }
    public string ToolTip { get; }

    public double Top { get; }
    public double Height { get; }

    /// <summary>Where the block starts across the day column (0 = left edge, 0.5 = middle).</summary>
    public double LeftFraction { get; }

    /// <summary>Part of the day column width the block takes (1 = whole column).</summary>
    public double WidthFraction { get; }
}
