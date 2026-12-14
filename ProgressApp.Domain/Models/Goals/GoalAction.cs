namespace ProgressApp.Domain.Models.Goals;

public class GoalAction
{
    public Guid Id { get; set; }
    public Guid MilestoneId { get; set; }
    
    public string Title { get; set; } = string.Empty;
    
    public int TargetCountPerWeek { get; set; } 

    public Milestone Milestone { get; set; } = null!;
    public List<ActionLog> Logs { get; set; } = new();
    
    public int GetEffectiveTargetForPeriod(DateOnly periodStart, DateOnly periodEnd)
    {
        var daysInPeriod = (periodEnd.DayNumber - periodStart.DayNumber) + 1;
        if (daysInPeriod <= 0) return 0;

        var scaledTarget = (int)Math.Ceiling(TargetCountPerWeek * daysInPeriod / 7.0);
        return Math.Clamp(scaledTarget, 1, daysInPeriod);
    }

    public int GetEffectiveTargetForCurrentWeek(Milestone milestone, DateOnly today)
    {
        var diffToMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var weekMonday = today.AddDays(-diffToMonday);
        var (periodStart, periodEnd) = GetWeekPeriod(milestone, weekMonday);

        return GetEffectiveTargetForPeriod(periodStart, periodEnd);
    }

    public static (DateOnly Start, DateOnly End) GetWeekPeriod(Milestone milestone, DateOnly weekMonday)
    {
        var milestoneStart = milestone.StartDate;
        var milestoneEnd = milestone.TargetDays > 0
            ? milestoneStart.AddDays(milestone.TargetDays - 1)
            : milestoneStart;

        var periodStart = weekMonday < milestoneStart ? milestoneStart : weekMonday;
        var periodEnd = weekMonday.AddDays(6) > milestoneEnd ? milestoneEnd : weekMonday.AddDays(6);

        return (periodStart, periodEnd);
    }
}
