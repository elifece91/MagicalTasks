namespace ToDoListApp.Controls;

public partial class TaskMeta : ContentView
{
    // Bugün ekranı tarihi ayrı (sadece gecikmişse) gösterdiği için kapatabilir
    public static readonly BindableProperty ShowDueProperty = BindableProperty.Create(
        nameof(ShowDue), typeof(bool), typeof(TaskMeta), true,
        propertyChanged: (b, _, n) => ((TaskMeta)b).DueHost.IsVisible = (bool)n);

    public bool ShowDue
    {
        get => (bool)GetValue(ShowDueProperty);
        set => SetValue(ShowDueProperty, value);
    }

    public TaskMeta()
    {
        InitializeComponent();
    }
}
