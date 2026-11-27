# Local times

Times in the web UI are stored and rendered in UTC, and the browser rewrites them into its own zone.
The server never learns the viewer's zone for text, so there is no query parameter, cookie or redirect involved.
What the server formats or draws itself, a chart or the pdf status lists, can't be rewritten that way, so it gets the zone from a cookie instead.

## Flow

`DateTimeOffsetExtensions.ToTimeDisplay` renders `<time datetime="…Z" data-ns-time>2026-11-27 14:05</time>`, with no zone name.
`DateTimeOffsetExtensions.TimeZoneLabel` renders `<span data-ns-time-zone>UTC</span>`, which goes in the column header or the definition list's `<dt>`, and after the time only where there is neither (the invoice's PDF badge).
A script at the bottom of `_Layout.cshtml` rewrites every `time[data-ns-time]` into local time with the UTC time as a hover title, and every `data-ns-time-zone` into the local zone's name.
The "Times" switch in the account menu picks Local or UTC and is kept in `localStorage` as `ns-time`, the same way the theme is kept as `ns-theme`.
Switching reloads the page, because times the server formatted for the old zone can't be rewritten in place.
Local is the default, and without script the page still reads correctly in UTC.

The zone name was first appended to every time, which widened columns that had never carried a zone, so it lives in the header instead.
A definition list's `<dt>` counts as a header, as in "Created (CT)".
The label is the generic name (`CT`, from `timeZoneName: 'shortGeneric'`) rather than `CST` or `CDT`, so one header is right for every row even when a count's history spans a daylight saving change.
Each time is still converted with its own date's offset.

`ToDateDisplay` is the same element with `data-ns-date`, for lists that show a timestamp as a day (the ledger's Created and Modified columns).
Converting it still matters, because a UTC date is a day ahead for every row recorded in a US evening.
It takes no zone label, because the reader of a day rarely cares which zone it's in, and the full UTC time is in its hover title in both modes.
`DateOnly` values (due, paid and payment dates, statement periods, library loan and acquired dates) are calendar dates with no zone, so they stay on `ToString`.

## Today on the server

A date input the server defaults from today (library lend and return, ledger create-invoice, add-payment and create-statement, days-since add-event, the chiro forms' date of service) gets it from `TimeZones.Today`, which reads the same cookie.
The server's clock is UTC, so `DateTime.UtcNow`, or `DateTime.Now` on App Service, which sets no `TZ`, is already tomorrow on a US evening.
Anything the server compares against today takes the same day: the library's overdue flag, and the days-since counts.
Before that, a loan showed as overdue from about 6pm Central on its due date, and a days-since count went up at UTC midnight.
It follows the menu, so in UTC mode the default is the UTC day.
The chiro date-of-service validator still uses the server's day, because it already allows a day ahead and only rejects dates far outside the visit.

The api has no cookie, so where it fills in today itself, the caller sends its own day instead.
Creating a days since takes `LastOccurrence` from the caller, within a day of the server's UTC day, and applying a library scan takes `LibraryScanApply.ReturnedDate`.
Without them, a days since created on an evening started at tomorrow's UTC day, which the page, counting from the viewer's day, showed as -1, and a scan's returns were recorded a day late.
The UI sends `TimeZones.Today`; the Tool runs on the user's machine, so it sends `DateTime.Now`'s day and counts "days ago" from it.
Both fall back to the UTC day when the field is left out, so an old client behaves as before.

A first version fixed the inputs in the browser instead, with an attribute that told the layout's script which UTC day each default came from so it could move the value.
It needed a property on every page model, an attribute on every input, and a rule to leave it off a form shown again after a failed post, all to correct a value the server could have computed right from the cookie.

## Limits

The script runs once, when the page loads.
A time added to the page later by script is not rewritten unless that script formats it itself.

## Server-formatted times

The count chart and both pdf status charts are PNGs drawn by ScottPlot in the api, and the pdf status api returns its times as already-formatted strings, so the zone has to reach the server.
The head script in `_Layout.cshtml` sets an `ns-tz` cookie (`TimeZones.CookieName`) to the browser's IANA zone (`America/Chicago`), or `UTC` when the menu says so.
It runs in the head, so the cookie is in place before the browser requests any chart image, even on a first visit.
The UI pages read the cookie and pass it to the api's `timeZone` parameter, falling back to UTC for a zone the server doesn't recognize.
The pdf status headers use `TimeZoneLabel` like any other page; the browser fills it from its own zone, which is the zone it put in the cookie.

Before the cookie, the pdf status page redirected to itself with an `HoursOffset` query parameter taken from the browser.
It sends a zone name rather than an hours offset, because a count's history and a 30-day pdf window both span daylight saving changes, and a fixed offset puts everything on the far side of one an hour off.
The Tool was worse, because it sent `BaseUtcOffset`, the standard offset, which is an hour off all summer.
`hoursOffset` was removed from the pdf status api and Client rather than kept for old callers, because the UI is the only consumer.
An old client that still sends it gets UTC, since an unbound query parameter is ignored.
.NET resolves both IANA and Windows ids on either platform, so the Tool sends `TimeZoneInfo.Local.Id` from Windows as is.
The "Generated" note on each chart names the zone by its UTC offset at generation time (`UTC-06:00`, `TimeZones.OffsetLabel`).
.NET has no zone abbreviations, a full name like "Central Standard Time" more than doubled the note, and the capitals of a name guess wrong outside the US (Berlin's winter name gives "CEST", its summer abbreviation).

A query parameter set by script was the alternative.
It would need the image's url built after load, so the chart would start loading later, and every chart page would need the same script.
Returning `DateTimeOffset`s from the pdf status api and rendering them with `ToTimeDisplay` was also considered.
It changes the published contract's property types, so it waits for a major version with other reasons to break.

## Converting a page

Replace `.ToString("yyyy-MM-dd HH:mm")` on a `DateTimeOffset` with `.ToTimeDisplay()`, and put `@DateTimeOffsetExtensions.TimeZoneLabel` where the header said "UTC", as in `Date (@DateTimeOffsetExtensions.TimeZoneLabel)`.
Use `.ToDateDisplay()` instead where the column only has room for `yyyy-MM-dd`.
Every page that shows a `DateTimeOffset` is converted, so a hand-formatted one in a page is a missed conversion rather than an exception.
