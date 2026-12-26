---
features:
  OrchardCore.ArchiveLater: Archive Later
---

# Archive later

The `OrchardCore.ArchiveLater` module adds the ability to schedule a published content item to be unpublished (archived) automatically at a future date and time.

## Usage

1. Enable the `Archive Later` feature.
2. Attach the **Archive Later Part** to any content type that should support scheduled archiving (in the content type definition).
3. When editing a published item of that type, set the scheduled archive date and time in the editor. The value is entered in the site/local time zone and stored as UTC.
4. To cancel a scheduled archive, clear the date or use the cancel option in the editor before the scheduled time.

## How it works

The part stores a single value, `ScheduledArchiveUtc`, on the content item via the `ArchiveLaterPart`.

A background task (`Content Items Archiver`) runs every minute. It finds published items whose scheduled archive time has passed, and queues a run of the **Archive Later** [job](../Jobs/README.md) for each of them, which clears its schedule and unpublishes it. A single server executes the run, whatever their number, so an item is archived once, and the run is listed under **Tools → Jobs → Runs** with its outcome. Because it relies on a background task, the scheduled archiving only runs while the tenant is active.

:::note

Archiving here means the item is **unpublished** — it is removed from the published frontend while its latest draft is preserved.

:::

See also [Publish later](../PublishLater/README.md) for scheduling the opposite operation.

## Video

This video schedules content with Publish Later and Archive Later.

<!-- video:publish-later-archive-later -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/_s-RUUfGr_o" title="Publish Later and Archive Later: Schedule Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
