namespace ProgressApp.Domain.Models.Goals;

public class GoalAction
{
    public Guid Id { get; set; }
    public Guid MilestoneId { get; set; }
    
    public string Title { get; set; } = string.Empty;
    
    public int TargetCountPerWeek { get; set; } 

    public Milestone Milestone { get; set; } = null!;
    public List<ActionLog> Logs { get; set; } = new();
    
    public int GetEffectiveTargetForPeriod(DateTime periodStart, DateTime periodEnd)
    {
        var daysInPeriod = (periodEnd - periodStart).Days + 1;
        if (daysInPeriod <= 0) return 0;

        var scaledTarget = (int)Math.Ceiling(TargetCountPerWeek * daysInPeriod / 7.0);
        return Math.Clamp(scaledTarget, 1, daysInPeriod);
    }
}
