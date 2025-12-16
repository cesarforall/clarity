using Clarity.Core.Models;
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

    private void OnTagsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BindingContext is TimerViewModel viewModel)
        {
            viewModel.SelectedTags.Clear();
            foreach (var item in e.CurrentSelection)
            {
                if (item is Tag tag)
                {
                    viewModel.SelectedTags.Add(tag);
                }
            }
        }
    }
}
