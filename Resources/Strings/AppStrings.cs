using System.Globalization;

namespace ToDoListApp.Resources.Strings;

// Uygulamadaki tüm yazılar burada. Telefonun dili Türkçe ise Türkçe, değilse İngilizce gösterilir.
// Yeni bir yazı eklemek için: public static string Ornek => T("English", "Türkçe");
public static class AppStrings
{
    public static bool IsTurkish { get; } =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

    private static string T(string en, string tr) => IsTurkish ? tr : en;

    // Tarih ve gün adları için kullanılan kültür (yazıların diliyle uyumlu olsun)
    public static CultureInfo Culture { get; } =
        IsTurkish ? new CultureInfo("tr-TR") : CultureInfo.CurrentCulture;

    // Haftanın günleri, dile göre ilk günden başlayarak (Türkçe'de Pazartesi)
    public static IEnumerable<DayOfWeek> WeekOrder()
    {
        int first = (int)Culture.DateTimeFormat.FirstDayOfWeek;
        for (int i = 0; i < 7; i++)
            yield return (DayOfWeek)((first + i) % 7);
    }

    // "Bugün", "Yarın", "Dün" ya da "20 Ara Cum"
    public static string RelativeDay(DateTime date)
    {
        var diff = (date.Date - DateTime.Today).Days;
        return diff switch
        {
            0 => T("Today", "Bugün"),
            1 => T("Tomorrow", "Yarın"),
            -1 => T("Yesterday", "Dün"),
            _ => date.Year == DateTime.Today.Year
                ? date.ToString("d MMM ddd", Culture)
                : date.ToString("d MMM yyyy", Culture)
        };
    }

    public static string Greeting()
    {
        int h = DateTime.Now.Hour;
        if (h >= 5 && h < 12) return T("Good morning", "Günaydın");
        if (h >= 12 && h < 18) return T("Good afternoon", "İyi günler");
        if (h >= 18 && h < 23) return T("Good evening", "İyi akşamlar");
        return T("Good night", "İyi geceler");
    }

    public static string TodayDateText => DateTime.Today.ToString("d MMMM dddd", Culture);

    // --- Sekmeler ---
    public static string TabToday => T("Today", "Bugün");
    public static string TabTasks => T("Tasks", "Görevler");
    public static string TabSpellbook => T("Spellbook", "Büyü Kitabı");
    public static string TabGarden => T("Garden", "Bahçe");
    public static string TabSettings => T("Settings", "Ayarlar");

    // --- Bugün ekranı ---
    public static string SectionOverdue => T("Overdue", "Gecikenler");
    public static string SectionToday => T("Due today", "Bugün yapılacaklar");
    public static string SectionRoutine => T("Daily routine", "Günlük rutin");
    public static string SectionWeek => T("This week", "Bu hafta");
    public static string TodayProgressFormat => T("{0}/{1} done today", "Bugün {0}/{1} tamamlandı");
    public static string TodayFresh => T("✨ A new day, new magic", "✨ Yeni bir gün, yeni büyüler");
    public static string TodayAllDone => T("All of today's magic is done! 🧚", "Bugünün tüm büyüleri tamam! 🧚");
    public static string TodayEmpty => T("No spells for today yet.\nAdd your first task below ✨", "Bugün için henüz bir büyü yok.\nİlk görevini aşağıdan ekle ✨");
    public static string TodayAddPlaceholder => T("Add a task for today...", "Bugün için bir görev ekle...");

    // --- Geri al ---
    public static string TaskDeleted => T("Task deleted", "Görev silindi");
    public static string Undo => T("Undo", "Geri al");

    // --- Görev düzenleyici ---
    public static string NewTask => T("New Task", "Yeni Görev");
    public static string Repeat => T("Repeat", "Tekrar");
    public static string RepeatDaysHint => T("Which days? (none selected = every day)", "Hangi günler? (hiçbiri seçili değilse her gün)");
    public static string DueDateLabel => T("Due date", "Son tarih");
    public static string NoDate => T("No date", "Tarih yok");
    public static string TodayShort => T("Today", "Bugün");
    public static string TomorrowShort => T("Tomorrow", "Yarın");
    public static string NextWeek => T("Next week", "Gelecek hafta");
    public static string PickDate => T("Pick a date", "Tarih seç");
    public static string ReminderDailyHint => T("Repeats every day at this time", "Her gün bu saatte hatırlatır");
    public static string ReminderDaysHint => T("Repeats on the selected days at this time", "Seçili günlerde bu saatte hatırlatır");
    public static string ReminderWeeklyHint => T("Repeats every week on this day and time", "Her hafta bu gün ve saatte hatırlatır");
    public static string SubtasksLabel => T("Steps", "Adımlar");
    public static string AddSubtaskPlaceholder => T("Add a step...", "Bir adım ekle...");
    public static string FoldersLabel => T("Folders", "Klasörler");
    public static string Important => T("⭐ Important", "⭐ Önemli");
    public static string DetailsLabel => T("Details", "Detaylar");
    public static string AutoSaveHint => T("Changes are saved automatically ✨", "Değişiklikler otomatik kaydedilir ✨");
    public static string TaskNameRequired => T("Please give your task a name.", "Lütfen görevine bir ad ver.");

    public static string PeriodChipLabel(Models.TaskPeriod period) => period switch
    {
        Models.TaskPeriod.Daily => T("Every day", "Her gün"),
        Models.TaskPeriod.Weekly => T("Every week", "Her hafta"),
        Models.TaskPeriod.Monthly => T("Every month", "Her ay"),
        Models.TaskPeriod.Yearly => T("Every year", "Her yıl"),
        _ => T("Once", "Tek sefer")
    };

