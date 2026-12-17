# Known Issues

### 1. Mid-milestone `GoalAction` additions are evaluated from milestone start
- **Mechanism:** `GoalAction` does not currently store a `CreatedAt` / `StartDate` timestamp. When calculating weekly targets and consistency in `AnalyticsService`, every action is treated as active from `milestone.StartDate` through `milestone.EndDate`.
- **Impact:** Adding a new weekly action midway through an active milestone counts all previous completed weeks against that action as missed (`0`), artificially lowering `ConsistencyPercent`.
- **Planned fix:** Add a `CreatedAt` column to `GoalAction` via an EF Core migration. Skip periods ending before `CreatedAt`, and compute `effectiveStart = Max(milestone.StartDate, action.CreatedAt)` **before** calculating `daysInPeriod` so existing partial-week target scaling (`Ceiling(Target * daysInPeriod / 7.0)`) automatically applies to the week the action was added.

### 2. Deleting a `GoalAction` performs a hard delete
- **Mechanism:** Removing a `GoalAction` deletes the entity and its associated historical `ActionLog` rows from the database rather than marking it inactive.
- **Impact:** Historical daily/weekly scores and `ConsistencyPercent` are recalculated without the deleted action, altering past completed periods.
- **Planned fix:** Replace hard delete with soft-delete (`IsArchived` / `DeletedAt`). Filter archived actions out of the active Today view while keeping their logs intact, and bound the action's active window via `effectiveEnd = Min(milestone.EndDate, action.DeletedAt ?? DateOnly.MaxValue)`. This trims the week of deletion at `DeletedAt` and scales `effectiveTarget` proportionally instead of penalizing days after removal.

### 3. `ConsistencyPercent` displays `0%` when no weekly periods are closed yet
- **Mechanism:** `CalculateWeeklyScore` only includes a weekly period when `periodEnd <= todayDate`. On the first days of a milestone with only weekly actions (or no completed daily actions), `totalDailyWeight + totalWeeklyWeight` evaluates to `0`, and `ConsistencyPercent` renders as `0%` even if weekly check-ins are logged.
- **Rationale:** Prevents artificial score drops at the start of every new calendar week before the user has had time to meet their weekly target. Live progress for the active week is shown separately as `X / Y` on the Today screen via `TodayAnalytics`.
- **Planned fix:** Return a nullable/empty state (`null` → `—` in UI) when no periods have closed yet. If early crediting (`completed >= effectiveTarget` for an in-progress week) is added, either explicitly treat recalculation as dynamic against the current `Target` (acknowledging that raising `Target` mid-week can revert the week to in-progress and drop `ConsistencyPercent`), or disallow editing `Target` on active actions in favor of recreating the action with a new `CreatedAt`.


---

## Resolved in v2.1.0

- **Missed Sunday check-in wiping out weekly score:** Fixed by aggregating weekly actions per calendar week in `CalculateWeeklyScore` (`while (currentWeekMonday <= milestoneEnd)`) and checking `periodEnd <= todayDate`, rather than relying on a `DailyCheckin` row existing on Sunday.
- **Unscaled targets in partial weeks at milestone edges:** Fixed via proportional target scaling (`Ceiling(Target * daysInPeriod / 7.0)`, clamped to `[1, daysInPeriod]`) for trimmed start/end weeks.
- **Duplicate check-ins inflating weekly counts:** Fixed by deduplicating `ActionLog` entries by calendar date in `GetCompletedCountForPeriod`.
- **Unbounded `GoalAction.Title` length:** Added validation and max length constraints across UI (`MaxLength`), domain/service checks, and EF Core configuration.
