using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Net.NetworkInformation;

partial class PanelApp
{
    static string[] Brands => [L("Універсальний"), "TP-Link", "ASUS", "D-Link", "Keenetic", "Mercusys", "Xiaomi", "NETGEAR", "MikroTik", "Tenda"];
    static string[] Radios(string s) => (s??"").ToLowerInvariant().Replace('-',':').Split([',',' '], StringSplitOptions.RemoveEmptyEntries);
    static bool ValidRadio(string s) => Regex.IsMatch(s, @"^([a-f0-9]{2}:){5}[a-f0-9]{2}$");
    Dictionary<string,string> signals = new();
    static async Task<string> Wlan(string args)
    {
        try {
            using var p = Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"netsh.exe"),"wlan show "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
            var read = p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            return await read;
        } catch { return ""; }
    }
    static async Task<Dictionary<string,string>> ReadSignals()
    {
        var data = new Dictionary<string,string>();
        var current = (await Wlan("interfaces")).ToLowerInvariant();
        var all = (await Wlan("networks mode=bssid")).ToLowerInvariant();
        foreach(Match m in Regex.Matches(all,@"(?ms)^\s*bssid\s+\d+\s*:\s*([a-f\d:]{17})(.*?)(?=^\s*(?:b?ssid)\s+\d+\s*:|\z)")){
            var id=m.Groups[1].Value;
            var level=Regex.Match(m.Value,@"\d{1,3}%").Value;
            var band=Regex.Match(m.Value,@"(2[.,]4|5|6)\s*(ghz|ггц)").Value;
            data[id]=(current.Contains(id)?L("Підключено · "):"")+band+" "+level;
        }
        return data;
    }
    string SignalText(DeviceEntry x) => string.Join("    /    ", Radios(x.Bssid).Where(signals.ContainsKey).Select(k=>signals[k]));
    void RouterView(DeviceEntry x)
    {
        var d = new Window {Owner=this,Title=x.Name,Width=530,SizeToContent=SizeToContent.Height,Background=C(Bg),WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var box=Stack(T(x.Name,21,Ink,true,12),T(x.IP==""?L("IP панелі ще невідомий"):x.IP,16,Sub,false,12));
        foreach(var id in Radios(x.Bssid)) box.Children.Add(T(id+"   "+signals.GetValueOrDefault(id,L("Сигнал невідомий")),14,Ink,false,8));
        box.Children.Add(T(L("Базові налаштування"),17,Ink,true,8));
        box.Children.Add(T(L("У штатній панелі відкрий Wi-Fi / Wireless для зміни назви й пароля. Для вибору режиму знайди Operation Mode. Назви меню залежать від прошивки."),15,Sub,false,12));
        box.Children.Add(T(L("IP повторювача шукай у списку клієнтів DHCP основного роутера. Звір MAC-адресу та впиши IP у профілі."),14,Sub,false,16));
        if (Private(x.IP)!=null) box.Children.Add(Btn(L("Штатна панель  ↗"),()=>{
            try { Process.Start(new ProcessStartInfo((x.Https?"https":"http")+"://"+x.IP+"/"){UseShellExecute=true}); }
            catch {MessageBox.Show(d,L("Не вдалося запустити браузер."));}
        }));
        box.Children.Add(Btn(L("Редагувати профіль"),()=>{d.Close(); EditEntry(x);},"#34506B"));
        box.Margin=new Thickness(24); d.Content=box; d.ShowDialog();
    }
}