    // --- Tamamlananları gizle/göster ---
    public static string ShowCompletedFormat => T("✓ {0} done · show", "✓ {0} tamamlandı · göster");
    public static string HideCompleted => T("✓ Hide completed", "✓ Tamamlananları gizle");

    // --- Genel ---
    public static string Ok => T("OK", "Tamam");
    public static string Cancel => T("Cancel", "Vazgeç");
    public static string Save => T("Save", "Kaydet");
    public static string Delete => T("Delete", "Sil");
    public static string SearchTasksPlaceholder => T("Search all tasks...", "Tüm görevlerde ara...");
    public static string NoSearchResults => T("No spell matches that word", "Bu kelimeyle eşleşen bir büyü yok");
    public static string StatsTitle => T("Spell Journal", "Büyü Günlüğü");
    public static string StatsOpen => T("Open the Spell Journal", "Büyü Günlüğünü aç");
    public static string StatsThisWeek => T("this week", "bu hafta");
    public static string StatsThisMonth => T("this month", "bu ay");
    public static string StatsTotal => T("all time", "toplam");
    public static string StatsStreak => T("day streak", "günlük seri");
    public static string StatsBestStreak => T("best streak", "en uzun seri");
    public static string StatsPerfectDays => T("perfect days", "kusursuz gün");
    public static string StatsLast7 => T("Last 7 days", "Son 7 gün");
    public static string StatsStarMap => T("Star Map", "Yıldız Haritası");
    public static string StatsStarMapDesc => T("The last 4 weeks. Every busy day lights a star.", "Son 4 hafta. Görev tamamladığın her gün bir yıldız parlar.");
    public static string StatsWeekUpFormat => T("{0} more than this time last week ✨", "Geçen haftanın bu zamanından {0} fazla ✨");
    public static string StatsWeekDownFormat => T("{0} fewer than this time last week, you can catch up!", "Geçen haftanın bu zamanından {0} eksik, yetişebilirsin!");
    public static string StatsWeekSame => T("Same pace as last week, keep the magic going", "Geçen haftayla aynı tempo, büyü sürsün");
    public static string StatsStartHint => T("Complete a task to light your first star", "İlk yıldızını yakmak için bir görev tamamla");
    public static string StatsBestDayFormat => T("Brightest day: {0} · {1} tasks", "En parlak gün: {0} · {1} görev");
    public static string StatsActiveDaysFormat => T("{0} active days recorded", "{0} aktif gün kaydedildi");
    public static string WidgetTitle => T("Today's spells", "Bugünün büyüleri");
    public static string WidgetAllDone => T("All of today's spells are done! 🧚", "Bugünün tüm büyüleri tamam! 🧚");
    public static string WidgetNothing => T("A quiet day. Tap to add a spell ✨", "Sakin bir gün. Büyü eklemek için dokun ✨");
    public static string WidgetMoreFormat => T("+{0} more", "+{0} görev daha");
    public static string WidgetNewDay => T("A new day dawned ✨ Tap to see your spells", "Yeni bir gün doğdu ✨ Büyülerini görmek için dokun");
    public static string VitalityTitle => T("Tree's life", "Ağacın canlılığı");
    public static string VitalityHint => T("Each day without a task, your tree fades a little. Every task brings it back to life, and magic water helps too.",
                                           "Görev yapmadığın her gün ağacın biraz solar. Her görev onu canlandırır, sihirli su da yardım eder.");
    public static string MoodRadiant => T("Radiant", "Işıl ışıl");
    public static string MoodThirsty => T("Thirsty", "Susamış");
    public static string MoodWilting => T("Wilting", "Kuruyor");
    public static string MoodDormant => T("Deep sleep", "Derin uykuda");
    public static string MoodResting => T("Winter rest", "Kış uykusu");
    public static string MoodRadiantDesc => T("Your tree is healthy and happy. Keep it glowing with a task today.", "Ağacın sağlıklı ve mutlu. Bugün bir görevle ışığını koru.");
    public static string MoodThirstyDesc => T("No spells were cast for a day. Its leaves are losing their glow.", "Bir gündür büyü yapılmadı, yaprakların ışığı soluyor.");
    public static string MoodWiltingDesc => T("Leaves are falling! Complete a task or water it with magic water.", "Yapraklar dökülüyor! Bir görev yap ya da sihirli suyla sula.");
    public static string MoodDormantDesc => T("Your tree fell asleep. Its growth is safe; complete tasks or water it to wake it up.", "Ağacın uykuya daldı. Büyümesi kaybolmadı; görev yaparak ya da sulayarak onu uyandır.");
    public static string MoodRestingDesc => T("Winter rest is on for today. Your tree won't fade today and wakes up tomorrow.", "Kış uykusu bugün açık. Ağacın bugün solmayacak, yarın uyanacak.");
    public static string WaterButtonFormat => T("Magic water · {0}", "Sihirli su · {0}");
    public static string WaterFull => T("Your tree is already full of life ✨", "Ağacın zaten canlılıkla dolu ✨");
    public static string WaterNotEnoughFormat => T("You need {0} Fairy Dust. Complete tasks to earn more!", "{0} Peri Tozu gerekiyor. Görev tamamlayarak kazanabilirsin!");
    public static string VacationLabel => T("Winter rest (holiday mode)", "Kış uykusu (tatil modu)");
    public static string VacationDesc => T("Can't cast spells today? Your tree won't fade today. It turns off by itself tomorrow.", "Bugün görev yapamayacak mısın? Ağacın bugün solmaz. Yarın kendiliğinden kapanır.");
    public static string RestLeftFormat => T("Free this month: {0}/{1}", "Bu ay kalan ücretsiz hak: {0}/{1}");
    public static string RestNeedAd => T("No free days left this month. Watch an ad to rest today.", "Bu ayki ücretsiz hakların bitti. Bugün için reklam izleyerek açabilirsin.");
    public static string RestOnToday => T("On for today · turns off tomorrow", "Bugün açık · yarın kendiliğinden kapanır");
    public static string SwipeComplete => T("Done", "Tamam");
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
    public static string StreakFormat => T("{0}-day streak", "{0} günlük seri");
    public static string ManaFormat => T("{0} Fairy Dust", "{0} Peri Tozu");

