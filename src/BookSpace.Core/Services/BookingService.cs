using BookSpace.Core.Abstractions;
using BookSpace.Core.Common;
using BookSpace.Core.Domain;
using BookSpace.Core.Rules;

namespace BookSpace.Core.Services;

/// <summary>US-05 დაჯავშნა, US-06 ჩემი ჯავშნები, US-07 გაუქმება.</summary>
public class BookingService
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IClock _clock;
    private readonly BookingRules _rules;
    private readonly DailyLimitPolicy _dailyLimit;

    public BookingService(IRoomRepository rooms, IBookingRepository bookings, IClock clock, BookingRules rules)
    {
        _rooms = rooms;
        _bookings = bookings;
        _clock = clock;
        _rules = rules;
        _dailyLimit = new DailyLimitPolicy(rules.MaxBookingsPerDay);
    }

    public async Task<Result<Booking>> BookAsync(int userId, int roomId, DateOnly date, int startHour,
        CancellationToken ct = default)
    {
        if (!_rules.IsWithinOpeningHours(startHour))
        {
            return Result<Booking>.Fail(ErrorCode.Validation,
                $"დაჯავშნა შესაძლებელია {_rules.OpeningHour:00}:00-დან {_rules.ClosingHour:00}:00-მდე.");
        }

        var now = _clock.Now;
        var today = DateOnly.FromDateTime(now);
        var startsAt = date.ToDateTime(new TimeOnly(startHour, 0));

        if (startsAt <= now)
        {
            return Result<Booking>.Fail(ErrorCode.Validation, "წარსული დროის დაჯავშნა შეუძლებელია.");
        }

        if (date > today.AddDays(_rules.MaxDaysAhead))
        {
            return Result<Booking>.Fail(ErrorCode.Validation,
                $"დაჯავშნა შესაძლებელია მაქსიმუმ {_rules.MaxDaysAhead} დღით ადრე.");
        }

        var room = await _rooms.GetByIdAsync(roomId, ct);
        if (room is null || !room.IsActive)
        {
            return Result<Booking>.Fail(ErrorCode.NotFound, "ოთახი ვერ მოიძებნა.");
        }

        var roomBookings = await _bookings.GetActiveForRoomAsync(roomId, date, ct);
        var existing = roomBookings.FirstOrDefault(b => b.StartHour == startHour);
        if (existing is not null)
        {
            return SameRequestOrConflict(existing, userId, room);
        }

        var userBookings = await _bookings.GetForUserAsync(userId, ct);
        if (userBookings.Any(b => b.IsActive && b.Date == date && b.StartHour == startHour))
        {
            return Result<Booking>.Fail(ErrorCode.Conflict, "ამ საათზე უკვე გაქვთ სხვა ჯავშანი.");
        }

        if (!_dailyLimit.CanBook(userBookings, date))
        {
            return Result<Booking>.Fail(ErrorCode.LimitExceeded,
                $"ერთ დღეში მაქსიმუმ {_rules.MaxBookingsPerDay} ჯავშნის გაკეთება შეგიძლიათ.");
        }

        var booking = new Booking
        {
            RoomId = roomId,
            UserId = userId,
            Date = date,
            StartHour = startHour,
            Status = BookingStatus.Active,
            CreatedAt = now
        };

        // ბოლო დაცვა ერთდროული მოთხოვნებისგან — ბაზის unique index.
        if (!await _bookings.TryAddAsync(booking, ct))
        {
            // შეიძლება სლოტი ჩვენივე წინა მცდელობამ დაიკავა (retry timeout-ის შემდეგ, როცა INSERT უკვე შესრულდა).
            var winner = (await _bookings.GetActiveForRoomAsync(roomId, date, ct))
                .FirstOrDefault(b => b.StartHour == startHour);
            return winner is null
                ? Result<Booking>.Fail(ErrorCode.Conflict, "ეს დრო უკვე დაკავებულია.")
                : SameRequestOrConflict(winner, userId, room);
        }

        booking.Room ??= room;
        return Result<Booking>.Ok(booking);
    }

    /// <summary>
    /// Idempotency: დაჯავშნის გასაღები არის (ოთახი, თარიღი, საათი, სტუდენტი).
    /// თუ იგივე სტუდენტი იგივე მოთხოვნას იმეორებს (retry, ორჯერ დაჭერა) — ვაბრუნებთ არსებულ ჯავშანს
    /// და ახალი არ იქმნება. სხვისი ჯავშანი — 409 Conflict.
    /// </summary>
    private static Result<Booking> SameRequestOrConflict(Booking existing, int userId, Room room)
    {
        if (existing.UserId != userId)
        {
            return Result<Booking>.Fail(ErrorCode.Conflict, "ეს დრო უკვე დაკავებულია.");
        }

        existing.Room ??= room;
        return Result<Booking>.Ok(existing);
    }

    public async Task<MyBookings> GetMyBookingsAsync(int userId, CancellationToken ct = default)
    {
        var now = _clock.Now;
        var all = await _bookings.GetForUserAsync(userId, ct);

        var upcoming = all
            .Where(b => b.IsActive && b.EndsAt > now)
            .OrderBy(b => b.StartsAt)
            .ToList();

        var history = all
            .Except(upcoming)
            .OrderByDescending(b => b.StartsAt)
            .ToList();

        return new MyBookings(upcoming, history);
    }

    public async Task<Result> CancelAsync(int userId, int bookingId, CancellationToken ct = default)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, ct);
        if (booking is null)
        {
            return Result.Fail(ErrorCode.NotFound, "ჯავშანი ვერ მოიძებნა.");
        }

        if (booking.UserId != userId)
        {
            return Result.Fail(ErrorCode.Forbidden, "სხვისი ჯავშნის გაუქმება არ შეიძლება.");
        }

        // მდგომარეობის დიაგრამა (docs/diagrams/state-booking.md): Cancel დაშვებულია მხოლოდ Active / Reminded-დან.
        var state = BookingLifecycle.StateOf(booking, _clock.Now);
        if (state == BookingState.Cancelled)
        {
            return Result.Fail(ErrorCode.Conflict, "ჯავშანი უკვე გაუქმებულია.");
        }

        if (!BookingLifecycle.CanApply(state, BookingEvent.Cancel))
        {
            return Result.Fail(ErrorCode.Validation, "დაწყებული ან წარსული ჯავშნის გაუქმება შეუძლებელია.");
        }

        booking.Status = BookingStatus.Cancelled;
        await _bookings.UpdateAsync(booking, ct);
        return Result.Ok();
    }
}

public record MyBookings(IReadOnlyList<Booking> Upcoming, IReadOnlyList<Booking> History)
{
    public bool IsEmpty => Upcoming.Count == 0 && History.Count == 0;
}
