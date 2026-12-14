# Ledger receivables

Receivables answer "who do I need to follow up with?": what each customer owes each business, and how much of it is overdue.
It is exposed in the api (`GET ledger/receivables`), the Client (`GetReceivablesAsync`) and `/ui/ledger/receivables`, the first card on the ledger page.

## Shape

There is one `LedgerReceivable` per customer and business pair that has any invoice, not one per customer.
A customer billed by two businesses shows on two rows, because a payment is applied per business (see [`ledger-payments.md`](ledger-payments.md)), and each row's "Apply payment" link pre-selects its business with `?businessId=`.
On the page, each customer is a block: a row for the customer, then one indented row per business holding its amounts and its link.
A customer billed by one business still gets the indented row, so amounts always sit beside a business name.
Customers with no invoices are left out.
Rows with nothing open are hidden too, each on its own, since there is nothing to follow up; "Show paid up" (`?all=true`) brings them back, mostly for their last payment date.
It is a link rather than a checkbox because a link needs no script, and it is a `GET` that changes nothing.
The totals row sums every receivable, shown or not, though hidden rows add nothing to it.
A total invoice count per row was considered and left out: how long a customer has been billed says nothing about whether to chase them.

It is its own page rather than columns on the customer list, which was tried first.
The customer list is a directory, looked through by name; sorting it by money owed made a name harder to find, and customers with no invoices were empty rows.

It is a separate endpoint rather than computed fields on `Customer`, so reading a customer doesn't have to load every invoice.
Open invoices go out as whole `Invoice` entities, and the counts and sums are computed on the contract from them.

## Open and overdue

Open means `Balance > 0`, computed after loading every invoice of the account with its lines and payments, because `Total` is summed in code from the lines and can't be queried.
That is fine at a personal ledger's volume; an account with thousands of invoices would need a stored total first.

Overdue is decided by the caller through `OverdueBalance(today)`, not by the server: the server's clock is UTC, so on a US evening it would count an invoice due today as late.
The page passes `TimeZones.Today(Request)`.
An invoice is overdue from the day after its due date.

The page sorts customers by overdue amount, then open balance, then name, so the ones to chase are at the top; a customer's business rows are ordered by business name.

## Customer page

The customer page shows the same receivables for one customer, limited to the businesses where something is open, each with its "Apply payment" link.
Below that are the customer's invoices, 20 at a time, and their newest 10 statements.
Both lists come from the account-wide list endpoints with a `customerId` filter (`GetCustomerInvoicesAsync`, `GetCustomerStatementsAsync`).
They are separate Client methods rather than a new optional parameter on `GetInvoicesAsync` and `GetStatementsAsync`, because adding a parameter changes those methods' signatures, a binary break for anything compiled against the published Client.
A `long` overload of `GetInvoicesAsync(int skip, ...)` was avoided as well: a call with an int literal would silently bind to the paging overload.

The invoices come in the list endpoint's order, unpaid first and then by paid date, newest first, so the open ones lead without a second request.
Statements have no paging on the page, because a customer gets few of them.

## Invoice badges

Every list of invoices (the invoice list, a statement, the customer page) draws its status badges from one partial, `_InvoiceBadges.cshtml`, so they can't mark the same invoice differently.

- **Overdue**: a balance and a due date before the browser's today (`TimeZones.Today`), like the receivable columns.
- A "not sent" badge for an unpaid invoice with no pdf was tried and dropped: the missing PDF badge already says it.
- **Paid** carries its date as a tooltip rather than in the badge, to keep the column narrow.
