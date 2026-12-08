# BookSpace — არქიტექტურა (პრაქტიკული 2)

> სცენარი: **D. საკუთარი იდეა** — სასწავლო ოთახების დაჯავშნის ვებპლატფორმა უნივერსიტეტისთვის.

## 1. არქიტექტურული სტილი: მოდულური მონოლითი (Modular Monolith) Clean Architecture-ის ფენებით

სისტემა არის **ერთი deploy-ის ASP.NET Core MVC აპლიკაცია** (მონოლითი), რომლის კოდი მკაცრად გამოყოფილ მოდულებად — სამ პროექტად — არის დაყოფილი. ეს ზუსტად ის გზაა, რასაც ლექცია 4 პატარა გუნდს ურჩევს („მოდულური მონოლითი Clean Architecture-ის ფენებით“): ერთი deploy, მაგრამ მოდული საჭიროებისას მარტივად გადადის ცალკე სერვისზე.

| ფენა | პროექტი | პასუხისმგებლობა |
|---|---|---|
| Presentation | `BookSpace.Web` | MVC კონტროლერები, Razor Views, REST API, ავტორიზაცია (cookie) |
| Domain / Application | `BookSpace.Core` | ენტიტები, ბიზნეს-წესები, სერვისები, ინტერფეისები. **არცერთ ფრეიმვორკზე არ არის დამოკიდებული** |
| Infrastructure | `BookSpace.Infrastructure` | EF Core + MS SQL Server, რეპოზიტორიები, ჰეშერი, ელფოსტა, საათი |

დამოკიდებულების მიმართულება: `Web → Core ← Infrastructure` (Dependency Inversion — Core განსაზღვრავს ინტერფეისებს, Infrastructure ახორციელებს).

Clean Architecture-ის ფენებთან შესაბამისობა (**Dependency Rule** — დამოკიდებულება მხოლოდ შიგნით):

| Clean Architecture ფენა | BookSpace |
|---|---|
| Entities | `Core/Domain` (`Room`, `Booking`, `User`) + `Core/Rules` (`DailyLimitPolicy`, `BookingRules`) |
| Use Cases | `Core/Services` (`BookingService`, `AvailabilityService`, …) |
| Interface Adapters | `Web/Controllers` (MVC + API), `Infrastructure/Repositories` |
| Frameworks & Drivers | ASP.NET Core, EF Core, MS SQL Server |

`BookSpace.Core`-ს არცერთი NuGet პაკეტი და ფრეიმვორკი არ სჭირდება — ამიტომ ბიზნეს-წესები unit-ტესტებით ბაზის გარეშე მოწმდება, და SQL Server-ის სხვა ბაზით ჩანაცვლება Core-ს არ ეხება.

**არგუმენტები:**

1. **მასშტაბი და გუნდი.** 1 დეველოპერი, 1 სემესტრი, ~200 ოთახი და 100 ერთდროული მომხმარებელი (NFR-2). Microservices-ის ოპერაციული ხარჯი (ცალკე deploy, ქსელური შეცდომები, განაწილებული ტრანზაქციები) აქ არაფერს გვაძლევს. ერთი deploy ერთეული მარტივია IIS-ზე ან Azure App Service-ზე.
2. **ტესტირებადობა.** ბიზნეს-წესები (გადაფარვა, დღიური ლიმიტი, სამუშაო საათები) `Core`-შია და არ საჭიროებს ბაზას ან HTTP-ს — unit-ტესტები მილიწამებში ეშვება ფეიკ-რეპოზიტორიებით. Integration-ტესტები ცალკე ამოწმებს Infrastructure-ს რეალურ SQL Server-ზე.
3. **ევოლუციის გზა.** თუ მომავალში საჭირო გახდა (მაგ. მობილური აპი ან შეხსენებების ცალკე სერვისი), `Core` უცვლელად გადავა; REST API უკვე არსებობს, ხოლო `ReminderService` შეიძლება ცალკე Worker-ად გამოვიდეს.

## 2. კომპონენტების დიაგრამა

> დომენის UML-მოდელები (კლასების, ობიექტის, Sequence, აქტიურობის, მდგომარეობის) — [docs/diagrams](diagrams/README.md).


```mermaid
flowchart LR
    subgraph Client["კლიენტი"]
        B["ბრაუზერი<br/>Razor + Bootstrap"]
        M["მომავალი მობილური / SPA"]
    end

    subgraph Web["BookSpace.Web (ASP.NET Core MVC)"]
        MVC["MVC Controllers<br/>Account · Rooms · Bookings · Statistics"]
        API["REST API v1<br/>/api/v1/rooms · /api/v1/bookings<br/>Swagger · Rate limiting"]
        AUTH["Cookie Authentication<br/>+ Role Authorization"]
        BG["ReminderBackgroundService<br/>(ყოველ 5 წთ)"]
    end

    subgraph Core["BookSpace.Core (დომენი)"]
        SVC["Services<br/>Auth · Room · Availability · Booking · Reminder · Statistics"]
        RULES["Rules & Validation<br/>BookingRules · DailyLimitPolicy · Validators"]
        IF["Interfaces<br/>IRoomRepository · IBookingRepository · IUserRepository<br/>IClock · IPasswordHasher · IEmailSender"]
    end

    subgraph Infra["BookSpace.Infrastructure"]
        EF["BookSpaceDbContext<br/>(EF Core 8)"]
        REPO["Repositories"]
        ADP["IdentityPasswordHasher · SystemClock · LoggingEmailSender"]
    end

    DB[("MS SQL Server<br/>Users · Rooms · Bookings")]
    SMTP["SMTP / ელფოსტის სერვისი"]

    B --> MVC
    M --> API
    MVC --> AUTH
    API --> AUTH
    MVC --> SVC
    API --> SVC
    BG --> SVC
    SVC --> RULES
    SVC --> IF
    REPO -. implements .-> IF
    ADP -. implements .-> IF
    REPO --> EF --> DB
    ADP --> SMTP
```

