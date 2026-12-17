using CommunityToolkit.Mvvm.ComponentModel;
using ProgressApp.Domain.Models.Goals;

namespace ProgressApp.WpfUI.ViewModels.Today;

public partial class ActionCheckboxViewModel : ObservableObject
{
    public Guid ActionId { get; }
    public string Title { get; }

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    [NotifyPropertyChangedFor(nameof(HasWeeklyProgress))]
    private int _completed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    [NotifyPropertyChangedFor(nameof(HasWeeklyProgress))]
    private int _target;

    public bool HasWeeklyProgress => Target > 0;
    public string ProgressText => HasWeeklyProgress ? $"{Completed}/{Target}" : string.Empty;

    public ActionCheckboxViewModel(GoalAction action)
    {
        ActionId = action.Id;
        Title = action.Title;
    }

    public void ApplyWeeklyProgress(ActionWeekProgress? progress)
    {
        Completed = progress?.Completed ?? 0;
        Target = progress?.Target ?? 0;
    }
}