    // --- Dönemler ---
    public static string TaskPeriods => T("Task Periods", "Görev Dönemleri");
    public static string DailyTasks => T("Daily Tasks", "Günlük Görevler");
    public static string WeeklyTasks => T("Weekly Tasks", "Haftalık Görevler");
    public static string MonthlyTasks => T("Monthly Tasks", "Aylık Görevler");
    public static string YearlyTasks => T("Yearly Tasks", "Yıllık Görevler");
    public static string OneTimeTasks => T("To-dos", "Yapılacaklar");
    public static string OneTimeDesc => T("One-off tasks, with or without a due date", "Tek seferlik işler, istersen son tarihli");
    public static string DailyDesc => T("Your routine, renewed every morning", "Her sabah yenilenen rutinin");
    public static string WeeklyDesc => T("Renewed at the start of every week", "Her hafta başında yenilenir");
    public static string MonthlyDesc => T("Monthly goals, renewed every month", "Her ay yenilenen aylık hedeflerin");
    public static string YearlyDesc => T("Your biggest goals, renewed every year", "Her yıl yenilenen büyük hedeflerin");
    public static string NoTasksYet => T("No tasks yet", "Henüz görev yok");
    public static string CompletedCountFormat => T("{0}/{1} completed", "{0}/{1} tamamlandı");

    public static string PeriodTitle(Models.TaskPeriod period) => period switch
    {
        Models.TaskPeriod.Weekly => WeeklyTasks,
        Models.TaskPeriod.Monthly => MonthlyTasks,
        Models.TaskPeriod.Yearly => YearlyTasks,
        Models.TaskPeriod.Daily => DailyTasks,
        _ => OneTimeTasks
    };

    // --- Görev listesi ---
    public static string AllFolder => T("All", "Tümü");
    public static string EmptyTasks => T("You haven't added any tasks yet.", "Henüz hiç görev eklemedin.");
    public static string NewTaskPlaceholder => T("Type a new task...", "Yeni bir görev yaz...");
    public static string AddButton => T("➕ Add", "➕ Ekle");
    public static string AddFromAll => T("➕ Add from All", "➕ Tümünden ekle");
    public static string DeleteFolder => T("🗑 Delete folder", "🗑 Klasörü sil");
    public static string ReorderHint => T("Tap to edit · hold & drag to reorder · swipe to finish or delete", "Dokun: düzenle · basılı tut: sırala · kaydır: tamamla / sil");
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
    public static string ReminderLabel => T("Reminder", "Hatırlatıcı");
    public static string SetReminder => T("⏰ Reminder", "⏰ Hatırlatıcı");
    public static string DeleteTask => T("Delete Task", "Görevi Sil");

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
    public static string SearchPlaceholder => T("Search your spells...", "Büyülerinde ara...");
    public static string WriteNewNote => T("Write a New Note", "Yeni Not Yaz");
    public static string DeleteScroll => T("Delete Scroll", "Parşömeni Sil");
    public static string BurnConfirmFormat => T("Are you sure you want to burn the scroll \"{0}\"?", "\"{0}\" parşömenini yakmak istediğine emin misin?");
    public static string YesBurn => T("Yes, burn it", "Evet, yak");
    public static string NewScroll => T("New Scroll", "Yeni Parşömen");
    public static string EditScroll => T("Edit Scroll", "Parşömeni Düzenle");
    public static string SaveButton => T("💾 Save", "💾 Kaydet");
    public static string NoteTitlePlaceholder => T("Title of your spell...", "Büyünün başlığı...");
    public static string NoteContentPlaceholder => T("Write your magical secrets here...", "Büyülü sırlarını buraya yaz...");

