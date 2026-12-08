# BookSpace

[![CI](https://github.com/Metalfacex/bookspace/actions/workflows/ci.yml/badge.svg)](https://github.com/Metalfacex/bookspace/actions/workflows/ci.yml)

სასწავლო ოთახების დაჯავშნის ვებპლატფორმა უნივერსიტეტისთვის — **ASP.NET Core MVC 8 + MS SQL Server**.

| | |
|---|---|
| Product Backlog (GitHub Projects) | [github.com/users/Metalfacex/projects/5](https://github.com/users/Metalfacex/projects/5) |
| არქიტექტურა (პრაქტიკული 2) | [docs/architecture.md](docs/architecture.md) |
| კლიენტ-სერვერის სქემა, განაწილებული რისკები (CAP, timeout, retry, idempotency), .NET ტექნოლოგიები (ლექცია 6) | [architecture.md §8–§11](docs/architecture.md#8-კლიენტ-სერვერის-სქემა-ლექცია-6-სავარჯიშო-a) |
| UML დიაგრამები (ლექცია 7, პრაქტიკული 5): კლასების, ობიექტის, Sequence, აქტიურობის, მდგომარეობის | [docs/diagrams](docs/diagrams/README.md) |
| ტესტ-სცენარები (პრაქტიკული 3) | [docs/testing/test-scenarios.md](docs/testing/test-scenarios.md) |
| ტესტირების სტრატეგია (პირამიდა, QA/QC) | [docs/testing/test-strategy.md](docs/testing/test-strategy.md) |
| API დოკუმენტაცია (Swagger) | გაშვებულ აპლიკაციაში: `/swagger` |
| TDD ციკლი | [docs/testing/tdd-cycle.md](docs/testing/tdd-cycle.md) |
| Coverage ანგარიში | [docs/testing/coverage.md](docs/testing/coverage.md) |
| Code Review | [docs/testing/code-review.md](docs/testing/code-review.md) |

## გაშვება

**საჭიროა:** .NET 8 SDK და MS SQL Server (Visual Studio-ს LocalDB, ან Docker).

რეპოზიტორიაში **არცერთი პაროლი არ ინახება**. არასაიდუმლო პარამეტრები — `appsettings.json`, შაბლონი — [`appsettings.Example.json`](src/BookSpace.Web/appsettings.Example.json), საიდუმლოებები — `dotnet user-secrets` (ლოკალურად) ან გარემოს ცვლადები (სერვერზე).

```bash
# 1. ადმინისტრატორის და მენეჯერის ანგარიშები (ერთხელ; ინახება შენს პროფილში, არა პროექტში)
cd src/BookSpace.Web
dotnet user-secrets set "BookSpace:Seed:AdminEmail"      "admin@bookspace.edu.ge"
dotnet user-secrets set "BookSpace:Seed:AdminPassword"   "<შენი პაროლი>"
dotnet user-secrets set "BookSpace:Seed:ManagerEmail"    "manager@bookspace.edu.ge"
dotnet user-secrets set "BookSpace:Seed:ManagerPassword" "<შენი პაროლი>"
cd ../..

# 2a. LocalDB (Windows / Visual Studio): connection string უკვე appsettings.Development.json-შია (პაროლის გარეშე)
dotnet run --project src/BookSpace.Web

# 2b. ან SQL Server Docker-ში
cp .env.example .env                     # .env-ში ჩაწერე საკუთარი SA პაროლი
docker compose up -d
dotnet user-secrets --project src/BookSpace.Web set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=BookSpace;User Id=sa;Password=<იგივე პაროლი>;TrustServerCertificate=True"
dotnet run --project src/BookSpace.Web
```

პირველი გაშვებისას ბაზა, საწყისი ოთახები და user-secrets-ში მითითებული ანგარიშები ავტომატურად იქმნება. სტუდენტი თავად რეგისტრირდება `@...edu.ge` ელფოსტით.

**დამოკიდებულებები:** პაკეტების ვერსიები ფიქსირებულია `packages.lock.json`-ით (`Directory.Build.props`), განახლებებს Dependabot ყოველ კვირა PR-ით გვთავაზობს (`.github/dependabot.yml`). პაკეტის დამატების შემდეგ: `dotnet restore --force-evaluate`.

## ტესტები

```bash
dotnet test                                   # unit + integration + API (ლოკალურად SQLite-ზე)
dotnet test --collect:"XPlat Code Coverage"   # coverage-ით
```

| დონე | რაოდენობა | სად |
|---|---:|---|
| Unit | 108 | `tests/BookSpace.UnitTests` |
| Integration (ბაზა) | 14 | `tests/BookSpace.IntegrationTests` |
| API (HTTP) | 20 | `tests/BookSpace.ApiTests` |
| End-to-End (ბრაუზერი) | 3 | `tests/BookSpace.E2ETests` |
| დატვირთვა (k6) | 2 სცენარი | `load/rooms-load.js` |

Integration- და API-ტესტები MS SQL Server-ზე რომ გაეშვას, მიუთითეთ გარემოს ცვლადი
`BOOKSPACE_TEST_SQLSERVER="Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True"`.
GitHub Actions-ში (`.github/workflows/ci.yml`) ეს ავტომატურად ხდება SQL Server 2022 კონტეინერით; იქვე ეშვება ფორმატის შემოწმება, E2E და დატვირთვის ტესტი.

**E2E ლოკალურად** (Windows PowerShell):

```powershell
dotnet run --project src/BookSpace.Web            # პირველ ფანჯარაში
pwsh tests/BookSpace.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium   # ერთხელ
$env:BOOKSPACE_E2E_URL = "http://localhost:5180"
dotnet test tests/BookSpace.E2ETests              # მეორე ფანჯარაში
```

დეტალები: [docs/testing/test-strategy.md](docs/testing/test-strategy.md).

## დომენის მოდელი (კლასების დიაგრამა)

დაჯავშნის მოდულის ძირითადი კლასები. დანარჩენი დიაგრამები (ობიექტის, Sequence, აქტიურობის, მდგომარეობის) — [docs/diagrams](docs/diagrams/README.md).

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

## პროექტის სტრუქტურა

```
src/
  BookSpace.Core/            დომენი: ენტიტები, წესები, სერვისები, ინტერფეისები (ფრეიმვორკის გარეშე)
  BookSpace.Infrastructure/  EF Core + SQL Server, რეპოზიტორიები, ჰეშერი, ელფოსტა
  BookSpace.Web/             ASP.NET Core MVC: კონტროლერები, Razor Views, REST API
tests/
  BookSpace.UnitTests/         xUnit, AAA, ფეიკ-რეპოზიტორიები
  BookSpace.IntegrationTests/  xUnit + რეალური ბაზა (SQL Server / SQLite)
  BookSpace.ApiTests/          HTTP-ტესტები მთელ აპლიკაციაზე (WebApplicationFactory)
  BookSpace.E2ETests/          Playwright, ბრაუზერში
load/rooms-load.js           k6 დატვირთვის ტესტი (NFR-1, NFR-2)
database/schema.sql          T-SQL სქემა
docs/                        არქიტექტურა და ტესტირების დოკუმენტაცია
```

## რეალიზებული Story-ები

| Story | სად |
|---|---|
| US-01 რეგისტრაცია, US-02 შესვლა | `AuthService`, `AccountController` |
| US-03 ოთახების სია, US-08 დამატება, US-09 რედაქტირება | `RoomService`, `RoomsController` |
| US-04 თავისუფალი დროები | `AvailabilityService`, `Rooms/Details` |
| US-05 დაჯავშნა, US-06 ჩემი ჯავშნები, US-07 გაუქმება | `BookingService`, `BookingsController`, `/api/v1/bookings` |
| US-10 შეხსენება ელფოსტით | `ReminderService` + `ReminderBackgroundService` (დეველოპმენტში წერილი ლოგში იწერება) |
| US-11 სტატისტიკა | `StatisticsService`, `StatisticsController` |
| US-12 განმეორებადი ჯავშნები (US-12.1–12.4) | Won't have (this time) — მომავლის იდეა, არ არის რეალიზებული |

---

# Product Backlog (პრაქტიკული 1)

## პროექტის აღწერა
BookSpace არის ვებპლატფორმა, რომელიც სტუდენტებს საშუალებას აძლევს უნივერსიტეტში თავისუფალი სასწავლო ოთახები მოიძიონ და წინასწარ დაჯავშნონ. სისტემა აჩვენებს ოთახების ხელმისაწვდომობას კონკრეტულ თარიღსა და დროს და ხელს უშლის ჯავშნების გადაფარვას. ადმინისტრატორი მართავს ოთახებსა და ჯავშნებს, ხოლო უნივერსიტეტის მენეჯერი აკვირდება სივრცეების გამოყენებას. პროექტის მიზანია სასწავლო სივრცეების ორგანიზებულად და ეფექტიანად განაწილება.

## Stakeholders
| როლი | ინტერესი |
|---|---|
| სტუდენტი | თავისუფალი ოთახის მოძიება და სწრაფი დაჯავშნა |
| ადმინისტრატორი | ოთახების მონაცემებისა და ჯავშნების მართვა |
| უნივერსიტეტის მენეჯერი | სივრცეების დატვირთვის შეფასება და მოთხოვნების დამტკიცება |
| უნივერსიტეტი (დამკვეთი/გადამხდელი) | პროექტის დაფინანსება და სასწავლო სივრცეების ეფექტიანი გამოყენება |

**ვეტოს უფლება:** უნივერსიტეტის უფლებამოსილ მენეჯერს აქვს მოთხოვნების და საბოლოო რელიზის დამტკიცების ან უარყოფის უფლება.

## არაფუნქციური მოთხოვნები
1. ოთახების სია 50 ერთდროული მომხმარებლის პირობებში მოთხოვნების მინიმუმ 95%-ში ჩაიტვირთოს მაქსიმუმ 2 წამში (ტესტური მონაცემები: 200 ოთახი).
2. სისტემა გაუმკლავდეს 100 ერთდროულ აქტიურ მომხმარებელს, შეცდომების წილი არ აღემატებოდეს 1%-ს 10-წუთიანი დატვირთვის ტესტის დროს.
3. ჯავშნის შექმნის მოთხოვნების 95% დასრულდეს მაქსიმუმ 3 წამში 50 ერთდროული მომხმარებლის პირობებში.

## Definition of Done
- ფუნქცია მუშაობს User Story-ის აღწერის შესაბამისად და Given/When/Then კრიტერიუმები შესრულებულია.
- კოდი ატვირთულია რეპოზიტორიაში, Pull Request გადახედილია და გაერთიანებულია მთავარ ბრენჩში.
- შესაბამისი ავტომატური ტესტები წარმატებით სრულდება, მათ შორის შეცდომის სცენარები.
- არ არის ღია კრიტიკული ან მაღალი სიმძიმის ხარვეზი ამ Story-ში.
- საჭიროების შემთხვევაში განახლებულია README ან ტექნიკური დოკუმენტაცია.
- Story-ს სტატუსი Done ენიჭება მხოლოდ ზემოთ ჩამოთვლილის შემოწმების შემდეგ.

## MoSCoW და MVP
**Must have (MVP):** US-01–US-08 = **30 SP**.
**Should have:** US-09–US-10 = 8 SP.
**Could have:** US-11 = 8 SP.
**Won't have (this time):** US-12 = 13 SP (დაშლილია US-12.1–US-12.4-ად, იხ. ქვემოთ „მომავლის იდეები“).
**მთლიანი შეფასება:** 59 SP; მიმდინარე რელიზის კანდიდატები (Won't-ის გარეშე): 46 SP.

MVP-ის დასრულებისას სტუდენტს შეუძლია რეგისტრაცია, შესვლა, ოთახების და ხელმისაწვდომი დროების ნახვა, ოთახის დაჯავშნა, საკუთარი ჯავშნების ნახვა და გაუქმება; ადმინისტრატორს შეუძლია ოთახის დამატება. ჯავშნის გადაფარვა უნდა იბლოკებოდეს სერვერზე, მათ შორის ერთდროული მოთხოვნების დროს.

## შეფასების წესი
Story Points გამოყენებულია Fibonacci-ის სკალით (1, 2, 3, 5, 8, 13). შეფასებები არის ინდივიდუალური საწყისი ვარაუდები და არა რეალური გუნდური Planning Poker-ის შედეგები. US-12 (13 SP) ზედმეტად დიდია ერთი Sprint-ისთვის, ამიტომ დაიშალა ოთხ პატარა Story-ად (2–5 SP), რომლებიც GitHub-ზე US-12-ის sub-issue-ებია.

## GitHub Projects
- დაფა: [github.com/users/Metalfacex/projects/5](https://github.com/users/Metalfacex/projects/5)
- სვეტები: `Backlog`, `Todo`, `In Progress`, `In Review`, `Done`.
- ველები: `Priority` (Must have / Should have / Could have / Won't have) და `Story Points` (Number).
- 12 Issue (US-01…US-12) შექმნილია `.github/workflows/import-bookspace-backlog.yml`-ით; თითოეულს აქვს User Story, Given/When/Then კრიტერიუმები, MoSCoW და Story Points (ასევე label-ებად: `MoSCoW: …`, `SP: …`, `MVP`).

## Backlog
| ID | სათაური | MoSCoW | SP |
|---|---|---|---:|
| US-01 | სტუდენტის რეგისტრაცია | Must have | 3 |
| US-02 | სისტემაში შესვლა | Must have | 3 |
| US-03 | ოთახების სიის ნახვა | Must have | 3 |
| US-04 | თავისუფალი დროების ნახვა | Must have | 5 |
| US-05 | ოთახის დაჯავშნა | Must have | 5 |
| US-06 | ჩემი ჯავშნების ნახვა | Must have | 3 |
| US-07 | ჯავშნის გაუქმება | Must have | 3 |
| US-08 | ოთახის დამატება | Must have | 5 |
| US-09 | ოთახის მონაცემების რედაქტირება | Should have | 3 |
| US-10 | ჯავშნის შეხსენება ელფოსტით | Should have | 5 |
| US-11 | ოთახების გამოყენების სტატისტიკა | Could have | 8 |
| US-12 | განმეორებადი ჯავშნები *(epic → US-12.1–12.4)* | Won’t have (this time) | 13 |

## მომავლის იდეები (Won't have this time)

US-12-ის დაშლა პატარა Story-ებად. ამ რელიზში არ კეთდება; თითოეულს GitHub Issue-ში აქვს Given/When/Then კრიტერიუმები.

| ID | Story | MoSCoW | SP | Issue |
|---|---|---|---:|---|
| US-12.1 | ყოველკვირეული ჯავშნების სერიის შექმნა (მაქს. 8 კვირა) | Won't have | 5 | [#13](https://github.com/Metalfacex/bookspace/issues/13) |
| US-12.2 | სერიის კონფლიქტების შემოწმება (ნაწილობრივი სერია არ იქმნება) | Won't have | 3 | [#14](https://github.com/Metalfacex/bookspace/issues/14) |
| US-12.3 | სერიის ნახვა „ჩემს ჯავშნებში“ | Won't have | 2 | [#15](https://github.com/Metalfacex/bookspace/issues/15) |
| US-12.4 | სერიის ან ერთი შემთხვევის გაუქმება | Won't have | 3 | [#16](https://github.com/Metalfacex/bookspace/issues/16) |
| | **ჯამი** | | **13** | |

_ბოლო განახლება: 2026-11-17_
