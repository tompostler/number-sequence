# Days since

A days since is an "X days since Y" sign, public at `/ui/days-since/{id}` and edited by its owner.
It is exposed in the api (`/dayssinces`, also routed as `/days-since`), the Client (`DaysSinceOperations`), the Tool (`days-since`) and `/ui/days-since`.

## Last occurrence

`LastOccurrence` is stored, not derived at read time, and the counter on the sign runs from it.
Every change to the events recomputes it: the latest remaining `EventDate`, or the creation date once there are no events.
So deleting the latest event moves the counter back to the event before it, which is what correcting a mistaken entry should do.

## Deleting an event

An event's key to its days since (`DaysSinceId`) is optional and has no cascade, a leftover of how the relationship was first mapped.
Dropping an event from `DaysSince.Events` and saving only nulls that key, leaving an orphan row that nothing reads.
So the delete endpoint removes the row itself rather than going through the collection.
The full-object `PUT` still treats an event missing from the request as removed by dropping it from the collection, so it orphans the row.

## Deleting a days since

Deleting a days since removes its events in the same save, because the missing cascade means the database refuses to delete one that still has event rows pointing at it.
It is the only delete in the feature that frees the id, so a new days since can take that url afterwards.
The detail page puts it in a separate danger box below the event history rather than beside "Add event", so it isn't one mis-tap from the common action.

## Caching

The detail page sends `public, max-age=3600` only to viewers who don't own the sign, since a sign changes at most daily for them.
The owner's view gets no cache header, because every edit redirects back to it and a cached copy would show the sign as it was before the edit.
