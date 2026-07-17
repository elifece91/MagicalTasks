using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;

namespace ToDoListApp.ViewModels;

public partial class AddTaskViewModel : ObservableObject
{
    [ObservableProperty]
    private string? _taskTitle;

    [ObservableProperty]
    private string? _taskDescription;

    [ObservableProperty]
    private TaskPeriod _selectedPeriod;

    [ObservableProperty]
    private string? _categoryName; // Örn: Film, Ödev

    [ObservableProperty]
    private int _priorityValue; // Sıra numarası veya Yıldız sayısı

    // Kullanıcının ekrandan seçebilmesi için periyotları (Günlük, Haftalık) listeye dönüştürüyoruz
    public List<TaskPeriod> Periods { get; } = Enum.GetValues(typeof(TaskPeriod)).Cast<TaskPeriod>().ToList();

    [RelayCommand]
    private async Task SaveTaskAsync()
    {
        // Burada ileride (Aşama 7) görevimizi SQLite veritabanına kaydedeceğiz.
        // Şimdilik işlemi tamamlayıp önceki sayfaya dönmesini sağlıyoruz.
        await Shell.Current.GoToAsync("..");
    }
}
