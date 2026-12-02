using Avalonia.Controls;

namespace Kinora.Views;

public partial class StatisticsView : UserControl
{
    public StatisticsView()
    {
        InitializeComponent();
        // As wide as the window: the cards wrap to as many columns as fit
        SizeChanged += (_, e) => Page.Width = Math.Max(0, e.NewSize.Width - Page.Margin.Left - Page.Margin.Right);
    }
}
