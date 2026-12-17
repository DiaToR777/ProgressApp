using ProgressApp.Domain.Models.Goals;

namespace ProgressApp.Domain.Models.Journal;

public class  DailyCheckin
{
    public Guid Id { get; set; }
    public Guid? MilestoneId { get; set; }
    
    public DayResult Result { get; set; }  
    public DateOnly Date { get; set; }
    public DateTime CreatedAt { get; set; }
     
    public required string Description { get; set; }

    public Milestone? Milestone { get; set; }
    
    public List<ActionLog> ActionLogs { get; set; } = new();
}