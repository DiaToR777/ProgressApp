namespace ProgressApp.Domain.Models.Goals;

public sealed record ActionWeekProgress(Guid ActionId, int Completed, int Target);
//read model