## 3. Design Patterns

### Backend

| Pattern | სად | რატომ |
|---|---|---|
| **Repository** | `IBookingRepository` → `BookingRepository` | სერვისები არ იცნობს EF Core-ს; unit-ტესტებში იცვლება `InMemoryBookingRepository`-ით |
| **Dependency Injection / Inversion of Control** | `DependencyInjection.AddBookSpaceInfrastructure()` | ყველა დამოკიდებულება კონსტრუქტორით შემოდის — ადვილი ჩანაცვლება და ტესტირება |
| **Service Layer** | `BookingService`, `RoomService`… | ბიზნეს-ლოგიკა ერთ ადგილზეა; MVC და REST API ერთსა და იმავე სერვისს იყენებს |
| **Strategy** | `IClock`, `IEmailSender` | დრო და ელფოსტა ცვალებადი ქცევაა: პროდაქშენში `SystemClock`/SMTP, ტესტებში `FakeClock`/`FakeEmailSender` |
| **Adapter** | `IdentityPasswordHasher` | ASP.NET Identity-ის `PasswordHasher<T>`-ს ვახვევთ საკუთარ `IPasswordHasher` ინტერფეისში |
| **Result Object** | `Result<T>` + `ErrorCode` | ბიზნეს-შეცდომები exception-ების გარეშე; კონტროლერი `ErrorCode`-ს HTTP სტატუსზე ასახავს (400/403/404/409/422) |

### Frontend (Razor MVC)

| Pattern | სად | რატომ |
|---|---|---|
| **MVC** | Controllers + Views | View მხოლოდ აჩვენებს, Controller მართავს ნაკადს |
| **ViewModel** | `RoomDetailsViewModel`, `RegisterViewModel` | View იღებს ზუსტად იმ მონაცემებს, რაც სჭირდება; ვალიდაცია DataAnnotations-ით |
| **Composite / Partial View** | `_Layout`, `_Alerts`, `_RoomForm` | ერთი ფორმა გამოიყენება Create-შიც და Edit-შიც |
| **Post/Redirect/Get** | `BookingsController.Create` → `Rooms/Details` | გვერდის განახლება ჯავშანს ხელმეორედ არ აგზავნის |

## 4. REST API (6 endpoint, ვერსია v1)

**რატომ REST და არა GraphQL.** ლექციის წესით: მარტივი CRUD და საჯარო API → REST; ბევრი სხვადასხვა ეკრანი დაკავშირებული მონაცემით → GraphQL. BookSpace-ის მონაცემები მარტივია (ოთახი, სლოტი, ჯავშანი), ეკრანები ცოტაა და თითოეულს ერთი-ორი რესურსი სჭირდება, ამიტომ over-/under-fetching პრობლემა არ გვაქვს. REST-ს ემატება უფასო HTTP ქეშირება და მარტივი სწავლა; GraphQL-ის სქემა და ერთი endpoint აქ მხოლოდ სირთულეს დაამატებდა.

**REST best practices, რომლებიც დაცულია:**

- **ვერსიონირება** — ყველა მისამართი `/api/v1/...`; ახალი, შეუთავსებელი ვერსია იქნება `/api/v2`, ძველი კლიენტები არ გატყდება.
- **არსებითი სახელი მრავლობითში**, ზმნის გარეშე (`/rooms`, `/bookings`); მოქმედებას HTTP მეთოდი განსაზღვრავს.
- **იერარქია კავშირისთვის** — `/rooms/{id}/availability`.
- **სწორი სტატუს-კოდები** (`201` + `Location`, `204`, `400`, `401`, `403`, `404`, `409`, `422`, `429`) და **ერთგვაროვანი შეცდომის ფორმატი** `{ "error", "message" }`.
- **დოკუმენტაცია OpenAPI (Swagger)** სტანდარტით — გაშვებულ აპლიკაციაში `/swagger` (ინტერაქტიული) და `/swagger/v1/swagger.json`.
- **Rate limiting** — ერთ მომხმარებელს (ან IP-ს) წუთში 60 მოთხოვნა (`BookSpace:RateLimit`), შემდეგ `429 Too Many Requests`.
- **უსაფრთხოება** — HTTPS redirect + HSTS, ავთენტიფიკაცია cookie-ით (HttpOnly, SameSite=Strict), არაავტორიზებულზე `401` (არა redirect).

| # | მეთოდი და მისამართი | აღწერა | პასუხები | Story |
|---|---|---|---|---|
| 1 | `GET /api/v1/rooms` | აქტიური ოთახების სია | `200` | US-03 |
| 2 | `GET /api/v1/rooms/{id}/availability?date=2026-11-11` | დღის სლოტები (`Free`/`Booked`/`Past`) | `200`, `404` | US-04 |
| 3 | `POST /api/v1/bookings` | ჯავშნის შექმნა | `201` + `Location`, `400`, `401`, `404`, `409` (დაკავებულია), `422` (დღიური ლიმიტი) | US-05 |
| 4 | `GET /api/v1/bookings/{id}` | ჩემი ერთი ჯავშანი | `200`, `401`, `404` | US-06 |
| 5 | `GET /api/v1/bookings/me` | ჩემი მომავალი ჯავშნები და ისტორია | `200`, `401` | US-06 |
| 6 | `DELETE /api/v1/bookings/{id}` | ჯავშნის გაუქმება | `204`, `401`, `403` (სხვისია), `404`, `409` | US-07 |

