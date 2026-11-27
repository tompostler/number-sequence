# Days since

A days since is an "X days since Y" sign, public at `/ui/days-since/{id}` and edited by its owner.
It is exposed in the api (`/dayssinces`, also routed as `/days-since`), the Client (`DaysSinceOperations`), the Tool (`days-since`) and `/ui/days-since`.

## Last occurrence

`LastOccurrence` is stored, not derived at read time, and the counter on the sign runs from it.
Every change to the events recomputes it: the latest remaining `EventDate`, or the creation date once there are no events.
On create it is the caller's today, as described in [`local-times.md`](local-times.md); the no-events fallback is the creation date's UTC day, so it can land a day ahead for one created on a US evening.
So deleting the latest event moves the counter back to the event before it, which is what correcting a mistaken entry should do.

## Deleting

An event's key to its days since is required and cascades, so dropping an event from `DaysSince.Events` deletes its row, and deleting a days since deletes its events.
Both the event delete endpoint and the full-object `PUT`, which treats an event missing from the request as removed, rely on that.

It wasn't always: the relationship was first left to EF's conventions, which made the shadow key optional with no cascade.
Dropping an event then only nulled its key, so every event removed through the `PUT` was left behind as an orphan row.
The `DaysSinceEventCascade` migration deleted those orphans before making the key required, and its `Down` can't bring them back.

Deleting a days since frees its id, so a new days since can take that url afterwards.
The detail page puts it in a separate danger box below the event history rather than beside "Add event", so it isn't one mis-tap from the common action.

## Event limit

`TierLimits.DaysSinceEventsPerEvent` caps the events on one days since, and the api answers 409 to a request that would go over it.
Unlike counts, there is no option to drop the oldest event instead.

## Caching

The detail page sends `public, max-age=3600` only to viewers who don't own the sign, since a sign changes at most daily for them.
The owner's view gets no cache header, because every edit redirects back to it and a cached copy would show the sign as it was before the edit.
