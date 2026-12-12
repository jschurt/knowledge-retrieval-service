# Dates & time zones (DateTime vs DateTimeOffset)

This is one of the biggest sources of *silent* bugs in software: code that works on your machine,
passes tests, and then shows the wrong time in production because a time zone was assumed instead of
being explicit. This note explains the concept and why we prefer `DateTimeOffset` for timestamps.

## Why this rarely bit us in Brazil, but bites in the US
In day-to-day Brazilian business software, everything (server, database, users, team) is usually in
**one** time zone (Brasília time), and Brazil dropped daylight saving in 2019. When everyone shares
the same offset, a "naive" `DateTime` works *by luck*: everybody silently agrees that "18:00" means
the same instant. The bug is still there — it just never has a different time zone to reveal it.

The US breaks that: **multiple time zones** (Eastern, Central, Mountain, Pacific, ...) **plus daylight
saving time** (DST), which shifts clocks twice a year. The company operates across states. "3 PM" is
meaningless without saying *3 PM where*.

## Core idea: an instant is absolute; "clock time" is relative
There is exactly **one** physical instant when something happens. That instant is the same everywhere
in the universe. What changes is **which number shows on each person's clock** at that instant:

```
One upload instant:
  = 2026-09-01 18:00 in Miami        (Eastern, -04:00 in summer)
  = 2026-09-01 15:00 in Los Angeles  (Pacific, -07:00 in summer)
  = 2026-09-01 22:00 in UTC          (the worldwide reference, offset 0)
```

Three different "clock times" for the **same instant**. **UTC** (Coordinated Universal Time) is the
neutral ruler — the "zero time zone" everyone converts against.

## The two C# types

### `DateTime` — ambiguous about the zone
`DateTime` stores a date and time, but its time zone lives in a fragile little flag called `Kind`
(`Utc`, `Local`, or the dangerous `Unspecified`). That flag is **easily lost**: when you persist it,
serialize it to JSON, or read it back, `Kind` often becomes `Unspecified`. Then you are left with a
number (`18:00`) and no idea which zone it belongs to — an **orphan number**.

```csharp
DateTime dt = DateTime.Now;   // 18:00, Kind=Local... but local to WHOM? the server.
// Save to DB, read back -> "18:00", Kind=Unspecified. 18:00 where? Nobody knows.
```

### `DateTimeOffset` — carries the zone with it
`DateTimeOffset` stores the date/time **together with the offset** (the distance from UTC),
explicitly. It cannot become an orphan — the zone travels glued to the value:

```csharp
DateTimeOffset dto = new DateTimeOffset(2026, 9, 1, 18, 0, 0, TimeSpan.FromHours(-4));
//                                                              ^^^^^ "I am 4 hours behind UTC"
// Unambiguous: it can be converted to any zone with no guessing.
```

## The golden rule of the industry
> **Store and transmit in UTC. Convert to a local zone only when displaying to the user, and that
> conversion is the presentation layer's job (the front-end / the API client).**

The back-end always works on the neutral ruler (UTC). The client (e.g., our React app) knows the
user's zone and converts on screen. The server never has to guess anyone's zone.

## Why `DateTimeOffset` is preferred for timestamps

| | `DateTime` (UTC) | `DateTimeOffset` |
|---|---|---|
| Stores the offset? | No (only `Kind`, which gets lost) | Yes, explicit and permanent |
| Can become an "orphan number"? | Yes, on serialize/persist | No |
| In JSON | `"...T22:00:00Z"` if Kind=Utc, or **no `Z`** if Unspecified | `"...T22:00:00+00:00"` (offset always present) |

The painful failure mode: if `Kind` is `Unspecified` when a `DateTime` is serialized, the JSON comes
out **without** the trailing `Z`. The client receives `"2026-09-01T22:00:00"` and JavaScript reads it
as the **browser's local time**, not UTC. A user in LA then sees a time that is off by hours and
nobody understands why. With `DateTimeOffset` the offset is always in the text, so that entire class
of bug simply does not exist.

## What we do in this project
- Timestamps use **`DateTimeOffset`**, always representing the instant in UTC (offset `+00:00`) on the
  server side.
- We never call `DateTime.Now` (server-local, ambiguous). We use `DateTimeOffset.UtcNow`.
- The API returns the offset in the JSON; the client is responsible for converting to the user's zone
  for display.

## Gotchas
- **Never `DateTime.Now`.** It returns the *server's* local time — ambiguous and machine-dependent.
  Use `DateTimeOffset.UtcNow` (or `DateTime.UtcNow` if forced to use `DateTime`).
- **SQLite has no native date type.** The EF Core provider stores `DateTimeOffset` as ISO-8601 text
  (e.g., `"2026-09-01T22:00:00+00:00"`). `ORDER BY`/comparisons compare the *text*, not the normalized
  instant — so two equal instants written with *different* offsets could sort wrong. We avoid this by
  always writing UTC (offset `+00:00`), which keeps the text ordering correct.
- **JavaScript parses a bare timestamp as local time.** If the server sends `"...T22:00:00"` (no `Z`,
  no offset), `new Date(...)` in the browser treats it as the browser's local zone. Always emit the
  offset — which `DateTimeOffset` guarantees.
- **`DateTimeOffset` is not a "time zone".** It stores an offset (a number like `-04:00`), not a zone
  name like "America/New_York". The offset already changed for DST; the zone *name* is only needed if
  you must reason about future DST transitions. For "when did this happen" (our case), the offset is
  enough.

## Related
- `UploadedAt` on the `Document` entity and its projection in `DocumentSummary`.
