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
- **Configured in the Logic App:** the site and root folder, so nothing identifying the clinic's tenant is in this public repo.

The trigger url, with its signature, is the `email-chiro-sharepoint-uri` secret, wired to `Email__ChiroSharePointUri` the same way as `email-chiro-batch-uri`.
`ChiroSharePoint` never logs it.

"Create file" is reported to fail with "name already in use" rather than replace an existing file.
If an upload lands but its response is lost, every retry then fails the same way, so a row stuck pending whose file is already in SharePoint only needs its `ProcessedAt` set by hand.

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
