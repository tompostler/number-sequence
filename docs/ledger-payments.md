# Ledger payments

An invoice's payments are `InvoicePayment` rows, added one invoice at a time (`invoices/{id}/payments`) or as one payment from a customer split across their open invoices (`customers/{id}/payments`).
The split is exposed in the api, the Client (`PreviewCustomerPaymentAsync`, `ApplyCustomerPaymentAsync`), the Tool (`ledger customer apply-payment <customerId>`) and `/ui/ledger/customers/{id}/apply-payment`, linked from the customer page.

## Paid date

`Invoice.PaidDate` is stored, but it is derived entirely from the invoice's lines and payments by `RecomputePaidDate`: the date of the payment that brings the running total, in payment-date order, up to the invoice total, or null while a balance remains.
**Every write to an invoice's lines or payments calls it**: the three line endpoints, the invoice `PUT` (which replaces the line list), the three payment endpoints and the split.
Before it existed, each payment endpoint had its own rule and the line endpoints had none, so adding a line to a paid invoice left it marked paid with a balance owing.
That mattered beyond the badge: `PaidDate` is what stops pdf re-rendering after a payment and what `ReprocessLedgerRegularlyBackgroundService` skips, so the reopened invoice was never sent again.

A back-dated payment can move the paid date earlier, because the date is the one that crossed the total in date order, not the first one recorded.
An invoice with no lines and no payments counts as unpaid.
Rows that went stale before the fix were not backfilled, because `Total` is computed in code from the lines; each corrects itself at the next edit of a line or payment.

## Splitting a payment across invoices

A split payment is scoped to one business and one customer, because a real payment goes to one payee.
It pays the open invoices oldest due first (`DueDate`, then `Id`), each up to its balance, and the last one touched may be paid only in part.
Open means `Balance > 0`, computed in memory after loading, rather than `PaidDate == null`, so the split doesn't depend on the paid date being right.
Every open invoice is a candidate, including ones not yet ready for a pdf, because the preview shows exactly which ones it will touch.

The split rule lives in `LedgerPaymentSplit`, which both the preview and the apply endpoint call, so a preview can't drift from what applying does.
It was first written client side in the Tool (`ledger invoice payment add-bulk`), where you picked invoices by hand.
That command was never used, so it was replaced by the api, letting the Tool and the page share one rule, and moved under `customer` without a major bump.

**A payment more than the open balance is rejected**, with the open balance in the message.
There is nothing to hold a credit, and silently leaving part of a payment unapplied (what the Tool's first version did) is how a ledger drifts from the bank.

Each invoice touched gets its own `InvoicePayment` with the same date.
There is no column linking the rows of one split; the details are the link.
When a payment touches more than one invoice, each row's details get ` (split 1/3, from $110.00)` added, kept in the format the Tool's first version used.
**Details too long to fit that note in 128 characters are rejected** rather than cut off, so what was typed is never silently lost.
Because the rows are independent, deleting one row of a split leaves the others, and the payment's history is then only in the notes.

The apply endpoint saves every split row in one `SaveChangesAsync`, then re-renders the pdf of each invoice that still has a balance, as a single payment does.

On the page, Preview and Apply are separate named handlers.
The Apply form posts the previewed values from hidden fields, not the editable form, so changing the amount after a preview can't apply something that was never previewed.