    // --- Peri Bahçesi ---
    public static string GardenTitle => T("Fairy Garden", "Peri Bahçesi");
    public static string GardenSubtitle => T("Every finished task makes your tree grow", "Bitirdiğin her görev ağacını büyütür");
    public static string StageFormat => T("Stage {0} of {1}", "Aşama {0}/{1}");
    public static string GardenNextOne => T("1 more spell to the next stage", "Sonraki aşamaya 1 büyü kaldı");
    public static string GardenNextFormat => T("{0} more spells to the next stage", "Sonraki aşamaya {0} büyü kaldı");
    public static string GardenTodayLeftFormat => T("Today up to {0} more spells can grow your tree", "Bugün en fazla {0} büyü daha ağacını büyütebilir");
    public static string GardenTodayFull => T("Your tree has grown enough for today. Come back tomorrow!", "Ağacın bugünlük yeterince büyüdü, yarın devam!");
    public static string GardenMax => T("Your tree has reached its highest form ✨", "Ağacın en yüce hâline ulaştı ✨");
    public static string TotalTasksFormat => T("{0} tasks", "{0} görev");
    public static string BestStreakFormat => T("Best {0}", "En iyi {0}");
    public static string ShopTitle => T("Magic Shop", "Büyülü Dükkân");
    public static string ShopDesc => T("Spend Fairy Dust on new colour spells", "Peri Tozunu yeni renk büyülerine harca");
    public static string ShopOwned => T("Owned · tap to use", "Sahipsin · kullanmak için dokun");
    public static string ShopInUse => T("In use", "Kullanılıyor");
    public static string ShopBuy => T("Unlock", "Aç");
    public static string ShopConfirmFormat => T("Unlock this theme for {0} Fairy Dust?", "Bu tema {0} Peri Tozu karşılığında açılsın mı?");
    public static string ShopNotEnoughFormat => T("This theme costs {0} Fairy Dust. You need {1} more — keep completing tasks!", "Bu tema {0} Peri Tozu. {1} tane daha gerekiyor, görevleri tamamlamaya devam!");
    public static string AchievementsTitle => T("Achievements", "Başarımlar");
    public static string AchievementsCountFormat => T("{0} of {1} earned", "{0}/{1} kazanıldı");
    public static string AchievementUnlocked => T("Achievement unlocked!", "Başarım kazanıldı!");
    public static string RewardFormat => T("+{0} Fairy Dust", "+{0} Peri Tozu");

    // --- Ayarlar ---
    public static string Settings => T("Settings", "Ayarlar");
    public static string SoundEffects => T("Sound effects", "Ses efektleri");
    public static string Ambience => T("Ambient sound", "Ortam sesi");
    public static string AmbienceDesc => T("Relaxing nature sounds while you work", "Çalışırken rahatlatıcı doğa sesleri");
    public static string AmbienceVolume => T("Volume", "Ses seviyesi");
    public static string DailyReminder => T("Daily reminder", "Günlük hatırlatma");
    public static string DailyReminderDesc => T("Let the fairies remind you of your tasks", "Periler sana görevlerini hatırlatsın");
    public static string ThemeTitle => T("Magic theme", "Büyülü tema");
    public static string ThemeDesc => T("Choose the colour spell of your realm", "Diyarının renk büyüsünü seç");
    public static string ReminderTime => T("Time", "Saat");
    public static string Backup => T("Backup", "Yedekleme");
    public static string BackupDesc => T("Save your tasks and notes, or restore them on a new phone.", "Görevlerini ve notlarını kaydet ya da yeni telefonuna geri yükle.");
    public static string Export => T("Export", "Dışa aktar");
    public static string Import => T("Import", "İçe aktar");
    public static string ImportConfirmTitle => T("Restore Backup", "Yedeği Geri Yükle");
    public static string ImportConfirmFormat => T("All current tasks and notes will be replaced with the backup ({0} tasks, {1} notes). Continue?", "Mevcut tüm görev ve notların yedektekilerle değiştirilecek ({0} görev, {1} not). Devam edilsin mi?");
    public static string ImportSuccess => T("Backup restored ✨", "Yedek geri yüklendi ✨");
    public static string ImportFailed => T("This file could not be read. Please choose a Magical Tasks backup file.", "Bu dosya okunamadı. Lütfen bir Magical Tasks yedek dosyası seç.");
    public static string ExportShareTitle => T("Magical Tasks backup", "Magical Tasks yedeği");
    public static string RateApp => T("Rate Magical Tasks", "Magical Tasks'a puan ver");
    public static string ShowIntro => T("Show intro again", "Tanıtımı tekrar göster");
    public static string VersionFormat => "Magical Tasks v{0}";

    // --- Bildirimler ---
    public static string DailyNotifTitle => "✨ Magical Tasks";
    public static string DailyNotifPendingOne => T("The fairies are waiting for you ✨ You have 1 pending task.", "Periler seni bekliyor ✨ 1 bekleyen görevin var.");
    public static string DailyNotifPendingFormat => T("The fairies are waiting for you ✨ You have {0} pending tasks.", "Periler seni bekliyor ✨ {0} bekleyen görevin var.");
    public static string DailyNotifMissYou => T("The fairies miss you ✨ Take a look at today's tasks.", "Periler seni özledi ✨ Bugünün görevlerine bir göz at.");
    public static string DailyNotifEmpty => T("A new day, new magic ✨ Add today's tasks.", "Yeni bir gün, yeni büyüler ✨ Bugünün görevlerini ekle.");

    // --- Puanlama ---
    public static string ReviewTitle => T("Enjoying Magical Tasks? ✨", "Magical Tasks'ı sevdin mi? ✨");
    public static string ReviewMessage => T("Your rating helps more people discover the magic. It only takes a moment!", "Puanın, büyüyü daha çok kişinin keşfetmesine yardım eder. Sadece birkaç saniye sürer!");
    public static string RateNow => T("Rate now ⭐", "Şimdi puan ver ⭐");
    public static string Later => T("Later", "Sonra");

