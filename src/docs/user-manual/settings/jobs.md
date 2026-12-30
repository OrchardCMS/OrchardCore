---
title: Jobs
description: Follow the work the site does in the background, run a job now, cancel or rerun a run, and schedule jobs.
technical_manual:
  - reference/modules/Jobs/README.md
---

# Jobs

Jobs are work the site does in the background, once, even when the site runs on several servers: publishing and archiving content scheduled for later, cleaning up old audit trail events, workflow instances and content versions, updating shared search indexes, running timed workflows, importing a deployment package or running a recipe. The features you turn on add their own jobs. **Tools → Jobs** shows each run of a job with its status, its progress and its log, and lets you run jobs, cancel their runs, and change when they run.

| | |
| --- | --- |
| **Menu** | **Tools → Jobs → Runs**, **Tools → Jobs → Jobs**, **Tools → Jobs → Schedules** |
| **Permission** | *View jobs, their runs and their schedules* to see them, without the parameters, the result and the log of the runs; *Manage jobs: run them, cancel and delete their runs, and change their schedules* to change anything (the Administrator role has both by default) |
| **Feature** | **Jobs** (`OrchardCore.Jobs`) |

Some jobs also need the permission of what they do, to run them, to change their schedules and to manage their runs. For example, the **Run workflow** job needs the permission to execute workflows.

Without these permissions, you can still open the page of a run that does something you asked for, such as an import or a recipe, from the link you get when you start it, to see how it went.

## Follow the runs

Open **Tools → Jobs → Runs**. Each row shows a run of a job: its title, its **Status** (**Queued**, **Running**, **Waiting for child runs**, **Succeeded**, **Failed** or **Canceled**), its **Trigger**, when it **Started**, its **Duration**, and the **Server** that executes it. The list stays up to date while it is open. A job that runs very often, such as **Workflow timers**, only keeps the runs that didn't succeed and its last run that did.

Use **Filter by status** and **Filter by job** to find runs. Click **Details** to see the timeline of a run, its attempts, its error and its child runs, and, with the permission to manage jobs, its parameters, its result and its log.

## Cancel, rerun or delete a run

1. In the run's row, open the **Actions** menu.
2. Click **Cancel** to stop a run that didn't end, **Run again** to queue a new run with the same parameters, or **Delete** to remove a run that ended.

A running run stops within a few seconds. Only the runs of a job that can be run from the admin can be run again. A run that didn't end, or a child run whose parent run didn't end, can't be deleted. To act on several runs, check them, then pick the action in the **Actions** menu above the list.

A run whose job is not available, such as when its feature is turned off, stays **Queued**, and fails after a day.

## Run a job now

1. Open **Tools → Jobs → Jobs**.
2. In the job's row, open the **Actions** menu and click **Run now**, or **Run with parameters** to give the run a title and its parameters. **Add schedule** schedules the job, see below.

You see *A run of the job was queued.*, with a link to the run. A job whose runs only its feature can queue says so in its menu: *The runs of this job are queued by its feature.*

## Schedule a job

1. Open **Tools → Jobs → Schedules** and click **Add schedule**.
2. Pick the **Job**, and optionally give the schedule a **Name**.
3. Type the **Schedule** as a cron expression, or pick one in **Common schedules**. The editor describes it, and shows its next occurrences.
4. Pick the **Time zone** the schedule follows. The time zone of the site is the default, and the schedule follows it when it changes.
5. Leave **Enabled** checked, and type the **Parameters** of the runs when the job needs some.
6. Click **Save**.

You see *The schedule was created.* Each occurrence of the schedule queues a run, unless the run of an earlier occurrence didn't end yet.

The schedules that features declare, such as the daily trimming of the audit trail, are already in the list. They can be changed or disabled, but not deleted. **Content version pruning** is disabled by default: enable its schedule to prune old content versions.

## Turn a schedule off or on

1. In the schedule's row, click **Disable** (or **Enable** for a disabled schedule).

A disabled schedule doesn't queue runs. The schedule of a job that is not available, such as when its feature is off, can be disabled but not enabled. To queue one run at once, open the **Actions** menu of the schedule and click **Run now**.
