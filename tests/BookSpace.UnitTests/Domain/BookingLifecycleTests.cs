using BookSpace.Core.Domain;

namespace BookSpace.UnitTests.Domain;

/// <summary>
/// მდგომარეობის დიაგრამის ტესტები (docs/diagrams/state-booking.md):
/// თითო დაშვებული გადასვლა — ერთი ტესტი, დაუშვებელი გადასვლები — exception.
/// </summary>
public class BookingLifecycleTests
{
    // ჯავშანი: 2026-11-11, 14:00–15:00
    private static Booking NewBooking() => new()
    {
        Date = new DateOnly(2026, 11, 11),
        StartHour = 14,
        Status = BookingStatus.Active
    };

    private static DateTime At(int hour, int minute = 0) => new(2026, 11, 11, hour, minute, 0);

    // ---------- დაშვებული გადასვლები (6 ისარი დიაგრამაზე) ----------

    [Theory]
    [InlineData(BookingState.Active, BookingEvent.SendReminder, BookingState.Reminded)]
    [InlineData(BookingState.Active, BookingEvent.Cancel, BookingState.Cancelled)]
    [InlineData(BookingState.Active, BookingEvent.Start, BookingState.InProgress)]
    [InlineData(BookingState.Reminded, BookingEvent.Cancel, BookingState.Cancelled)]
    [InlineData(BookingState.Reminded, BookingEvent.Start, BookingState.InProgress)]
    [InlineData(BookingState.InProgress, BookingEvent.Finish, BookingState.Completed)]
    public void Apply_AllowedTransition_ReturnsNextState(BookingState from, BookingEvent @event, BookingState expected)
    {
        // Act
        var next = BookingLifecycle.Apply(from, @event);

        // Assert
        Assert.Equal(expected, next);
        Assert.True(BookingLifecycle.CanApply(from, @event));
    }

    [Fact]
    public void AllowedTransitions_ContainsExactlySixArrows()
    {
        // Assert — დიაგრამაზე 6 ისარია; ახალი გადასვლა დიაგრამის განახლებასაც მოითხოვს
        Assert.Equal(6, BookingLifecycle.AllowedTransitions.Count);
    }

    // ---------- დაუშვებელი გადასვლები ----------

    [Theory]
    [InlineData(BookingState.Cancelled, BookingEvent.Cancel)]
    [InlineData(BookingState.Cancelled, BookingEvent.Start)]
    [InlineData(BookingState.Cancelled, BookingEvent.SendReminder)]
    [InlineData(BookingState.InProgress, BookingEvent.Cancel)]
    [InlineData(BookingState.Completed, BookingEvent.Cancel)]
    [InlineData(BookingState.Completed, BookingEvent.Start)]
    [InlineData(BookingState.Reminded, BookingEvent.SendReminder)]
    [InlineData(BookingState.Active, BookingEvent.Finish)]
    public void Apply_ForbiddenTransition_Throws(BookingState from, BookingEvent @event)
    {
        // Act & Assert
        Assert.False(BookingLifecycle.CanApply(from, @event));
        Assert.Throws<InvalidOperationException>(() => BookingLifecycle.Apply(from, @event));
    }

    // ---------- მიმდინარე მდგომარეობა (დაცვები / guards) ----------

    [Fact]
    public void StateOf_FutureBookingWithoutReminder_IsActive()
    {
        Assert.Equal(BookingState.Active, BookingLifecycle.StateOf(NewBooking(), At(10)));
    }

    [Fact]
    public void StateOf_ReminderSent_IsReminded()
    {
        // Arrange
        var booking = NewBooking();
        booking.ReminderSentAt = At(13);

        // Act & Assert
        Assert.Equal(BookingState.Reminded, BookingLifecycle.StateOf(booking, At(13, 30)));
    }

    [Theory]
    [InlineData(13, 59, BookingState.Active)]      // დაწყებამდე 1 წუთი
    [InlineData(14, 0, BookingState.InProgress)]   // ზღვარი: [now ≥ startsAt]
    [InlineData(14, 59, BookingState.InProgress)]
    [InlineData(15, 0, BookingState.Completed)]    // ზღვარი: [now ≥ endsAt]
    public void StateOf_TimeGuards(int hour, int minute, BookingState expected)
    {
        Assert.Equal(expected, BookingLifecycle.StateOf(NewBooking(), At(hour, minute)));
    }

    [Fact]
    public void StateOf_CancelledBooking_IsCancelledEvenAfterItsTime()
    {
        // Arrange
        var booking = NewBooking();
        booking.Status = BookingStatus.Cancelled;

        // Act & Assert
        Assert.Equal(BookingState.Cancelled, BookingLifecycle.StateOf(booking, At(16)));
    }
}
