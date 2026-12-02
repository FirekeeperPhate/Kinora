using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Kinora.ViewModels;

/// <summary>The Statistics page (issue 13): counted again each time it opens.</summary>
public partial class MainWindowViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowLibrary))]
    public partial StatisticsViewModel? Statistics { get; private set; }

    [RelayCommand]
    private void OpenStatistics()
    {
        Remember(new StatisticsPage());
        var old = Statistics;
        Statistics = new StatisticsViewModel(this, _s);
        old?.Dispose();
        CloseCalendar();
        CloseDetail();
        ClosePerson();
    }

    private void CloseStatistics()
    {
        var old = Statistics;
        Statistics = null;
        old?.Dispose();
    }
}
