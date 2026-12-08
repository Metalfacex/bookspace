# მდგომარეობის დიაგრამა — ჯავშნის სასიცოცხლო ციკლი

5 მდგომარეობა, 6 დაშვებული გადასვლა, დაცვები (guard) კვადრატულ ფრჩხილებში. კოდში: [`src/BookSpace.Core/Domain/BookingLifecycle.cs`](../../src/BookSpace.Core/Domain/BookingLifecycle.cs), ტესტები: [`BookingLifecycleTests`](../../tests/BookSpace.UnitTests/Domain/BookingLifecycleTests.cs).

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Active : BookAsync() [სლოტი თავისუფალია ∧ დღეს < 3]
    Active --> Reminded : SendReminder [startsAt − now ≤ 60 წთ]
    Active --> Cancelled : Cancel [მფლობელი ∧ now < startsAt]
    Reminded --> Cancelled : Cancel [მფლობელი ∧ now < startsAt]
    Active --> InProgress : Start [now ≥ startsAt]
    Reminded --> InProgress : Start [now ≥ startsAt]
    InProgress --> Completed : Finish [now ≥ endsAt]
    Completed --> [*]
    Cancelled --> [*]

    Active : Active — დაჯავშნილია
    Reminded : Reminded — შეხსენება გაიგზავნა
    InProgress : InProgress — მიმდინარეობს
    Completed : Completed — დასრულდა
    Cancelled : Cancelled — გაუქმდა, სლოტი თავისუფალია
```

## კოდი: enum + გადასვლების ცხრილი

```csharp
[(Active,     SendReminder)] = Reminded,
[(Active,     Cancel)]       = Cancelled,
[(Active,     Start)]        = InProgress,
[(Reminded,   Cancel)]       = Cancelled,
[(Reminded,   Start)]        = InProgress,
[(InProgress, Finish)]       = Completed,
```

ცხრილში არარსებული ყველა გადასვლა აკრძალულია: `BookingLifecycle.Apply` აგდებს `InvalidOperationException`-ს, `CanApply` აბრუნებს `false`-ს.

| აკრძალული გადასვლა | რატომ | სად ჩანს |
|---|---|---|
| `Cancelled → Cancel` | უკვე გაუქმებულია | `CancelAsync` → `409 Conflict` |
| `InProgress → Cancel`, `Completed → Cancel` | დაწყებულის/წარსულის გაუქმება არ შეიძლება | `CancelAsync` → `400`, TS-11 |
| `Reminded → SendReminder` | შეხსენება ორჯერ არ იგზავნება | `ReminderService` იღებს მხოლოდ `Active`-ს |
| `Cancelled → Start`, `Completed → Start`, `Active → Finish` | ციკლის გამოტოვება | `BookingLifecycleTests.Apply_ForbiddenTransition_Throws` |

## სად ინახება მდგომარეობა

ბაზაში ინახება მხოლოდ `Status` (`Active` / `Cancelled`) და `ReminderSentAt`. `InProgress` და `Completed` დროიდან გამომდინარეობს (`BookingLifecycle.StateOf(booking, now)`), ამიტომ ფონური პროცესი, რომელიც სტატუსს ყოველ საათზე შეცვლიდა, საჭირო არ არის. ასე unique index-იც (`WHERE Status = Active`) უცვლელი რჩება.

## ტესტები (თითო გადასვლაზე)

| ტესტი | რას ამოწმებს |
|---|---|
| `Apply_AllowedTransition_ReturnsNextState` × 6 | დიაგრამის თითოეული ისარი |
| `AllowedTransitions_ContainsExactlySixArrows` | ცხრილი და დიაგრამა სინქრონშია |
| `Apply_ForbiddenTransition_Throws` × 8 | აკრძალული გადასვლები |
| `StateOf_TimeGuards` × 4 | დაცვების ზღვრები: 13:59 → Active, **14:00 → InProgress**, 14:59 → InProgress, **15:00 → Completed** |
| `StateOf_*` × 3 | Active, Reminded, Cancelled |
