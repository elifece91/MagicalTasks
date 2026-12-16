namespace ToDoListApp.Controls;

public partial class TaskMeta : ContentView
{
    // Bugün ekranı tarihi ayrı (sadece gecikmişse) gösterdiği için kapatabilir
    public static readonly BindableProperty ShowDueProperty = BindableProperty.Create(
        nameof(ShowDue), typeof(bool), typeof(TaskMeta), true,
        propertyChanged: (b, _, _) => ((TaskMeta)b).UpdateDue());

    public bool ShowDue
    {
        get => (bool)GetValue(ShowDueProperty);
        set => SetValue(ShowDueProperty, value);
    }

    private Models.TodoItem? _task;

    public TaskMeta()
    {
        InitializeComponent();
    }

    // Gizli tarih grubu FlexLayout'ta yer kaplamasın diye kabı tamamen gizlenir
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_task != null)
            _task.PropertyChanged -= OnTaskPropertyChanged;
        _task = BindingContext as Models.TodoItem;
        if (_task != null)
            _task.PropertyChanged += OnTaskPropertyChanged;
        UpdateDue();
    }

    private void OnTaskPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => UpdateDue();

    private void UpdateDue() => DueHost.IsVisible = ShowDue && _task?.HasDueDate == true;
}
