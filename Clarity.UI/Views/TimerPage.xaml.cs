using Clarity.UI.ViewModels;

namespace Clarity.UI.Views;

public partial class TimerPage : ContentPage
{
    public TimerPage(TimerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is TimerViewModel viewModel)
        {
            await viewModel.LoadDataAsync();
        }
    }
}