ყველა endpoint-ზე შეიძლება `429` (rate limit).

მაგალითი:

```http
POST /api/v1/bookings
Content-Type: application/json

{ "roomId": 1, "date": "2026-11-11", "startHour": 14 }
```

```json
HTTP/1.1 201 Created
Location: /api/v1/bookings/17

{ "id": 17, "roomId": 1, "roomName": "ოთახი 101", "date": "2026-11-11", "startHour": 14, "status": "Active" }
```

შეცდომის ფორმატი: `{ "error": "Conflict", "message": "ეს დრო უკვე დაკავებულია." }`

## 5. მონაცემთა ბაზა: SQL (MS SQL Server)

**რატომ SQL და არა NoSQL:**

- მონაცემები მკაცრად რელაციურია (User 1—N Booking N—1 Room) და საჭიროა foreign key-ები.
- მთავარი ბიზნეს-წესი — **ერთ სლოტზე ერთი ჯავშანი** — ბაზის დონეზე მოგვარებულია **filtered unique index**-ით. NoSQL-ში იგივე გარანტია ბევრად რთული იქნებოდა.
- სტატისტიკა (US-11) არის `GROUP BY` აგრეგაცია, რაც SQL-ის ბუნებრივი ძალაა.
- .NET + EF Core + SQL Server უნივერსიტეტის ინფრასტრუქტურაში (Windows / Azure) სტანდარტული წყვილია.

```mermaid
erDiagram
    USERS ||--o{ BOOKINGS : "აკეთებს"
    ROOMS ||--o{ BOOKINGS : "ჯავშნის"

    USERS {
        int Id PK
        nvarchar Email UK "254, unique"
        nvarchar PasswordHash "PBKDF2"
        int Role "0 Student, 1 Admin, 2 Manager"
        datetime2 CreatedAt
    }
    ROOMS {
        int Id PK
        nvarchar Name "100"
        nvarchar Location "200"
        int Capacity "CHECK 1..100"
        bit IsActive
    }
    BOOKINGS {
        int Id PK
        int RoomId FK
        int UserId FK
        date Date
        int StartHour "8..21"
        int Status "0 Active, 1 Cancelled"
        datetime2 CreatedAt
        datetime2 ReminderSentAt "nullable"
    }
```

ინდექსები:

- `UX_Bookings_ActiveSlot` — `UNIQUE (RoomId, Date, StartHour) WHERE Status = 0` — გადაფარვის დაცვა, მათ შორის ერთდროული მოთხოვნებისას. გაუქმებული ჯავშანი სლოტს ათავისუფლებს.
- `IX_Users_Email` — unique, ერთ ელფოსტაზე ერთი ანგარიში.
- `IX_Bookings_UserId_Date` — "ჩემი ჯავშნები" და დღიური ლიმიტის შემოწმება.

სრული T-SQL: [`database/schema.sql`](../database/schema.sql).

## 6. ტექნოლოგიური სტეკი

| ფენა | ტექნოლოგია |
|---|---|
| ენა / runtime | C# 12, .NET 8 (LTS) |
| ვები | ASP.NET Core MVC 8, Razor Views, საკუთარი CSS (Noto Serif/Sans Georgian) |
| API | ASP.NET Core Web API კონტროლერები (JSON), `/api/v1`, OpenAPI/Swagger (Swashbuckle), ჩაშენებული Rate Limiter |
| ავტორიზაცია | Cookie Authentication, როლები Student / Admin / Manager, PBKDF2 პაროლის ჰეში |
| ბაზა | MS SQL Server 2022 (დეველოპმენტში LocalDB ან Docker), EF Core 8 |
| ფონური ამოცანები | `BackgroundService` + `PeriodicTimer` |
| ტესტები | xUnit (unit, integration), `WebApplicationFactory` (API), Playwright (E2E), k6 (დატვირთვა), coverlet + ReportGenerator |
| CI | GitHub Actions: lint (`dotnet format`), ტესტები SQL Server კონტეინერზე, E2E + დატვირთვის ტესტი გაშვებულ აპლიკაციაზე |
| ამოცანების მართვა | GitHub Issues + GitHub Projects |

## 7. რისკები და შემცირება