    // --- Tanıtım ---
    public static string Onb1Title => T("This seed is yours", "Bu tohum senin");
    public static string Onb1Text => T("Deep in the enchanted forest, a tiny seed has been waiting for you. Magical Tasks turns your to-do list into a little fairy tale.",
        "Büyülü ormanın derinliklerinde minik bir tohum seni bekliyordu. Magical Tasks yapılacaklar listeni küçük bir masala dönüştürür.");
    public static string Onb2Title => T("Your tasks make it grow", "Görevlerin onu büyütür");
    public static string Onb2Text => T("Every task you finish grows your tree and earns Fairy Dust. Daily routines renew every morning, and your notes live in your spellbook.",
        "Bitirdiğin her görev ağacını büyütür ve sana Peri Tozu kazandırır. Günlük rutinlerin her sabah yenilenir, notların da büyü kitabında saklanır.");
    public static string Onb3Title => T("Take care of it", "Ona iyi bak");
    public static string Onb3Text => T("On days without tasks your tree fades a little. Keep your streak, raise your tree to its highest form and grow your own Fairy Forest.",
        "Görev yapmadığın günlerde ağacın biraz solar. Serini koru, ağacını en yüce hâline ulaştır ve kendi Peri Ormanı'nı büyüt.");
    public static string Next => T("Next", "İleri");
    public static string Skip => T("Skip", "Geç");
    public static string Begin => T("Start the magic ✨", "Büyü başlasın ✨");

    // --- Seri kurtarma ---
    public static string RescueTitle => T("Your flame is flickering!", "Alevin sönmek üzere!");
    public static string RescueStreakFormat => T("{0}-day streak", "{0} günlük seri");
    public static string RescueText => T("You missed a day and your streak is about to go out. The fairies can rekindle it, but only today.",
        "Dün bir gün kaçırdın ve serin sönmek üzere. Periler onu yeniden yakabilir, ama yalnızca bugün.");
    public static string RescueDustFormat => T("Rekindle with {0} Fairy Dust", "{0} Peri Tozu ile yeniden yak");
    public static string RescueNotEnoughFormat => T("You need {0} Fairy Dust (you have {1})", "{0} Peri Tozu gerekli (sende {1} var)");
    public static string RescueAd => T("Watch a short ad and rekindle", "Kısa bir reklam izle ve yeniden yak");
    public static string RescueAdLimit => T("No more ads today", "Bugünlük reklam hakkın bitti");
    public static string RescueLeftFormat => T("Rescues left this month: {0}", "Bu ay kalan kurtarma hakkı: {0}");
    public static string RescueDecline => T("Let it go, start fresh", "Bırak sönsün, yeniden başlarım");
    public static string RescueDoneTitle => T("The flame burns again!", "Alev yeniden yanıyor!");
    public static string RescueDoneFormat => T("Your {0}-day streak is saved. Do a task today to keep it going.",
        "{0} günlük serin kurtarıldı. Devam etmesi için bugün bir görev yap.");
    public static string RescueDoneTodayFormat => T("Your streak is saved: {0} days and counting!", "Serin kurtarıldı: {0} gün ve devam ediyor!");

    // --- Test reklamı (AdMob bağlanana kadar) ---
    public static string AdTestTitle => T("Test ad", "Test reklamı");
    public static string AdTestText => T("A real rewarded ad will play here once ads are set up.", "Reklamlar bağlandığında burada gerçek bir ödüllü reklam oynayacak.");
    public static string AdTestWatched => T("Watched", "İzledim");

    // --- Günlük ödüller ---
    public static string ChestReady => T("Your daily fairy chest is ready!", "Günlük peri sandığın hazır!");
    public static string ChestOpen => T("Open", "Aç");
    public static string ChestGotFormat => T("+{0} Fairy Dust from the chest!", "Sandıktan +{0} Peri Tozu çıktı!");
    public static string ChestJackpotFormat => T("Jackpot! +{0} Fairy Dust!", "Büyük ikramiye! +{0} Peri Tozu!");
    public static string ChestExtra => T("One more", "Bir tane daha");
    public static string ChestComeBack => T("A new chest appears tomorrow", "Yarın yeni bir sandık gelecek");
    public static string BonusFormat => T("First spell of the day: +{0} bonus Fairy Dust!", "Günün ilk büyüsü: +{0} bonus Peri Tozu!");
    public static string BonusDouble => T("Double it", "2 katına çıkar");
    public static string FreeWater => T("Watch an ad · water for free", "Reklam izle · ücretsiz sula");

