# UML დიაგრამები (ლექცია 7, პრაქტიკული დავალება 5)

BookSpace-ის დაჯავშნის მოდული ხუთ დიაგრამაზე. ყველა დიაგრამა **კოდად** ინახება რეპოზიტორიაში (Mermaid — GitHub-ზე პირდაპირ იხატება; აქტიურობის — PlantUML) და Pull Request-ით მოწმდება, ისევე როგორც კოდი.

| # | დიაგრამა | კითხვა, რომელსაც პასუხობს | ფაილი | ფორმატი |
|---|---|---|---|---|
| 1 | კლასების | რისგან შედგება მოდული და როგორ არის ნაწილები დაკავშირებული? | [class-diagram.md](class-diagram.md) | Mermaid |
| 2 | ობიექტის | რა ობიექტები არსებობს 2026-11-11, 13:30-ზე? | [object-diagram.md](object-diagram.md) | Mermaid |
| 3 | Sequence | ვინ ვის ეძახის „დაჯავშნის“ დაჭერისას? (`alt` ფრაგმენტები) | [sequence-booking.md](sequence-booking.md) | Mermaid |
| 4 | აქტიურობის | რა ნაბიჯებისგან შედგება პროცესი და ვინ ასრულებს? | [activity-booking.md](activity-booking.md) | PlantUML → SVG |
| 5 | მდგომარეობის | რა მდგომარეობები აქვს ჯავშანს და რა ცვლის მათ? | [state-booking.md](state-booking.md) | Mermaid + კოდი |

## მოთხოვნების შემოწმება

| მოთხოვნა (პრაქტიკული 5) | როგორ არის შესრულებული |
|---|---|
| კლასების: 6–10 კლასი, ატრიბუტები, ოპერაციები | 10 კლასი: `User`, `Room`, `Booking`, `BookingsController`, `BookingService`, `IBookingRepository`, `IRoomRepository`, `DailyLimitPolicy`, `Result`, `Result<T>` |
| მემკვიდრეობა, კომპოზიცია, აგრეგაცია/ასოციაცია | `Result` ◁— `Result<T>`; `BookingService` ◆— `DailyLimitPolicy`; `Room` ◇— `Booking`; `Booking` → `User` |
| სიმრავლეობა ყველა კავშირზე | `1`, `0..*` ყველა სტრუქტურულ კავშირზე |
| ობიექტის: 4–6 ობიექტი, ერთი მომენტი | 6 ობიექტი: `nino`, `giorgi`, `room101`, `b17`, `b18`, `b19` |
| Sequence: აქტორი, UI, სერვისი, ბაზა, `alt`/`loop` | სტუდენტი → `BookingsController` → `BookingService` → რეპოზიტორიები → MS SQL; ორი ჩადგმული `alt` |
| აქტიურობის: ≥ 2 ზონა, განშტოება, fork/join | 3 ზონა, 2 განშტოება + შერწყმა, 1 fork/join |
| მდგომარეობის: 4–6 მდგომარეობა, ≥ 1 guard | 5 მდგომარეობა, ყველა გადასვლაზე guard |
| დიაგრამა როგორც კოდი `docs/diagrams/`-ში | ხუთივე — ტექსტად; კლასების დიაგრამა ასევე მთავარ README-შია |

## შესაბამისობის შემოწმება (Review: „დიაგრამა კოდს შეესაბამება?“)

- [x] **Sequence → კლასები:** Sequence-დიაგრამის ყველა შეტყობინება კლასების დიაგრამის ოპერაციაა — ცხრილი: [sequence-booking.md](sequence-booking.md#შეტყობინება--ოპერაცია-შესაბამისობის-შემოწმება).
- [x] **ობიექტი → სიმრავლეობა:** ობიექტის დიაგრამა სიმრავლეობებს არ არღვევს — ცხრილი: [object-diagram.md](object-diagram.md#სიმრავლეობების-შემოწმება-კლასების-დიაგრამასთან-შესაბამისობა).
- [x] **კლასები → კოდი:** სახელები, ატრიბუტები და ოპერაციები აღებულია `src/BookSpace.Core`-დან; კომპოზიცია ასახავს `new DailyLimitPolicy(...)`-ს `BookingService`-ის კონსტრუქტორში.
- [x] **მდგომარეობა → კოდი → ტესტები:** დიაგრამის 6 ისარი = `BookingLifecycle`-ის გადასვლების ცხრილის 6 ჩანაწერი; ამას ამოწმებს `AllowedTransitions_ContainsExactlySixArrows`. თითო გადასვლაზე და თითო აკრძალულ გადასვლაზე — unit-ტესტი (`BookingLifecycleTests`, 22 შემთხვევა).
- [x] **მდგომარეობა გამოიყენება:** `BookingService.CancelAsync` და `ReminderService` გადაწყვეტილებას მდგომარეობის მანქანით იღებს, არა ცალკეული `if`-ებით.

## ხელახლა დახატვა

```bash
# Mermaid — GitHub-ზე ავტომატურად; ლოკალურად: VS Code „Markdown Preview Mermaid Support“ ან
npx -p @mermaid-js/mermaid-cli mmdc -i diagram.mmd -o diagram.svg
# PlantUML (აქტიურობის დიაგრამა)
plantuml -tsvg docs/diagrams/activity-booking.puml
```
