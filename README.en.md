# Repeater Manager

[Українська](README.md) · English

**[Download Repeater.exe for Windows x64](https://github.com/sliusardev/RepeaterManager/releases/latest/download/Repeater.exe)** · [Website](https://sliusardev.github.io/RepeaterManager/en/) · [Releases](https://github.com/sliusardev/RepeaterManager/releases)

Manage router and extender profiles, compare Wi-Fi signals and check where latency increases. The portable Windows 10/11 x64 app includes .NET 10. Some features use the Windows copy of curl.exe.

![My devices with sample profiles](docs/en/devices-040.png)

## Language

Choose **Settings · EN** or **Параметри · UA** in the sidebar, then **English** or **Українська**. The interface changes immediately. The first launch uses Ukrainian on Ukrainian Windows and English elsewhere. Your choice is stored in %LOCALAPPDATA%\RepeaterManager\language.txt. User-defined names, SSIDs and the device’s web interface keep their original language.

## Add a device

1. Connect your PC to the local network over Wi-Fi or Ethernet.
2. Open **My devices → Add device**. Choose a template or keep **Auto-detect**.
3. Select **Find automatically**. Check the results before choosing an address. The gateway is usually your main router. If necessary, enter the device IP from the main router’s DHCP list.
4. Name the profile and select **Save**. Switching profiles leaves your PC connected to the same Wi-Fi network.

## Compatibility

| Profile | Features |
| --- | --- |
| Wireless-N • zjqi.cn | Status, network scanning, diagnostics and experimental configuration after MAC verification |
| Wi-Fi Extender • W/R | Panel checks, network list, browser setup wizard and a temporary Ethernet session for 10.10.10.254 |
| Generic, TP-Link, ASUS, D-Link, Keenetic, Mercusys, Xiaomi, NETGEAR, MikroTik and Tenda | Common addresses, HTTP or HTTPS availability, browser access and BSSID-based signal monitoring |

Discovery checks known addresses, saved profiles, gateways and the address you enter. A web response alone does not identify the router model. Select a router template for HTTPS. Profiles are stored without passwords in %LOCALAPPDATA%\RepeaterManager\devices.json. A temporary W/R Ethernet session requires Windows administrator approval to add 10.10.10.100 for up to ten minutes.

![Wireless-N status and latency charts](docs/en/overview-040.png)

## Wireless-N

Compare the last 60 probes to the repeater, router and internet. The Wi-Fi page scans from the repeater and shows channels, BSSIDs and signal strength. Configuration supports 2.4 GHz WPA2PSK/AES networks. Check the IP and MAC against your router's client list before confirming a device. ARP verification cannot guarantee identity.

![Wi-Fi networks in dark mode](docs/en/wifi-040.png)

All screenshots use sample data.

## Troubleshooting

- **Only source code downloaded?** Open Releases → Assets → Repeater.exe. The executable is unsigned. Check its SHA-256 against the release notes with PowerShell **Get-FileHash .\Repeater.exe**.
- **No panel response?** Check the address in your browser and update the profile. Devices with identical cases can run different firmware.
- **Same network name?** Enter comma-separated BSSIDs in the router profile. Without an IP you can still monitor signals if Windows allows Wi-Fi access and the adapter is enabled.
- **Connection lost after changing mode?** Wait 30–60 seconds and check the DHCP list. Access point mode needs a cable from the main router.
- **Cannot apply settings?** Verify the MAC first. Never confirm an unexpected device.

## Privacy and limitations

Wireless-N sends the Wi-Fi password over unencrypted HTTP. Use only on trusted networks. Configuration writes are experimental and have not been verified on physical hardware. Applying changes may disconnect you. Diagnostics send ICMP probes every two seconds and the optional Cloudflare speed test transfers 15 MB over the current Windows route. The --check option produces local screenshots with network details in the ignored work folder.

## Build

Use the .NET 10 SDK on Windows. Run **dotnet publish -c Release -o bin/publish** to produce bin/publish/Repeater.exe. Optional environment variables include REPEATER_IP, REPEATER_MAC and ROUTER_IP. The default router for diagnostics is 192.168.0.1.