    // --- Peri Ormanı ---
    public static string ForestTitle => T("Fairy Forest", "Peri Ormanı");
    public static string ForestCardFormat => T("Fairy Forest · {0} trees", "Peri Ormanı · {0} ağaç");
    public static string ForestCardEmpty => T("Fairy Forest", "Peri Ormanı");
    public static string ForestSeedReady => T("Your Star Seed is ready! ✨", "Yıldız Tohumun hazır! ✨");
    public static string StarSeedTitle => T("Star Seed", "Yıldız Tohumu");
    public static string StarSeedText => T("Your tree reached its highest form! Move it to the Fairy Forest, where it will glow forever, and plant a new seed. Pick a kind below.",
        "Ağacın en yüce hâline ulaştı! Onu sonsuza dek parlayacağı Peri Ormanı'na taşı ve yeni bir tohum dik. Aşağıdan bir tür seç.");
    public static string StarSeedLockedFormat => T("When your tree reaches its highest form you get a Star Seed and can plant a new kind. At least {0} more days of care.",
        "Ağacın en yüce hâline ulaşınca bir Yıldız Tohumu kazanırsın ve yeni bir tür dikebilirsin. En az {0} gün daha emek vermelisin.");
    public static string SpeciesTitle => T("Kinds of trees", "Ağaç türleri");
    public static string SpeciesCurrent => T("Growing now", "Şu an büyüyor");
    public static string SpeciesOwned => T("Unlocked", "Açık");
    public static string SpeciesCostFormat => T("{0} Fairy Dust", "{0} Peri Tozu");
    public static string SpeciesPlant => T("Plant", "Dik");
    public static string SpeciesPlantCostFormat => T("Plant · {0}", "Dik · {0}");
    public static string MyForestTitle => T("Your forest", "Ormanın");
    public static string MyForestEmpty => T("Trees that reach their highest form live here forever.", "En yüce hâline ulaşan ağaçların burada sonsuza dek yaşar.");
    public static string ForestGrownFormat => T("Grown {0}", "{0} tarihinde yetişti");
    public static string PlantConfirmTitleFormat => T("Plant a {0}?", "{0} dikilsin mi?");
    public static string PlantConfirmText => T("Your current tree will move to the Fairy Forest and the new seed starts growing with your next task.",
        "Şu anki ağacın Peri Ormanı'na taşınacak; yeni tohum bir sonraki görevinle büyümeye başlar.");
    public static string PlantYes => T("Plant", "Dik");
    public static string PlantedTitle => T("A new seed is planted!", "Yeni tohum dikildi!");
    public static string PlantedTextFormat => T("Your {0} now glows in the Fairy Forest.", "{0} artık Peri Ormanı'nda parlıyor.");
    public static string PlantNotEnoughFormat => T("You need {0} Fairy Dust for this kind.", "Bu tür için {0} Peri Tozu gerekli.");

    // --- Bahçe süsleri ---
    public static string DecorTitle => T("Garden Decorations", "Bahçe Süsleri");
    public static string DecorDesc => T("Decorate around your tree. Tap one you own to show or hide it.", "Ağacının çevresini süsle. Sahip olduğun bir süse dokunarak göster ya da kaldır.");
    public static string DecorShown => T("In your garden · tap to hide", "Bahçende · kaldırmak için dokun");
    public static string DecorHidden => T("Put away · tap to show", "Kaldırıldı · göstermek için dokun");

    // --- Tema denemesi ---
    public static string ShopBuyFormat => T("Unlock for {0} Fairy Dust", "{0} Peri Tozu ile aç");
    public static string ShopNeedFormat => T("Unlock (you need {0} more)", "Aç ({0} Peri Tozu daha gerekli)");
    public static string ShopTrial => T("Watch an ad · try for 24 hours", "Reklam izle · 24 saat dene");
    public static string ShopTrialLeftFormat => T("Trying · {0} h left", "Deneniyor · {0} saat kaldı");

    // --- Haftalık büyü görevleri ---
    public static string QuestsTitle => T("Weekly Quests", "Haftalık Büyü Görevleri");
    public static string QuestsDaysLeftFormat => T("{0} days left", "{0} gün kaldı");
    public static string QuestClaim => T("Claim", "Topla");
    public static string QuestClaimed => T("Claimed", "Toplandı");

    // --- Büyülü atmosfer (arka plan efektleri) ---
    public static string EffectsTitle => T("Magic Atmosphere", "Büyülü Atmosfer");
    public static string EffectsDesc => T("Choose what drifts behind every screen.", "Her ekranın arkasında neyin süzüleceğini seç.");
    public static string EffectInUse => T("In use", "Kullanılıyor");
    public static string EffectsSetting => T("Background effects", "Arka plan efektleri");
    public static string EffectsSettingDesc => T("Fireflies and other magic drifting behind the screens", "Ekranların arkasında süzülen ateşböcekleri ve diğer büyüler");

    // --- Periler ---
    public static string FairiesTitle => T("Fairy friends", "Peri dostları");
    public static string FairiesDesc => T("Fairies can't be bought. They join you for your effort. The more days you spend together, the stronger their gift.", "Periler satın alınamaz, emeğine karşılık yanına gelir. Birlikte geçirdiğiniz günler arttıkça hediyesi güçlenir.");
    public static string FairyWithYou => T("By your side", "Yanında");
    public static string FairyLevelFormat => T("Friendship {0}/{1} · {2} more days", "Dostluk {0}/{1} · {2} gün daha");
    public static string FairyLevelMaxFormat => T("Friendship {0} · Best friends", "Dostluk {0} · Can dostu");
    public static string FairyUnlockStreakFormat => T("Joins you after a {0}-day streak", "{0} günlük seriye ulaşınca gelir");
    public static string FairyUnlockTreesFormat => T("Joins you once {0} trees grow in your forest", "Ormanında {0} ağaç büyüyünce gelir");
    public static string FairyUnlockQuestsFormat => T("Joins you after {0} weekly quests", "{0} haftalık görev tamamlayınca gelir");
    public static string FairyPerkLumi => T("First task of the day: +{0} extra fairy dust", "Günün ilk görevine +{0} peri tozu");
    public static string FairyPerkNilu => T("Watering costs {0} less dust", "Sulama {0} peri tozu daha ucuz");
    public static string FairyPerkEmber => T("1 free streak shield a month, rescue {0} dust cheaper", "Ayda 1 ücretsiz seri kalkanı, kurtarma {0} toz ucuz");
    public static string FairyPerkFlora => T("Tree grows +1 a day, thirst slows by {0}", "Ağaç günde +1 büyür, susuzluk {0} yavaşlar");
    public static string FairyPerkSelene => T("Chests give {0}% more dust", "Sandıklar %{0} fazla peri tozu verir");
    public static string RescueFreeShield => T("Use Ember's free shield", "Ember'in ücretsiz kalkanını kullan");

