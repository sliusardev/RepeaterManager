using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

partial class PanelApp
{
    static bool English;
    static readonly string LanguageFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RepeaterManager", "language.txt");
    static readonly Dictionary<string, string> Translations = new()
    {
        ["Файл профілів пошкоджений або несумісний. Зміни не записано."] = "The profiles file is damaged or incompatible. Changes were not saved.",
        ["Список пристроїв змінився в іншому вікні. Перезапусти програму, щоб завантажити актуальний список."] = "Another window changed the device list. Restart the app to reload it.",
        ["Не вдалося записати профілі. Перевір доступ до файлу та спробуй ще раз."] = "Could not save profiles. Check file permissions and try again.",
        ["Панель не відповідає вибраному типу. Перевірте IP і тип пристрою."] = "The panel does not match the selected device type. Check the IP and device type.",
        ["Не вдалося визначити тип. Перевірте адресу або виберіть тип вручну."] = "Could not identify the device. Check the address or select a type manually.",
        ["Не перевірено"] = "Not checked",
        ["Ще не виміряно"] = "Not measured yet",
        ["Не вдалося прочитати всі профілі. Запис заблоковано для захисту даних."] = "Some profiles could not be read. Saving is disabled to protect your data.",
        ["Автовизначення"] = "Auto-detect",
        ["Перевірка…"] = "Checking…",
        ["Потрібен сеанс Ethernet"] = "Ethernet session required",
        ["Панель доступна"] = "Panel available",
        ["Невідома панель"] = "Unknown panel",
        ["Немає відповіді"] = "No response",
        ["IP невідомий"] = "IP unknown",
        ["Панель відповідає"] = "Panel responding",
        ["Панель не відповідає"] = "Panel not responding",
        ["   ·   Немає даних Wi-Fi"] = "   ·   No Wi-Fi data",
        ["Підключити"] = "Connect",
        ["Відкрити"] = "Open",
        ["Редагувати"] = "Edit",
        ["Профілі зберігаються на цьому ПК без паролів. Вибір профілю не перемикає Wi-Fi комп’ютера. Для тимчасової адреси Windows запитає підтвердження."] = "Profiles are saved on this PC without passwords. Selecting one keeps your current Wi-Fi connection. Windows will ask for permission to add a temporary IP address.",
        ["Максимум 24 пристрої."] = "You can save up to 24 devices.",
        ["Додати пристрій"] = "Add device",
        ["Редагувати пристрій"] = "Edit device",
        ["Роутер • "] = "Router • ",
        ["Знайти автоматично"] = "Find automatically",
        ["Залиш IP порожнім і натисни «Знайти автоматично»."] = "Leave the IP blank and select “Find automatically”.",
        ["Підставити IP основного шлюзу"] = "Use default gateway IP",
        ["Вкажи адресу вручну. Знайдені шлюзи — "] = "Enter the address manually. Gateways found — ",
        ["BSSID через кому • можна вказати замість IP"] = "BSSIDs separated by commas • can replace the IP",
        ["Панель відповідає. Перевір назву й натисни «Зберегти»."] = "Panel responding. Check the name and select “Save”.",
        ["Перевіряю відомі адреси…"] = "Checking known addresses…",
        ["Для перевірки 10.10.10.254 потрібен сеанс Ethernet. Підключи кабель і вибери «Підключити» у профілі W/R або введи поточний IP."] = "An Ethernet session is required for 10.10.10.254. Connect the cable and select “Connect” in the W/R profile or enter its current IP.",
        ["За відомими адресами панелі не знайдено. Перевір підключення або введи IP зі списку DHCP основного роутера."] = "No panel found at known addresses. Check your connection or enter the IP from your main router’s DHCP list.",
        ["Вибери адресу. Відповідь вебсторінки не підтверджує модель. Шлюз зазвичай є основним роутером."] = "Choose an address. A web response does not confirm the model. The gateway is usually your main router.",
        ["Знайдено кілька панелей. Вибери потрібну."] = "Several panels found. Choose one.",
        [" · шлюз"] = " · gateway",
        [" · збережено"] = " · saved",
        ["Пошук не завершився. Перевір підключення або введи IP вручну."] = "Search failed. Check your connection or enter the IP manually.",
        ["Шаблон пристрою"] = "Device template",
        ["Назва пристрою"] = "Device name",
        ["Локальна IPv4-адреса"] = "Local IPv4 address",
        ["Зберегти"] = "Save",
        ["Формат BSSID — AA:BB:CC:DD:EE:FF"] = "BSSID format — AA:BB:CC:DD:EE:FF",
        ["Вкажіть назву та локальну IPv4-адресу, наприклад 192.168.11.1."] = "Enter a name and a local IPv4 address such as 192.168.11.1.",
        ["Ця IP-адреса або BSSID вже є у списку."] = "This IP address or BSSID is already listed.",
        ["Скасувати"] = "Cancel",
        ["Видалити зі списку"] = "Remove from list",
        ["Видалити профіль «"] = "Remove “",
        ["» лише з цього ПК?"] = "” from this PC only?",
        ["Видалення профілю"] = "Remove profile",
        ["Адреса панелі репітера"] = "Extender panel address",
        ["Заводська адреса 10.10.10.254. Поточну можна знайти в списку DHCP роутера."] = "The factory IP is 10.10.10.254. Find the current IP in your router’s DHCP list.",
        ["Перевірити адресу"] = "Check address",
        ["Вкажіть локальну адресу IPv4."] = "Enter a local IPv4 address.",
        ["Отримання • ПК"] = "Receive • PC",
        ["Надсилання • ПК"] = "Send • PC",
        ["Помилки Ethernet"] = "Ethernet errors",
        ["Панель "] = "Panel ",
        ["Мережі та штатний майстер доступні у меню."] = "Networks and the built-in setup wizard are available in the menu.",
        ["Для доступу за заводською адресою підключи кабель Ethernet."] = "Connect an Ethernet cable to use the factory IP.",
        ["Завершити тимчасовий сеанс"] = "End temporary session",
        ["Підключити панель на 10 хвилин"] = "Connect for 10 minutes",
        ["Перевірити панель"] = "Check panel",
        ["Затримка через поточний маршрут Windows"] = "Latency over the current Windows route",
        ["Діагностика й тест швидкості   →"] = "Diagnostics and speed test   →",
        [" Мбіт/с"] = " Mbps",
        ["ETHERNET   /   Немає зв’язку"] = "ETHERNET   /   Disconnected",
        ["Перевір кабель"] = "Check the cable",
        ["Підключення"] = "Connection",
        ["Підтвердити пристрій на цей сеанс"] = "Confirm device for this session",
        ["Звірте MAC та IP із переліком клієнтів вашого роутера. Дозволити зміну налаштувань для "] = "Check the MAC and IP against your router’s client list. Allow settings changes for ",
        ["Перевірка пристрою"] = "Verify device",
        ["Підключитися"] = "Connect",
        ["Введіть приватну IPv4-адресу."] = "Enter a private IPv4 address.",
        ["Мережа: "] = "Network: ",
        ["невідома"] = "unknown",
        ["Пристрій уже підтверджено."] = "Device already verified.",
        ["Для перегляду підтвердження не потрібне. Перед записом звірте адресу з даними роутера."] = "Viewing requires no confirmation. Before applying changes, verify the address on your router.",
        ["Огляд"] = "Overview",
        ["Мережі Wi-Fi"] = "Wi-Fi networks",
        ["Налаштування"] = "Settings",
        ["Діагностика"] = "Diagnostics",
        ["Мої пристрої"] = "My devices",
        ["Репітер"] = "Repeater",
        ["Адреса панелі"] = "Panel address",
        ["Перевірити MAC"] = "Verify MAC",
        ["☀   Світла тема"] = "☀   Light theme",
        ["☾   Темна тема"] = "☾   Dark theme",
        ["Штатна панель  ↗"] = "Device panel  ↗",
        ["Оновлення…"] = "Refreshing…",
        ["Оновити"] = "Refresh",
        ["Оновити стан"] = "Refresh status",
        ["●   ПАНЕЛЬ НА ЗВ’ЯЗКУ"] = "●   PANEL ONLINE",
        ["○   НЕМАЄ ЗВ’ЯЗКУ"] = "○   OFFLINE",
        ["Репітер   /   "] = "Repeater   /   ",
        ["Очікування відповіді"] = "Waiting for response",
        ["Дані на "] = "Updated at ",
        ["Режим"] = "Mode",
        ["Ethernet цього ПК"] = "PC Ethernet",
        ["Перевірка MAC"] = "MAC check",
        ["Збігається"] = "Match",
        ["Не підтверджено"] = "Unverified",
        ["Затримка мережі"] = "Network latency",
        ["Останні 60 проб"] = "Last 60 probes",
        ["Знайти доступні мережі Wi-Fi   →"] = "Find Wi-Fi networks   →",
        ["Пошук із репітера"] = "Scan from repeater",
        ["Під час пошуку можливі короткі перебої."] = "Scanning may briefly interrupt your connection.",
        ["Сканувати"] = "Scan",
        ["Вибрати"] = "Select",
        ["Прихована мережа"] = "Hidden network",
        ["Канал "] = "Channel ",
        ["Немає даних"] = "No data",
        ["Можна вибрати захищену мережу WPA2PSK/AES на 2,4 ГГц. Якщо назви збігаються, звір BSSID з адресою точки доступу на роутері."] = "Select a WPA2PSK/AES network on 2.4 GHz. If names match, compare the BSSID with the access point address on your router.",
        ["Швидкість інтернету"] = "Internet speed",
        ["Cloudflare • 10 МБ завантаження і 5 МБ віддачі. Тест використовує поточний маршрут Windows."] = "Cloudflare • 10 MB download and 5 MB upload over the current Windows route.",
        ["Виміряти швидкість"] = "Run speed test",
        ["Проби що дві секунди до "] = "Probes every two seconds to ",
        [" та 1.1.1.1. Пропуск відповіді ICMP не завжди означає втрату з’єднання."] = " and 1.1.1.1. A missed ICMP response does not always mean a lost connection.",
        ["Немає зв’язку"] = "Disconnected",
        ["Роутер"] = "Router",
        ["Інтернет"] = "Internet",
        ["Очікування…"] = "Waiting…",
        ["  ·  пропуски "] = "  ·  missed ",
        ["Без відповіді"] = "No reply",
        [" мс"] = " ms",
        ["Не налаштовано"] = "Not configured",
        ["Повторювач (2)"] = "Repeater (2)",
        ["Код "] = "Code ",
        ["Тест не завершено"] = "Test incomplete",
        ["Перевірте доступ до мережі."] = "Check your network connection.",
        ["Операція не завершена. Перевір з’єднання та спробуй знову."] = "Operation incomplete. Check your connection and try again.",
        ["Панель недоступна. Відкрий «Мої пристрої» і звір адресу "] = "Panel unavailable. Open “My devices” and check ",
        [" у списку DHCP роутера."] = " in your router’s DHCP list.",
        ["Повторювач"] = "Repeater",
        ["Точка доступу"] = "Access point",
        ["Потрібен кабель від основного роутера. З поточним кабелем до ПК інтернет може зникнути."] = "A cable from the main router is required. Keeping the current cable connected to the PC may interrupt internet access.",
        ["Репітер отримує інтернет через Wi-Fi та передає його на комп’ютер кабелем."] = "The repeater connects over Wi-Fi and shares the connection with the PC via Ethernet.",
        ["Вибрати мережу роутера →"] = "Select router network →",
        ["Назва мережі репітера"] = "Repeater network name",
        ["Новий пароль Wi-Fi"] = "New Wi-Fi password",
        ["Пароль вибраної мережі роутера"] = "Selected router network password",
        ["Пароль не зберігається на диску. Пристрій отримує його через HTTP без шифрування. Використовуй лише в довіреній мережі."] = "The password is not saved to disk. It is sent over unencrypted HTTP. Use only on a trusted network.",
        ["Переглянути зміни"] = "Review changes",
        ["Для запису відкрийте «Перевірити MAC» і підтвердьте MAC-адресу."] = "Open “Verify MAC” and confirm the MAC address before applying changes.",
        ["Назва має містити 1–32 байти UTF-8. Пароль має містити 8–63 друковані символи ASCII."] = "Use 1–32 UTF-8 bytes for the name and 8–63 printable ASCII characters for the password.",
        ["Точка доступу • потрібен кабель від роутера"] = "Access point • cable from router required",
        ["Повторювач через "] = "Repeater via ",
        ["\nНазва Wi-Fi: "] = "\nWi-Fi name: ",
        ["\n\nЗміни замінять поточну конфігурацію. Зв’язок може зникнути, а IP змінитися. Застосувати?"] = "\n\nThis will replace the current configuration. You may lose connectivity and the IP may change. Apply changes?",
        ["Підтвердження"] = "Confirm",
        ["Пристрій або його конфігурація змінилися. Запис скасовано."] = "Device or configuration changed. Changes cancelled.",
        ["Репітер прийняв запит. Через 30 секунд онови стан."] = "Request accepted. Refresh in 30 seconds.",
        ["Немає підтвердження. Онови стан."] = "No confirmation received. Refresh the status.",
        ["Зв’язок перервався. Перш ніж повторювати запис, перевір стан через 30 секунд."] = "Connection interrupted. Check the status in 30 seconds before trying again.",
        ["Репітер • Керування Wi-Fi"] = "Repeater • Wi-Fi Manager",
        ["Помилка панелі: "] = "Panel error: ",
        ["Сеанс завершено"] = "Session ended",
        ["Підключення скасовано."] = "Connection cancelled.",
        ["Не вдалося додати адресу. Перевір DHCP і кабель Ethernet."] = "Could not add the address. Check DHCP and the Ethernet cable.",
        ["Додати 10.10.10.100 до Ethernet на 10 хвилин? Адресу буде прибрано після закриття програми або завершення сеансу. Windows запитає права адміністратора."] = "Add 10.10.10.100 to Ethernet for 10 minutes? The address will be removed when the app closes or the session ends. Windows will request administrator permission.",
        ["Підключення до репітера"] = "Connect to repeater",
        ["Wi-Fi Extender • на зв’язку"] = "Wi-Fi Extender • online",
        ["Спершу підключіть панель у розділі «Огляд»."] = "Connect to the panel in Overview first.",
        ["Штатний майстер Wi-Fi Extender"] = "Wi-Fi Extender setup wizard",
        ["Вибір мережі, пароль і режим роботи налаштовуються у браузері на сторінці репітера. Поки триває сеанс, залишай програму відкритою. Застосування змін може перервати інтернет."] = "Select a network, password and mode in the device’s browser interface. Keep the app open during the session. Applying changes may interrupt internet access.",
        ["Відкрити майстер у браузері  ↗"] = "Open wizard in browser  ↗",
        ["Спочатку підключи панель у розділі «Огляд»."] = "Connect to the panel in Overview first.",
        ["Прочитати список із репітера"] = "Read list from repeater",
        ["Відкрити штатний майстер  ↗"] = "Open device wizard  ↗",
        ["Універсальний"] = "Generic",
        ["Підключено · "] = "Connected · ",
        ["IP панелі ще невідомий"] = "Panel IP unknown",
        ["Сигнал невідомий"] = "Signal unknown",
        ["Базові налаштування"] = "Basic settings",
        ["У штатній панелі відкрий Wi-Fi / Wireless для зміни назви й пароля. Для вибору режиму знайди Operation Mode. Назви меню залежать від прошивки."] = "Open Wi-Fi / Wireless in the device panel to change the name and password. Look for Operation Mode to switch modes. Menu names depend on the firmware.",
        ["IP повторювача шукай у списку клієнтів DHCP основного роутера. Звір MAC-адресу та впиши IP у профілі."] = "Look up the extender in your main router’s DHCP client list. Verify the MAC address and enter the IP in the profile.",
        ["Не вдалося запустити браузер."] = "Could not open the browser.",
        ["Редагувати профіль"] = "Edit profile",
    };
    static string L(string text) => English ? Translations.GetValueOrDefault(text, text) : text;
    static void LoadLanguage()
    {
        English = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "uk";
        try
        {
            if (File.Exists(LanguageFile) && File.ReadAllText(LanguageFile).Trim() is string code && code is "uk" or "en")
                English = code == "en";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
    Border LanguageBar()
    {
        Button Option(bool en)
        {
            bool active = en == English;
            var text = en ? "English" : "Українська";
            var option = Btn(text, () => SetLanguage(en),
                active ? "#76E8D1" : "#213E55", active ? "#10283E" : "#FFFFFF");
            option.Margin = new Thickness(0);
            option.Padding = new Thickness(1, 7, 1, 7);
            option.FontSize = 13;
            option.ToolTip = en ? "Switch to English" : "Перейти на українську";
            System.Windows.Automation.AutomationProperties.SetName(option, text +
                (active ? (en ? " (selected)" : " (вибрано)") : ""));
            return option;
        }
        return new Border {
            Background = C("#213E55"), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 15),
            Child = Row((96, Option(false)), (0, Option(true)))
        };
    }

    void SetLanguage(bool useEnglish)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LanguageFile));
            File.WriteAllText(LanguageFile, useEnglish ? "en" : "uk");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, English ? "Could not save the language." : "Не вдалося зберегти мову.");
            return;
        }
        if (English == useEnglish) return;
        string TranslateStatus(string value)
        {
            foreach (var (uk, en) in Translations)
                if (value == (English ? en : uk)) return useEnglish ? en : uk;
            return value;
        }
        mode = TranslateStatus(mode).Replace(English ? "Code " : "Код ", useEnglish ? "Code " : "Код ");
        panel = TranslateStatus(panel);
        speed = TranslateStatus(speed).Replace(English ? " Mbps" : " Мбіт/с", useEnglish ? " Mbps" : " Мбіт/с");
        scanTime = scanTime.Replace(English ? "Access points found" : "Знайдено точок доступу", useEnglish ? "Access points found" : "Знайдено точок доступу");
        foreach (var key in signals.Keys.ToArray())
            signals[key] = signals[key].Replace(English ? "Connected · " : "Підключено · ", useEnglish ? "Connected · " : "Підключено · ");
        English = useEnglish;
        Title = L("Репітер • Керування Wi-Fi");
        notice = "";
        Draw();
    }
}