| # | რისკი | გავლენა | შემცირება |
|---|---|---|---|
| 1 | **ერთდროული დაჯავშნა (race condition)** — ორი სტუდენტი ერთსა და იმავე წამს აჭერს „დაჯავშნას“ | ორმაგი ჯავშანი, კონფლიქტი ოთახში | სერვისის შემოწმების გარდა, filtered unique index ბაზაში; `TryAddAsync` იჭერს 2601/2627 შეცდომას და აბრუნებს `409 Conflict`. დაფარულია integration-ტესტით `ConcurrentRequests_ForSameSlot_CreateAtMostOneBooking` |
| 2 | **დროის სარტყელი** — სერვერი UTC-ში, უნივერსიტეტი UTC+4 | „წარსული“ სლოტის დაჯავშნა ან სწორი სლოტის დაბლოკვა | `IClock` აბრუნებს დროს `Asia/Tbilisi` სარტყელში (`BookSpace:TimeZone`); ბიზნეს-ლოგიკა არასდროს იძახებს `DateTime.Now`-ს პირდაპირ |
| 3 | **სქემის ცვლილება** — `EnsureCreated` არ აკეთებს მიგრაციას | ახალი სვეტი არსებულ ბაზაში არ დაემატება | MVP-ში მისაღებია; პროდაქშენამდე გადასვლა EF Core Migrations-ზე (`dotnet ef migrations add Initial`) |
| 4 | **ელფოსტის მიწოდება (US-10)** — SMTP მიუწვდომელია | შეხსენება არ მივა | `ReminderSentAt` იწერება მხოლოდ წარმატებული გაგზავნის შემდეგ, ასე რომ შემდეგ ციკლში თავიდან სცდის; შეცდომა ილოგება და სერვისი არ ჩერდება |
| 5 | **API-ს ბოროტად გამოყენება** — ბოტი ან შეცდომით დაწერილი კლიენტი ასობით მოთხოვნას აგზავნის | სერვერის გადატვირთვა, სხვა სტუდენტებისთვის შენელება | Rate limiting (60 მოთხოვნა/წთ მომხმარებელზე, შემდეგ `429`); დაფარულია API-ტესტით `FourthRequestInWindow_Returns429` |

## 8. კლიენტ-სერვერის სქემა (ლექცია 6, სავარჯიშო A)

სქემა აჩვენებს BookSpace-ს **პროდაქშენში**, ორ ინსტანციაზე. ისარზე წერია პროტოკოლი და კომუნიკაციის ტიპი: **sync** (კლიენტი პასუხს ელოდება) ან **async** (გამგზავნი არ ელოდება, შედეგი მოგვიანებით მოდის).

```mermaid
flowchart LR
    subgraph Clients["კლიენტები"]
        BR["ბრაუზერი<br/>Razor გვერდები (SSR)"]
        MOB["მობილური / სხვა კლიენტი<br/>REST API v1"]
    end

    LB["Load Balancer<br/>(Azure App Service front end / Nginx)<br/>TLS termination · health check"]

    subgraph App["BookSpace.Web × 2 ინსტანცია (stateless)"]
        A1["ინსტანცია 1<br/>MVC + API /api/v1"]
        A2["ინსტანცია 2<br/>MVC + API /api/v1"]
        BG["ReminderBackgroundService<br/>(მხოლოდ 1 ინსტანციაზე)"]
    end

    CACHE[("Cache<br/>IMemoryCache → Redis<br/>ოთახების სია")]
    DB[("MS SQL Server<br/>Users · Rooms · Bookings")]
    SMTP["გარე სერვისი:<br/>SMTP (ელფოსტა)"]

    BR -->|"HTTPS (HTTP/1.1, HTML) · sync"| LB
    MOB -->|"HTTPS (JSON) · sync"| LB
    LB -->|"HTTP · sync · round-robin"| A1
    LB -->|"HTTP · sync · round-robin"| A2
    A1 -->|"TDS/TCP 1433 · sync · timeout 15 წმ, 3 retry"| DB
    A2 -->|"TDS/TCP 1433 · sync · timeout 15 წმ, 3 retry"| DB
    A1 -.->|"RESP/TCP 6379 · sync (cache-aside)"| CACHE
    A2 -.->|"RESP/TCP 6379 · sync (cache-aside)"| CACHE
    BG -->|"TDS · sync (ყოველ 5 წთ)"| DB
    BG -->|"SMTP/TLS 587 · async ჯავშნის მიმართ"| SMTP
```

| ისარი | პროტოკოლი | sync / async | რატომ |
|---|---|---|---|
| ბრაუზერი → Load Balancer | HTTPS (HTML ფორმები, cookie) | **sync** | სტუდენტი ელოდება გვერდს — „დაჯავშნა“ უნდა დაადასტუროს მაშინვე |
| მობილური → Load Balancer | HTTPS + JSON (`/api/v1`) | **sync** | REST: მოთხოვნა → პასუხი (`201`, `409`…) |
| Load Balancer → ინსტანციები | HTTP (შიდა ქსელი) | **sync** | round-robin; health check `GET /` ჩავარდნილ ინსტანციას აშორებს |
| ინსტანცია → MS SQL Server | TDS (SQL Server-ის პროტოკოლი), TCP 1433 | **sync** | ჯავშნის შენახვა ტრანზაქციულია — პასუხი ბაზის დადასტურების შემდეგ |
| ინსტანცია → Cache | RESP (Redis), TCP 6379 | **sync**, cache-aside | ოთახების სია იშვიათად იცვლება; ჯერ ქეში, მერე ბაზა |
| ReminderService → SMTP | SMTP + TLS, 587 | **async** ჯავშნის მიმართ | წერილი იგზავნება ფონურად; SMTP-ის გათიშვა დაჯავშნას არ აჩერებს |

**ამჟამად რეალიზებული vs. დაგეგმილი:**

| კომპონენტი | ახლა (MVP) | მასშტაბირებისას |
|---|---|---|
| Load Balancer | 1 ინსტანცია, LB არ არის საჭირო | Azure App Service scale-out (2+) ან Nginx |
| სესია | cookie-ში (stateless სერვერი) | იგივე + **საერთო Data Protection keys** (ბაზაში ან Blob-ში), რომ ერთ ინსტანციაზე შექმნილი cookie მეორემაც წაიკითხოს |
| Cache | არ არის (200 ოთახი, p95 = 10 ms — არ გვჭირდება) | `IMemoryCache` → 2+ ინსტანციაზე Redis (`IDistributedCache`), TTL 5 წთ, ოთახის შეცვლისას წაშლა |
| ფონური სერვისი | იმავე პროცესში (`BackgroundService`) | მხოლოდ ერთ ინსტანციაზე (`BookSpace:Reminders:Enabled=false` დანარჩენებზე) ან ცალკე Worker |
| Rate limiting | ინსტანციის მეხსიერებაში | Redis-ზე ან LB-ზე, რომ ლიმიტი ყველა ინსტანციაზე ერთი იყოს |

