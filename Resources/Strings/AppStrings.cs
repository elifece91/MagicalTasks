using System.Globalization;

namespace ToDoListApp.Resources.Strings;

// Uygulamadaki tüm yazılar burada. Telefonun dili Türkçe ise Türkçe, değilse İngilizce gösterilir.
// Yeni bir yazı eklemek için: public static string Ornek => T("English", "Türkçe");
public static class AppStrings
{
    public static bool IsTurkish { get; } =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

    private static string T(string en, string tr) => IsTurkish ? tr : en;

    // --- Genel ---
    public static string Ok => T("OK", "Tamam");
    public static string Cancel => T("Cancel", "Vazgeç");
    public static string Save => T("Save", "Kaydet");
    public static string Delete => T("Delete", "Sil");
    public static string Add => T("Add", "Ekle");
    public static string Info => T("Info", "Bilgi");
    public static string No => T("No", "Hayır");
    public static string Continue => T("Continue", "Devam");

    // --- Ana sayfa ---
    public static string Welcome => T("Welcome", "Hoş Geldin");
    public static string PendingNone => T("You have no pending tasks today.", "Bugün bekleyen görevin yok.");
    public static string PendingOne => T("You have 1 pending task today.", "Bugün 1 bekleyen görevin var.");
    public static string PendingManyFormat => T("You have {0} pending tasks today.", "Bugün {0} bekleyen görevin var.");
    public static string NotesButton => T("📝 Notes", "📝 Notlar");
    public static string TasksButton => T("📋 Tasks", "📋 Görevler");
    public static string StreakFormat => T("🔥 {0}-day streak", "🔥 {0} günlük seri");
    public static string ManaFormat => T("✨ {0} Fairy Dust", "✨ {0} Peri Tozu");

    // --- Dönemler ---
    public static string TaskPeriods => T("Task Periods", "Görev Dönemleri");
    public static string DailyTasks => T("Daily Tasks", "Günlük Görevler");
    public static string WeeklyTasks => T("Weekly Tasks", "Haftalık Görevler");
    public static string MonthlyTasks => T("Monthly Tasks", "Aylık Görevler");
    public static string YearlyTasks => T("Yearly Tasks", "Yıllık Görevler");
    public static string DailyDesc => T("Prioritize your daily routine (1, 2, 3...)", "Günlük rutinini sırala (1, 2, 3...)");
    public static string WeeklyDesc => T("Manage your week", "Haftanı planla");
    public static string MonthlyDesc => T("Long-term monthly goals", "Aylık uzun vadeli hedefler");
    public static string YearlyDesc => T("Your biggest goals and resolutions", "En büyük hedeflerin ve kararların");
    public static string NoTasksYet => T("No tasks yet", "Henüz görev yok");
    public static string CompletedCountFormat => T("{0}/{1} completed", "{0}/{1} tamamlandı");

    public static string PeriodTitle(Models.TaskPeriod period) => period switch
    {
        Models.TaskPeriod.Weekly => WeeklyTasks,
        Models.TaskPeriod.Monthly => MonthlyTasks,
        Models.TaskPeriod.Yearly => YearlyTasks,
        _ => DailyTasks
    };

    // --- Görev listesi ---
    public static string AllFolder => T("All", "Tümü");
    public static string EmptyTasks => T("You haven't added any tasks yet.", "Henüz hiç görev eklemedin.");
    public static string NewTaskPlaceholder => T("Type a new task...", "Yeni bir görev yaz...");
    public static string AddButton => T("➕ Add", "➕ Ekle");
    public static string AddFromAll => T("➕ Add from All", "➕ Tümünden ekle");
    public static string DeleteFolder => T("🗑 Delete folder", "🗑 Klasörü sil");
    public static string ReorderHint => T("Hold a task and drag to reorder", "Sıralamak için göreve basılı tutup sürükle");
    public static string NewFolderTitle => T("New Folder", "Yeni Klasör");
    public static string NewFolderMessage => T("Type a folder name (e.g. Movies, Groceries):", "Bir klasör adı yaz (ör. Filmler, Market):");
    public static string NoMoreTasksToAdd => T("There are no other tasks to add.", "Eklenebilecek başka görev yok.");
    public static string SelectTaskToAddFormat => T("Select a task to add to {0}", "{0} klasörüne eklenecek görevi seç");
    public static string DeleteFolderTitle => T("Delete Folder", "Klasörü Sil");
    public static string DeleteFolderMessageFormat => T("Delete the folder \"{0}\"? Your tasks will stay in All.", "\"{0}\" klasörü silinsin mi? Görevlerin \"Tümü\" içinde kalır.");
    public static string ManaGain => T("+10 Fairy Dust ✨", "+10 Peri Tozu ✨");