    // --- Işıltılı ve mevsimlik ağaçlar ---
    public static string SeasonalLeftFormat => T("This month only · {0} days left", "Bu aya özel · {0} gün kaldı");
    public static string ShinyTag => T("✨ Shimmering", "✨ Işıltılı");
    public static string ShinyPrefix => T("Shimmering ", "Işıltılı ");
    public static string ShinySeedTitle => T("A shimmering seed! ✨", "Işıltılı bir tohum! ✨");
    public static string ShinySeedText => T("Rare luck: your new tree is a golden shimmering one. Only 1 in 10 seeds glow like this.", "Nadir bir şans: yeni ağacın altın gibi ışıldıyor. Her 10 tohumdan yalnızca biri böyle parlar.");

    // --- Peri rütbesi ---
    public static string RankNextFormat => T("{0} light to {1}", "{1} olmana {0} ışık");
    public static string RankMax => T("Highest rank reached", "En yüce rütbedesin");
    public static string RankUpTitle => T("Your rank rose! ✨", "Rütben yükseldi! ✨");
    public static string RankUpFormat => T("You are now a {0}. Your fairy friends are proud of you.", "Artık bir {0} oldun. Peri dostların seninle gurur duyuyor.");
    public static string RankDownTitle => T("Your light dimmed", "Işığın söndü");
    public static string RankDownFormat => T("Tasks were left waiting and your rank fell to {0}. Complete tasks to rise again.", "Görevler bekletilince rütben {0} oldu. Görev yaptıkça yeniden yükselirsin.");
    public static string RankInfoTitle => T("Your fairy rank", "Peri rütben");
    public static string RankInfoText => T("You are a fairy too! Every task gives you 2 fairy light (up to 6 tasks a day), a perfect day gives 5 more. Each day without tasks, your light fades: 10, then 20, then 30 for every day in a row. Winter rest protects you.\n\nRanks:\n{0}",
        "Sen de bir perisin! Her görev 2 peri ışığı verir (günde en fazla 6 görev), kusursuz gün 5 ışık daha. Görev yapılmayan her gün ışığın söner: art arda günlerde 10, 20, sonra 30. Kış uykusu seni korur.\n\nRütbeler:\n{0}");

    // --- Hikâyeli tanıtım (Lumi anlatır) ---
    public static string DefaultPlayerName => T("little fairy", "küçük peri");
    public static string StoryWelcomeTitle => T("Welcome to Fairyland", "Peri Diyarı'na hoş geldin");
    public static string Story1 => T("Hello! I'm Lumi, the fairy of light. ✨ Welcome to Fairyland! I've been waiting for you for so long.",
        "Merhaba! Ben Lumi, ışık perisiyim. ✨ Peri Diyarı'na hoş geldin! Uzun zamandır seni bekliyordum.");
    public static string Story2 => T("But first, tell me... what's your name?", "Ama önce söyle bakalım... senin adın ne?");
    public static string StoryNamePlaceholder => T("Your name", "Adın");
    public static string Story3 => T("What a lovely name, {0}! From today on, you are a fairy too. 🌟 In Fairyland, every fairy shines through the tasks they complete.",
        "Ne güzel bir isim, {0}! Bugünden itibaren sen de bir perisin. 🌟 Peri Diyarı'nda her peri bitirdiği görevlerle parlar.");
    public static string Story4 => T("Look, {0}, this magic seed is yours. Every task you finish makes it grow and earns you Fairy Dust. But be patient: a real fairy tree takes many days to grow.",
        "Bak {0}, bu büyülü tohum senin. Bitirdiğin her görev onu büyütür ve sana Peri Tozu kazandırır. Ama sabırlı ol: gerçek bir peri ağacı günler içinde büyür.");
    public static string Story5 => T("Right now you're a Bud Sprite. The more hard-working you are, the brighter your light and the higher your rank, all the way to Ancient Fairy! But if you neglect your tasks, your light fades and your rank falls.",
        "Şu an bir Tomurcuk Perisi'sin. Çalışkan oldukça ışığın artar, rütben yükselir; ta Kadim Peri olana kadar! Ama görevlerini ihmal edersen ışığın söner, rütben düşer.");
    public static string Story6 => T("On days without tasks, your tree fades a little. As you keep going, new fairy friends will come to help you: Nilu, Ember, Flora and Luna are waiting to meet you!",
        "Görev yapmadığın günlerde ağacın biraz solar. Emek verdikçe sana yardım etmek için yeni peri dostları gelecek: Nilu, Ember, Flora ve Luna seninle tanışmayı bekliyor!");
    public static string Story7 => T("I'll always be by your side, {0}. Come on, let's write your very first task!",
        "Ben hep yanında olacağım, {0}. Haydi, ilk görevini birlikte yazalım!");
    public static string StoryBegin => T("Begin the adventure ✨", "Maceraya başla ✨");
    public static string StoryContinue => T("Continue", "Devam");
    public static string NamePromptTitleFormat => T("{0} is asking ✨", "{0} soruyor ✨");
    public static string NamePromptText => T("We've never really met! What should I call you?", "Daha doğru dürüst tanışmadık! Sana nasıl seslenmemi istersin?");
    public static string PlayerNameSetting => T("Your fairy name", "Peri adın");

