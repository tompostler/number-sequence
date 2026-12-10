# Chiro pipeline alerts

Once a day at 8 AM Central, `ChiroPipelineHealthBackgroundService` posts to pobot if any chiro work is stuck, and stays quiet when nothing is.

## Why

Every step of the pipeline retries on its own: `ReprocessChiroRegularlyBackgroundService` for pdf generation, `RedeliverChiroRegularlyBackgroundService` for the SharePoint upload, and the next scheduled run for batches.
A recipient whose batch fails doesn't stop the others in the same run; its rows stay pending until the next scheduled send.
There is deliberately no sooner retry for batches, because this alert reports a missed send the next morning.
None of them says when retrying isn't working, and the page that shows it, `/ui/pdf-status`, only helps when someone opens it.
The emailed pdfs stopped reaching SharePoint for two months before anyone noticed (see [`docs/chiro-pdf-delivery.md`](chiro-pdf-delivery.md)), and an alert is what would have caught that in a day.

## What counts as stuck

Each threshold sits past the point the step's own retries should have handled it, so a post means a person is needed.

- **A record without a pdf for three hours.**
  Reprocessing starts an hour after a record is recorded and retries hourly, so three hours is a couple of failed attempts.
- **A pdf not delivered to SharePoint for a day.**
  Redelivery takes one document an hour, so a day means a document keeps failing or a backlog is draining.
  During a backfill this posts daily with a falling count, which is the progress report.
- **A batch row that missed the last scheduled send.**
  The schedule is `ChiroBatchSendBackgroundService.Schedule` itself rather than a copy, so a change to the send days moves the check with it.
  It also catches a clinic abbreviation missing from `ChiroBatchMap`, which the sender only logs.

A broken Logic App connection, an expired SharePoint sign-in, or a missing secret all show up as one of these.

## Red and orange

A count alone can't tell a backlog that is draining from one that is stuck, so the color comes from progress.
A pdf delivered more than an hour after it was created can only have come from redelivery, because the orchestration's own retries finish in about 20 minutes.
So if any were delivered that way in the last day, undelivered pdfs are draining, and the post is orange, titled "Chiro pipeline is catching up".
It is red, titled "Chiro pipeline has stuck work", when anything isn't improving on its own: a record without a pdf, a batch row that missed its send, or undelivered pdfs with no redelivery in the last day.
The worst problem decides the whole post.

The pdf line carries the redelivered count, so each day's post during a backfill shows how far it has come.
Neither title reads like a failure, because po colors a title containing "failed" or "unsuccessful" red when no color is sent.

## Pobot

`DataAccess/Pobot` posts `{ Title, Description, Color }` with the `pobot-api-key` secret, the same endpoint and key the pipelines use for deploy and release results.
Local runs prefix the title with `[LOCALDEV]`, keyed off `LocalDevToOverride` like the email and SharePoint paths, because `nslocal` is a copy of prod and its stuck work is prod's.
