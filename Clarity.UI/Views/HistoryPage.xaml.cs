using Clarity.Core.Models;
using Clarity.UI.ViewModels;

namespace Clarity.UI.Views;

public partial class HistoryPage : ContentPage
{
    public HistoryPage(HistoryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is HistoryViewModel viewModel)
        {
            await viewModel.LoadDataAsync();
        }
    }

    private async void OnContextMenuClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is HistoryTaskItem task)
        {
            var action = await DisplayActionSheet("Opciones", "Cancelar", null, "Editar", "Eliminar", "Categorizar");

            if (BindingContext is HistoryViewModel viewModel)
            {
                switch (action)
                {
                    case "Editar":
                        await viewModel.EditTaskCommand.ExecuteAsync(task);
                        break;
                    case "Eliminar":
                        await viewModel.DeleteTaskCommand.ExecuteAsync(task);
                        break;
                    case "Categorizar":
                        await viewModel.RecategorizeTaskCommand.ExecuteAsync(task);
                        break;
                }
            }
        }
    }
}
