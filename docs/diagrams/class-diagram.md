# კლასების დიაგრამა — დაჯავშნის მოდული

10 კლასი პროექტის კოდიდან (`src/BookSpace.Core`, `src/BookSpace.Web`). სახელები, ატრიბუტები და ოპერაციები ზუსტად კოდს ემთხვევა.

```mermaid
classDiagram
    direction LR

    class User {
        +int Id
        +string Email
        +string PasswordHash
        +UserRole Role
        +DateTime CreatedAt
    }

    class Room {
        +int Id
        +string Name
        +string Location
        +int Capacity
        +bool IsActive
    }

    class Booking {
        +int Id
        +DateOnly Date
        +int StartHour
        +BookingStatus Status
        +DateTime CreatedAt
        +DateTime? ReminderSentAt
        +StartsAt() DateTime
        +EndsAt() DateTime
        +IsActive() bool
    }

    class BookingsController {
        +Create(roomId, date, startHour) IActionResult
        +My() IActionResult
        +Cancel(id) IActionResult
    }

    class BookingService {
        -IBookingRepository _bookings
        -IRoomRepository _rooms
        -DailyLimitPolicy _dailyLimit
        +BookAsync(userId, roomId, date, startHour) Result~Booking~
        +GetMyBookingsAsync(userId) MyBookings
        +CancelAsync(userId, bookingId) Result
    }

    class IBookingRepository {
        <<interface>>
        +GetByIdAsync(id) Booking
        +GetActiveForRoomAsync(roomId, date) IReadOnlyList~Booking~
        +GetForUserAsync(userId) IReadOnlyList~Booking~
        +TryAddAsync(booking) bool
        +UpdateAsync(booking)
    }

    class IRoomRepository {
        <<interface>>
        +GetByIdAsync(id) Room
        +GetAllAsync(includeInactive) IReadOnlyList~Room~
    }

    class DailyLimitPolicy {
        +int MaxPerDay
        +RemainingFor(userBookings, date) int
        +CanBook(userBookings, date) bool
    }

    class Result {
        +bool IsSuccess
        +ErrorCode Error
        +string Message
        +Ok()$ Result
        +Fail(error, message)$ Result
    }

    class ResultT["Result&lt;T&gt;"] {
        +T Value
        +Ok(value)$ Result~T~
    }

    Result <|-- ResultT : განზოგადება (is-a)
    Room "1" o-- "0..*" Booking : აგრეგაცია — განრიგი
    Booking "0..*" --> "1" User : ეკუთვნის
    BookingService "1" *-- "1" DailyLimitPolicy : კომპოზიცია
    BookingService "1" --> "1" IBookingRepository
    BookingService "1" --> "1" IRoomRepository
    BookingsController "1" --> "1" BookingService
    BookingService ..> ResultT : «returns»
    IBookingRepository ..> Booking : «uses»
```

## კავშირები და რატომ ასეა

| კავშირი | ტიპი | სიმრავლეობა | რატომ |
|---|---|---|---|
| `Result` ◁— `Result<T>` | **განზოგადება** (მემკვიდრეობა) | — | `Result<T> : Result` — წარმატება/შეცდომა + მნიშვნელობა (`Common/Result.cs`) |
| `BookingService` ◆— `DailyLimitPolicy` | **კომპოზიცია** | 1 — 1 | სერვისი თავად ქმნის წესს კონსტრუქტორში (`new DailyLimitPolicy(rules.MaxBookingsPerDay)`) და ის სერვისთან ერთად ქრება |
| `Room` ◇— `Booking` | **აგრეგაცია** | 1 — 0..* | ოთახს აქვს განრიგი. ოთახი არ იშლება, მხოლოდ გამოირთვება (`IsActive = false`), და ჯავშნები ისტორიაში რჩება (`OnDelete(Restrict)`) |
| `Booking` → `User` | მიმართული **ასოციაცია** | 0..* — 1 | ჯავშანმა იცის მფლობელი (`UserId`); `User`-ს ჯავშნების სია არ აქვს |
| `BookingService` → `IBookingRepository`, `IRoomRepository` | ასოციაცია | 1 — 1 | კონსტრუქტორით შემოდის (Dependency Injection) |
| `BookingsController` → `BookingService` | ასოციაცია | 1 — 1 | MVC კონტროლერი ბიზნეს-ლოგიკას სერვისს გადასცემს |
| `BookingService` ⇢ `Result<T>` | დამოკიდებულება | — | მეთოდები აბრუნებს `Result<Booking>`-ს |

`UserRole` (`Student`, `Admin`, `Manager`) და `BookingStatus` (`Active`, `Cancelled`) — enum-ებია, ატრიბუტების ტიპებად ჩანს. `BookingRepository` ახორციელებს `IBookingRepository`-ს (realization) — `Infrastructure`-შია და დიაგრამაზე არ არის, რომ 10 კლასს არ გადავაჭარბოთ.
