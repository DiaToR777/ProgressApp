using ProgressApp.Domain.Models.Journal;

namespace ProgressApp.Domain.Models.Heatmap
{
    //TODO move to presentation layer
    public class DayCell
    {
        //TODO add DateOnly Date and DateTime CreatedAt for statistics
        public DateOnly Date { get; init; }
        public string? Description { get; init; }
        public DayResult? Result { get; init; }
        public double? Score { get; set; }
        public List<ActionLogInfo> ActionLogs { get; set; } = new();
    }
}