## 9. განაწილებული რისკები (ლექცია 6, სავარჯიშო B)

### CAP — რას ვირჩევთ

ქსელის გაყოფისას (Partition) სისტემა ირჩევს ან **C**-ს (Consistency — ყველა ერთსა და იმავე მონაცემს ხედავს, ან შეცდომას იღებს) ან **A**-ს (Availability — ყოველთვის პასუხობს, შეიძლება მოძველებულით).

| ოპერაცია | არჩევანი | რატომ |
|---|---|---|
| **ჯავშნის შექმნა** (`POST /api/v1/bookings`, „დაჯავშნა“ ღილაკი) | **CP** | ორმაგი ჯავშანი (ორი ჯგუფი ერთ ოთახში) უარესია, ვიდრე „სცადეთ მოგვიანებით“. ბაზა მიუწვდომელია → უარი, არა „შენახულია“ |
| **შეხსენების გაგზავნა** (US-10) | **AP** | ჯობს წერილი რამდენიმე წუთით დააგვიანდეს (ან იშვიათად ორჯერ მოვიდეს), ვიდრე საერთოდ არ მოვიდეს |
| ოთახების სიის ნახვა | **AP** | 5 წუთით მოძველებული სია (ქეშიდან) მისაღებია; რეალური შემოწმება დაჯავშნისას ხდება (CP) |

### კრიტიკული ოპერაცია 1: ჯავშნის შექმნა

**რა მოხდება გათიშვისას:**

| სცენარი | შედეგი |
|---|---|
| ბაზა მიუწვდომელია 1–2 წამით (ქსელის „blip“) | EF Core თავად იმეორებს (retry) — მომხმარებელი ვერაფერს ამჩნევს |
| ბაზა მიუწვდომელია ხანგრძლივად | 3 მცდელობის შემდეგ შეცდომის გვერდი; **არაფერი ინახება** (CP), სტუდენტი მოგვიანებით ცდის |
| ბაზამ ჩაწერა, მაგრამ პასუხი გზაში დაიკარგა (timeout) | კლიენტი იმეორებს → **idempotency**: ბრუნდება იგივე ჯავშანი, მეორე არ იქმნება |
| ორი სტუდენტი ერთსა და იმავე წამს | ბაზის filtered unique index — ერთი იღებს `201`-ს, მეორე `409 Conflict`-ს |
| ერთი ინსტანცია ჩავარდა | Load Balancer health check-ით აშორებს; cookie stateless-ია, სტუდენტი მეორე ინსტანციაზე გრძელდება |

**Timeout / Retry / Idempotency — რა არის კოდში:**

| მექანიზმი | სად | მნიშვნელობა |
|---|---|---|
| **Timeout** | `DependencyInjection.cs` → `sql.CommandTimeout(15)` | SQL ბრძანება 15 წამზე მეტს არ ელოდება — გაჭედილი გვერდის ნაცვლად შეცდომა |
| **Retry** | `DependencyInjection.cs` → `sql.EnableRetryOnFailure(3, 5 წმ)` | მხოლოდ **დროებით** (transient) შეცდომებზე (deadlock, კავშირის გაწყვეტა, Azure throttling), exponential backoff-ით. ბიზნეს-შეცდომას (`409`) არ იმეორებს |
| **Idempotency** | `BookingService.SameRequestOrConflict` | გასაღები = (ოთახი, თარიღი, საათი, სტუდენტი). იგივე სტუდენტის განმეორებითი მოთხოვნა აბრუნებს **არსებულ** ჯავშანს (იგივე `id`) |
| **ბოლო დაცვა** | filtered unique index `UX_Bookings_ActiveSlot` (`RoomId, Date, StartHour`, `WHERE Status = Active`) | ორი პარალელური INSERT-დან მხოლოდ ერთი გადის — retry-ც კი ვერ შექმნის დუბლიკატს |

ტესტები: `BookingServiceTests.Book_SameStudentRepeatsSameRequest_IsIdempotent` (unit), `BookingsApiTests.CreateBooking_RepeatedSameRequest_IsIdempotent` (API), `BookingPersistenceTests.ConcurrentRequests_ForSameSlot_CreateAtMostOneBooking` (რეალური SQL Server).

> Retry-ს და idempotency-ს ერთად სჭირდება ერთმანეთი: retry idempotency-ის გარეშე ქმნის დუბლიკატებს, idempotency retry-ის გარეშე — უბრალოდ შეცდომას აბრუნებს.

### დანარჩენი პრობლემები და გადაწყვეტები (ლექცია 6)

