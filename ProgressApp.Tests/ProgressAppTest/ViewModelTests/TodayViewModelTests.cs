using CommunityToolkit.Mvvm.Input;
using Moq;
using FluentAssertions;
using ProgressApp.Domain.Models.Journal;
using ProgressApp.WpfUI.ViewModels.Today;
using ProgressApp.Domain.Interfaces.IService;
using ProgressApp.Domain.Models.Goals;
using ProgressApp.WpfUI.Services;

namespace ProgressAppTest.ViewModelTests;

[TestClass]
public sealed class TodayViewModelTests
{
    private Mock<ICheckinService> _serviceMock;
    private Mock<IMessageService> _messageMock;
    private Mock<IAnalyticsService> _analyticsMock;

    [TestInitialize]
    public void TestInit()
    {
        _serviceMock = new Mock<ICheckinService>();
        _messageMock = new Mock<IMessageService>();
        _analyticsMock = new Mock<IAnalyticsService>();
        _analyticsMock.Setup(a => a.GetCurrentStreakAsync()).ReturnsAsync(5);
        _analyticsMock.Setup(a => a.GetTodayAnalyticsAsync()).ReturnsAsync((TodayAnalytics?)null);
        _serviceMock.Setup(s => s.GetActiveActionsAsync()).ReturnsAsync(new List<GoalAction>());
    }

    [TestMethod]
    public async Task Initialize_ShouldLoadStreakAndSetDefaultResult_WhenNoEntry()
    {
        _serviceMock.Setup(s => s.GetTodayAsync()).ReturnsAsync((DailyCheckin)null);
        var vm = CreateViewModel();
        
        await vm.Initialization;
        vm.CurrentStreak.Should().Be(5);
        vm.SelectedResult.Should().Be(DayResult.PartialSuccess);
        vm.Description.Should().BeEmpty();
    }

    [TestMethod]
    public async Task SaveCommand_ShouldUpdateStreakAfterSaving()
    {
        _serviceMock.Setup(s => s.GetTodayAsync()).ReturnsAsync((DailyCheckin)null);
        _analyticsMock.Setup(a => a.GetCurrentStreakAsync()).ReturnsAsync(10);
        var vm = CreateViewModel();

        await vm.Initialization;

        vm.Description = "Valid description";

        _analyticsMock.Setup(a => a.GetCurrentStreakAsync()).ReturnsAsync(11);
        await ((IAsyncRelayCommand)vm.SaveCommand).ExecuteAsync(null);
        
        _serviceMock.Verify(s => s.SaveTodayAsync("Valid description", It.IsAny<DayResult>(), It.IsAny<Dictionary<Guid, bool>>()), Times.Once);
        vm.CurrentStreak.Should().Be(11);
        _messageMock.Verify(m => m.ShowInfoAsync("Msg_RecordSaved"), Times.Once);
    }

    [TestMethod]
    public async Task Initialize_WhenMilestoneActive_ShouldLoadActionsAndSetFlags()
    {
        var actionId = Guid.NewGuid();
        _analyticsMock.Setup(a => a.GetTodayAnalyticsAsync())
            .ReturnsAsync(new TodayAnalytics(new MilestoneProgress { IsExpired = false }, []));
        _serviceMock.Setup(s => s.GetActiveActionsAsync())
            .ReturnsAsync([new GoalAction { Id = actionId, Title = "Test Action" }]);
        _serviceMock.Setup(s => s.GetTodayAsync())
            .ReturnsAsync(new DailyCheckin
            {
                Description = "Done",
                Result = DayResult.Success,
                ActionLogs = [new ActionLog { GoalActionId = actionId, IsCompleted = true }]
            });

        var vm = CreateViewModel();
        await vm.Initialization;

        vm.IsMilestoneActive.Should().BeTrue();
        vm.CanShowActions.Should().BeTrue();
        vm.ActiveActions.Should().ContainSingle(a => a.ActionId == actionId && a.IsCompleted);
    }

    [TestMethod]
    public async Task Initialize_WhenWeeklyProgressPresent_ShouldShowCompletedOverEffectiveTarget()
    {
        var weeklyActionId = Guid.NewGuid();
        var dailyActionId = Guid.NewGuid();

        _analyticsMock.Setup(a => a.GetTodayAnalyticsAsync())
            .ReturnsAsync(new TodayAnalytics(
                new MilestoneProgress { IsExpired = false },
                [new ActionWeekProgress(weeklyActionId, 3, 5)]));
        _serviceMock.Setup(s => s.GetActiveActionsAsync())
            .ReturnsAsync([
                new GoalAction { Id = weeklyActionId, Title = "Weekly", TargetCountPerWeek = 5 },
                new GoalAction { Id = dailyActionId, Title = "Daily", TargetCountPerWeek = 7 }
            ]);
        _serviceMock.Setup(s => s.GetTodayAsync()).ReturnsAsync((DailyCheckin)null);

        var vm = CreateViewModel();
        await vm.Initialization;

        var weekly = vm.ActiveActions.Single(a => a.ActionId == weeklyActionId);
        weekly.ProgressText.Should().Be("3/5");
        weekly.HasWeeklyProgress.Should().BeTrue();

        var daily = vm.ActiveActions.Single(a => a.ActionId == dailyActionId);
        daily.ProgressText.Should().BeEmpty();
        daily.HasWeeklyProgress.Should().BeFalse();
    }

    [TestMethod]
    public async Task Save_WhenMilestoneExpires_ShouldNotifyActionStateAndHideActions()
    {
        var actionId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetTodayAsync()).ReturnsAsync((DailyCheckin)null!);
        _analyticsMock.Setup(a => a.GetTodayAnalyticsAsync())
            .ReturnsAsync(new TodayAnalytics(new MilestoneProgress { IsExpired = false }, []));
        _serviceMock.Setup(s => s.GetActiveActionsAsync())
            .ReturnsAsync([new GoalAction { Id = actionId, Title = "Test Action", TargetCountPerWeek = 5 }]);

        var vm = CreateViewModel();
        await vm.Initialization;

        vm.Description = "Valid note";

        var changedProperties = new List<string>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != null)
                changedProperties.Add(e.PropertyName);
        };

        _analyticsMock.Setup(a => a.GetTodayAnalyticsAsync())
            .ReturnsAsync(new TodayAnalytics(new MilestoneProgress { IsExpired = true }, []));

        await ((IAsyncRelayCommand)vm.SaveCommand).ExecuteAsync(null);

        vm.HasActiveActions.Should().BeTrue();
        vm.IsMilestoneActive.Should().BeFalse();
        vm.CanShowActions.Should().BeFalse();
        changedProperties.Should().Contain(nameof(vm.HasActiveActions));
        changedProperties.Should().Contain(nameof(vm.CanShowActions));
    }
    
    [TestMethod]
    public void SaveCommand_CanExecute_ShouldDependOnDescription()
    {
        var vm = CreateViewModel();

        vm.SaveCommand.CanExecute(null).Should().BeFalse();

        vm.Description = "   ";
        vm.SaveCommand.CanExecute(null).Should().BeFalse();

        vm.Description = "Valid note";
        vm.SaveCommand.CanExecute(null).Should().BeTrue();
    }
    
    private TodayViewModel CreateViewModel()
    {
        return new TodayViewModel(_serviceMock.Object, _messageMock.Object, _analyticsMock.Object);
    }
}