using Clarity.UI.Views;

namespace Clarity.UI;

public partial class App : Application
{
	public App(IServiceProvider serviceProvider)
	{
		InitializeComponent();

		MainPage = serviceProvider.GetRequiredService<TimerPage>();
	}
}
