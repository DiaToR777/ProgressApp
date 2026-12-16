namespace ProgressApp.Domain.Models.Goals;

public sealed record TodayAnalytics(
    MilestoneProgress Progress,
    IReadOnlyList<ActionWeekProgress> WeeklyActions);
//read model
