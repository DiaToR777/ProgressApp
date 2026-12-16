using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProgressApp.Domain.Exceptions;
using ProgressApp.Domain.Interfaces.IService;
using ProgressApp.Domain.Models.Goals;
using ProgressApp.Domain.Models.Journal;
using ProgressApp.WpfUI.Localization.Helpers;
using ProgressApp.WpfUI.Services;
using Serilog;

namespace ProgressApp.WpfUI.ViewModels.Today
{
    public partial class TodayViewModel : ObservableObject
    {
        public Task Initialization { get; }
        public ObservableCollection<ActionCheckboxViewModel> ActiveActions { get; } = new();
        
        public Action? RequestShowGoal { get; set; }
        
        public bool HasActiveActions => ActiveActions.Count > 0;
        
        public bool CanShowActions => HasActiveActions && IsMilestoneActive;
        
        private readonly ICheckinService _checkinService;
        private readonly IMessageService _messageService;
        private readonly IAnalyticsService _analyticsService;

        public DateOnly CurrentDate { get; } = DateOnly.FromDateTime(DateTime.Now);
        public IEnumerable<LocalizedEnum<DayResult>> AllResult { get; }
        
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsMilestoneActive))]
        [NotifyPropertyChangedFor(nameof(CanShowActions))]
        private bool _isMilestoneMissing;
        
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsMilestoneActive))]
        [NotifyPropertyChangedFor(nameof(CanShowActions))]
        private bool _isMilestoneExpired;
        
        public bool IsMilestoneActive => !IsMilestoneExpired && !IsMilestoneMissing;
        
        [ObservableProperty]
        private MilestoneProgress? _milestoneProgress;
        
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _description = string.Empty;

        [ObservableProperty]
        private DayResult _selectedResult;

        [ObservableProperty]
        private int _currentStreak;

        public TodayViewModel(ICheckinService checkinService, IMessageService messageService, IAnalyticsService analyticsService)
        {
            _checkinService = checkinService;
            _messageService = messageService;
            _analyticsService = analyticsService;

            AllResult = Enum.GetValues(typeof(DayResult))
                            .Cast<DayResult>()
                            .Select(r => new LocalizedEnum<DayResult>(r))
                            .ToList();
            
            Initialization = InitializeAsync();
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task Save()
        {
            try
            {
                var completions = ActiveActions.ToDictionary(a => a.ActionId, a => a.IsCompleted);
                await _checkinService.SaveTodayAsync(Description, SelectedResult, completions);

                CurrentStreak = await _analyticsService.GetCurrentStreakAsync();
                var analytics = await _analyticsService.GetTodayAnalyticsAsync();
                ApplyAnalytics(analytics);

                await _messageService.ShowInfoAsync("Msg_RecordSaved");
                Log.Debug("TodayViewModel: Entry saved successfully");
            }
            catch (AppException ex)
            {
                Log.Error(ex, "TodayViewModel: Failed to save entry");
                await _messageService.ShowErrorAsync(ex);
            }
        }

        private bool CanSave() => !string.IsNullOrWhiteSpace(Description);

        private async Task InitializeAsync()
        {
            try
            {
                Log.Debug("TodayViewModel: Loading data for {Date}", CurrentDate);

                var entry = await _checkinService.GetTodayAsync();
                var analytics = await _analyticsService.GetTodayAnalyticsAsync();
                ApplyAnalytics(analytics);

                if (IsMilestoneActive)
                {
                    var actions = await _checkinService.GetActiveActionsAsync();
                    foreach (var action in actions)
                    {
                        var vm = new ActionCheckboxViewModel(action);

                        var existingLog = entry?.ActionLogs.FirstOrDefault(l => l.GoalActionId == action.Id);
                        if (existingLog != null)
                            vm.IsCompleted = existingLog.IsCompleted; 

                        ActiveActions.Add(vm);
                    }

                    ApplyWeeklyProgress(analytics?.WeeklyActions);

                    RaiseActionStateChanged();
                }
                
                CurrentStreak = await _analyticsService.GetCurrentStreakAsync();

                if (entry != null)
                {
                    Description = entry.Description?.Length > 1500 ? entry.Description[..1500] : entry.Description;
                    SelectedResult = entry.Result;
                }
                else
                {
                    SelectedResult = DayResult.PartialSuccess;
                }
            }
            catch (AppException ex)
            {
                Log.Error(ex, "TodayViewModel: Error loading today's entry");
                await _messageService.ShowErrorAsync(ex);
            }
        }
        
        [RelayCommand]
        private void GoToGoal()
        {
            RequestShowGoal?.Invoke();
        }
        
        private void ApplyWeeklyProgress(IReadOnlyList<ActionWeekProgress>? weeklyProgress)
        {
            var byAction = weeklyProgress?
                .ToDictionary(p => p.ActionId) ?? new Dictionary<Guid, ActionWeekProgress>();

            foreach (var action in ActiveActions)
                action.ApplyWeeklyProgress(byAction.GetValueOrDefault(action.ActionId));
        }

        private void ApplyAnalytics(TodayAnalytics? analytics)
        {
            MilestoneProgress = analytics?.Progress;
            UpdateMilestoneState();
            ApplyWeeklyProgress(analytics?.WeeklyActions);
            RaiseActionStateChanged();
        }

        private void RaiseActionStateChanged()
        {
            OnPropertyChanged(nameof(HasActiveActions));
            OnPropertyChanged(nameof(CanShowActions));
        }

        private void UpdateMilestoneState()
        {
            if (MilestoneProgress == null)
            {
                IsMilestoneMissing = true;
                IsMilestoneExpired = false;
            }
            else
            {
                IsMilestoneMissing = false;
                IsMilestoneExpired = MilestoneProgress.IsExpired;
            }
        }
    }
}


