using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json.Nodes;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Net;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Markup;
using B = System.Windows.Controls.Button;
partial class PanelApp : Window
{
    static string ip = LocalAddress("REPEATER_IP", "192.168.11.1");
    static string LocalAddress(string key, string fallback)
    {
        return Private(Environment.GetEnvironmentVariable(key)) ?? fallback;
    }
    static string Private(string value)
    {
        if (IPAddress.TryParse(value, out var addr))
        {
            var b = addr.GetAddressBytes();
            if (b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] <= 31)) return addr.ToString();
        }
        return null;
    }
    static HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(28), MaxResponseContentBufferSize = 524288 };
    [DllImport("iphlpapi.dll")] static extern int SendARP(uint addr, uint src, byte[] b, ref int n);
    string expected = Environment.GetEnvironmentVariable("REPEATER_MAC")?.Replace(":", "").Replace("-", "").ToUpperInvariant();
    string observed;
    static string Mac()
    {
        byte[] b = new byte[8]; int n = 8;
        return SendARP(BitConverter.ToUInt32(IPAddress.Parse(ip).GetAddressBytes()), 0, b, ref n) == 0 && n == 6 ? BitConverter.ToString(b, 0, 6) : null;
    }
    async Task Discover()
    {
        if (Private(Environment.GetEnvironmentVariable("REPEATER_IP")) != null) { await Status(); return; }
        try
        {
            var addresses = await Dns.GetHostAddressesAsync("zjqi.cn").WaitAsync(TimeSpan.FromSeconds(3));
            var local = addresses.Select(a => Private(a.ToString())).FirstOrDefault(a => a != null);
            if (local != null) { ip = targets[0] = local; await Status(); return; }
        }
        catch { }
        ip = targets[0] = "192.168.11.1";
        await Status();
    }
    void Device()
    {
        var address = new TextBox { Text = ip, FontSize = 16, Padding = new Thickness(8), Margin = new Thickness(0, 8, 0, 16) };
        var dialog = new Window { Title = L("Підключення"), Owner = this, Width = 470, Height = 400, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = C(Bg), ResizeMode = ResizeMode.NoResize };
        var confirm = Btn(L("Підтвердити пристрій на цей сеанс"), () =>
        {
            if (MessageBox.Show(dialog, L("Звірте MAC та IP із переліком клієнтів вашого роутера. Дозволити зміну налаштувань для ") + ip + " (" + observed + ")?", L("Перевірка пристрою"), MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                expected = observed.Replace("-", ""); dialog.Close(); Run(Status);
            }
        });
        confirm.IsEnabled = online && observed != null && !known && expected == null;
        address.TextChanged += (_, _) => confirm.IsEnabled = false;
        var content = Stack(T(L("Локальна IPv4-адреса"), 18, Ink, true), address, Btn(L("Підключитися"), () =>
        {
            var value = Private(address.Text.Trim());
            if (value == null) { MessageBox.Show(dialog, L("Введіть приватну IPv4-адресу.")); return; }
            dialog.Close();
            if (ip != value) { selected = null; expected = null; chosen = null; name = ssid = mode = last = scanTime = ""; nets.Clear(); foreach (var l in traces) l.Clear(); }
            ip = targets[0] = value; pass.Clear(); page = 0; Run(Status);
        }), T(L("Мережа: ") + (online ? ssid : "—") + "   •   MAC: " + (online ? observed ?? L("невідома") : "—"), 14, Sub, false, 12),
        T(known ? L("Пристрій уже підтверджено.") : L("Для перегляду підтвердження не потрібне. Перед записом звірте адресу з даними роутера."), 14, Sub, false, 12), confirm);
        content.Margin = new Thickness(22); dialog.Content = content; dialog.ShowDialog();
    }
    static async Task<JsonNode> Read(string path, string host = null)
    {
        var info = new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "curl.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        foreach (var v in new[] { "-q", "--noproxy", "*", "-fs", "--max-time", path == "getApList" ? "22" : "6", "--max-filesize", "524288", "http://" + (host ?? ip) + "/goform/" + path }) info.ArgumentList.Add(v);
        using var proc = Process.Start(info); var result = await proc.StandardOutput.ReadToEndAsync(); await proc.WaitForExitAsync(); if (proc.ExitCode != 0) throw new IOException();
        var j = JsonNode.Parse(result);
        if (j?["error"]?.ToString() != "0" || (path == "get_sys_main" && (j["opt"]?.ToString() != "main" || j["workmode"] == null))) throw new Exception(); return j;
    }
    bool dark = false, busy = false, known = false, online = false, testing = false;
    int page = 0; string ssid = "", mode = "", notice = "", scanTime = "", last = "", speed = L("Ще не виміряно");
    List<JsonNode> nets = new(); JsonNode chosen;
    string name = ""; bool ap = false; PasswordBox pass = new();
    List<int>[] traces = [[], [], []]; string[] targets = [ip, LocalAddress("ROUTER_IP", "192.168.0.1"), "1.1.1.1"];
    string Ink => dark ? "#EFF6FF" : "#152A40"; string Sub => dark ? "#ABBED2" : "#52677D"; string Paper => dark ? "#182A3A" : "#FFFFFF"; string Bg => dark ? "#0E1C29" : "#F0F4F8"; string Accent => dark ? "#60DDC5" : "#007863";
    static SolidColorBrush C(string s) => (SolidColorBrush)new BrushConverter().ConvertFromString(s);
    TextBlock T(string text, double size = 15, string color = null, bool bold = false, double bottom = 0) => new() { Text = text, FontSize = size, Foreground = C(color ?? Ink), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 0, 0, bottom), TextWrapping = TextWrapping.Wrap };
    StackPanel Stack(params UIElement[] items) { var s = new StackPanel(); foreach (var x in items) s.Children.Add(x); return s; }
    Border Card(UIElement child, string color = null, int pad = 22) => new() { Background = C(color ?? Paper), CornerRadius = new CornerRadius(14), Padding = new Thickness(pad), Margin = new Thickness(0, 0, 0, 14), Child = child };
    Grid Row(params (double w, UIElement el)[] items) { var g = new Grid(); foreach (var (w, e) in items) { Grid.SetColumn(e, g.ColumnDefinitions.Count); g.ColumnDefinitions.Add(new() { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) }); g.Children.Add(e); } return g; }
    B Btn(string text, Action action, string bg = "#087966", string fg = "White")
    {
        var b = new B { Content = text, FontSize = 14, FontWeight = FontWeights.SemiBold, Background = C(bg), Foreground = C(fg), Padding = new Thickness(14, 11, 14, 11), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 0, 5) };
        b.Template = (ControlTemplate)XamlReader.Parse("""
 <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Border CornerRadius="8" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value=".83"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".52"/></Trigger></ControlTemplate.Triggers></ControlTemplate>
 """); b.Click += (_, _) => action(); return b;
    }
    B HeaderButton(string text, string glyph, Action action, bool primary = false)
    {
        var button = primary ? Btn(text, action) : Btn(text, action, dark ? "#20394B" : "#E0E9F1", Ink);
        button.Height = 34;
        button.Padding = new Thickness(12, 0, 12, 0);
        button.Margin = new Thickness(0);
        button.VerticalAlignment = VerticalAlignment.Center;
        var icon = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 13, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 7, 0) };
        var label = new TextBlock { Text = text, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, label } };
        System.Windows.Automation.AutomationProperties.SetName(button, text);
        return button;
    }
    string[] titles => [L("Огляд"), L("Мережі Wi-Fi"), L("Налаштування"), L("Діагностика"), L("Мої пристрої")];
    StackPanel body; TextBlock[] stats = new TextBlock[3]; Canvas[] graphs = new Canvas[3];
    void Go(int p) { pass.Clear(); page = p; notice = ""; Draw(); }
    void Draw()
    {
        Background = C(Bg); var menu = Stack(Row((44, new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/Repeater.png")), Width = 36, Height = 36, HorizontalAlignment = HorizontalAlignment.Left }), (0, T(L("Репітер"), 25, "White", true, 5))), T(page == 4 ? "  Repeater Manager" : DeviceName, 14, "#9AB5CB", false, 14));
        menu.Children.Add(LanguageBar());
        menu.Children.Add(Btn(L("Мої пристрої"), ListDevices, page == 4 ? "#087966" : "#213E55"));
        for (int i = 0; i < 4; i++) { int k = i; var b = Btn(titles[i], () => Go(k), page == i ? "#275069" : "#10283E", page == i ? "#72F0D4" : "#DAE7F2"); if (page != 4) menu.Children.Add(b); }
        var foot = Stack(Btn(second ? L("Адреса панелі") : L("Перевірити MAC"), () => { if (second) AddressDialog(); else Device(); }, "#213E55"), Btn(dark ? L("☀   Світла тема") : L("☾   Темна тема"), () => { dark = !dark; Draw(); }, "#213E55"), Btn(L("Штатна панель  ↗"), NativePage, "#213E55"), T(ip, 14, "#B7CBDA"));
        if (page == 4) { foot.Children.RemoveAt(3); foot.Children.RemoveAt(2); foot.Children.RemoveAt(0); }
        foreach (var button in menu.Children.OfType<B>()) button.Padding = new Thickness(10, 8, 10, 8);
        var side = new DockPanel(); DockPanel.SetDock(foot, Dock.Bottom); side.Children.Add(foot); side.Children.Add(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var refresh = HeaderButton(busy ? L("Оновлення…") : L("Оновити"), "\uE72C",
            () => Run(page == 4 ? RefreshDevices : second ? CheckPanel : Status));
        refresh.ToolTip = L("Оновити стан");
        refresh.IsEnabled = !busy;
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(refresh);
        if (page == 4)
        {
            var add = HeaderButton(L("Додати пристрій"), "\uE710", () => EditEntry(null), true);
            add.Margin = new Thickness(8, 0, 0, 0);
            actions.Children.Add(add);
        }
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        header.Children.Add(T(titles[page], 29, null, true));
        body = Stack(header);
        body.Margin = new Thickness(30, 24, 30, 20);
        if (notice != "") body.Children.Add(Card(T(notice, 15, "#644308", true), "#FFF1CA", 14));
        if (page == 4) DevicesView();
        else if (second && page == 1) StationView();
        else if (second && page == 2) NativeSettings();
        else if (second && page == 0) CableView();
        else if (page == 0)
        {
            var hero = Stack(T(online ? L("●   ПАНЕЛЬ НА ЗВ’ЯЗКУ") : L("○   НЕМАЄ ЗВ’ЯЗКУ"), 13, "#88F2D2", true, 9), T(ssid == "" ? "Wireless-N" : ssid, 28, "White", true, 10), T(L("Репітер   /   ") + ip + "      •      " + (last == "" ? L("Очікування відповіді") : L("Дані на ") + last), 14, "#C5DCEE"));
            body.Children.Add(Card(Row((0, hero), (116, Wifi())), "#123F53", 26));
            body.Children.Add(Card(Row((0, Stack(T(L("Режим"), 13, Sub, false, 6), T(mode, 17, null, true))), (0, Stack(T(L("Ethernet цього ПК"), 13, Sub, false, 6), T(Link(), 17, null, true))), (0, Stack(T(L("Перевірка MAC"), 13, Sub, false, 6), T(known ? L("Збігається") : L("Не підтверджено"), 16, known ? Accent : Sub, true))))));
            body.Children.Add(Row((0, T(L("Затримка мережі"), 20, null, true, 10)), (166, T(L("Останні 60 проб"), 14, Sub))));
            Graphs(); body.Children.Add(Btn(L("Знайти доступні мережі Wi-Fi   →"), () => { Go(1); Run(Scan); }));
        }
        else if (page == 1)
        {
            body.Children.Add(Card(Row((0, Stack(T(L("Пошук із репітера"), 18, null, true, 5), T(scanTime == "" ? L("Під час пошуку можливі короткі перебої.") : scanTime, 14, Sub))), (155, Btn(L("Сканувати"), () => Run(Scan))))));
            foreach (var n in nets)
            {
                int.TryParse(n["dbm"]?.ToString(), out int d);
                var pick = Btn(L("Вибрати"), () => { chosen = n; ap = false; name = ssid; Go(2); }); pick.IsEnabled = Valid(n);
                body.Children.Add(Card(Row((0, Stack(T(n["ssid"]?.ToString() is { Length: > 0 } v ? v : L("Прихована мережа"), 17, null, true), T(n["bssid"] + "   ·   " + n["security"], 13, Sub))), (145, Stack(T(L("Канал ") + n["channel"]), T(d < 0 && d >= -120 ? d + " dBm" : L("Немає даних"), 13, Sub))), (111, pick)), null, 16));
            }
            body.Children.Add(T(L("Можна вибрати захищену мережу WPA2PSK/AES на 2,4 ГГц. Якщо назви збігаються, звір BSSID з адресою точки доступу на роутері."), 14, Sub));
        }
        else if (page == 2) Settings();
        else { Graphs(); body.Children.Add(Card(Stack(T(L("Швидкість інтернету"), 20, null, true, 8), T(speed, 16, Accent, true, 10), T(L("Cloudflare • 10 МБ завантаження і 5 МБ віддачі. Тест використовує поточний маршрут Windows."), 14, Sub, false, 13), Btn(L("Виміряти швидкість"), () => Run(Test))))); body.Children.Add(T(L("Проби що дві секунди до ") + (second ? "" : ip + ", ") + targets[1] + L(" та 1.1.1.1. Пропуск відповіді ICMP не завжди означає втрату з’єднання."), 14, Sub)); }
        Content = Row((210, new Border { Child = side, Padding = new Thickness(17, 20, 17, 16), Background = C("#10283E") }), (0, new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto })); ((Grid)Content).Background = Background; IsEnabled = !busy;
    }
    UIElement Wifi() { var c = new Canvas { Width = 108, Height = 97 }; foreach (int r in new[] { 18, 33, 48 }) c.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse($"M {54 - r}, {80 - r} Q 54,{80 - 2 * r} {54 + r},{80 - r}"), Stroke = C("#72E8CD"), StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); var e = new Ellipse { Width = 12, Height = 12, Fill = C("#72E8CD") }; Canvas.SetLeft(e, 48); Canvas.SetTop(e, 74); c.Children.Add(e); return c; }
    static string Link() { var a = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(x => x.Name == "Ethernet" && x.OperationalStatus == OperationalStatus.Up); return a == null ? L("Немає зв’язку") : a.Speed / 1000000 + L(" Мбіт/с"); }
    void Graphs() { var s = Stack(); for (int i = second ? 1 : 0; i < 3; i++) { stats[i] = T("", 13, Sub); graphs[i] = new Canvas { Height = 44, ClipToBounds = true }; var row = Row((195, Stack(T(new[] { L("Репітер"), L("Роутер"), L("Інтернет") }[i], 16, null, true, 3), stats[i])), (0, graphs[i])); row.Margin = new Thickness(0, 7, 0, 7); s.Children.Add(row); } body.Children.Add(Card(s)); Paint(); }
    void Paint()
    {
        if (page != 0 && page != 3) return; for (int i = second ? 1 : 0; i < 3; i++)
        {
            var l = traces[i]; var g = graphs[i]; g.Children.Clear(); var good = l.Where(x => x >= 0).ToArray(); stats[i].Text = l.Count == 0 ? L("Очікування…") : (good.Length == 0 ? "—" : (English ? $"{good.Average():0.#} ms" : $"{good.Average():0.#} мс")) + L("  ·  пропуски ") + (l.Count - good.Length) + "/" + l.Count;
            double w = g.ActualWidth / 60; for (int k = 0; k < 60; k++) { int v = k < l.Count ? l[k] : 0; double h = v < 0 ? 42 : Math.Min(42, 4 + v * 1.1); var bar = new Rectangle { Width = Math.Max(1, w - 2), Height = h, RadiusX = 2, RadiusY = 2, Fill = C(k >= l.Count ? Bg : v < 0 ? "#E66B50" : Accent), ToolTip = k >= l.Count ? null : v < 0 ? L("Без відповіді") : v + L(" мс") }; Canvas.SetLeft(bar, k * w); Canvas.SetTop(bar, 43 - h); g.Children.Add(bar); }
        }
    }
    async Task Probe() { if (testing || page == 4) return; testing = true; var generation = profileId; if (second) RefreshCable(); var vals = await Task.WhenAll(targets.Select(async h => { if (second && h == targets[0] && h != targets[1]) return -1; try { using var p = new Ping(); var r = await p.SendPingAsync(h, 1200); return r.Status == IPStatus.Success ? (int)r.RoundtripTime : -1; } catch { return -1; } })); if (generation != profileId) { testing = false; return; } for (int i = 0; i < 3; i++) { traces[i].Add(vals[i]); if (traces[i].Count > 60) traces[i].RemoveAt(0); } Paint(); testing = false; }
    async Task Status()
    {
        online = known = false; var j = await Read("get_sys_main"); online = true; observed = await Task.Run(Mac); known = observed != null && observed.Replace("-", "") == expected; ssid = j["ssid"]?.ToString() ?? ""; mode = j["isconfig"]?.ToString() == "0" ? L("Не налаштовано") : j["workmode"]?.ToString() == "2" ? L("Повторювач (2)") : L("Код ") + j["workmode"]; last = DateTime.Now.ToString("HH:mm:ss"); if (name == "") name = ssid;
    }
    async Task Scan() { await Status(); var j = await Read("getApList"); nets = j["apclientlist"]?.AsArray().Where(x => x is JsonObject).ToList() ?? []; scanTime = (English ? $"Access points found: {nets.Count}   ·   {DateTime.Now:HH:mm:ss}" : $"Знайдено точок доступу: {nets.Count}   ·   {DateTime.Now:HH:mm:ss}"); }
    static bool Valid(JsonNode n) => n?["security"]?.ToString() == "WPA2PSK/AES" && int.TryParse(n["channel"]?.ToString(), out int ch) && ch >= 1 && ch <= 14 && n["bssid"] != null && n["extch"] != null && n["ssid"]?.ToString().Length > 0;
    async Task Test()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(35) }; speed = L("Тест не завершено"); var t = Stopwatch.StartNew(); var a = await client.GetByteArrayAsync("https://speed.cloudflare.com/__down?bytes=10000000"); if (a.Length != 10000000) throw new Exception(); speed = (English ? $"↓ {80 / t.Elapsed.TotalSeconds:0.0} Mbps" : $"↓ {80 / t.Elapsed.TotalSeconds:0.0} Мбіт/с"); using var bytes = new ByteArrayContent(new byte[5000000]); t.Restart(); using var r = await client.PostAsync("https://speed.cloudflare.com/__up", bytes); r.EnsureSuccessStatusCode(); speed += (English ? $"     ↑ {40 / t.Elapsed.TotalSeconds:0.0} Mbps     ·     {DateTime.Now:HH:mm}" : $"     ↑ {40 / t.Elapsed.TotalSeconds:0.0} Мбіт/с     ·     {DateTime.Now:HH:mm}");
    }
    async void Run(Func<Task> f) { if (busy) return; busy = true; notice = ""; Draw(); try { await f(); } catch { notice = second ? L("Перевірте доступ до мережі.") : online ? L("Операція не завершена. Перевір з’єднання та спробуй знову.") : L("Панель недоступна. Відкрий «Мої пристрої» і звір адресу ") + ip + L(" у списку DHCP роутера."); } finally { busy = false; Draw(); } }
    void Settings()
    {
        B Tab(string title, bool val) => Btn(title, () => { ap = val; pass.Clear(); Draw(); }, ap == val ? "#087966" : "#39546B");
        body.Children.Add(Row((0, Tab(L("Повторювач"), false)), (10, T("")), (0, Tab(L("Точка доступу"), true))));
        var input = new TextBox { Text = name, FontSize = 16, Padding = new Thickness(9), Margin = new Thickness(0, 6, 0, 14) };
        input.TextChanged += (_, _) => name = input.Text;
        pass = new PasswordBox { FontSize = 16, Padding = new Thickness(9), Margin = new Thickness(0, 6, 0, 14), MaxLength = 63 };
        var s = Stack(T(ap ? L("Потрібен кабель від основного роутера. З поточним кабелем до ПК інтернет може зникнути.") : L("Репітер отримує інтернет через Wi-Fi та передає його на комп’ютер кабелем."), 15, Sub, false, 15));
        if (!ap) s.Children.Add(Btn(chosen == null ? L("Вибрати мережу роутера →") : chosen["ssid"] + "  ·  " + chosen["bssid"] + "   →", () => Go(1), "#34506B"));
        s.Children.Add(T(L("Назва мережі репітера"), 15, null, true)); s.Children.Add(input); s.Children.Add(T(ap ? L("Новий пароль Wi-Fi") : L("Пароль вибраної мережі роутера"), 15, null, true)); s.Children.Add(pass);
        s.Children.Add(T(L("Пароль не зберігається на диску. Пристрій отримує його через HTTP без шифрування. Використовуй лише в довіреній мережі."), 14, Sub, false, 12));
        var save = Btn(L("Переглянути зміни"), Review); save.IsEnabled = known && online && (ap || Valid(chosen)); s.Children.Add(save);
        if (!known) s.Children.Add(T(L("Для запису відкрийте «Перевірити MAC» і підтвердьте MAC-адресу."), 14, Sub));
        body.Children.Add(Card(s));
    }
    static Dictionary<string, string> Fields(bool point, JsonNode n, string title, string key) => point ? new() { { "ssid", title }, { "security", "1" }, { "key", key } } : new() { { "ssid", n["ssid"].ToString() }, { "channel", n["channel"].ToString() }, { "extch", n["extch"].ToString() }, { "security", "WPA2PSK" }, { "enc", "AES" }, { "key", key }, { "bssid", n["bssid"].ToString() }, { "extap2g", title }, { "extap5g", "" } };
    void Review()
    {
        if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl) || Encoding.UTF8.GetByteCount(name) > 32 || pass.Password.Length < 8 || pass.Password.Any(x => x < 32 || x > 126)) { MessageBox.Show(this, L("Назва має містити 1–32 байти UTF-8. Пароль має містити 8–63 друковані символи ASCII.")); return; }
        if (MessageBox.Show(this, (ap ? L("Точка доступу • потрібен кабель від роутера") : L("Повторювач через ") + chosen["ssid"] + " (" + chosen["bssid"] + ")") + L("\nНазва Wi-Fi: ") + name + L("\n\nЗміни замінять поточну конфігурацію. Зв’язок може зникнути, а IP змінитися. Застосувати?"), L("Підтвердження"), MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var data = Fields(ap, chosen, name, pass.Password); pass.Clear(); var before = ssid;
        Run(async () =>
        {
            await Status(); if (!known || ssid != before) { notice = L("Пристрій або його конфігурація змінилися. Запис скасовано."); return; }
            try { using var form = new FormUrlEncodedContent(data); using var r = await http.PostAsync("http://" + ip + "/goform/" + (ap ? "workmode" : "wisp_conf"), form); r.EnsureSuccessStatusCode(); notice = JsonNode.Parse(await r.Content.ReadAsStringAsync())?["error"]?.ToString() == "0" ? L("Репітер прийняв запит. Через 30 секунд онови стан.") : L("Немає підтвердження. Онови стан."); } catch { notice = L("Зв’язок перервався. Перш ніж повторювати запис, перевір стан через 30 секунд."); }
            online = known = false; page = 0;
        });
    }
    public PanelApp(bool check)
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Repeater/1.0"); http.DefaultRequestHeaders.Accept.ParseAdd("*/*"); Icon = new BitmapImage(new Uri("pack://application:,,,/Assets/Repeater.ico")); Title = L("Репітер • Керування Wi-Fi"); Width = 1020; Height = 768; MinWidth = 840; MinHeight = 610; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = new FontFamily("Segoe UI"); InitCatalog(check); Draw();
        if (check) { ShowInTaskbar = false; Left = -10000; WindowStartupLocation = WindowStartupLocation.Manual; }
        if (!check) Loaded += async (_, _) => { if (page == 4) Run(RefreshDevices); else if (second && Environment.GetCommandLineArgs().Contains("--connect")) Run(ConnectCable); else Run(second ? CheckPanel : Discover); var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; timer.Tick += async (_, _) => await Probe(); timer.Start(); await Probe(); };
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--temporary-ip" && int.TryParse(args[1], out int parent) && Guid.TryParse(args[2], out var id))
        {
            try { Environment.ExitCode = Lease(parent, id); } catch { Environment.ExitCode = 10; }
            return;
        }
        LoadLanguage();
        var app = new Application(); app.DispatcherUnhandledException += (_, e) => { e.Handled = true; MessageBox.Show(L("Помилка панелі: ") + e.Exception.GetType().Name + " — " + e.Exception.Message); }; bool check = args.Contains("--check"); var w = new PanelApp(check); w.Closed += (_, _) => w.EndLease();
        if (check) w.Loaded += async (_, _) =>
        {
            try
            {
                Directory.CreateDirectory("work");
                try { if (w.second && args.Contains("--session-test")) await w.ConnectCable(); else if (w.second) await w.CheckPanel(); else { await w.Discover(); await w.Scan(); } } catch { w.notice = L("Немає відповіді"); }
                await w.Probe(); var n = w.nets.FirstOrDefault(Valid); if (n != null && Fields(false, n, "test", "dummy123")["extap2g"] != "test") throw new Exception();
                await w.RefreshDevices(); for (int i = 0; i < 5; i++) { w.Go(i); w.UpdateLayout(); w.Paint(); w.UpdateLayout(); var bmp = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, PixelFormats.Pbgra32); bmp.Render((Visual)w.Content); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); using var f = File.Create($"work/view{i}.png"); png.Save(f); }
                File.WriteAllText("work/check.txt", $"identified {w.identified} stations {w.stations.Count} online {w.online} known {w.known} networks {w.nets.Count} eligible {w.nets.Count(Valid)}");
            }
            catch (Exception e) { File.WriteAllText("work/check.txt", e.ToString()); }
            app.Shutdown();
        };
        app.Run(w);
    }
}