| პრობლემა | გადაწყვეტა | BookSpace-ში |
|---|---|---|
| ჯაჭვური ჩავარდნა | **Circuit Breaker** | ერთი ბაზა და ერთი გარე სერვისი (SMTP) — ჯერ არ გვჭირდება. რეალური SMTP-ის დამატებისას: Polly / `Microsoft.Extensions.Http.Resilience` (5 შეცდომის შემდეგ 30 წამით შეწყვეტა) |
| ნაწილობრივი ჩავარდნა | **Graceful degradation** | SMTP გაითიშა → საიტი და დაჯავშნა მუშაობს, მხოლოდ შეხსენება აგვიანებს |
| სინქრონული ჯაჭვი | **ასინქრონული რიგი** | შეხსენებების „რიგი“ ბაზაა: `ReminderSentAt IS NULL` ჩანაწერებს ფონური სერვისი ამუშავებს (outbox-ის მსგავსი). მასშტაბირებისას — Azure Service Bus / RabbitMQ |
| საათები განსხვავდება | ერთი დროის წყარო | `IClock` (`Asia/Tbilisi`), ბიზნეს-ლოგიკა `DateTime.Now`-ს არ იძახებს; ჯავშნის ID-ს ბაზა ანიჭებს (IDENTITY) |

**8 მცდარი დაშვება** (Deutsch / Gosling) და რას ვაკეთებთ: „ქსელი საიმედოა“ → retry + idempotency; „დაყოვნება ნულია“ → timeout 15 წმ, ერთ გვერდზე მინიმალური მოთხოვნები; „ქსელი უსაფრთხოა“ → HTTPS + HSTS, cookie `HttpOnly`/`SameSite=Strict`, ბაზასთან `Encrypt`; „ტოპოლოგია არ იცვლება“ → connection string კონფიგურაციაშია, არა კოდში.

### კრიტიკული ოპერაცია 2: შეხსენების გაგზავნა (US-10)

**რა მოხდება გათიშვისას:**

| სცენარი | შედეგი |
|---|---|
| SMTP მიუწვდომელია | `ReminderSentAt` **არ** იწერება → 5 წუთში შემდეგი ციკლი თავიდან ცდის. დაჯავშნა და საიტი მუშაობს (async) |
| ბაზა მიუწვდომელია | ციკლი ლოგავს შეცდომას და აგრძელებს; შემდეგ ციკლში ცდის |
| წერილი გაიგზავნა, მაგრამ `ReminderSentAt`-ის ჩაწერამდე პროცესი გაითიშა | შემდეგ ციკლში წერილი **მეორედ** მიდის — at-least-once მიწოდება (AP-ის ფასი) |
| 2 ინსტანცია, ორივეზე ჩართული სერვისი | ორივე გაგზავნის → ამიტომ სერვისი მხოლოდ ერთ ინსტანციაზეა ჩართული (`BookSpace:Reminders:Enabled`) |

| მექანიზმი | მნიშვნელობა |
|---|---|
| **Timeout** | ციკლი `CancellationToken`-ით ჩერდება აპლიკაციის გაჩერებისას; რეალური SMTP კლიენტისთვის (MVP-ში `LoggingEmailSender`) — დაგეგმილი timeout 10 წმ, რომ ერთმა გაჭედილმა წერილმა მთელი ციკლი არ შეაჩეროს |
| **Retry** | ყოველ 5 წუთში (`PeriodicTimer`) — გაუგზავნელი შეხსენებები ავტომატურად მეორდება, სანამ ჯავშნის დრო არ დადგება |
| **Idempotency** | `ReminderSentAt` ველი: გაგზავნილი შეხსენება აღარ მეორდება. გაუმჯობესება — ატომური „დაკავება“: `UPDATE … SET ReminderSentAt = now WHERE Id = @id AND ReminderSentAt IS NULL` გაგზავნამდე, რომ ორმა ინსტანციამ ერთი და იგივე ვერ აიღოს |

## 10. .NET ტექნოლოგიების არჩევანი (ლექცია 6, სავარჯიშო C)

შეფასება ხუთი კრიტერიუმით, 1–5 ქულა (5 = საუკეთესო BookSpace-ისთვის):

1. **დეველოპმენტის სიჩქარე** — რამდენად სწრაფად იწერება ფორმები, ვალიდაცია, CRUD
2. **წარმადობა** — სიჩქარე NFR-1/NFR-2-ის ფარგლებში (100 მომხმარებელი, p95 ≤ 2 წმ)
3. **ტესტირებადობა** — რამდენად მარტივად იწერება unit / integration / API ტესტები
4. **სწავლის მრუდი / გუნდის გამოცდილება** — 1 დეველოპერი, 1 სემესტრი
5. **პროექტთან შესაბამისობა** — SSR გვერდები + REST API, მარტივი მონაცემები

### Minimal API თუ MVC (Controllers)

| კრიტერიუმი | Minimal API | **MVC (Controllers)** |
|---|:-:|:-:|
| დეველოპმენტის სიჩქარე | 4 | **5** — Razor Views, Model Binding, `[ValidateAntiForgeryToken]`, ViewModel-ის ვალიდაცია ერთ ადგილზე |
| წარმადობა | **5** — ოდნავ ნაკლები overhead | 4 — სხვაობა მილიწამებია, NFR-ისთვის უმნიშვნელო (p95 = 10 ms) |
| ტესტირებადობა | 4 | **5** — `WebApplicationFactory` ორივეს ერთნაირად ტესტავს; კონტროლერი ცალკეც ტესტდება |
| სწავლის მრუდი | 5 | **5** — კურსის მასალა და ASP.NET-ის სტანდარტი |
| შესაბამისობა | 2 — HTML გვერდებს ვერ აგენერირებს | **5** — ერთი ფრეიმვორკი Razor გვერდებისთვისაც და `/api/v1`-ისთვისაც |
| **ჯამი** | 20 | **24** |

**არჩევანი: MVC.** BookSpace-ის უმეტესობა HTML გვერდებია; API კონტროლერები (`[ApiController]`) იმავე ფილტრებს, ავტორიზაციას და Swagger-ის ატრიბუტებს იყენებს. Minimal API გამართლებული იქნებოდა მხოლოდ API-ზე ორიენტირებული მიკროსერვისისთვის.

