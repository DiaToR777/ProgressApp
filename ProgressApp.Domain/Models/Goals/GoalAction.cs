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
}
