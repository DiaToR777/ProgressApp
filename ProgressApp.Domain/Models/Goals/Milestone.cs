using ProgressApp.Domain.Models.Journal;

namespace ProgressApp.Domain.Models.Goals;

public class Milestone
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    
    public DateOnly StartDate { get; set; }
    public int TargetDays { get; set; }
    
    public DateOnly EndDate => TargetDays > 0
        ? StartDate.AddDays(TargetDays - 1)
        : StartDate;
    
    public MilestoneStatus Status { get; set; } = MilestoneStatus.Active;

    public Goal Goal { get; set; } = null!;
    public List<GoalAction> Actions { get; set; } = new();
    public List<DailyCheckin> Checkins { get; set; } = new();

    public IReadOnlyList<ActionWeekProgress> GetCurrentWeekProgress(DateOnly today)
    {
        var weeklyActions = Actions.Where(a => a.TargetCountPerWeek < 7).ToList();
        if (weeklyActions.Count == 0) return Array.Empty<ActionWeekProgress>();

        var diffToMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var weekMonday = today.AddDays(-diffToMonday);
        var (periodStart, periodEnd) = GoalAction.GetWeekPeriod(this, weekMonday);

        return weeklyActions
            .Select(action => new ActionWeekProgress(
                action.Id,
                GetCompletedCountForPeriod(periodStart, periodEnd, action.Id),
                action.GetEffectiveTargetForPeriod(periodStart, periodEnd)))
            .Where(progress => progress.Target > 0)
            .ToList();
    }

    public int GetCompletedCountForPeriod(DateOnly periodStart, DateOnly periodEnd, Guid actionId)
    {
        return Checkins
            .Where(c => c.Date >= periodStart && c.Date <= periodEnd)
            .GroupBy(c => c.Date)
            .Select(g => g.First())
            .SelectMany(c => c.ActionLogs)
            .Count(l => l.GoalActionId == actionId && l.IsCompleted);
    }
    
    
}