    // Görev seçenekleri menüsü
    public static string TaskOptions => T("Task Options", "Görev Seçenekleri");
    public static string AddStar => T("⭐ Add Star", "⭐ Yıldız Ekle");
    public static string RemoveStar => T("⭐ Remove Star", "⭐ Yıldızı Kaldır");
    public static string EditTask => T("✏️ Edit Task", "✏️ Görevi Düzenle");
    public static string SetReminder => T("⏰ Reminder", "⏰ Hatırlatıcı");
    public static string DeleteTask => T("🗑 Delete Task", "🗑 Görevi Sil");

    // Görev düzenleme
    public static string EditTaskTitle => T("Edit Task", "Görevi Düzenle");
    public static string TaskNamePlaceholder => T("Task name", "Görev adı");
    public static string DetailsPlaceholder => T("Details (optional)...", "Detaylar (isteğe bağlı)...");

    // Hatırlatıcı
    public static string ReminderTitle => T("Reminder", "Hatırlatıcı");
    public static string RemoveReminder => T("Remove reminder", "Hatırlatıcıyı kaldır");
    public static string ReminderPast => T("Please choose a time in the future.", "Lütfen ileri bir zaman seç.");
    public static string NotificationsDenied => T("Notifications are turned off. You can enable them in your phone's settings.", "Bildirimler kapalı. Telefonunun ayarlarından açabilirsin.");
    public static string TaskReminderTitle => T("✨ Magical reminder", "✨ Büyülü hatırlatma");

    // --- Notlar ---
    public static string Spellbook => T("Spellbook", "Büyü Kitabı");
    public static string NotesSubtitle => T("Your magical notes & secrets", "Büyülü notların ve sırların");
    public static string NotesEmpty => T("The spellbook is empty. Write your first spell...", "Büyü kitabı boş. İlk büyünü yaz...");
    public static string SearchPlaceholder => T("🔍 Search your spells...", "🔍 Büyülerinde ara...");
    public static string WriteNewNote => T("✨ Write a New Note", "✨ Yeni Not Yaz");
    public static string DeleteScroll => T("Delete Scroll", "Parşömeni Sil");
    public static string BurnConfirmFormat => T("Are you sure you want to burn the scroll \"{0}\"?", "\"{0}\" parşömenini yakmak istediğine emin misin?");
    public static string YesBurn => T("Yes, burn it", "Evet, yak");
    public static string NewScroll => T("New Scroll", "Yeni Parşömen");
    public static string EditScroll => T("Edit Scroll", "Parşömeni Düzenle");
    public static string SaveButton => T("💾 Save", "💾 Kaydet");
    public static string NoteTitlePlaceholder => T("Title of your spell...", "Büyünün başlığı...");
    public static string NoteContentPlaceholder => T("Write your magical secrets here...", "Büyülü sırlarını buraya yaz...");

