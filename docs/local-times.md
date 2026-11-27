# Local times

Times in the web UI are stored and rendered in UTC, and the browser rewrites them into its own zone.
The server never learns the viewer's zone for text, so there is no query parameter, cookie or redirect involved.

## Flow

`DateTimeOffsetExtensions.ToTimeDisplay` renders `<time datetime="…Z" data-ns-time>2026-11-27 14:05</time>`, with no zone name.
`DateTimeOffsetExtensions.TimeZoneLabel` renders `<span data-ns-time-zone>UTC</span>`, which goes in the column header, or after the time where there is no header.
A script at the bottom of `_Layout.cshtml` rewrites every `time[data-ns-time]` into local time with the UTC time as a hover title, and every `data-ns-time-zone` into the local zone's name.
The "Times" switch in the account menu picks Local or UTC and is kept in `localStorage` as `ns-time`, the same way the theme is kept as `ns-theme`.
Local is the default, and without script the page still reads correctly in UTC.

The zone name was first appended to every time, which widened columns that had never carried a zone, so it lives in the header instead.
The label is the generic name (`CT`, from `timeZoneName: 'shortGeneric'`) rather than `CST` or `CDT`, so one header is right for every row even when a count's history spans a daylight saving change.
Each time is still converted with its own date's offset.

## Limits

The script runs once, when the page loads.
A time added to the page later by script is not rewritten unless that script formats it itself.

Server-side day bucketing and server-rendered charts can't be fixed this way, because the browser only sees the finished text or image.
PdfStatus still takes an `HoursOffset` query parameter for its day buckets and chart.

## Converting a page

Replace `.ToString("yyyy-MM-dd HH:mm")` on a `DateTimeOffset` with `.ToTimeDisplay()`, and put `@DateTimeOffsetExtensions.TimeZoneLabel` where the header said "UTC", as in `Date (@DateTimeOffsetExtensions.TimeZoneLabel)`.
Pages converted so far: counts index and detail.
