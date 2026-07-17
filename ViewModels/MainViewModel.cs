using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using ToDoListApp.Models;

namespace ToDoListApp.ViewModels;

// Aşçımız sihirli paketi (ObservableObject) kullanıyor
public partial class MainViewModel : ObservableObject
{
    // Ekranda listelenecek görevleri tutan "Gözlemlenebilir" özel liste
    [ObservableProperty]
    private ObservableCollection<TodoItem> _tasks = new();

    // Kullanıcının yeni görev eklerken kutuya yazacağı metin
    [ObservableProperty]
    private string _newTaskTitle = string.Empty;
}
