using System.Globalization;
using VolleyballManager.Core.Models;

namespace VolleyballManager.Core.Services;

/// <summary>One event placed in the week calendar.</summary>
public class CalendarBlock
{
    public EventRow Event { get; set; } = new();

    /// <summary>0 = Monday … 6 = Sunday.</summary>
    public int DayIndex { get; set; }

    /// <summary>Events that overlap in time stand side by side: Column of ColumnCount.</summary>
    public int Column { get; set; }
    public int ColumnCount { get; set; } = 1;
}

/// <summary>
/// Decides where each event stands in the week calendar.
/// Pure logic without WPF, so it is easy to test.
/// </summary>
public static class CalendarLayout
{
    /// <summary>Monday of the week that contains the date.</summary>
    public static DateTime StartOfWeek(DateTime date)
    {
        int daysFromMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-daysFromMonday);
    }

    /// <summary>Week number as in the school calendar (ISO 8601: the week with the first Thursday is week 1).</summary>
    public static int WeekNumber(DateTime date) => ISOWeek.GetWeekOfYear(date);

    /// <summary>All events of the week that starts on weekStart (a Monday), with their places.</summary>
    public static List<CalendarBlock> ForWeek(IEnumerable<EventRow> events, DateTime weekStart)
    {
        DateTime weekEnd = weekStart.AddDays(7);
        var blocks = new List<CalendarBlock>();

        var days = events
            .Where(e => e.StartsAt >= weekStart && e.StartsAt < weekEnd)
            .GroupBy(e => e.StartsAt.Date);

        foreach (var day in days)
        {
            int dayIndex = (int)(day.Key - weekStart).TotalDays;
            blocks.AddRange(PlaceDay(day.OrderBy(e => e.StartsAt).ThenBy(e => e.EndsAt).ToList(), dayIndex));
        }

        return blocks.OrderBy(b => b.DayIndex).ThenBy(b => b.Event.StartsAt).ToList();
    }

    /// <summary>
    /// Events of one day, sorted by start time. Events that overlap form a group;
    /// inside a group each event takes the first column that is free at its start time.
    /// </summary>
    private static List<CalendarBlock> PlaceDay(List<EventRow> dayEvents, int dayIndex)
    {
        var result = new List<CalendarBlock>();
        var group = new List<CalendarBlock>();
        var columnEnds = new List<DateTime>(); // when each column of the group becomes free
        DateTime groupEnd = DateTime.MinValue;

        foreach (var ev in dayEvents)
        {
            // This event does not overlap the group: the group is finished.
            if (group.Count > 0 && ev.StartsAt >= groupEnd)
            {
                FinishGroup(group, columnEnds.Count, result);
                columnEnds.Clear();
            }

            int column = columnEnds.FindIndex(end => end <= ev.StartsAt);
            if (column < 0)
            {
                column = columnEnds.Count;
                columnEnds.Add(ev.EndsAt);
            }
            else
            {
                columnEnds[column] = ev.EndsAt;
            }

            group.Add(new CalendarBlock { Event = ev, DayIndex = dayIndex, Column = column });
            groupEnd = group.Count == 1 ? ev.EndsAt : (ev.EndsAt > groupEnd ? ev.EndsAt : groupEnd);
        }

        FinishGroup(group, columnEnds.Count, result);
        return result;
    }

    private static void FinishGroup(List<CalendarBlock> group, int columnCount, List<CalendarBlock> result)
    {
        foreach (var block in group)
        {
            block.ColumnCount = Math.Max(1, columnCount);
        }

        result.AddRange(group);
        group.Clear();
    }
}
