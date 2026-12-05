using ProgressApp.Domain.Interfaces.IRepository;
using ProgressApp.Domain.Interfaces.IService;
using ProgressApp.Domain.Exceptions;
using ProgressApp.Domain.Models.Goals;
using ProgressApp.Domain.Models.Heatmap;
using ProgressApp.Domain.Models.Journal;
using Serilog;

namespace ProgressApp.Application.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly IAnalyticsRepository _analyticsRepository;
        private readonly IUserRepository _userRepository;
        private readonly IGoalRepository _goalRepository;

        private const double SuccessThresholdPercent = 70;

        public AnalyticsService(IAnalyticsRepository analyticsRepository,
            IUserRepository userRepository, IGoalRepository goalRepository)
        {
            _userRepository = userRepository;
            _goalRepository = goalRepository;
            _analyticsRepository = analyticsRepository;
        }

        public async Task<DateTime?> GetFirstEntryDateAsync()
        {
            try
            {
                var firstEntry = await _analyticsRepository.GetFirstEntryDateAsync();

                Log.Debug("AnalyticsService: First entry date: {Date}", firstEntry?.Date);
                return firstEntry?.Date;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "AnalyticsService: Failed to get first entry date.");
                throw new AppException("Msg_ErrorLoadingHeatmapData", isCritical: true);
                //TODO Custom ServiceResult 
            }
        }

        public async Task<List<DayCell>> GetHeatmapCellsAsync(DateTime from, DateTime to)
        {
            try
            {
                var entries = await _analyticsRepository.GetEntriesByDateRangeAsync(from, to);
                var lookup = entries.ToDictionary(e => e.Date.Date);

                var cells = new List<DayCell>();
                for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
                {
                    var entry = lookup.GetValueOrDefault(date);

                    double? score = null;
                    if (entry != null)
                    {
                        score = entry.ActionLogs.Count > 0
                            ? (double)entry.ActionLogs.Count(l => l.IsCompleted) / entry.ActionLogs.Count
                            : entry.Result switch
                            {
                                DayResult.Success => 1.0,
                                DayResult.PartialSuccess => 0.5,
                                DayResult.Relapse => 0.0,
                                _ => (double?)null
                            };
                    }

                    cells.Add(new DayCell
                    {
                        Date = date,
                        Result = entry?.Result,
                        Description = entry?.Description,
                        Score = score,
                        ActionLogs = entry?.ActionLogs
                            .Select(l => new ActionLogInfo { Title = l.GoalAction.Title, IsCompleted = l.IsCompleted })
                            .ToList() ?? new List<ActionLogInfo>()
                    });
                }

                Log.Debug("AnalyticsService: Fetched {Count} heatmap cells from {From} to {To}.",
                    cells.Count, from.ToShortDateString(), to.ToShortDateString());
                return cells;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "AnalyticsService: Failed to get heatmap cells from {From} to {To}.", from, to);
                throw new AppException("Msg_ErrorLoadingHeatmapData", isCritical: true);
            }
        }

        public async Task<int> GetCurrentStreakAsync()
        {
            try
            {
                var entries = await _analyticsRepository.GetEntriesForStreakAsync();

                var streak = CalculateCurrentStreak(entries.Select(e => (e.Date, e.Result)));
                Log.Debug("AnalyticsService: Current streak: {Streak} days.", streak);
                return streak;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "AnalyticsService: Failed to calculate current streak.");
                throw new AppException("Msg_ErrorLoadingStreak", isCritical: true);
            }
        }

        private int CalculateCurrentStreak(IEnumerable<(DateTime Date, DayResult Result)> entries)
        {
            var entriesList = entries.ToList();
            if (!entriesList.Any()) return 0;

            var today = DateTime.Today;

            if (entriesList[0].Date.Date < today.AddDays(-1))
                return 0;

            int streak = 0;
            DateTime expectedDate = entriesList[0].Date.Date;

            foreach (var entry in entriesList)
            {
                if (entry.Result == DayResult.Relapse)
                    break;

                if (entry.Date.Date == expectedDate)
                {
                    streak++;
                    expectedDate = expectedDate.AddDays(-1);
                }
                else if (entry.Date.Date < expectedDate)
                    break;
            }

            return streak;
        }

        public async Task<MilestoneProgress?> GetActiveMilestoneProgressAsync()
        {
            try
            {
                var user = await _userRepository.GetUserAsync();
                if (user == null) return null;

                var goal = await _goalRepository.GetActiveGoalAsync(user.Id);
                if (goal == null) return null;

                var milestone = await _goalRepository.GetActiveMilestoneAsync(goal.Id);
                if (milestone == null) return null;

                var today = DateTime.Today;

                return CalculateMilestoneProgress(milestone, today);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to calculate milestone progress.");
                throw new AppException("Msg_ErrorLoadingGoalProgress", isCritical: true);
            }
        }

        internal MilestoneProgress CalculateMilestoneProgress(Milestone milestone, DateTime today)
        {
            var todayDate = today.Date;
            
            var milestoneStart = milestone.StartDate.Date;
            
            var milestoneEnd = milestone.TargetDays > 0
                ? milestoneStart.AddDays(milestone.TargetDays - 1)
                : milestoneStart;

            var daysElapsed = (todayDate - milestoneStart).Days + 1;
            
            daysElapsed = Math.Clamp(daysElapsed, 0, milestone.TargetDays);

            var daysCompletionPercent = milestone.TargetDays > 0
                ? Math.Clamp(Math.Round((double)daysElapsed / milestone.TargetDays * 100, 1), 0, 100)
                : 0;

            var effectiveEnd = todayDate < milestoneEnd ? todayDate : milestoneEnd;
            var allCheckins = milestone.Checkins.ToList();
            var checkinsByDate = allCheckins
                .GroupBy(c => c.Date.Date)
                .ToDictionary(g => g.Key, g => g.First());

            var dailyActions = milestone.Actions.Where(a => a.TargetCountPerWeek >= 7).ToList();
            var weeklyActions = milestone.Actions.Where(a => a.TargetCountPerWeek < 7).ToList();

            double dailyScore = 0;
            double dailyWeight = 0;

            if (daysElapsed > 0 && dailyActions.Count > 0)
            {
                for (var date = milestoneStart; date <= effectiveEnd; date = date.AddDays(1))
                {
                    dailyWeight += 1.0;
                    if (checkinsByDate.TryGetValue(date, out var checkin))
                    {
                        dailyScore += CalculateDailyScoreForDay(checkin, dailyActions);
                    }
                }
            }

            var (weeklyScore, weeklyWeight) = CalculateWeeklyScore(
                milestoneStart,
                milestoneEnd,
                todayDate,
                weeklyActions,
                allCheckins);

            var totalScore = dailyScore + weeklyScore;
            var totalDenominator = dailyWeight + weeklyWeight;

            var consistencyPercent = totalDenominator > 0
                ? Math.Round(totalScore / totalDenominator * 100, 1)
                : 0;

            var isExpired = todayDate > milestoneEnd;
            var clampedConsistency = Math.Clamp(consistencyPercent, 0, 100);

            return new MilestoneProgress
            {
                MilestoneId = milestone.Id,
                TargetDays = milestone.TargetDays,
                DaysElapsed = daysElapsed,
                DaysCompletionPercent = daysCompletionPercent,
                ConsistencyPercent = clampedConsistency,
                IsExpired = isExpired,
                SuggestedStatus = clampedConsistency >= SuccessThresholdPercent
                    ? MilestoneStatus.Success
                    : MilestoneStatus.Fail
            };
        }

        private static double CalculateDailyScoreForDay(DailyCheckin checkin, List<GoalAction> dailyActions)
        {
            if (checkin.ActionLogs.Count == 0)
            {
                return checkin.Result switch
                {
                    DayResult.Success => 1.0,
                    DayResult.PartialSuccess => 0.5,
                    _ => 0.0
                };
            }

            var completedDailyCount = checkin.ActionLogs
                .Count(l => l.IsCompleted && dailyActions.Any(a => a.Id == l.GoalActionId));

            return (double)completedDailyCount / dailyActions.Count;
        }

        private static (double Score, double Weight) CalculateWeeklyScore(
            DateTime milestoneStart,
            DateTime milestoneEnd,
            DateTime todayDate,
            List<GoalAction> weeklyActions,
            List<DailyCheckin> allCheckins)
        {
            if (weeklyActions.Count == 0 || milestoneEnd < milestoneStart)
                return (0, 0);

            var diffToMonday = ((int)milestoneStart.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var currentWeekMonday = milestoneStart.AddDays(-diffToMonday);

            double totalWeeklyScore = 0;
            double totalWeeklyWeight = 0;

            while (currentWeekMonday <= milestoneEnd)
            {
                var currentWeekSunday = currentWeekMonday.AddDays(6);

                var periodStart = currentWeekMonday < milestoneStart ? milestoneStart : currentWeekMonday;
                var periodEnd = currentWeekSunday > milestoneEnd ? milestoneEnd : currentWeekSunday;

                if (periodEnd <= todayDate)
                {
                    var daysInPeriod = (periodEnd - periodStart).Days + 1;
                    double periodScoreSum = 0;

                    foreach (var action in weeklyActions)
                    {
                        var scaledTarget = (int)Math.Ceiling(action.TargetCountPerWeek * daysInPeriod / 7.0);
                        var effectiveTarget = Math.Clamp(scaledTarget, 1, daysInPeriod);

                        var completed = allCheckins
                            .Where(c => c.Date.Date >= periodStart && c.Date.Date <= periodEnd)
                            .SelectMany(c => c.ActionLogs)
                            .Count(l => l.GoalActionId == action.Id && l.IsCompleted);

                        periodScoreSum += Math.Min(1.0, (double)completed / effectiveTarget);
                    }

                    totalWeeklyScore += periodScoreSum / weeklyActions.Count;
                    totalWeeklyWeight += 1.0;
                }

                currentWeekMonday = currentWeekMonday.AddDays(7);
            }

            return (totalWeeklyScore, totalWeeklyWeight);
        }

      
    }
}