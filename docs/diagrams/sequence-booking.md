# Sequence-დიაგრამა — ოთახის დაჯავშნა (US-05)

პრაქტიკული 3-ის მთავარი სცენარი (TS-01, TS-05, TS-07, TS-23). ყველა შეტყობინება კლასების დიაგრამის ოპერაციაა.

```mermaid
sequenceDiagram
    autonumber
    actor S as სტუდენტი
    participant UI as :BookingsController
    participant SVC as :BookingService
    participant RR as :IRoomRepository
    participant BR as :IBookingRepository
    participant DL as :DailyLimitPolicy
    participant DB as MS SQL Server

    S->>UI: „დაჯავშნა“ (POST /Bookings/Create)
    UI->>SVC: BookAsync(userId, roomId, date, startHour)
    SVC->>RR: GetByIdAsync(roomId)
    RR-->>SVC: room
    SVC->>BR: GetActiveForRoomAsync(roomId, date)
    BR->>DB: SELECT … WHERE RoomId, Date, Status = Active
    DB-->>BR: rows
    BR-->>SVC: roomBookings

    alt [სლოტი სხვა სტუდენტს უკავია]
        SVC-->>UI: Result.Fail(Conflict)
        UI-->>S: „ეს დრო უკვე დაკავებულია“
    else [იგივე სტუდენტის ჯავშანია — განმეორებითი მოთხოვნა]
        SVC-->>UI: Result.Ok(existing) — idempotency
        UI-->>S: „დაჯავშნილია“ (ახალი ჩანაწერი არ იქმნება)
    else [სლოტი თავისუფალია]
        SVC->>BR: GetForUserAsync(userId)
        BR-->>SVC: userBookings
        SVC->>DL: CanBook(userBookings, date)
        DL-->>SVC: bool
        alt [დღიური ლიმიტი ამოწურულია]
            SVC-->>UI: Result.Fail(LimitExceeded)
            UI-->>S: „ერთ დღეში მაქსიმუმ 3 ჯავშანი“
        else [ლიმიტი რჩება]
            SVC->>BR: TryAddAsync(booking)
            BR->>DB: INSERT Booking (UX_Bookings_ActiveSlot)
            DB-->>BR: OK
            BR-->>SVC: true
            SVC-->>UI: Result.Ok(booking)
            UI-->>S: 302 → /Rooms/Details (Post/Redirect/Get) „დაჯავშნილია“
        end
    end
```

## შეტყობინება → ოპერაცია (შესაბამისობის შემოწმება)

| # | შეტყობინება | კლასი და ოპერაცია კლასების დიაგრამაზე |
|---|---|---|
| 1 | „დაჯავშნა“ | `BookingsController.Create(roomId, date, startHour)` |
| 2 | `BookAsync(...)` | `BookingService.BookAsync(userId, roomId, date, startHour)` |
| 3 | `GetByIdAsync(roomId)` | `IRoomRepository.GetByIdAsync(id)` |
| 5 | `GetActiveForRoomAsync(...)` | `IBookingRepository.GetActiveForRoomAsync(roomId, date)` |
| — | `Result.Fail(...)`, `Result.Ok(...)` | `Result.Fail(error, message)`, `Result<T>.Ok(value)` |
| — | `GetForUserAsync(userId)` | `IBookingRepository.GetForUserAsync(userId)` |
| — | `CanBook(...)` | `DailyLimitPolicy.CanBook(userBookings, date)` |
| — | `TryAddAsync(booking)` | `IBookingRepository.TryAddAsync(booking)` |
| — | `SELECT`, `INSERT` | ბაზის საზღვარი — SQL-ს EF Core აგენერირებს `BookingRepository`-ში |

სამუშაო საათების, წარსული დროისა და 14-დღიანი ზღვრის შემოწმება `BookAsync`-ის დასაწყისშია (TS-02…TS-04) — დიაგრამა მოკლეა, რომ მთავარი ტოტები ჩანდეს.
