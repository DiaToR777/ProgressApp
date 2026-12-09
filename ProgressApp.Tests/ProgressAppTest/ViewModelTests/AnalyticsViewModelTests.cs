using FluentAssertions;
using Moq;
using ProgressApp.Domain.Interfaces.IService;
using ProgressApp.Domain.Models.Heatmap;
using ProgressApp.WpfUI.Services;
using ProgressApp.WpfUI.ViewModels.Analytics;
using ProgressApp.WpfUI.ViewModels.Analytics.Enums;
using ProgressApp.WpfUI.ViewModels.Analytics.Heatmap;

namespace ProgressAppTest.ViewModelTests;

[TestClass]
public sealed class AnalyticsViewModelTests
{
    private Mock<IServiceProvider> _spMock;

    [TestInitialize]
    public void TestInit()
    {
        _spMock = new Mock<IServiceProvider>();
    }

    [TestMethod]
    public async Task SelectedViewOption_ChangeToHeatmap_ShouldSwitchView()
    {
        var analyticsMock = new Mock<IAnalyticsService>();
        var msgMock = new Mock<IMessageService>();

        analyticsMock.Setup(a => a.GetFirstEntryDateAsync()).ReturnsAsync(DateOnly.FromDateTime(DateTime.Today));
        analyticsMock.Setup(a => a.GetHeatmapCellsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
               .ReturnsAsync(new List<DayCell>());

        var heatmapVm = new HeatmapViewModel(analyticsMock.Object, msgMock.Object);

        _spMock.Setup(sp => sp.GetService(typeof(HeatmapViewModel)))
               .Returns(heatmapVm);

        var vm = new AnalyticsViewModel(_spMock.Object);

        vm.SelectedViewOption = AnalyticsMode.Heatmap;

        await vm.UpdateViewCommand.ExecuteAsync(AnalyticsMode.Heatmap);

        vm.CurrentAnalyticsView.Should().NotBeNull("because UpdateView should have completed");
        vm.CurrentAnalyticsView.Should().BeSameAs(heatmapVm);
    }
}