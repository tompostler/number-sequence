# Local times

Times in the web UI are stored and rendered in UTC, and the browser rewrites them into its own zone.
The server never learns the viewer's zone for text, so there is no query parameter, cookie or redirect involved.
A chart the server draws can't be rewritten that way, so it gets the zone from a cookie instead.

## Flow

`DateTimeOffsetExtensions.ToTimeDisplay` renders `<time datetime="…Z" data-ns-time>2026-11-27 14:05</time>`, with no zone name.
`DateTimeOffsetExtensions.TimeZoneLabel` renders `<span data-ns-time-zone>UTC</span>`, which goes in the column header or the definition list's `<dt>`, and after the time only where there is neither (the invoice's PDF badge).
A script at the bottom of `_Layout.cshtml` rewrites every `time[data-ns-time]` into local time with the UTC time as a hover title, and every `data-ns-time-zone` into the local zone's name.
The "Times" switch in the account menu picks Local or UTC and is kept in `localStorage` as `ns-time`, the same way the theme is kept as `ns-theme`.
Local is the default, and without script the page still reads correctly in UTC.

The zone name was first appended to every time, which widened columns that had never carried a zone, so it lives in the header instead.
A definition list's `<dt>` counts as a header, as in "Created (CT)".
The label is the generic name (`CT`, from `timeZoneName: 'shortGeneric'`) rather than `CST` or `CDT`, so one header is right for every row even when a count's history spans a daylight saving change.
Each time is still converted with its own date's offset.

`ToDateDisplay` is the same element with `data-ns-date`, for lists that show a timestamp as a day (the ledger's Created and Modified columns).
Converting it still matters, because a UTC date is a day ahead for every row recorded in a US evening.
It takes no zone label, because the reader of a day rarely cares which zone it's in, and the full UTC time is in its hover title in both modes.
`DateOnly` values (due, paid and payment dates, statement periods) are calendar dates with no zone, so they stay on `ToString`.

## Limits

The script runs once, when the page loads.
A time added to the page later by script is not rewritten unless that script formats it itself.

PdfStatus still takes an `HoursOffset` query parameter for its day buckets and chart, and hasn't moved to the cookie.

## Charts

The count chart is a PNG drawn by ScottPlot in the api, so the zone has to reach the server.
The head script in `_Layout.cshtml` sets an `ns-tz` cookie to the browser's IANA zone (`America/Chicago`), or `UTC` when the menu says so.
It runs in the head, so the cookie is in place before the browser requests any chart image, even on a first visit.
The UI chart page (`Pages/UI/Counts/Chart.cshtml.cs`) reads the cookie and passes it to the api's `timeZone` parameter, falling back to UTC for a zone the server doesn't recognize.
Switching the menu resets the cookie and reloads every `img[data-ns-time-chart]`, so a chart follows the switch without a page reload.

It sends a zone name rather than an hours offset, as PdfStatus does, because a count's history spans daylight saving changes and a fixed offset puts half of it an hour off.
.NET resolves both IANA and Windows ids on either platform, so the Tool sends `TimeZoneInfo.Local.Id` from Windows as is.
The "Generated" note names the zone by its UTC offset at generation time (`UTC-06:00`).
.NET has no zone abbreviations, a full name like "Central Standard Time" more than doubled the note, and the capitals of a name guess wrong outside the US (Berlin's winter name gives "CEST", its summer abbreviation).

A query parameter set by script was the alternative.
It would need the image's url built after load, so the chart would start loading later, and every chart page would need the same script.

## Converting a page

Replace `.ToString("yyyy-MM-dd HH:mm")` on a `DateTimeOffset` with `.ToTimeDisplay()`, and put `@DateTimeOffsetExtensions.TimeZoneLabel` where the header said "UTC", as in `Date (@DateTimeOffsetExtensions.TimeZoneLabel)`.
Use `.ToDateDisplay()` instead where the column only has room for `yyyy-MM-dd`.
Pages converted so far: counts and ledger.
