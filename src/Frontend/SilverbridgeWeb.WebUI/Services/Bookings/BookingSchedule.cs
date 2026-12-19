using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services.Bookings;

#pragma warning disable CA1515 // Component parameters must be public, so the types they carry are too.
public readonly record struct BookingSlot(DateTime StartsAtUtc, DateTime EndsAtUtc);
#pragma warning restore CA1515

/// <summary>Works out which times a booking form asks for, and how bookings read on a club-local day.</summary>
internal static class BookingSchedule
{
    /// <summary>
    /// Expands the form into slots. Repeats follow the API's rules: the selected weekdays from the start date to
    /// <paramref name="repeatUntil"/>, at the same club-local time. Returns nothing while the form is
    /// incomplete, or when any date falls in the hour skipped as the clocks go forward: the API refuses the whole series.
    /// </summary>
    public static IReadOnlyList<BookingSlot> GetSlots(
        DateTime? start,
        DateTime? end,
        IReadOnlyCollection<DayOfWeek>? repeatDays = null,
        DateTime? repeatUntil = null)
    {
        if (start is not { } startsAt || end is not { } endsAt || endsAt <= startsAt)
        {
            return [];
        }

        if (repeatDays is null)
        {
            return ToSlot(startsAt, endsAt) is { } slot ? [slot] : [];
        }

        DateTime lastAllowedDate = startsAt.Date.AddDays(365);
        DateTime lastDate = repeatUntil is { } until && until.Date < lastAllowedDate ? until.Date : lastAllowedDate;
        TimeSpan duration = endsAt - startsAt;
        List<BookingSlot> slots = [];

        for (DateTime date = startsAt.Date; repeatUntil is not null && date <= lastDate; date = date.AddDays(1))
        {
            if (!repeatDays.Contains(date.DayOfWeek))
            {
                continue;
            }

            DateTime occurrence = date.Add(startsAt.TimeOfDay);
            if (ToSlot(occurrence, occurrence.Add(duration)) is not { } slot)
            {
                return [];
            }

            slots.Add(slot);
        }

        return slots;
    }

    public static bool Overlaps(BookingItemResponse booking, BookingSlot slot) =>
        booking.StartsAtUtc < slot.EndsAtUtc && booking.EndsAtUtc > slot.StartsAtUtc;

    public static bool IsOnDay(BookingItemResponse booking, DateTime day) =>
        ClubTime.ToLocal(booking.StartsAtUtc) < day.Date.AddDays(1) && ClubTime.ToLocal(booking.EndsAtUtc) > day.Date;

    /// <summary>The part of the booking that falls on the day, such as "18:00–19:30" or "Until 10:00".</summary>
    public static string GetTimeLabel(BookingItemResponse booking, DateTime day)
    {
        DateTime startsAt = ClubTime.ToLocal(booking.StartsAtUtc);
        DateTime endsAt = ClubTime.ToLocal(booking.EndsAtUtc);
        bool startsEarlier = startsAt < day.Date;
        bool endsLater = endsAt > day.Date.AddDays(1);

        return (startsEarlier, endsLater) switch
        {
            (true, true) => "All day",
            (true, false) => $"Until {endsAt:HH:mm}",
            (false, true) => $"From {startsAt:HH:mm}",
            _ => $"{startsAt:HH:mm}–{endsAt:HH:mm}"
        };
    }

    private static BookingSlot? ToSlot(DateTime startsAt, DateTime endsAt) =>
        // An hour is skipped when the clocks go forward, so some local times don't exist.
        ClubTime.TimeZone.IsInvalidTime(startsAt) || ClubTime.TimeZone.IsInvalidTime(endsAt)
            ? null
            : new BookingSlot(ClubTime.ToUtc(startsAt), ClubTime.ToUtc(endsAt));
}