### EF Core თუ Dapper

| კრიტერიუმი | **EF Core 8** | Dapper |
|---|:-:|:-:|
| დეველოპმენტის სიჩქარე | **5** — LINQ, ავტომატური სქემა (`EnsureCreated`), change tracking | 3 — ყველა SQL ხელით |
| წარმადობა | 4 — ჩვენს მოცულობაზე საკმარისი; `AsNoTracking` წაკითხვისას | **5** — თითქმის „სუფთა“ ADO.NET |
| ტესტირებადობა | **5** — provider-ის შეცვლა: SQL Server (CI) ↔ SQLite (ლოკალურად), ერთი კოდი | 3 — SQL dialect-ზე დამოკიდებული |
| სწავლის მრუდი | 4 | 4 |
| შესაბამისობა | **5** — unique index, retry (`EnableRetryOnFailure`), timeout კონფიგურაციით | 3 — retry/timeout ხელით (Polly) |
| **ჯამი** | **23** | 18 |

**არჩევანი: EF Core.** Dapper ღირს მძიმე, ბევრი JOIN-იანი ანგარიშებისთვის — მომავალში შეიძლება სტატისტიკის (`StatisticsService`) ერთი მოთხოვნა Dapper-ით გადაიწეროს, `IBookingRepository` ინტერფეისი ამას საშუალებას იძლევა (Repository pattern).

### Blazor (რომელი რეჟიმი) თუ JS Frontend თუ Razor MVC

| კრიტერიუმი | **Razor MVC (SSR)** | Blazor Static SSR | Blazor Interactive Server | Blazor WebAssembly | React/Vue (JS SPA) |
|---|:-:|:-:|:-:|:-:|:-:|
| დეველოპმენტის სიჩქარე | **5** | 4 | 4 | 3 | 2 — ორი პროექტი, ორი ენა |
| წარმადობა | **5** — მზა HTML, JS არ იტვირთება | 5 | 3 — SignalR კავშირი თითო მომხმარებელზე | 3 — პირველი ჩატვირთვა ~2–5 MB | 4 |
| ტესტირებადობა | **5** — HTTP + Playwright | 4 | 3 — bUnit / circuit | 4 | 4 |
| სწავლის მრუდი | **5** | 4 | 4 | 3 | 2 |
| შესაბამისობა | **5** — ფორმები, PRG, antiforgery; ინტერაქტივი თითქმის არ გვჭირდება | 4 | 3 — LB-ზე sticky sessions სჭირდება | 2 | 2 |
| **ჯამი** | **25** | 21 | 17 | 15 | 14 |

**არჩევანი: Razor MVC, სერვერზე რენდერინგი (SSR), JavaScript-ის გარეშე.** თუ მომავალში ინტერაქტიული განრიგი (drag & drop) დაგვჭირდება, საუკეთესო გზაა **Blazor Static SSR + Interactive Server მხოლოდ იმ ერთ კომპონენტზე** — დანარჩენი გვერდები უცვლელად SSR რჩება.

### რენდერინგი გვერდების მიხედვით

| გვერდი | მისამართი | რენდერინგი | რატომ |
|---|---|---|---|
| მთავარი | `/` | SSR | სტატიკური შინაარსი, სწრაფი პირველი ჩატვირთვა |
| ოთახების სია + ფილტრი | `/Rooms` | SSR, ფილტრი `GET` ფორმით (`?q=&size=`) | ბმული გაზიარებადია, მუშაობს JS-ის გარეშე; ქეშირებადია |
| ოთახის განრიგი, დაჯავშნა | `/Rooms/Details/{id}?date=` | SSR + `POST` ფორმა → **Post/Redirect/Get** | თავისუფალი სლოტები ყოველთვის ახალია (CP) |
| შესვლა / რეგისტრაცია | `/Account/Login`, `/Account/Register` | SSR, antiforgery token | უსაფრთხოება: CSRF დაცვა, პაროლი JS-ში არ მუშავდება |
| ჩემი ჯავშნები | `/Bookings/My` | SSR (ავტორიზებული) | პირადი მონაცემები — არ იქეშება |
| ოთახის დამატება/რედაქტირება | `/Rooms/Create`, `/Rooms/Edit/{id}` | SSR, Admin როლი | მარტივი CRUD ფორმა |
| სტატისტიკა | `/Statistics` | SSR (ცხრილები + CSS ზოლები) | Manager როლი, ანგარიში — ინტერაქტივი არ სჭირდება |
| API დოკუმენტაცია | `/swagger` | **Client-side** (Swagger UI, JS) | ერთადერთი JS გვერდი — მზა ინსტრუმენტი დეველოპერებისთვის |
| REST API | `/api/v1/*` | JSON (რენდერინგი კლიენტზე) | მობილური / სხვა კლიენტებისთვის |

## 11. კონფიგურაცია, საიდუმლოებები და დამოკიდებულებები

