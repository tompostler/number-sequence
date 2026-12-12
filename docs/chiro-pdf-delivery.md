# Chiro pdf delivery

Each chiro pdf goes straight into the clinic's SharePoint as soon as it is generated, in a folder named for the species in lowercase (`canine`, `feline`, `equine`).
The batches to clinics and CC addresses (`ChiroBatchSendBackgroundService`) are unchanged and still go by email.

## Why it stopped being an email

Until 8.8, `EmailPdfActivity` emailed every chiro pdf to the clinic's address, and an M365 automation in the clinic's tenant saved the attachment into SharePoint.
Nobody read those emails, so the mailbox was only a pass-through.
Around 2026-10-01 the clinic's account became a shared mailbox, the automation stopped firing, and about 200 forms never reached SharePoint.
Nothing here noticed for two months, because the step that failed was outside the app: the emails had been sent, so every row looked done.
Uploading directly puts the last step inside the app, so a failure leaves `EmailDocument.ProcessedAt` null and the row shows as pending on `/ui/pdf-status`.

## Why a Logic App

The clinic's M365 tenant is not the tenant this app runs in, so the app's managed identity can't be granted access to the clinic's SharePoint.
Calling Graph directly would need an app registration consented in the clinic's tenant plus a stored secret for it.
A Logic App with an HTTP trigger is the pattern `ChiroBatchUri` already uses, and its SharePoint connection handles the cross-tenant sign-in.
That connection has to be a licensed user who can write to the site, because a shared mailbox can't sign in.

## The Logic App

It lives in the clinic's tenant, not in this repo, so this is the description to rebuild it from.

- **Trigger:** HTTP request with the json body `{ "folder": "canine", "name": "<attachment>.pdf", "contentBytes": "<base64>" }`.
  The names are pinned with `JsonPropertyName` on `ChiroSharePoint.Payload`, since `RelaxedJson.Options` would otherwise send them PascalCase.
- **Action:** SharePoint "Create file" at the root folder joined with `folder`, named `name`, with the content `base64ToBinary(contentBytes)`.
- **Response:** 200 from a Response action after "Create file", and 500 from a second one that runs only if "Create file" fails.
- **Configured in the Logic App:** the site and root folder, so nothing identifying the clinic's tenant is in this public repo.

Both chiro Logic Apps, this one and the batch one behind `ChiroBatchUri`, have to answer from a Response action placed after their real work.
Without one, the trigger replies 202 as soon as the run starts, and a caller that took any 2xx as success marked rows done whether the work happened or not.
So `LogicAppResponse.EnsureCompleted` accepts only 200, and calls out a 202 as the missing Response action.
The asynchronous response setting, a 202 with a `Location` to poll, is for runs longer than the two-minute request timeout, which one file or one email never needs, and `HttpClient` doesn't follow it anyway.

The trigger url, with its signature, is the `email-chiro-sharepoint-uri` secret, wired to `Email__ChiroSharePointUri` the same way as `email-chiro-batch-uri`.
`ChiroSharePoint` never logs it.

"Create file" is reported to fail with "name already in use" rather than replace an existing file.
If an upload lands but its response is lost, every retry then fails the same way, so a row stuck pending whose file is already in SharePoint only needs its `ProcessedAt` set by hand.

## Redelivery

The orchestration retries delivery for about 20 minutes (`DefaultExponentialRetryOptions`), and `ReprocessChiroRegularlyBackgroundService` never looks at a record again once its pdf exists.
So `RedeliverChiroRegularlyBackgroundService` delivers one undelivered chiro document per hour, among those more than an hour old so the orchestration's own retries have finished.

**One per hour is on purpose.**
A backlog, such as the one the shared-mailbox outage left, drains gradually instead of dropping hundreds of files on the clinic at once.

**The document is picked at random, not oldest first.**
A document that fails every time, such as one hitting "name already in use", would otherwise block every document behind it, and the pending count would simply stop falling.
Picked at random, it costs an occasional hour.

**Redelivery never sends a batch again.**
Batch rows are written once, by `ChiroPdfGenerationActivity`, which refuses a record whose pdf already exists, and `ChiroBatchSendBackgroundService` reads only their own `ProcessedAt`.
Redelivery only uploads the pdf and sets `EmailDocument.ProcessedAt`, so a clinic or CC that already got the pdf in a batch doesn't get it again.
A backfill resets `EmailDocuments.ProcessedAt` alone and must never touch `ChiroEmailBatches`.

**Local runs redeliver too**, like the other sweeping services, and their uploads land under `localdev/` the same way the activity's do.

It also catches orchestrations that were in flight during the 8.8 deploy, whose history names `EmailPdfActivity` and so can't replay into the new delivery activity.

## The October backfill

The `BackfillChiroSharePointDelivery` migration reset `ProcessedAt` on the chiro email documents created from 2026-10-01 (Central) until 8.8 was committed, which redelivery then drains one an hour.
To catch up within a day, redelivery runs every 2 minutes instead of every hour until the backlog is drained, and that change is reverted afterward.
It ends at the commit rather than running to the present because documents created after the deploy were already uploaded, and "Create file" would fail on them as duplicates.
A form submitted between the commit and the deploy going live, if any, was emailed and isn't covered.
A document from the window that the automation did manage to copy fails the same way and stays pending; its file is already in SharePoint, so set its `ProcessedAt` by hand.

## Names

The file is named `{AttachmentName}.pdf`, the name the email attachment had, so files from before and after the change match.

The folder comes from `ChiroOrchestrationNaming.Species`, which reads the template id back out of `EmailDocument.Id`, the orchestration instance id.
The row carries nothing else naming the species, and redelivering a document only has the row, not the `ChiroRecord` behind it.
So `ChiroOrchestrationNaming.InstanceId` has to keep the template id as its second `_`-separated segment.

Local runs upload to `localdev/{species}`, keyed off `LocalDevToOverride` like the email paths' `[LOCALDEV]` subject, because `nslocal` is a copy of prod and a local run would otherwise write into the clinic's real folders.

## What stayed

- **`EmailDocument` rows still record chiro pdfs**, because the blob path, `/ui/pdf-status`, `Kind`, `AccountName` and the batch backfill in [`docs/pdf-status.md`](pdf-status.md) all hang off them.
  For chiro, `ProcessedAt` now means delivered, and `To` is still filled from `PdfTemplate.EmailTo` though nothing sends to it.
- **`ChiroInput.ToEmail` stays**, because it is in the published `Contracts` package and removing it would be a major bump for nothing.
- **`EmailPdfActivity` still sends the ledger pdfs.**
