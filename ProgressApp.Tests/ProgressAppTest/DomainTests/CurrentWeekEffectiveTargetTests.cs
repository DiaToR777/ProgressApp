using FluentAssertions;
using ProgressApp.Domain.Models.Goals;
using ProgressApp.Domain.Models.Journal;

namespace ProgressAppTest.DomainTests;

[TestClass]
public class CurrentWeekEffectiveTargetTests
{
    private static GoalAction CreateAction(Guid id, int targetPerWeek) => new()
    {
        Id = id,
        TargetCountPerWeek = targetPerWeek
    };

    private static DailyCheckin CreateCheckin(DateOnly date, Guid actionId, bool completed = true) => new()
    {
        Date = date,
        CreatedAt = date.ToDateTime(TimeOnly.MinValue),
        Result = DayResult.Success,
        Description = "",
        ActionLogs = [new ActionLog { GoalActionId = actionId, IsCompleted = completed }]
    };

    [TestMethod]
    public void GetEffectiveTargetForCurrentWeek_ShouldScaleClippedWeek()
    {
        var start = new DateOnly(2026, 12, 3);
        var today = new DateOnly(2026, 12, 6);
        var action = CreateAction(Guid.NewGuid(), 4);
        var milestone = new Milestone
        {
            StartDate = start,
            TargetDays = 14,
            Actions = [action]
        };

        var target = action.GetEffectiveTargetForCurrentWeek(milestone, today);

        target.Should().Be(3);
    }

    [TestMethod]
    public void GetEffectiveTargetForCurrentWeek_OutsideMilestone_ShouldReturnZero()
    {
        var action = CreateAction(Guid.NewGuid(), 4);
        var milestone = new Milestone
        {
            StartDate = new DateOnly(2026, 12, 14),
            TargetDays = 7,
            Actions = [action]
        };

        action.GetEffectiveTargetForCurrentWeek(milestone, new DateOnly(2026, 12, 7)).Should().Be(0);
        action.GetEffectiveTargetForCurrentWeek(milestone, new DateOnly(2026, 12, 21)).Should().Be(0);
    }

    [TestMethod]
    public void GetCurrentWeekProgress_ShouldUseCompletedLogsInsideClippedWeek()
    {
        var start = new DateOnly(2026, 12, 3);
        var today = new DateOnly(2026, 12, 6);
        var weeklyId = Guid.NewGuid();
        var weekly = CreateAction(weeklyId, 4);
        var otherId = Guid.NewGuid();
        var milestone = new Milestone
        {
            StartDate = start,
            TargetDays = 14,
            Actions = [weekly],
            Checkins =
            [
                CreateCheckin(start, weeklyId),
                CreateCheckin(start.AddDays(1), weeklyId),
                CreateCheckin(start.AddDays(1), otherId),
                CreateCheckin(start.AddDays(2), weeklyId, completed: false),
                CreateCheckin(start.AddDays(7), weeklyId)
            ]
        };

        var progress = milestone.GetCurrentWeekProgress(today);

        progress.Should().ContainSingle();
        progress[0].ActionId.Should().Be(weeklyId);
        progress[0].Completed.Should().Be(2);
        progress[0].Target.Should().Be(3);
    }

    [TestMethod]
    public void GetCurrentWeekProgress_ShouldExcludeDailyActions()
    {
        var start = new DateOnly(2026, 12, 7);
        var today = new DateOnly(2026, 12, 13);
        var daily = CreateAction(Guid.NewGuid(), 7);
        var milestone = new Milestone
        {
            StartDate = start,
            TargetDays = 7,
            Actions = [daily],
            Checkins = [CreateCheckin(start, daily.Id)]
        };

        milestone.GetCurrentWeekProgress(today).Should().BeEmpty();
    }

    [TestMethod]
    public void GetCurrentWeekProgress_OutsideMilestone_ShouldReturnEmpty()
    {
        var start = new DateOnly(2026, 12, 7);
        var weekly = CreateAction(Guid.NewGuid(), 4);
        var milestone = new Milestone
        {
            StartDate = start,
            TargetDays = 7,
            Actions = [weekly],
            Checkins = [CreateCheckin(start, weekly.Id)]
        };

        milestone.GetCurrentWeekProgress(new DateOnly(2026, 12, 21)).Should().BeEmpty();
    }

    [TestMethod]
    public void GetCurrentWeekProgress_DuplicateCheckinsSameDate_ShouldCountOnce()
    {
        var start = new DateOnly(2026, 11, 30);
        var today = new DateOnly(2026, 12, 6);
        var weeklyId = Guid.NewGuid();
        var weekly = CreateAction(weeklyId, 3);
        var milestone = new Milestone
        {
            StartDate = start,
            TargetDays = 7,
            Actions = [weekly],
            Checkins =
            [
                CreateCheckin(start, weeklyId),
                CreateCheckin(start, weeklyId)
            ]
        };

        var progress = milestone.GetCurrentWeekProgress(today);

        progress.Should().ContainSingle();
        progress[0].Completed.Should().Be(1);
        progress[0].Target.Should().Be(3);
    }
}