| თემა | როგორ არის გაკეთებული |
|---|---|
| **.csproj** | 7 პროექტი (`src/` 3, `tests/` 4), ყველა `net8.0`, `Nullable` ჩართული; საერთო პარამეტრები — `Directory.Build.props` |
| **packages.lock.json** | `RestorePackagesWithLockFile=true` (`Directory.Build.props`): ყველა პაკეტის, მათ შორის ტრანზიტიულის, ზუსტი ვერსია და hash. CI-ში restore **locked mode**-შია — შეუსაბამო lock ფაილი build-ს აჩერებს. Lock ფაილებს `.github/workflows/lockfiles.yml` ქმნის/ანახლებს |
| **appsettings-ის შაბლონი** | `appsettings.json` — მხოლოდ არასაიდუმლო პარამეტრები (connection string ცარიელია). `appsettings.Example.json` — შაბლონი, რა უნდა შეივსოს. `appsettings.Development.json` — LocalDB (Windows ავთენტიფიკაცია, პაროლის გარეშე) |
| **საიდუმლოებები** | ლოკალურად — `dotnet user-secrets` (`UserSecretsId` `BookSpace.Web.csproj`-ში, ინახება პროფილში, არა რეპოზიტორიაში); სერვერზე — გარემოს ცვლადები (`ConnectionStrings__DefaultConnection`); Docker-ისთვის — `.env` (შაბლონი `.env.example`). ცარიელი connection string-ით აპლიკაცია მაშინვე ჩერდება გასაგები შეტყობინებით (fail fast) |
| **.gitignore** | `dotnet new gitignore` (სტანდარტული .NET შაბლონი: `bin/`, `obj/`, `.vs/`, `*.user`, `.env`…) + პროექტის წესები (`appsettings.Local.json`, `*.db`, `TestResults/`) |
| **Dependabot** | `.github/dependabot.yml`: NuGet — ყოველ ორშაბათს, Microsoft-ის პაკეტები ერთ PR-ში (`groups`), major ვერსია (.NET 9/10) — ხელით; GitHub Actions — თვეში ერთხელ. ყოველ PR-ზე CI ეშვება |

## 12. Twelve-Factor App, სუფთა კოდი და მიწოდების ჯაჭვის უსაფრთხოება (ლექცია 6)

### The Twelve-Factor App — ექვსი ფაქტორი

| ფაქტორი | წესი | BookSpace |
|---|---|---|
| I. Codebase | ერთი აპლიკაცია — ერთი რეპოზიტორია | ერთი `BookSpace.sln`, ერთი GitHub რეპოზიტორია; deploy-ები განსხვავდება მხოლოდ კონფიგურაციით |
| II. Dependencies | დამოკიდებულებები ცხადად | `PackageReference` `.csproj`-ში + `packages.lock.json` (ზუსტი ვერსიები და hash) |
| III. Config | კონფიგურაცია გარემოში, არა კოდში | `IConfiguration`: `appsettings.json` (არასაიდუმლო) → user-secrets → გარემოს ცვლადები (`ConnectionStrings__DefaultConnection`) |
| VI. Processes | stateless პროცესი | სესია cookie-შია, მონაცემები — SQL Server-ში; ნებისმიერ ინსტანციას შეუძლია მოთხოვნის დამუშავება (§8) |
| X. Dev/prod parity | dev ≈ production | ლოკალურად (`docker-compose.yml`) და CI-ში ერთი და იგივე SQL Server 2022 იმიჯი |
| XI. Logs | ლოგი — ნაკადი stdout-ში | `ILogger` → Console; ფაილში ჩაწერა აპლიკაციამ არ იცის |

### სუფთა კოდი — ხუთი პრინციპი

| პრინციპი | BookSpace-ში |
|---|---|
| გასაგები სახელები | `DailyLimitPolicy.CanBook`, `BookingLifecycle.StateOf`; C#-ის კონვენცია `.editorconfig`-ით მოწმდება CI-ში (PascalCase, `_camelCase` ველები, `I` ინტერფეისზე) |
| მცირე მეთოდები | ერთი მეთოდი — ერთი საქმე: `SameRequestOrConflict` გამოყოფილია `BookAsync`-იდან |
| DRY | წესები ერთ ადგილზეა (`BookingRules`, `DailyLimitPolicy`); MVC და API ერთსა და იმავე `BookingService`-ს იყენებს |
| KISS | მოდულური მონოლითი, `EnsureCreated`, ქეში არ არის, სანამ არ დაგვჭირდება |
| YAGNI | მიკროსერვისები, Redis, რიგი — მხოლოდ დიაგრამაზე „მასშტაბირებისას“ (§8), კოდში არა |

### მიწოდების ჯაჭვის (supply chain) უსაფრთხოება

| საფრთხე / ინსტრუმენტი | BookSpace |
|---|---|
| **SemVer** | `Version="8.0.x"` NuGet-ში ნიშნავს „მინიმუმ ეს ვერსია“, ყენდება უმცირესი შესაფერისი; .NET 8-ის MAJOR განახლება (9, 10) Dependabot-ში გამორთულია — ხელით, ცალკე PR-ით |
| **Lock-ფაილი** | `packages.lock.json` Git-ში; CI-ში restore locked mode-შია (`Directory.Build.props`) |
| **მოწყვლადობების სკანერი** | `NuGetAudit` (`Directory.Build.props`, ტრანზიტიულებიც) — restore-ისას გაფრთხილება; CI-ში ცალკე ნაბიჯი `dotnet list package --vulnerable --include-transitive` (შედეგი — Job Summary-ში) |
| **ავტო-განახლება** | Dependabot (nuget + github-actions) → PR → CI (`dotnet test`) → merge მხოლოდ მწვანეზე |
| **Typosquatting** | პაკეტების სია მცირეა და მხოლოდ ცნობილი გამომცემლებისაა (Microsoft, xUnit, Swashbuckle, Playwright); ახალი პაკეტი — მხოლოდ PR-ით და Review-ით |
| **SBOM** | თემა 12-ში: `dotnet CycloneDX BookSpace.sln` |

