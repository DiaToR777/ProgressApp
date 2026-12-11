using Moq;
using ProgressApp.Application.Services;
using ProgressApp.Domain.Interfaces.IRepository;
using ProgressApp.Domain.Models.Goals;
using ProgressApp.Domain.Models.Journal;

namespace ProgressAppTest.ServiceTests;

[TestClass]
public class MilestoneConsistencyCalculationTests
{
    private AnalyticsService _analyticsService = null!;
    
    private Mock<IAnalyticsRepository>  _analyticsRepository = null!;
    private Mock<IUserRepository>  _userRepository = null!;
    private Mock<IGoalRepository>  _goalRepository = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        _analyticsRepository = new();
        _userRepository = new();
        _goalRepository = new();
        
        _analyticsService = new AnalyticsService(_analyticsRepository.Object, _userRepository.Object, _goalRepository.Object);
    }
    
        private static GoalAction CreateAction(Guid id, int targetPerWeek) => new()
        {
            Id = id,
            TargetCountPerWeek = targetPerWeek
        };

        private static DailyCheckin CreateCheckin(DateOnly date, params (Guid actionId, bool completed)[] logs) => new()
        {
            Date = date,
            CreatedAt = date.ToDateTime(TimeOnly.MinValue),
            Result = DayResult.Success,
            Description = "",
            ActionLogs = logs.Select(l => new ActionLog
            {
                GoalActionId = l.actionId,
                IsCompleted = l.completed
            }).ToList()
        };
        
        [TestMethod]
        public void WeeklyAction_MissedSundayCheckin_ShouldStillCountCompletedWeek()
        {
            var start = new DateOnly(2026, 11, 30);
            var sunday = new DateOnly(2026, 12, 6);

            var weeklyActionId = Guid.NewGuid();

            var weeklyAction = CreateAction(id: weeklyActionId, targetPerWeek: 3);

            var milestone = new Milestone
            {
                Id = Guid.NewGuid(),
                StartDate = start,
                TargetDays = 7,
                Actions = new List<GoalAction> { weeklyAction },
                Checkins = new List<DailyCheckin>
                {
                    CreateCheckin(start, (weeklyActionId, true)),             
                    CreateCheckin(start.AddDays(2), (weeklyActionId, true)), 
                    CreateCheckin(start.AddDays(4), (weeklyActionId, true))   
                }
            };

            var progress = CalculateProgress(milestone, sunday);

            Assert.AreEqual(100.0, progress.ConsistencyPercent, 0.1);
        }
        
        [TestMethod]
        public void WeeklyAction_SundayCheckinWithoutWeeklyLog_ShouldCountWeeklyAction()
        {
            var start = new DateOnly(2026, 11, 30); 
            var sunday = new DateOnly(2026, 12, 6); 

            var  dailyActionId = Guid.NewGuid();
            var  weeklyActionId = Guid.NewGuid();
            
            
            var dailyAction = CreateAction(id: dailyActionId, targetPerWeek: 7);
            var weeklyAction = CreateAction(id: weeklyActionId, targetPerWeek: 2);

            var checkins = new List<DailyCheckin>();
            for (int i = 0; i < 7; i++)
            {
                var date = start.AddDays(i);
                    
                var dailyDone = i != 0;
                if (i == 1 || i == 3)
                    checkins.Add(CreateCheckin(date, (dailyActionId, dailyDone), (weeklyActionId, true)));
                else
                    checkins.Add(CreateCheckin(date, (dailyActionId, dailyDone)));
            }

            var milestone = new Milestone
            {
                Id = Guid.NewGuid(),
                StartDate = start,
                TargetDays = 7,
                Actions = new List<GoalAction> { dailyAction, weeklyAction },
                Checkins = checkins
            };

            var progress = CalculateProgress(milestone, sunday);

            Assert.AreEqual(87.5, progress.ConsistencyPercent, 0.1);
        }
        
        [TestMethod]
        public void WeeklyAction_MidWeekStart_ShouldClipWindowAndScaleTarget()
        {
            var thursday = new DateOnly(2026, 12, 3);
            var sunday = new DateOnly(2026, 12, 6);

            var  weeklyActionId = Guid.NewGuid();
            
            
            var weeklyAction = CreateAction(id: weeklyActionId, targetPerWeek: 4);

            var milestone = new Milestone
            {
                Id = Guid.NewGuid(),
                StartDate = thursday,
                TargetDays = 14,
                Actions = new List<GoalAction> { weeklyAction },
                Checkins = new List<DailyCheckin>
                {
                    CreateCheckin(thursday, (weeklyActionId, true)),            
                    CreateCheckin(thursday.AddDays(1), (weeklyActionId, true)), 
                    CreateCheckin(thursday.AddDays(2), (weeklyActionId, true))
                }
            };

            var progress = CalculateProgress(milestone, sunday);

            Assert.AreEqual(100.0, progress.ConsistencyPercent, 0.1);
        }
        
        [TestMethod]
        public void WeeklyAction_PartialCompletion_ShouldCalculateProportionalScore()
        {
            var start = new DateOnly(2026, 11, 30);
            var sunday = new DateOnly(2026, 12, 6); 

            var weeklyActionId = Guid.NewGuid();
            
            var weeklyAction = CreateAction(id: weeklyActionId, targetPerWeek: 3);

            var milestone = new Milestone
            {
                Id = Guid.NewGuid(),
                StartDate = start,
                TargetDays = 7,
                Actions = new List<GoalAction> { weeklyAction },
                Checkins = new List<DailyCheckin>
                {
                    CreateCheckin(start, (weeklyActionId, true)),            
                    CreateCheckin(start.AddDays(3), (weeklyActionId, true))  
                }
            };

            var progress = CalculateProgress(milestone, sunday);

            // 2 / 3 * 100 = 66.7%
            Assert.AreEqual(66.7, progress.ConsistencyPercent, 0.1);
        }
        
        [TestMethod]
        public void WeeklyAction_OverTarget_ShouldCapAt100Percent()
        {
            var start = new DateOnly(2026, 11, 30); 
            var sunday = new DateOnly(2026, 12, 6); 

            var weeklyActionId = Guid.NewGuid();
            
            var weeklyAction = CreateAction(id: weeklyActionId, targetPerWeek: 2);

            var milestone = new Milestone
            {
                Id = Guid.NewGuid(),
                StartDate = start,
                TargetDays = 7,
                Actions = [weeklyAction],
                Checkins = Enumerable.Range(0, 5)
                    .Select(d => CreateCheckin(start.AddDays(d), (weeklyActionId, true)))
                    .ToList()
            };

            var progress = CalculateProgress(milestone, sunday);

            Assert.AreEqual(100.0, progress.ConsistencyPercent, 0.1);
        }
        
        private MilestoneProgress CalculateProgress(Milestone milestone, DateOnly today)
        {
            return _analyticsService.CalculateMilestoneProgress(milestone, today);
        }
}