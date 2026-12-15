using System.Windows;
using System.Windows.Controls;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Http;
using System.Diagnostics;

partial class PanelApp
{
    bool second = Environment.GetCommandLineArgs().Contains("--extender");
    string secondIp = "10.10.10.254", firstIp = ip, panel = L("Не перевірено");
    int profileId;
    TextBlock linkLabel, localLabel, rx, tx, errors;
    long received, sent, stamp;

    void AddressDialog()
    {
        var box = new TextBox { Text = ip, FontSize = 17, Padding = new Thickness(8) };
        var d = new Window
        {
            Owner = this,
            Title = "Wi-Fi Range Extender",
            Width = 450,
            Height = 245,
            Background = C(Bg),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var content = Stack(T(L("Адреса панелі репітера"), 18, Ink, true, 8), box,
            T(L("Заводська адреса 10.10.10.254. Поточну можна знайти в списку DHCP роутера."), 14, Sub, false, 10),
            Btn(L("Перевірити адресу"), () =>
            {
                var value = Private(box.Text.Trim());
                if (value == null) { MessageBox.Show(d, L("Вкажіть локальну адресу IPv4.")); return; }
                if (value != ip) { EndLease(); selected = null; }
                ip = targets[0] = secondIp = value;
                d.Close(); Go(0); Run(CheckPanel);
            }));
        content.Margin = new Thickness(18); d.Content = content; d.ShowDialog();
    }

    async Task CheckPanel()
    {
        await Inspect();
        if (identified && page == 1) await ReadStations();
    }

    void CableView()
    {
        linkLabel = T("", 14, "#88F2D2", true, 7);
        localLabel = T("", 14, "#C5DCEE");
        body.Children.Add(Card(Row((0, Stack(linkLabel, T("Wi-Fi Range Extender", 26, "White", true, 8), localLabel)), (115, Wifi())), "#123F53"));
        rx = T("—", 18, Accent, true); tx = T("—", 18, Accent, true); errors = T("—", 18, Ink, true);
        body.Children.Add(Card(Row((0, Stack(T(L("Отримання • ПК"), 14, Sub, false, 5), rx)), (0, Stack(T(L("Надсилання • ПК"), 14, Sub, false, 5), tx)), (0, Stack(T(L("Помилки Ethernet"), 14, Sub, false, 5), errors)))));
        body.Children.Add(Card(Stack(T(L("Панель ") + ip + "   ·   " + (busy ? L("Перевірка…") : panel), 16, Ink, true, 6),
            T(identified ? L("Мережі та штатний майстер доступні у меню.") : L("Для доступу за заводською адресою підключи кабель Ethernet."), 14, Sub, false, 8),
            ip == Factory ? Btn(lease?.HasExited == false ? L("Завершити тимчасовий сеанс") : L("Підключити панель на 10 хвилин"), SessionClick) : Btn(L("Перевірити панель"), () => Run(CheckPanel))), null, 16));
        body.Children.Add(T(L("Затримка через поточний маршрут Windows"), 17, Ink, true, 10));
        Graphs(); RefreshCable();
        body.Children.Add(Btn(L("Діагностика й тест швидкості   →"), () => Go(3)));
    }

    void RefreshCable()
    {
        if (page != 0 || linkLabel == null) return;
        try
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Name == "Ethernet" && n.OperationalStatus == OperationalStatus.Up);
            if (nic != null)
            {
                var props = nic.GetIPProperties();
                var addr = props.UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork)?.Address;
                var gw = props.GatewayAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork)?.Address;
                if (gw != null && targets[1] != gw.ToString()) { targets[1] = gw.ToString(); traces[1].Clear(); }
                linkLabel.Text = "●   ETHERNET   /   " + nic.Speed / 1000000 + L(" Мбіт/с");
                localLabel.Text = (English ? $"Computer   {addr}      •      Gateway   {gw}" : $"Комп’ютер   {addr}      •      Шлюз   {gw}");
                var st = nic.GetIPStatistics(); long now = Stopwatch.GetTimestamp();
                double elapsed = (now - stamp) / (double)Stopwatch.Frequency;
                if (stamp != 0 && elapsed < 0.4) return;
                if (stamp != 0 && elapsed < 6)
                {
                    rx.Text = (English ? $"↓ {Math.Max(0, st.BytesReceived - received) * 8 / elapsed / 1e6:0.00} Mbps" : $"↓ {Math.Max(0, st.BytesReceived - received) * 8 / elapsed / 1e6:0.00} Мбіт/с");
                    tx.Text = (English ? $"↑ {Math.Max(0, st.BytesSent - sent) * 8 / elapsed / 1e6:0.00} Mbps" : $"↑ {Math.Max(0, st.BytesSent - sent) * 8 / elapsed / 1e6:0.00} Мбіт/с");
                }
                errors.Text = (st.IncomingPacketsWithErrors + st.OutgoingPacketsWithErrors).ToString();
                received = st.BytesReceived; sent = st.BytesSent; stamp = now; return;
            }
        }
        catch (NetworkInformationException) { }
        stamp = 0; linkLabel.Text = L("ETHERNET   /   Немає зв’язку"); localLabel.Text = L("Перевір кабель");
        rx.Text = tx.Text = errors.Text = "—";
    }
}
