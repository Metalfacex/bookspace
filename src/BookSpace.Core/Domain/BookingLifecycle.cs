namespace BookSpace.Core.Domain;

/// <summary>ჯავშნის მდგომარეობა სასიცოცხლო ციკლში (docs/diagrams/state-booking.md).</summary>
public enum BookingState
{
    /// <summary>დაჯავშნილია, შეხსენება ჯერ არ წასულა.</summary>
    Active,

    /// <summary>შეხსენება გაიგზავნა (US-10), ჯავშანი ჯერ არ დაწყებულა.</summary>
    Reminded,

    /// <summary>ჯავშნის საათი მიმდინარეობს.</summary>
    InProgress,

    /// <summary>ჯავშნის საათი დასრულდა.</summary>
    Completed,

    /// <summary>სტუდენტმა გააუქმა; სლოტი თავისუფალია.</summary>
    Cancelled
}

/// <summary>მოვლენა, რომელიც მდგომარეობას ცვლის.</summary>
public enum BookingEvent
{
    SendReminder,
    Start,
    Finish,
    Cancel
}

/// <summary>
/// მდგომარეობის დიაგრამა კოდად (ლექცია 7, სექცია 5): მდგომარეობები — <see cref="BookingState"/>,
/// გადასვლები — დაშვებული გადასვლების ცხრილი. ცხრილში არარსებული ყველა გადასვლა აკრძალულია.
/// </summary>
public static class BookingLifecycle
{
    private static readonly IReadOnlyDictionary<(BookingState From, BookingEvent Event), BookingState> Transitions =
        new Dictionary<(BookingState, BookingEvent), BookingState>
        {
            [(BookingState.Active, BookingEvent.SendReminder)] = BookingState.Reminded,
            [(BookingState.Active, BookingEvent.Cancel)] = BookingState.Cancelled,
            [(BookingState.Active, BookingEvent.Start)] = BookingState.InProgress,
            [(BookingState.Reminded, BookingEvent.Cancel)] = BookingState.Cancelled,
            [(BookingState.Reminded, BookingEvent.Start)] = BookingState.InProgress,
            [(BookingState.InProgress, BookingEvent.Finish)] = BookingState.Completed,
        };

    /// <summary>დაშვებული გადასვლების სრული ცხრილი (დოკუმენტაციისა და ტესტებისთვის).</summary>
    public static IReadOnlyDictionary<(BookingState From, BookingEvent Event), BookingState> AllowedTransitions =>
        Transitions;

    public static bool CanApply(BookingState state, BookingEvent @event) => Transitions.ContainsKey((state, @event));

    /// <summary>აბრუნებს ახალ მდგომარეობას; დაუშვებელ გადასვლაზე — <see cref="InvalidOperationException"/>.</summary>
    public static BookingState Apply(BookingState state, BookingEvent @event) =>
        Transitions.TryGetValue((state, @event), out var next)
            ? next
            : throw new InvalidOperationException($"{@event} დაუშვებელია მდგომარეობაში {state}.");

    /// <summary>
    /// ჯავშნის მიმდინარე მდგომარეობა. ბაზაში ინახება მხოლოდ <see cref="BookingStatus"/> და
    /// <see cref="Booking.ReminderSentAt"/>; დანარჩენი (დაწყებული, დასრულებული) დროიდან გამომდინარეობს —
    /// ეს არის დიაგრამის დაცვები (guard): [now ≥ startsAt], [now ≥ endsAt].
    /// </summary>
    public static BookingState StateOf(Booking booking, DateTime now)
    {
        if (booking.Status == BookingStatus.Cancelled)
        {
            return BookingState.Cancelled;
        }

        if (now >= booking.EndsAt)
        {
            return BookingState.Completed;
        }

        if (now >= booking.StartsAt)
        {
            return BookingState.InProgress;
        }

        return booking.ReminderSentAt is null ? BookingState.Active : BookingState.Reminded;
    }
}