    // --- Büyü Kitabı: klasörler ve bloklar ---
    public static string AllNotes => T("All", "Tümü");
    public static string ArchiveFolder => T("Archive", "Arşiv");
    public static string NewFolder => T("New book", "Yeni kitap");
    public static string NoFolder => T("No book", "Kitapsız");
    public static string FolderNameTitle => T("Name your spellbook", "Büyü kitabına isim ver");
    public static string FolderNameText => T("e.g. School, Lecture notes, Work, Recipes", "ör. Okul, Ders notları, İş, Tarifler");
    public static string FolderNamePlaceholder => T("Book name", "Kitap adı");
    public static string FolderRename => T("Rename", "Yeniden adlandır");
    public static string FolderColor => T("Change cover color", "Kapak rengini değiştir");
    public static string FolderDelete => T("Delete book", "Kitabı sil");
    public static string FolderDeleteConfirmFormat => T("Delete \"{0}\"? Its notes stay safe in All.", "\"{0}\" silinsin mi? İçindeki notlar silinmez, Tümü'nde kalır.");
    public static string FolderColorTitle => T("Cover color", "Kapak rengi");
    public static string MoveToFolder => T("Move to book", "Kitaba taşı");
    public static string NotePhoto => T("Add a photo", "Fotoğraf ekle");
    public static string BlockText => T("Text", "Metin");
    public static string BlockHeading => T("Heading", "Başlık");
    public static string BlockBullet => T("List", "Liste");
    public static string BlockCheck => T("Checklist", "Yapılacaklar");
    public static string BlockPhoto => T("Gallery", "Galeri");
    public static string BlockCamera => T("Camera", "Kamera");
    public static string BlockAudio => T("Voice", "Ses kaydı");
    public static string BlockMoveUp => T("Move up", "Yukarı taşı");
    public static string BlockMoveDown => T("Move down", "Aşağı taşı");
    public static string BlockMakeText => T("Make text", "Metne çevir");
    public static string BlockMakeHeading => T("Make heading", "Başlık yap");
    public static string BlockMakeBullet => T("Make list item", "Liste maddesi yap");
    public static string BlockMakeCheck => T("Make checklist item", "Yapılacak maddesi yap");
    public static string BlockDelete => T("Delete", "Sil");
    public static string BlockMenuTitle => T("Block", "Blok");
    public static string RecordingFormat => T("Recording… {0}", "Kaydediliyor… {0}");
    public static string StopRecording => T("Stop", "Bitir");
    public static string VoiceNoteFormat => T("Voice note · {0}", "Ses kaydı · {0}");
    public static string NoteMenuTitle => T("Scroll", "Parşömen");
    public static string NoteShare => T("Share", "Paylaş");
    public static string NoteArchive => T("Archive", "Arşivle");
    public static string NoteUnarchive => T("Restore from archive", "Arşivden çıkar");
    public static string NoteMediaErrorTitle => T("The magic fizzled", "Büyü tutmadı");
    public static string NoteMediaErrorText => T("That didn't work. Please try again.", "Bu işlem olmadı. Lütfen tekrar dene.");
    public static string PermissionTitle => T("Permission needed", "İzin gerekli");
    public static string CameraPermissionText => T("Allow camera access in settings to take photos for your notes.", "Notlarına fotoğraf çekebilmek için ayarlardan kamera iznini aç.");
    public static string MicPermissionText => T("Allow microphone access in settings to record voice notes.", "Ses kaydı için ayarlardan mikrofon iznini aç.");
    public static string ArchivedEmpty => T("No archived scrolls.", "Arşivde parşömen yok.");
    public static string FolderEmpty => T("This book is empty. Write its first scroll!", "Bu kitap boş. İlk parşömenini yaz!");
    public static string ShareAsText => T("Share as text", "Metin olarak paylaş");
    public static string ShareAsPhotos => T("Share the photos", "Fotoğrafları paylaş");
    public static string StyleConfirmFormat => T("Unlock {0} for {1} Fairy Dust?", "{0}, {1} Peri Tozu karşılığında açılsın mı?");
    public static string StyleNotEnoughFormat => T("This costs {0} Fairy Dust. You need {1} more — keep completing tasks!", "Bunun bedeli {0} Peri Tozu. {1} tane daha gerekiyor, görevleri tamamlamaya devam!");
    public static string PaperPanelTitle => T("Choose a parchment", "Parşömen seç");
    public static string FontPanelTitle => T("Choose a script", "Yazı tipi seç");
    public static string FontPreviewText => T("Aa", "Aa");
    public static string NoteReminderChip => T("Remind me", "Hatırlat");
    public static string NoteReminderNotifTitle => T("📜 Your spell book is calling", "📜 Büyü Kitabın sesleniyor");
    public static string NoteReminderPanelTitle => T("When should I remind you?", "Ne zaman hatırlatayım?");
    public static string NoteReminderSet => T("Set", "Kur");
    public static string NoteReminderRemove => T("Remove", "Kaldır");
    public static string NoteReminderPast => T("Pick a time in the future.", "İleride bir zaman seç.");
    public static string NoteReminderSetFormat => T("I'll remind you on {0:d MMM, HH:mm}.", "{0:d MMMM, HH:mm} tarihinde hatırlatacağım.");
    public static string NoteReminderNoPermission => T("Notifications are off, so I can't remind you. You can turn them on in system settings.", "Bildirimler kapalı olduğu için hatırlatamıyorum. Sistem ayarlarından açabilirsin.");
}
