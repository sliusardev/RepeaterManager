using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Net.NetworkInformation;

partial class PanelApp
{
    record DeviceEntry(string Name, string IP, int Kind, string Bssid="", bool Https=false);
    record Catalog(List<DeviceEntry> Items, string Selected);
    List<DeviceEntry> saved = new();
    readonly Dictionary<string, int> reports = new();
    readonly string catalogPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RepeaterManager", "devices.json");
    bool checkMode, catalogUnreadable;
    string lastCatalog;
    string selected;
    int revision; bool tryDefault;
    string DeviceName => saved.Find(x => x.IP == selected)?.Name ?? (second ? "Range Extender" : "Wireless-N");
    void InitCatalog(bool check)
    {
        checkMode = check;
        try
        {
            if (File.Exists(catalogPath))
            {
                lastCatalog = File.ReadAllText(catalogPath);
                var c = JsonSerializer.Deserialize<Catalog>(lastCatalog);
                saved = c.Items.Where(x => x != null && ((Private(x.IP) == x.IP && x.IP != null) || (x.Kind>=3 && x.IP=="" && Radios(x.Bssid).Any() && Radios(x.Bssid).All(ValidRadio))) && !string.IsNullOrWhiteSpace(x.Name) && x.Kind >= 0 && x.Kind < Brands.Length+3).DistinctBy(x => x.IP==""?x.Bssid:x.IP).Take(24).ToList();
                catalogUnreadable = saved.Count != c.Items.Count;
                selected = c.Selected;
            }
            else
            {
                tryDefault = true; saved.Add(new("Wireless-N", ip, 1));
                saved.Add(new("Wi-Fi Extender", Factory, 2));
            }
        }
        catch { catalogUnreadable = true; }
        if (second) selected = Factory;
        if (!second && Private(Environment.GetEnvironmentVariable("REPEATER_IP")) != null) selected = ip;
        var entry = saved.Find(x => x.IP == selected);
        if (entry != null && entry.Kind<3) { ip = targets[0] = entry.IP; second = entry.Kind == 2 || (entry.Kind == 0 && ip == Factory); }
        else if (second) ip = targets[0] = Factory;
        if (!check && !Environment.GetCommandLineArgs().Contains("--extender") && Environment.GetEnvironmentVariable("REPEATER_IP") == null) page = 4;
    }
    bool SaveCatalog(Catalog changes, Window owner)
    {
        if (checkMode) return false;
        if (catalogUnreadable)
        {
            MessageBox.Show(owner, L("Файл профілів пошкоджений або несумісний. Зміни не записано."));
            return false;
        }
        var tmp = catalogPath + "." + Guid.NewGuid() + ".tmp";
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(catalogPath));
            using var guard = new FileStream(catalogPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            var current = File.Exists(catalogPath) ? File.ReadAllText(catalogPath) : null;
            if (current != lastCatalog)
            {
                MessageBox.Show(owner, L("Список пристроїв змінився в іншому вікні. Перезапусти програму, щоб завантажити актуальний список."));
                return false;
            }
            var json = JsonSerializer.Serialize(changes);
            File.WriteAllText(tmp, json);
            File.Move(tmp, catalogPath, true);
            lastCatalog = json;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(owner, L("Не вдалося записати профілі. Перевір доступ до файлу та спробуй ще раз."));
            return false;
        }
        finally { try { File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
    static async Task<int> Detect(string address)
    {
        if (string.IsNullOrEmpty(address) || Private(address) != address) return 0;
        if (address == Factory && !NetworkInterface.GetAllNetworkInterfaces().Any(n => n.GetIPProperties().UnicastAddresses.Any(a => a.Address.ToString().StartsWith("10.10.10.")))) return -1;
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(3), MaxResponseContentBufferSize = 524288 };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Repeater/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("*/*");
            var url = "http://" + address;
            using var r = await client.GetAsync(url + "/");
            var html = await r.Content.ReadAsStringAsync();
            if (html.Contains("<title>Wi-Fi Extender</title>", StringComparison.OrdinalIgnoreCase) && html.Contains("selectap.html")) return 2;
            if (r.Headers.Location?.OriginalString.EndsWith("/home.html") == true || html.Contains("wispmode") || html.Contains("home.html"))
            {
                var j = await Read("get_sys_main", address);
                if (j["workmode"] != null) return 1;
            }
            return 3;
        }
        catch { return 0; }
    }
    static async Task<int> CheckAddress(DeviceEntry entry)
    {
        int result=0;
        if(entry.Kind<3) result=await Detect(entry.IP);
        else if(Private(entry.IP)!=null) {
            try {
                using var client=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false,UseProxy=false,UseCookies=false }) {Timeout=TimeSpan.FromSeconds(3)};
                using var response=await client.GetAsync((entry.Https?"https":"http")+"://"+entry.IP+"/",HttpCompletionOption.ResponseHeadersRead);
                result=4;
            } catch { }
        }
        return result;
    }
    async Task RefreshDevices()
    {
        int token = ++revision;
        if (tryDefault)
        {
            tryDefault = false;
            try
            {
                var records = await System.Net.Dns.GetHostAddressesAsync("zjqi.cn").WaitAsync(TimeSpan.FromSeconds(2));
                var local = records.Select(a => Private(a.ToString())).FirstOrDefault(a => a != null && a != Factory);
                if (local != null && await Detect(local) == 1) saved[0] = new("Wireless-N", local, 1);
            }
            catch { }
        }
        var wifi = saved.Any(x=>x.Kind>=3 && Radios(x.Bssid).Any()) ? ReadSignals() : null;
        using var throttle = new SemaphoreSlim(3);
        await Task.WhenAll(saved.ToArray().Select(async entry =>
        {
            await throttle.WaitAsync();
            try
            {
                if (token != revision) return;
                int result = await CheckAddress(entry);
                if (token == revision) reports[entry.IP] = result;
            }
            finally { throttle.Release(); }
        }));
        if(wifi!=null){var readings=await wifi; if(token==revision) signals=readings;}
    }
    void ListDevices()
    {
        Go(4); Run(RefreshDevices);
    }
    void Choose(DeviceEntry entry)
    {
        if(entry.Kind>=3){RouterView(entry);return;}
        var result = reports.GetValueOrDefault(entry.IP);
        if (result == 3 || (result > 0 && entry.Kind > 0 && entry.Kind != result))
        {
            MessageBox.Show(this, L("Панель не відповідає вибраному типу. Перевірте IP і тип пристрою.")); return;
        }
        var kind = entry.Kind == 0 ? (entry.IP == Factory ? 2 : result) : entry.Kind;
        if (kind < 1) { MessageBox.Show(this, L("Не вдалося визначити тип. Перевірте адресу або виберіть тип вручну.")); return; }
        if (entry.IP != ip || second != (kind == 2))
        {
            EndLease(); lease = null; profileId++;
            identified = known = online = ap = false; expected = observed = null; chosen = null;
            stations.Clear(); nets.Clear(); stamp = 0;
            foreach (var l in traces) l.Clear();
            panel = L("Не перевірено"); ssid = last = name = mode = scanTime = ""; speed = L("Ще не виміряно");
        }
        selected = ip = targets[0] = entry.IP;
        second = kind == 2;
        SaveCatalog(new Catalog(saved, selected), this); Go(0);
        if (second && ip == Factory && result == -1 && lease?.HasExited != false) { SessionClick(); return; }
        Run(second ? CheckPanel : Status);
    }
    void DevicesView()
    {
        if (catalogUnreadable) body.Children.Add(T(L("Не вдалося прочитати всі профілі. Запис заблоковано для захисту даних."), 14, Ink));
        foreach (var item in saved)
        {
            int result = reports.GetValueOrDefault(item.IP);
            string type = item.Kind switch { 1 => "Wireless-N", 2 => "Wi-Fi Extender", _ => result switch { 1 => "Wireless-N", 2 => "Wi-Fi Extender", _ => L("Автовизначення") } };
            string state = busy ? L("Перевірка…") : result switch { -1 => L("Потрібен сеанс Ethernet"), 1 or 2 => L("Панель доступна"), 3 => L("Невідома панель"), _ => L("Немає відповіді") };
            if(item.Kind>=3){
                type=Brands[item.Kind-3];
                if(!busy){
                    var signal=SignalText(item);
                    state=(item.IP==""?L("IP невідомий"):result==4?L("Панель відповідає"):L("Панель не відповідає"))+(signal!=""?"   ·   "+signal:Radios(item.Bssid).Any()?L("   ·   Немає даних Wi-Fi"):"");
                }
            }
            var label = T(item.Name, 20, Ink, true, 3);
            var info = Stack(label, T(type + (item.IP==""?"":"    /    " + item.IP), 14, Sub, false, 8), T("●  " + state, 14, result is 1 or 2 or 4 || SignalText(item)!="" ? Accent : Sub, true));
            var action = Stack(Btn(result == -1 ? L("Підключити") : L("Відкрити"), () => Choose(item)), Btn(L("Редагувати"), () => EditEntry(item), "#34506B"));
            body.Children.Add(Card(Row((0, info), (146, action))));
        }
        body.Children.Add(T(L("Профілі зберігаються на цьому ПК без паролів. Вибір профілю не перемикає Wi-Fi комп’ютера. Для тимчасової адреси Windows запитає підтвердження."), 14, Sub));
    }
    static bool Conflicts(DeviceEntry entry, string address, string[] ids) =>
        (address != "" && entry.IP == address) || Radios(entry.Bssid).Intersect(ids).Any();

    static int MatchKind(int template, int result) => template switch
    {
        0 when result is 1 or 2 or 3 => result,
        1 or 2 when result == template => result,
        >= 3 when result == 4 => template,
        _ => 0
    };

    void EditEntry(DeviceEntry old)
    {
        if (old == null && saved.Count >= 24) { MessageBox.Show(this, L("Максимум 24 пристрої.")); return; }
        var d = new Window { Owner = this, Title = old == null ? L("Додати пристрій") : L("Редагувати пристрій"), Width = 485, SizeToContent=SizeToContent.Height, MaxHeight=SystemParameters.WorkArea.Height, Background = C(Bg), WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize };
        TextBox Field(string value) => new() { Text = value, Padding = new Thickness(9), FontSize = 16, Margin = new Thickness(0, 4, 0, 14) };
        var nick = Field(old?.Name ?? ""); nick.MaxLength = 32;
        var addr = Field(old?.IP ?? "");
        var type = new ComboBox { ItemsSource = new[] { L("Автовизначення"), "Wireless-N • zjqi.cn", "Wi-Fi Extender • W/R" }.Concat(Brands.Select(b=>L("Роутер • ")+b)).ToArray(), SelectedIndex = old?.Kind ?? 0, FontSize = 15, Padding = new Thickness(8), Margin = new Thickness(0, 4, 0, 22) };
        var hint = T("", 14, Sub, false, 10);
        var matches = Stack();
        var find = Btn(L("Знайти автоматично"), () => { }, "#34506B");
        var search = Stack(find, hint, matches);
        void ResetSearch()
        {
            matches.Children.Clear();
            hint.Text = L("Залиш IP порожнім і натисни «Знайти автоматично».");
        }
        addr.TextChanged += (_, _) => ResetSearch();
        var radio=Field(old?.Bssid??"");
        var secure=new CheckBox{Content="HTTPS",Foreground=C(Ink),IsChecked=old?.Https??false,Margin=new Thickness(0,0,0,12)};
        var choices=new WrapPanel();
        var extras=Stack(choices,Btn(L("Підставити IP основного шлюзу"),()=>{
            var ips=Gateways();
            if(ips.Length==1) addr.Text=ips[0]; else MessageBox.Show(d,L("Вкажи адресу вручну. Знайдені шлюзи — ")+string.Join(", ",ips));
        },"#34506B"), T(L("BSSID через кому • можна вказати замість IP"),14,Ink),radio,secure);
        string[] Gateways() => NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211).SelectMany(n=>n.GetIPProperties().GatewayAddresses).Select(g=>Private(g.Address.ToString())).Where(a=>a!=null).Distinct().ToArray();
            string[] Suggestions() => type.SelectedIndex switch {
                5=>["192.168.50.1","192.168.1.1"],
                7=>["192.168.1.1"],
                9=>["192.168.31.1"],
                11=>["192.168.88.1"],
                _=>["192.168.0.1","192.168.1.1"]
            };
        secure.Click += (_, _) => ResetSearch();
        void UseAddress(string address, int kind)
        {
            if (type.SelectedIndex == 0) type.SelectedIndex = kind;
            matches.Children.Clear();
            addr.Text = address;
            if (string.IsNullOrWhiteSpace(nick.Text)) nick.Text = kind == 1 ? "Wireless-N" : kind == 2 ? "Wi-Fi Extender" : Brands[kind-3];
            var existing = saved.Find(x => x != old && x.IP == address);
            hint.Text = existing == null ? L("Панель відповідає. Перевір назву й натисни «Зберегти».")
                : (English ? $"This IP is already saved under “{existing.Name}”." : $"Цей IP уже є у профілі «{existing.Name}». Повторно додавати його не потрібно.");
        }
        find.Click += async (_, _) =>
        {
            find.IsEnabled = type.IsEnabled = addr.IsEnabled = extras.IsEnabled = false;
            matches.Children.Clear();
            hint.Text = L("Перевіряю відомі адреси…");
            try
            {
                int kind = type.SelectedIndex;
                bool https = kind >= 3 && secure.IsChecked == true;
                var gateways = Gateways();
                var candidates = new HashSet<string> { Private(addr.Text.Trim()) };
                foreach (var x in saved.Where(x => kind == 0 || x.Kind == kind || x.Kind == 0))
                    if (Private(x.IP) != null && (kind != 0 || !x.Https)) candidates.Add(x.IP);
                if (kind == 0 || kind >= 3)
                {
                    candidates.UnionWith(gateways);
                    candidates.UnionWith(Suggestions());
                }
                if (kind is 0 or 2) candidates.Add(Factory);
                if (kind is 0 or 1)
                {
                    candidates.Add("192.168.11.1");
                    try
                    {
                        var records = await System.Net.Dns.GetHostAddressesAsync("zjqi.cn").WaitAsync(TimeSpan.FromSeconds(2));
                        candidates.UnionWith(records.Select(a => Private(a.ToString())).Where(a => a != null).Take(2));
                    }
                    catch (Exception ex) when (ex is TimeoutException or System.Net.Sockets.SocketException) { }
                }
                if (!d.IsVisible) return;
                if (!https)
                    candidates.ExceptWith(saved.Where(x => x.Https).Select(x => x.IP));
                using var limit = new SemaphoreSlim(4);
                var results = await Task.WhenAll(candidates.Where(a => a != null).Select(async a =>
                {
                    await limit.WaitAsync();
                    try
                    {
                        int result = d.IsVisible ? await CheckAddress(new DeviceEntry("", a, kind, "", https)) : 0;
                        return (Address: a, Kind: MatchKind(kind, result), NeedsCable: result == -1);
                    }
                    finally { limit.Release(); }
                }));
                if (!d.IsVisible) return;
                var found = results.Where(r => r.Kind > 0).ToArray();
                if (found.Length == 1 && found[0].Kind is 1 or 2)
                    UseAddress(found[0].Address, found[0].Kind);
                else if (found.Length == 0)
                    hint.Text = kind == 2 && results.Any(r => r.NeedsCable)
                        ? L("Для перевірки 10.10.10.254 потрібен сеанс Ethernet. Підключи кабель і вибери «Підключити» у профілі W/R або введи поточний IP.")
                        : L("За відомими адресами панелі не знайдено. Перевір підключення або введи IP зі списку DHCP основного роутера.");
                else
                {
                    hint.Text = found.Any(r => r.Kind >= 3)
                        ? L("Вибери адресу. Відповідь вебсторінки не підтверджує модель. Шлюз зазвичай є основним роутером.")
                        : L("Знайдено кілька панелей. Вибери потрібну.");
                    foreach (var r in found.OrderByDescending(r => gateways.Contains(r.Address)))
                    {
                        var label = r.Kind switch { 1 => "Wireless-N", 2 => "Wi-Fi Extender", _ => https ? "HTTPS" : "HTTP" };
                        if (gateways.Contains(r.Address)) label += L(" · шлюз");
                        if (saved.Any(x => x != old && x.IP == r.Address)) label += L(" · збережено");
                        matches.Children.Add(Btn(r.Address + " · " + label, () => UseAddress(r.Address, r.Kind)));
                    }
                }
            }
            catch { hint.Text = L("Пошук не завершився. Перевір підключення або введи IP вручну."); }
            finally { find.IsEnabled = type.IsEnabled = addr.IsEnabled = extras.IsEnabled = true; }
        };
        string suggestedName = null;
        void Template(){

            ResetSearch();
            choices.Children.Clear();
            foreach(var candidate in Suggestions()){
                var button=Btn(candidate,()=>addr.Text=candidate,"#34506B");
                button.Width=169;button.Margin=new Thickness(0,0,8,8);
                choices.Children.Add(button);
            }
            extras.Visibility=type.SelectedIndex>=3?Visibility.Visible:Visibility.Collapsed;
            if (old == null && (nick.Text == "" || nick.Text == suggestedName))
            {
                suggestedName = type.SelectedIndex switch
                {
                    0 => "", 1 => "Wireless-N", 2 => "Wi-Fi Extender", _ => Brands[type.SelectedIndex - 3]
                };
                nick.Text = suggestedName;
            }
        }
        type.SelectionChanged+=(_,_)=>Template(); Template();
        void Finish(DeviceEntry next)
        {
            var items = saved.ToList();
            if (old == null) items.Add(next);
            else if (next == null) items.Remove(old);
            else items[items.IndexOf(old)] = next;
            bool detach = old != null && selected == old.IP && (next?.IP != old.IP || next?.Kind != old.Kind);
            if (!SaveCatalog(new Catalog(items, detach ? null : selected), d)) return;
            saved = items;
            if (detach) { EndLease(); selected = null; known = online = identified = false; expected = null; }
            d.Close();
            ListDevices();
        }
        var content = Stack(T(L("Шаблон пристрою"),15,Ink,true),type,T(L("Назва пристрою"), 15, Ink, true), nick, T(L("Локальна IPv4-адреса"), 15, Ink, true), addr, search, extras,
        Btn(L("Зберегти"), () =>
        {
            if (!find.IsEnabled) return;
            if (string.IsNullOrWhiteSpace(addr.Text) && (type.SelectedIndex < 3 || string.IsNullOrWhiteSpace(radio.Text)))
            {
                find.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                return;
            }
            var value = Private(addr.Text.Trim());
            var ids=type.SelectedIndex>=3?Radios(radio.Text).Distinct().ToArray():Array.Empty<string>();
            if(!ids.All(ValidRadio)){MessageBox.Show(d,L("Формат BSSID — AA:BB:CC:DD:EE:FF"));return;}
            if(ids.Length>0 && addr.Text.Trim()=="") value="";
            if (string.IsNullOrWhiteSpace(nick.Text) || value == null || value != addr.Text.Trim()) { MessageBox.Show(d, L("Вкажіть назву та локальну IPv4-адресу, наприклад 192.168.11.1.")); return; }
            if (saved.Any(x => x != old && Conflicts(x, value, ids))) { MessageBox.Show(d, L("Ця IP-адреса або BSSID вже є у списку.")); return; }
            var next = new DeviceEntry(nick.Text.Trim(), value, type.SelectedIndex,string.Join(", ",ids),type.SelectedIndex>=3 && secure.IsChecked==true);
            Finish(next);
        }), Btn(L("Скасувати"), () => d.Close(), "#34506B"));
        if (old != null) content.Children.Add(Btn(L("Видалити зі списку"), () =>
        {
            if (MessageBox.Show(d, L("Видалити профіль «") + old.Name + L("» лише з цього ПК?"), L("Видалення профілю"), MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes) { Finish(null); }
        }, "#993F38"));
        content.Margin = new Thickness(25); d.Content = new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}; d.ShowDialog();
    }
}