    // --- Ayarlar ---
    public static string Settings => T("Settings", "Ayarlar");
    public static string SoundEffects => T("🔊 Sound effects", "🔊 Ses efektleri");
    public static string Ambience => T("🌊 Waterfall ambience", "🌊 Şelale sesi");
    public static string AmbienceDesc => T("Relaxing forest sounds while you work", "Çalışırken rahatlatıcı orman sesleri");
    public static string DailyReminder => T("🔔 Daily reminder", "🔔 Günlük hatırlatma");
    public static string DailyReminderDesc => T("Let the fairies remind you of your tasks", "Periler sana görevlerini hatırlatsın");
    public static string ReminderTime => T("Time", "Saat");
    public static string Backup => T("💾 Backup", "💾 Yedekleme");
    public static string BackupDesc => T("Save your tasks and notes, or restore them on a new phone.", "Görevlerini ve notlarını kaydet ya da yeni telefonuna geri yükle.");
    public static string Export => T("Export", "Dışa aktar");
    public static string Import => T("Import", "İçe aktar");
    public static string ImportConfirmTitle => T("Restore Backup", "Yedeği Geri Yükle");
    public static string ImportConfirmFormat => T("All current tasks and notes will be replaced with the backup ({0} tasks, {1} notes). Continue?", "Mevcut tüm görev ve notların yedektekilerle değiştirilecek ({0} görev, {1} not). Devam edilsin mi?");
    public static string ImportSuccess => T("Backup restored ✨", "Yedek geri yüklendi ✨");
    public static string ImportFailed => T("This file could not be read. Please choose a Magical Tasks backup file.", "Bu dosya okunamadı. Lütfen bir Magical Tasks yedek dosyası seç.");
    public static string ExportShareTitle => T("Magical Tasks backup", "Magical Tasks yedeği");
    public static string RateApp => T("⭐ Rate Magical Tasks", "⭐ Magical Tasks'a puan ver");
    public static string ShowIntro => T("🧚 Show intro again", "🧚 Tanıtımı tekrar göster");
    public static string VersionFormat => "Magical Tasks v{0}";

    // --- Bildirimler ---
    public static string DailyNotifTitle => "✨ Magical Tasks";
    public static string DailyNotifPendingOne => T("The fairies are waiting for you ✨ You have 1 pending task.", "Periler seni bekliyor ✨ 1 bekleyen görevin var.");
    public static string DailyNotifPendingFormat => T("The fairies are waiting for you ✨ You have {0} pending tasks.", "Periler seni bekliyor ✨ {0} bekleyen görevin var.");
    public static string DailyNotifEmpty => T("A new day, new magic ✨ Add today's tasks.", "Yeni bir gün, yeni büyüler ✨ Bugünün görevlerini ekle.");

    // --- Puanlama ---
    public static string ReviewTitle => T("Enjoying Magical Tasks? ✨", "Magical Tasks'ı sevdin mi? ✨");
    public static string ReviewMessage => T("Your rating helps more people discover the magic. It only takes a moment!", "Puanın, büyüyü daha çok kişinin keşfetmesine yardım eder. Sadece birkaç saniye sürer!");
    public static string RateNow => T("Rate now ⭐", "Şimdi puan ver ⭐");
    public static string Later => T("Later", "Sonra");

    // --- Tanıtım ---
    public static string Onb1Title => T("Welcome to the enchanted forest", "Büyülü ormana hoş geldin");
    public static string Onb1Text => T("Magical Tasks turns your to-do list into a little fairy tale.", "Magical Tasks yapılacaklar listeni küçük bir masala dönüştürür.");
    public static string Onb2Title => T("Organize your days", "Günlerini düzenle");
    public static string Onb2Text => T("Add daily, weekly, monthly and yearly tasks. Tick them off to collect Fairy Dust ✨ and keep your streak alive 🔥", "Günlük, haftalık, aylık ve yıllık görevler ekle. Tamamladıkça Peri Tozu topla ✨ ve serini bozma 🔥");
    public static string Onb3Title => T("Your spellbook", "Büyü kitabın");
    public static string Onb3Text => T("Keep your notes and secrets in your spellbook. The fairies can remind you of your tasks every day.", "Notlarını ve sırlarını büyü kitabında sakla. Periler her gün görevlerini sana hatırlatabilir.");
    public static string Next => T("Next", "İleri");
    public static string Skip => T("Skip", "Geç");
    public static string Begin => T("Start the magic ✨", "Büyü başlasın ✨");
}
