using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Text;

partial class PanelApp
{
    const string AliasIP = "10.10.10.100", Factory = "10.10.10.254";
    EventWaitHandle stopLease;
    Process lease;
    bool identified;
    List<(string name, string mac)> stations = new();
    static NetworkInterface Cable() => NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(a => a.Name == "Ethernet" && a.NetworkInterfaceType == NetworkInterfaceType.Ethernet && a.OperationalStatus == OperationalStatus.Up);
    static bool HasAlias() => Cable()?.GetIPProperties().UnicastAddresses.Any(a => a.Address.ToString() == AliasIP && a.DuplicateAddressDetectionState == DuplicateAddressDetectionState.Preferred) == true;
    static string Net(string args)
    {
        using var cmd = Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "netsh.exe"), "interface ipv4 " + args) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
        string result = cmd.StandardOutput.ReadToEnd();
        cmd.WaitForExit();
        if (cmd.ExitCode != 0) throw new InvalidOperationException();
        return result;
    }
    static int Lease(int parent, Guid id)
    {
        using var owner = Process.GetProcessById(parent);
        if (owner.ProcessName != Process.GetCurrentProcess().ProcessName) return 1;
        using var stop = EventWaitHandle.OpenExisting("Local\\Repeater-" + id);
        var nic = Cable(); if (nic == null) return 2;
        var v4 = nic.GetIPProperties().GetIPv4Properties();
        if (!v4.IsDhcpEnabled || NetworkInterface.GetAllNetworkInterfaces().Any(a => a.GetIPProperties().UnicastAddresses.Any(u => u.Address.ToString().StartsWith("10.10.10.")))) return 3;
        int ix = v4.Index;
        string state = Net($"show interface interface={ix} level=verbose");
        bool changed = Regex.IsMatch(state, @"(?im)DHCP/Static IP coexistence\s*:\s*disabled");
        if (!changed && !Regex.IsMatch(state, @"(?im)DHCP/Static IP coexistence\s*:\s*enabled")) return 4;
        bool added = false;
        try
        {
            if (changed) Net($"set interface interface={ix} dhcpstaticipcoexistence=enabled store=active");
            if (!Regex.IsMatch(Net($"show interface interface={ix} level=verbose"), @"(?im)DHCP/Static IP coexistence\s*:\s*enabled")) return 5;
            Net($"add address name={ix} address={AliasIP} mask=255.255.255.0 store=active skipassource=false");
            added = true;
            if (Cable()?.GetIPProperties().GetIPv4Properties().IsDhcpEnabled != true) return 6;
            for (int i = 0; i < 600 && !owner.HasExited && !stop.WaitOne(1000); i++) { }
        }
        finally
        {
            try
            {
                if (added) Net($"delete address name={ix} address={AliasIP} store=active");
            }
            finally
            {
                if (changed) Net($"set interface interface={ix} dhcpstaticipcoexistence=disabled store=active");
                if (added && Cable()?.Id == nic.Id && !Cable().GetIPProperties().GetIPv4Properties().IsDhcpEnabled) Net($"set address name={ix} source=dhcp store=active");
            }
        }
        return 0;
    }
    void EndLease() { stopLease?.Set(); }
    async Task ConnectCable()
    {
        if (lease != null && !lease.HasExited)
        {
            EndLease(); await lease.WaitForExitAsync(); panel = L("Сеанс завершено"); identified = false; stations.Clear(); return;
        }
        if (!HasAlias())
        {
            var id = Guid.NewGuid();
            stopLease?.Dispose();
            stopLease = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\Repeater-" + id);
            try
            {
                lease = Process.Start(new ProcessStartInfo(Environment.ProcessPath, $"--temporary-ip {Environment.ProcessId} {id}") { Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
            }
            catch (System.ComponentModel.Win32Exception) { notice = L("Підключення скасовано."); return; }
            for (int i = 0; i < 40 && !lease.HasExited && !HasAlias(); i++) await Task.Delay(500);
            if (lease.HasExited || !HasAlias()) { EndLease(); notice = L("Не вдалося додати адресу. Перевір DHCP і кабель Ethernet."); return; }
            var current = lease;
            _ = WatchLease(current);
        }
        await CheckPanel();
        if (!identified) { EndLease(); return; }
        await ReadStations();
    }
    async Task WatchLease(Process current)
    {
        await current.WaitForExitAsync();
        while (current == lease && busy && IsVisible) await Task.Delay(200); if (current == lease && second && IsVisible)
        {
            identified = false; stations.Clear(); panel = L("Сеанс завершено"); Draw();
        }
    }
    void SessionClick()
    {
        if (lease?.HasExited == false || HasAlias() || MessageBox.Show(this, L("Додати 10.10.10.100 до Ethernet на 10 хвилин? Адресу буде прибрано після закриття програми або завершення сеансу. Windows запитає права адміністратора."), L("Підключення до репітера"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) Run(ConnectCable);
    }
    async Task<string> Fetch(string path)
    {
        var info = new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "curl.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        if (ip == Factory && HasAlias()) { info.ArgumentList.Add("-q"); info.ArgumentList.Add("--interface"); info.ArgumentList.Add(AliasIP); } else info.ArgumentList.Add("-q");
        foreach (var arg in new[] { "--noproxy", "*", "-fs", "--max-time", "7", "--max-filesize", "524288", "http://" + ip + "/" + path }) info.ArgumentList.Add(arg);
        using var proc = Process.Start(info);
        var result = await proc.StandardOutput.ReadToEndAsync(); await proc.WaitForExitAsync();
        if (proc.ExitCode != 0) throw new System.IO.IOException();
        return result;
    }
    async Task Inspect()
    {
        identified = false; stations.Clear(); panel = L("Немає відповіді");
        try
        {
            string html = await Fetch("");
            identified = html.Contains("<title>Wi-Fi Extender</title>", StringComparison.OrdinalIgnoreCase) && html.Contains("selectap.html");
            panel = identified ? L("Wi-Fi Extender • на зв’язку") : L("Невідома панель");
        }
        catch (System.IO.IOException) { }
    }
    async Task ReadStations()
    {
        stations.Clear(); if (!identified) return;
        var html = await Fetch("selectap.html");
        foreach (var part in html.Split("class='network-list'").Skip(1).Take(100))
        {
            var match = Regex.Match(part, @"var ssid='([^']{0,128})'.*?id='([0-9a-fA-F:]{17})'", RegexOptions.Singleline, TimeSpan.FromMilliseconds(100));
            if (!match.Success) continue;
            var ss = match.Groups[1].Value;
            if (ss.StartsWith("0x")) try { ss = Encoding.UTF8.GetString(Convert.FromHexString(ss.Substring(2))); } catch (FormatException) { }
            stations.Add((ss.Length == 0 ? L("Прихована мережа") : ss, match.Groups[2].Value));
        }
        scanTime = DateTime.Now.ToString("HH:mm:ss");
    }
    void NativePage()
    {
        if (second && !identified) { MessageBox.Show(this, L("Спершу підключіть панель у розділі «Огляд».")); return; }
        Process.Start(new ProcessStartInfo("http://" + ip + (second ? "/" : "/home.html")) { UseShellExecute = true });
    }
    void NativeSettings()
    {
        body.Children.Add(Card(Stack(T(L("Штатний майстер Wi-Fi Extender"), 20, Ink, true, 12), T(L("Вибір мережі, пароль і режим роботи налаштовуються у браузері на сторінці репітера. Поки триває сеанс, залишай програму відкритою. Застосування змін може перервати інтернет."), 15, Sub, false, 18), Btn(L("Відкрити майстер у браузері  ↗"), NativePage))));
    }
    void StationView()
    {
        body.Children.Add(Card(Stack(T(identified ? (English ? $"Access points • {stations.Count}    {scanTime}" : $"Точки доступу • {stations.Count}    {scanTime}") : L("Спочатку підключи панель у розділі «Огляд»."), 17, Ink, true, 8), Btn(L("Прочитати список із репітера"), () => Run(ReadStations)))));
        foreach (var item in stations) body.Children.Add(Card(Row((0, T(item.name, 17, Ink, true)), (180, T(item.mac, 14, Sub))), null, 15));
        body.Children.Add(Btn(L("Відкрити штатний майстер  ↗"), NativePage));
    }
}
