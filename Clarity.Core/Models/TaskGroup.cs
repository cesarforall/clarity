using System.Collections.ObjectModel;

namespace Clarity.Core.Models;

public class TaskGroup
{
    public string Date { get; set; } = string.Empty;
    public ObservableCollection<HistoryTaskItem> Tasks { get; set; } = new();
}
