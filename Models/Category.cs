using System;

namespace ToDoListApp.Models;

public class Category
{
    // Kategorinin benzersiz kimliği
    public Guid Id { get; set; }

    // Kategorinin adı (Örn: "Alışveriş")
    public string? Name { get; set; }

    // Kategorinin Rengi (Örn: "#FF5733" gibi HEX kodları tutacağız)
    public string? ColorHex { get; set; }
}