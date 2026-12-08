# ობიექტის დიაგრამა — ერთი მომენტი

**მომენტი:** 2026-11-11, 13:30. ნინოს დღეს ორი ჯავშანი აქვს ოთახ 101-ში; გიორგიმ თავისი 16:00-იანი ჯავშანი გააუქმა.

```mermaid
classDiagram
    direction LR

    class nino["nino : User"] {
        Id = 7
        Email = nino＠uni.edu.ge
        Role = Student
    }

    class giorgi["giorgi : User"] {
        Id = 8
        Email = giorgi＠uni.edu.ge
        Role = Student
    }

    class room101["room101 : Room"] {
        Id = 1
        Name = ოთახი 101
        Capacity = 6
        IsActive = true
    }

    class b17["b17 : Booking"] {
        Date = 2026-11-11
        StartHour = 10
        Status = Active
        ReminderSentAt = 09:00
    }

    class b18["b18 : Booking"] {
        Date = 2026-11-11
        StartHour = 14
        Status = Active
        ReminderSentAt = 13:00
    }

    class b19["b19 : Booking"] {
        Date = 2026-11-11
        StartHour = 16
        Status = Cancelled
        ReminderSentAt = null
    }

    room101 -- b17
    room101 -- b18
    room101 -- b19
    b17 --> nino
    b18 --> nino
    b19 --> giorgi
```

## სიმრავლეობების შემოწმება (კლასების დიაგრამასთან შესაბამისობა)

| წესი კლასების დიაგრამიდან | ამ მომენტში | ✓ |
|---|---|---|
| `Booking "0..*" --> "1" User` — ყოველ ჯავშანს ზუსტად 1 მფლობელი | b17 → nino, b18 → nino, b19 → giorgi | ✓ |
| `Room "1" o-- "0..*" Booking` — ყოველი ჯავშანი ზუსტად 1 ოთახში | სამივე → room101 | ✓ |
| ერთ ოთახში ერთ საათზე მაქსიმუმ 1 აქტიური ჯავშანი (unique index) | 10:00, 14:00 — სხვადასხვა საათი; 16:00 გაუქმებულია | ✓ |
| `DailyLimitPolicy.MaxPerDay = 3` | ნინოს დღეს 2 აქტიური ჯავშანი აქვს | ✓ |

**მდგომარეობები ამ მომენტში** ([მდგომარეობის დიაგრამა](state-booking.md)): b17 — `Completed` (10:00–11:00 გავიდა), b18 — `Reminded` (შეხსენება 13:00-ზე წავიდა), b19 — `Cancelled`.
