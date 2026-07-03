// =============================================================================
//  DECKHAND - keep your Windows shipshape
//  Free Windows 10/11 maintenance suite.
//  Drivers: official Microsoft Update catalog only (WHQL).
//  Apps: official Microsoft winget repository only.
//  No ads. No telemetry. Full source: https://promptowy.com/deckhand/
// =============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Deckhand
{
    public class DriverRow
    {
        public string Device { get; set; }
        public string Cls { get; set; }
        public string Maker { get; set; }
        public string Version { get; set; }
        public string DateStr { get; set; }
        public string Age { get; set; }
        public string AgeColor { get; set; }
    }

    public class UpdateRow
    {
        public bool Checked { get; set; }
        public string Title { get; set; }
        public string Maker { get; set; }
        public string DateStr { get; set; }
        public string Size { get; set; }
        public string UpdateID { get; set; }
    }

    public class AppRow
    {
        public bool Checked { get; set; }
        public string Name { get; set; }
        public string Id { get; set; }
        public string Current { get; set; }
        public string Available { get; set; }
        public string Source { get; set; }
    }

    public class CleanRow
    {
        public bool Checked { get; set; }
        public string Name { get; set; }
        public string Desc { get; set; }
        public string Count { get; set; }
        public string SizeStr { get; set; }
        public string Key { get; set; }
        public long Bytes { get; set; }
    }

    public class PackRow
    {
        public bool Checked { get; set; }
        public string Name { get; set; }
        public string Cat { get; set; }
        public string Desc { get; set; }
        public string Id { get; set; }
        public string AltIds { get; set; }   // warianty tego samego programu (np. instalator .EXE vs MSI), rozdzielone |
        public string State { get; set; }
        public string StateColor { get; set; }
    }

    public class ToolRow
    {
        public string Name { get; set; }
        public string Desc { get; set; }
        public string Cmd { get; set; }
        public string Key { get; set; }
    }

    public class StartRow
    {
        public string Name { get; set; }
        public string Command { get; set; }
        public string Source { get; set; }
        public string State { get; set; }
        public string StateColor { get; set; }
        public string Kind { get; set; }      // reg-cu | reg-lm | reg-lm32 | folder-user | folder-common | task
        public string RawPath { get; set; }   // nazwa wartosci rejestru / pelna sciezka pliku / sciezka zadania
        public bool Enabled { get; set; }
    }

    public static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int pid);

        [STAThread]
        public static void Main(string[] args)
        {
            string shotPath = null;
            bool selfTest = false;
            int shotTab = 2;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--shot" && i + 1 < args.Length) shotPath = args[i + 1];
                if (args[i] == "--tab" && i + 1 < args.Length) int.TryParse(args[i + 1], out shotTab);
                if (args[i] == "--selftest") selfTest = true;
            }

            bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent())
                .IsInRole(WindowsBuiltInRole.Administrator);
            if (!isAdmin && shotPath == null && !selfTest)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = Process.GetCurrentProcess().MainModule.FileName,
                        UseShellExecute = true,
                        Verb = "runas"
                    });
                }
                catch { /* uzytkownik odmowil UAC */ }
                return;
            }

            var main = new MainApp(shotPath, shotTab);
            if (selfTest)
            {
                AttachConsole(-1);
                Console.WriteLine();
                Console.WriteLine("SELFTEST OK - window built, " + main.ControlCount + " controls.");
                return;
            }
            var app = new Application();
            app.Run(main.Window);
        }
    }

    public class MainApp
    {
        public Window Window;
        public int ControlCount;

        private readonly string _shotPath;
        private readonly int _shotTab;
        private TextBlock _txtCounts, _txtStatus, _tabHdr1, _tabHdr2, _tabHdr3, _tabHdr4, _tabHdr5, _tabHdr6, _tabHdr7;
        private Button _btnScan, _btnSearch, _btnInstall, _btnBackup, _btnCheckAll, _btnCheckNone;
        private Button _btnCleanCalc, _btnCleanRun, _btnStartToggle, _btnStartRefresh, _btnStartOpen, _btnVendors, _btnToolRun, _btnPackInstall, _btnPackRefresh;
        private CheckBox _chkRestore;
        private TabControl _tabs;
        private TextBox _txtFilter, _txtLog;
        private ListView _lvDrivers, _lvUpdates, _lvApps, _lvClean, _lvStart, _lvTools, _lvPack;
        private StackPanel _pnlNoUpdates;
        private Ellipse _dotBusy;

        private List<DriverRow> _allDrivers = new List<DriverRow>();
        private List<UpdateRow> _updateRows = new List<UpdateRow>();
        private List<AppRow> _appRows = new List<AppRow>();
        private List<CleanRow> _cleanRows = new List<CleanRow>();
        private List<StartRow> _startRows = new List<StartRow>();
        private bool _cleanLoaded, _startLoaded, _packLoaded;
        private int _busyCount;

        public MainApp(string shotPath, int shotTab)
        {
            _shotPath = shotPath;
            _shotTab = shotTab;
            Window = (Window)XamlReader.Parse(Xaml);
            string[] names = {
                "txtCounts","btnScan","btnSearch","btnInstall","btnBackup","chkRestore","tabs",
                "txtFilter","lvDrivers","lvUpdates","lvApps","lvClean","lvStart","pnlNoUpdates",
                "btnCheckAll","btnCheckNone","btnCleanCalc","btnCleanRun","btnStartToggle","btnStartRefresh","btnStartOpen","btnVendors",
                "lvTools","btnToolRun","lvPack","btnPackInstall","btnPackRefresh",
                "txtLog","txtStatus","dotBusy","tabHdr1","tabHdr2","tabHdr3","tabHdr4","tabHdr5","tabHdr6","tabHdr7"
            };
            var found = names.Select(n => Window.FindName(n)).Where(o => o != null).ToList();
            ControlCount = found.Count;

            _txtCounts = (TextBlock)Window.FindName("txtCounts");
            _btnScan = (Button)Window.FindName("btnScan");
            _btnSearch = (Button)Window.FindName("btnSearch");
            _btnInstall = (Button)Window.FindName("btnInstall");
            _btnBackup = (Button)Window.FindName("btnBackup");
            _btnCheckAll = (Button)Window.FindName("btnCheckAll");
            _btnCheckNone = (Button)Window.FindName("btnCheckNone");
            _chkRestore = (CheckBox)Window.FindName("chkRestore");
            _tabs = (TabControl)Window.FindName("tabs");
            _txtFilter = (TextBox)Window.FindName("txtFilter");
            _txtLog = (TextBox)Window.FindName("txtLog");
            _lvDrivers = (ListView)Window.FindName("lvDrivers");
            _lvUpdates = (ListView)Window.FindName("lvUpdates");
            _lvApps = (ListView)Window.FindName("lvApps");
            _pnlNoUpdates = (StackPanel)Window.FindName("pnlNoUpdates");
            _txtStatus = (TextBlock)Window.FindName("txtStatus");
            _dotBusy = (Ellipse)Window.FindName("dotBusy");
            _tabHdr1 = (TextBlock)Window.FindName("tabHdr1");
            _tabHdr2 = (TextBlock)Window.FindName("tabHdr2");
            _tabHdr3 = (TextBlock)Window.FindName("tabHdr3");
            _tabHdr4 = (TextBlock)Window.FindName("tabHdr4");
            _tabHdr5 = (TextBlock)Window.FindName("tabHdr5");
            _lvClean = (ListView)Window.FindName("lvClean");
            _lvStart = (ListView)Window.FindName("lvStart");
            _btnCleanCalc = (Button)Window.FindName("btnCleanCalc");
            _btnCleanRun = (Button)Window.FindName("btnCleanRun");
            _btnStartToggle = (Button)Window.FindName("btnStartToggle");
            _btnStartRefresh = (Button)Window.FindName("btnStartRefresh");
            _btnStartOpen = (Button)Window.FindName("btnStartOpen");
            _btnVendors = (Button)Window.FindName("btnVendors");
            _lvTools = (ListView)Window.FindName("lvTools");
            _btnToolRun = (Button)Window.FindName("btnToolRun");
            _tabHdr6 = (TextBlock)Window.FindName("tabHdr6");
            _lvTools.ItemsSource = Tools;
            _btnToolRun.Click += async (s, e) => await RunSelectedTool();
            _lvTools.MouseDoubleClick += async (s, e) => await RunSelectedTool();
            _lvPack = (ListView)Window.FindName("lvPack");
            _btnPackInstall = (Button)Window.FindName("btnPackInstall");
            _btnPackRefresh = (Button)Window.FindName("btnPackRefresh");
            _tabHdr7 = (TextBlock)Window.FindName("tabHdr7");
            _lvPack.ItemsSource = PackApps;
            _btnPackInstall.Click += async (s, e) => await RunPackInstall();
            _btnPackRefresh.Click += async (s, e) => await RunPackScan();

            _btnScan.Click += async (s, e) => await RunScan();
            _btnSearch.Click += async (s, e) => await RunSearchAll();
            _btnInstall.Click += async (s, e) => await RunInstall();
            _btnBackup.Click += async (s, e) => await RunBackup();
            _btnCheckAll.Click += (s, e) => SetAllChecked(true);
            _btnCheckNone.Click += (s, e) => SetAllChecked(false);
            _txtFilter.TextChanged += (s, e) => ApplyFilter();
            _btnCleanCalc.Click += async (s, e) => await RunCleanCalc();
            _btnCleanRun.Click += async (s, e) => await RunCleanRun();
            _btnStartToggle.Click += async (s, e) => await ToggleSelectedStart();
            _btnStartRefresh.Click += async (s, e) => await RunStartScan();
            _btnStartOpen.Click += (s, e) => OpenSelectedStart();
            _btnVendors.Click += async (s, e) => await ShowVendorPages();
            _lvStart.SelectionChanged += (s, e) =>
            {
                var r = _lvStart.SelectedItem as StartRow;
                _btnStartToggle.Content = (r != null && !r.Enabled) ? "ENABLE" : "DISABLE";
            };
            _tabs.SelectionChanged += async (s, e) =>
            {
                if (!ReferenceEquals(e.OriginalSource, _tabs)) return;
                if (_tabs.SelectedIndex == 3 && !_cleanLoaded) { _cleanLoaded = true; await RunCleanCalc(); }
                if (_tabs.SelectedIndex == 4 && !_startLoaded) { _startLoaded = true; await RunStartScan(); }
                if (_tabs.SelectedIndex == 6 && !_packLoaded) { _packLoaded = true; await RunPackScan(); }
            };

            Window.Loaded += async (s, e) =>
            {
                Log("DECKHAND 1.0 ready. Drivers: Microsoft Update (WHQL). Apps and starter pack: winget. Plus cleanup, startup and toolbox.");
                if (_shotPath != null)
                {
                    await Task.WhenAll(RunScan(), RunSearchApps());
                    if (_shotTab == 3) { _cleanLoaded = true; await RunCleanCalc(); }
                    if (_shotTab == 4) { _startLoaded = true; await RunStartScan(); }
                    if (_shotTab == 6) { _packLoaded = true; await RunPackScan(); }
                    _tabs.SelectedIndex = _shotTab;
                    await Task.Delay(700);
                    CaptureShot();
                    Window.Close();
                }
                else
                {
                    await RunScan();
                }
            };
        }

        // ---------------------------------------------------------------- UI --
        private void Log(string msg)
        {
            _txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + "\r\n");
            _txtLog.ScrollToEnd();
        }

        private void SetStatus(string s) => _txtStatus.Text = s;

        private void Busy(bool on, string status = null)
        {
            _busyCount += on ? 1 : -1;
            if (_busyCount < 0) _busyCount = 0;
            bool busy = _busyCount > 0;
            foreach (var b in new[] { _btnScan, _btnSearch, _btnInstall, _btnBackup, _btnCleanCalc, _btnCleanRun, _btnStartToggle, _btnStartRefresh }) b.IsEnabled = !busy;
            _dotBusy.Fill = (Brush)new BrushConverter().ConvertFromString(busy ? "#E8590C" : "#2B8A3E");
            if (status != null) SetStatus(status);
            if (!busy)
            {
                SetStatus("Ready.");
                _btnInstall.IsEnabled = _updateRows.Count > 0 || _appRows.Count > 0;
            }
        }

        private void UpdateCounts()
        {
            _txtCounts.Text = _allDrivers.Count + " drivers • " +
                              _updateRows.Count + " driver updates • " +
                              _appRows.Count + " app updates";
            _tabHdr1.Text = "INSTALLED (" + _allDrivers.Count + ")";
            _tabHdr2.Text = "DRIVERS (" + _updateRows.Count + ")";
            _tabHdr3.Text = "APPS (" + _appRows.Count + ")";
        }

        private void SetAllChecked(bool v)
        {
            if (_tabs.SelectedIndex == 2) { foreach (var r in _appRows) r.Checked = v; _lvApps.Items.Refresh(); }
            else { foreach (var r in _updateRows) r.Checked = v; _lvUpdates.Items.Refresh(); }
        }

        private void ApplyFilter()
        {
            string f = _txtFilter.Text.Trim();
            _lvDrivers.ItemsSource = string.IsNullOrEmpty(f)
                ? _allDrivers
                : _allDrivers.Where(d =>
                    (d.Device ?? "").IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (d.Cls ?? "").IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (d.Maker ?? "").IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private void CaptureShot()
        {
            var content = (FrameworkElement)Window.Content;
            var rtb = new RenderTargetBitmap((int)Window.ActualWidth, (int)Window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(content);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.OpenWrite(_shotPath)) enc.Save(fs);
        }

        // ---------------------------------------------------------- operacje --
        private async Task RunScan()
        {
            Busy(true, "Scanning installed drivers...");
            try
            {
                var rows = await Task.Run(() => ScanDrivers());
                _allDrivers = rows;
                _lvDrivers.ItemsSource = _allDrivers;
                UpdateCounts();
                int problems = rows.Count(r => r.Cls == "PROBLEM");
                Log("Scan finished: " + (rows.Count - problems) + " drivers.");
                if (problems > 0)
                    Log("NOTE: " + problems + " devices with problems (top of the list) - click CHECK FOR UPDATES, Microsoft Update often has drivers for them.");
            }
            catch (Exception ex) { Log("Scan ERROR: " + ex.Message); }
            Busy(false);
        }

        private async Task RunSearchAll()
        {
            Log("Checking drivers (Microsoft Update) and apps (winget) in parallel...");
            await Task.WhenAll(RunSearchDrivers(), RunSearchApps());
        }

        private async Task RunSearchDrivers()
        {
            Busy(true, "Searching the Microsoft Update catalog - this can take a few minutes...");
            try
            {
                var progress = new Progress<string>(Log);
                var rows = await Task.Run(() => SearchDriverUpdates(progress));
                _updateRows = rows;
                _lvUpdates.ItemsSource = _updateRows;
                _pnlNoUpdates.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                UpdateCounts();
                Log("Driver updates available: " + rows.Count + ".");
                if (_tabs.SelectedIndex == 0) _tabs.SelectedIndex = rows.Count > 0 ? 1 : 2;
            }
            catch (Exception ex) { Log("Microsoft Update ERROR: " + ex.Message); }
            Busy(false);
        }

        private async Task RunSearchApps()
        {
            Busy(true, "Asking winget for app updates...");
            try
            {
                var rows = await Task.Run(() => SearchAppUpdates());
                _appRows = rows;
                _lvApps.ItemsSource = _appRows;
                UpdateCounts();
                Log("App updates available: " + rows.Count + ".");
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Log("winget is not available on this machine - the APPS tab will not work.");
                Log("Fix: install the free \"App Installer\" from the Microsoft Store and restart DECKHAND.");
            }
            catch (Exception ex) { Log("winget ERROR: " + ex.Message); }
            Busy(false);
        }

        private async Task RunInstall()
        {
            var drv = _updateRows.Where(r => r.Checked).ToList();
            var apps = _appRows.Where(r => r.Checked).ToList();
            if (drv.Count == 0 && apps.Count == 0)
            {
                MessageBox.Show("Select at least one item on the DRIVERS or APPS tab.",
                    "DECKHAND", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var sb = new StringBuilder();
            if (drv.Count > 0) { sb.AppendLine("Drivers (" + drv.Count + "):"); foreach (var d in drv) sb.AppendLine("  • " + d.Title); }
            if (apps.Count > 0) { sb.AppendLine("Apps (" + apps.Count + "):"); foreach (var a in apps) sb.AppendLine("  • " + a.Name + "  " + a.Current + " -> " + a.Available); }
            sb.AppendLine();
            sb.Append("Sources: the Microsoft Update catalog and the winget repository.");
            if (MessageBox.Show(sb.ToString(), "DECKHAND - confirm", MessageBoxButton.YesNo, MessageBoxImage.Question)
                != MessageBoxResult.Yes) return;

            Busy(true, "Preparing installation...");
            bool reboot = false;
            try
            {
                var progress = new Progress<string>(Log);
                var statusProgress = new Progress<string>(SetStatus);
                if (drv.Count > 0)
                {
                    var res = await Task.Run(() => InstallDrivers(
                        drv.Select(d => d.UpdateID).ToList(), _chkRestore.IsChecked == true, progress, statusProgress));
                    Log("Drivers: " + res.Item1 + " OK, " + res.Item2 + " failed.");
                    reboot = res.Item3;
                }
                if (apps.Count > 0)
                {
                    int ok = 0, fail = 0;
                    foreach (var a in apps)
                    {
                        SetStatus("Updating: " + a.Name + " (" + (ok + fail + 1) + "/" + apps.Count + ")...");
                        bool success = await Task.Run(() => UpgradeApp(a, progress));
                        if (success) ok++; else fail++;
                    }
                    Log("Apps: " + ok + " OK, " + fail + " failed.");
                }
            }
            catch (Exception ex) { Log("Install ERROR: " + ex.Message); }
            Busy(false);

            await RunSearchApps();
            if (reboot)
            {
                if (MessageBox.Show("Driver installation requires a restart. Restart now?",
                        "DECKHAND", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 15 /c \"DECKHAND: restart after driver installation\"") { CreateNoWindow = true, UseShellExecute = false });
                else Log("Restart postponed - do not forget about it.");
            }
        }

        private async Task RunBackup()
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog
            { Description = "Choose a folder for the full driver backup" };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            string folder = System.IO.Path.Combine(dlg.SelectedPath, "DECKHAND-backup-" + DateTime.Now.ToString("yyyy-MM-dd"));
            Busy(true, "Exporting all drivers (pnputil)...");
            Log("Backing up to: " + folder);
            try
            {
                int count = await Task.Run(() =>
                {
                    Directory.CreateDirectory(folder);
                    int code;
                    string outp = RunProcess("pnputil.exe", "/export-driver * \"" + folder + "\"", null, out code);
                    return System.Text.RegularExpressions.Regex.Matches(outp, @"oem\d+\.inf").Count;
                });
                Log("Backup done: " + count + " drivers in " + folder);
            }
            catch (Exception ex) { Log("Backup ERROR: " + ex.Message); }
            Busy(false);
        }

        // ------------------------------------------------------------ silnik --
        private static List<DriverRow> ScanDrivers()
        {
            var rows = new List<DriverRow>();
            var seen = new HashSet<string>();
            using (var searcher = new ManagementObjectSearcher(
                "SELECT DeviceName, DeviceClass, Manufacturer, DriverVersion, DriverDate FROM Win32_PnPSignedDriver"))
            foreach (ManagementObject mo in searcher.Get())
            {
                string name = mo["DeviceName"] as string;
                string ver = mo["DriverVersion"] as string;
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(ver)) continue;
                if (!seen.Add(name + "|" + ver)) continue;

                string dateStr = "", age = "", color = "#6E695F";
                string raw = mo["DriverDate"] as string;
                if (!string.IsNullOrEmpty(raw))
                {
                    try
                    {
                        var dt = ManagementDateTimeConverter.ToDateTime(raw);
                        dateStr = dt.ToString("yyyy-MM-dd");
                        if (dt.Year > 2007)
                        {
                            double years = (DateTime.Now - dt).TotalDays / 365.25;
                            age = years.ToString("N1") + " yrs";
                            color = years >= 5 ? "#C92A2A" : years >= 2 ? "#E8590C" : "#2B8A3E";
                        }
                        else age = "-";  // 2006-06-21 = generyczna data sterownikow wbudowanych
                    }
                    catch { }
                }
                rows.Add(new DriverRow
                {
                    Device = name,
                    Cls = mo["DeviceClass"] as string,
                    Maker = mo["Manufacturer"] as string,
                    Version = ver,
                    DateStr = dateStr,
                    Age = age,
                    AgeColor = color
                });
            }
            var sorted = rows.OrderBy(r => r.Device, StringComparer.OrdinalIgnoreCase).ToList();

            // urzadzenia z problemami (jak w Menedzerze urzadzen) - na gorze listy;
            // pomijamy kod 22 (wylaczone swiadomie) i 45 (niepodlaczone)
            var problems = new List<DriverRow>();
            try
            {
                using (var s2 = new ManagementObjectSearcher(
                    "SELECT Name, DeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                foreach (ManagementObject mo in s2.Get())
                {
                    int code = Convert.ToInt32(mo["ConfigManagerErrorCode"]);
                    if (code == 22 || code == 45) continue;
                    string name = (mo["Name"] as string);
                    if (string.IsNullOrEmpty(name)) name = (mo["DeviceID"] as string) ?? "Unknown device";
                    problems.Add(new DriverRow
                    {
                        Device = name,
                        Cls = "PROBLEM",
                        Maker = "",
                        Version = "",
                        DateStr = "",
                        Age = CmErrorDesc(code),
                        AgeColor = "#C92A2A"
                    });
                }
            }
            catch { }
            return problems.Concat(sorted).ToList();
        }

        private static string CmErrorDesc(int code)
        {
            switch (code)
            {
                case 1: return "misconfigured (code 1)";
                case 10: return "cannot start (code 10)";
                case 12: return "resource conflict (code 12)";
                case 28: return "NO DRIVER (code 28)";
                case 31: return "not working properly (code 31)";
                case 43: return "reported a failure (code 43)";
                default: return "problem (code " + code + ")";
            }
        }

        private static dynamic CreateSearcher(IProgress<string> log)
        {
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            dynamic searcher = session.CreateUpdateSearcher();
            try
            {
                dynamic sm = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.ServiceManager"));
                sm.AddService2("7971f918-a847-4430-9279-4a52d1efe18d", 7, "");
                searcher.ServerSelection = 3;
                searcher.ServiceID = "7971f918-a847-4430-9279-4a52d1efe18d";
                if (log != null) log.Report("Catalog: full Microsoft Update (not just Windows Update).");
            }
            catch
            {
                if (log != null) log.Report("Catalog: Windows Update (Microsoft Update opt-in failed).");
            }
            return searcher;
        }

        private static List<UpdateRow> SearchDriverUpdates(IProgress<string> log)
        {
            dynamic searcher = CreateSearcher(log);
            dynamic result = searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
            var rows = new List<UpdateRow>();
            int n = result.Updates.Count;
            for (int i = 0; i < n; i++)
            {
                dynamic u = result.Updates.Item(i);
                var r = new UpdateRow { Checked = true, Title = (string)u.Title, UpdateID = (string)u.Identity.UpdateID };
                try { r.Maker = (string)u.DriverManufacturer; } catch { r.Maker = ""; }
                try { r.DateStr = ((DateTime)u.DriverVerDate).ToString("yyyy-MM-dd"); } catch { r.DateStr = ""; }
                try
                {
                    double mb = Convert.ToDouble(u.MaxDownloadSize) / 1048576.0;
                    r.Size = mb > 0 ? mb.ToString("N1") + " MB" : "";
                }
                catch { r.Size = ""; }
                rows.Add(r);
            }
            return rows;
        }

        private static Tuple<int, int, bool> InstallDrivers(List<string> ids, bool restorePoint,
            IProgress<string> log, IProgress<string> status)
        {
            if (restorePoint)
            {
                status.Report("Creating a system restore point...");
                const string srKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
                const string srVal = "SystemRestorePointCreationFrequency";
                object prevFreq = null;
                try
                {
                    // tymczasowo zdejmujemy 24h throttle punktow przywracania i PRZYWRACAMY
                    // poprzedni stan po utworzeniu - zadnych trwalych zmian w konfiguracji systemu
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(srKey, true))
                    {
                        if (k != null) { prevFreq = k.GetValue(srVal); k.SetValue(srVal, 0, Microsoft.Win32.RegistryValueKind.DWord); }
                    }
                    var scope = new ManagementScope(@"\\.\root\default");
                    var sr = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
                    try { sr.InvokeMethod("Enable", new object[] { Environment.GetEnvironmentVariable("SystemDrive") + "\\" }); } catch { }
                    sr.InvokeMethod("CreateRestorePoint", new object[] { "DECKHAND - before driver installation", 12u, 100u });
                    log.Report("Restore point created.");
                }
                catch (Exception ex) { log.Report("WARNING: restore point failed: " + ex.Message); }
                finally
                {
                    try
                    {
                        using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(srKey, true))
                        {
                            if (k != null)
                            {
                                if (prevFreq == null) k.DeleteValue(srVal, false);
                                else k.SetValue(srVal, prevFreq);
                            }
                        }
                    }
                    catch { }
                }
            }

            status.Report("Fetching the selected drivers...");
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            dynamic searcher = session.CreateUpdateSearcher();
            try
            {
                dynamic sm = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.ServiceManager"));
                sm.AddService2("7971f918-a847-4430-9279-4a52d1efe18d", 7, "");
                searcher.ServerSelection = 3;
                searcher.ServiceID = "7971f918-a847-4430-9279-4a52d1efe18d";
            }
            catch { }
            dynamic result = searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
            dynamic coll = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl"));
            int total = result.Updates.Count;
            for (int i = 0; i < total; i++)
            {
                dynamic u = result.Updates.Item(i);
                if (!ids.Contains((string)u.Identity.UpdateID)) continue;
                if (!(bool)u.EulaAccepted) u.AcceptEula();
                coll.Add(u);
            }
            if ((int)coll.Count == 0)
                throw new Exception("Selected updates not found (they may have been installed already).");

            status.Report("Downloading " + (int)coll.Count + " packages from Microsoft servers...");
            dynamic downloader = session.CreateUpdateDownloader();
            downloader.Updates = coll;
            downloader.Download();
            log.Report("Downloaded " + (int)coll.Count + " packages.");

            status.Report("Installing drivers...");
            dynamic installer = session.CreateUpdateInstaller();
            installer.Updates = coll;
            dynamic ir = installer.Install();

            int ok = 0, fail = 0;
            for (int i = 0; i < (int)coll.Count; i++)
            {
                int rc = (int)ir.GetUpdateResult(i).ResultCode;
                if (rc == 2) { ok++; log.Report("OK: " + (string)coll.Item(i).Title); }
                else { fail++; log.Report("FAILED (code " + rc + "): " + (string)coll.Item(i).Title); }
            }
            return Tuple.Create(ok, fail, (bool)ir.RebootRequired);
        }

        // -------------------------------------------------------- czyszczenie --
        private async Task RunCleanCalc()
        {
            Busy(true, "Calculating what can be safely cleaned...");
            try
            {
                var rows = await Task.Run(() => ScanCleanable());
                var old = _cleanRows.ToDictionary(r => r.Key, r => r.Checked);
                foreach (var r in rows) if (old.ContainsKey(r.Key)) r.Checked = old[r.Key];
                _cleanRows = rows;
                _lvClean.ItemsSource = _cleanRows;
                _tabHdr4.Text = "CLEANUP (" + FmtSize(rows.Sum(r => r.Bytes)) + ")";
                Log("Cleanable (all categories): " + FmtSize(rows.Sum(r => r.Bytes)) + ".");
            }
            catch (Exception ex) { Log("Calculation ERROR: " + ex.Message); }
            Busy(false);
        }

        private async Task RunCleanRun()
        {
            var sel = _cleanRows.Where(r => r.Checked).ToList();
            if (sel.Count == 0)
            {
                MessageBox.Show("Select at least one category.", "DECKHAND", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var lista = string.Join("\n", sel.Select(r => "  • " + r.Name + "  (" + r.SizeStr + ")"));
            if (MessageBox.Show("Clean the following categories?\n\n" + lista +
                    "\n\nOnly temporary files and caches are removed. Files locked by running programs will be skipped.",
                    "DECKHAND - confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            Busy(true, "Cleaning...");
            try
            {
                var progress = new Progress<string>(SetStatus);
                long freed = await Task.Run(() => CleanCategories(sel.Select(r => r.Key).ToList(), progress));
                Log("Done. Space recovered: " + FmtSize(freed) + ".");
            }
            catch (Exception ex) { Log("Cleanup ERROR: " + ex.Message); }
            Busy(false);
            await RunCleanCalc();
        }

        private static string FmtSize(long b)
        {
            if (b >= 1073741824L) return (b / 1073741824.0).ToString("N2") + " GB";
            if (b >= 1048576L) return (b / 1048576.0).ToString("N1") + " MB";
            return (b / 1024.0).ToString("N0") + " KB";
        }

        private static IEnumerable<string> BrowserCacheDirs()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (var userData in new[] { System.IO.Path.Combine(local, @"Google\Chrome\User Data"), System.IO.Path.Combine(local, @"Microsoft\Edge\User Data") })
            {
                if (!Directory.Exists(userData)) continue;
                var profiles = new List<string> { System.IO.Path.Combine(userData, "Default") };
                try { profiles.AddRange(Directory.GetDirectories(userData, "Profile *")); } catch { }
                foreach (var p in profiles)
                    foreach (var sub in new[] { "Cache", "Code Cache", "GPUCache" })
                    {
                        string d = System.IO.Path.Combine(p, sub);
                        if (Directory.Exists(d)) yield return d;
                    }
            }
            string ffProfiles = System.IO.Path.Combine(local, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ffProfiles))
            {
                string[] dirs;
                try { dirs = Directory.GetDirectories(ffProfiles); } catch { dirs = new string[0]; }
                foreach (var p in dirs)
                {
                    string d = System.IO.Path.Combine(p, "cache2");
                    if (Directory.Exists(d)) yield return d;
                }
            }
        }

        private static bool IsReparsePoint(string path)
        {
            // dowiazania (junction/symlink) traktujemy jako obce terytorium - nie wchodzimy,
            // zeby zlosliwy lub przypadkowy link w Temp nie wyprowadzil nas poza czyszczony katalog
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch { return true; }
        }

        private static void MeasureDir(string dir, ref long bytes, ref long count)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir))
                {
                    try { bytes += new FileInfo(f).Length; count++; } catch { }
                }
                foreach (var d in Directory.EnumerateDirectories(dir))
                {
                    if (IsReparsePoint(d)) continue;
                    MeasureDir(d, ref bytes, ref count);
                }
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO { public int cbSize; public int pad; public long i64Size; public long i64NumItems; }
        [DllImport("shell32.dll")]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);
        [DllImport("shell32.dll")]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        private static List<CleanRow> ScanCleanable()
        {
            var rows = new List<CleanRow>();
            Action<string, string, string, string[]> addDirs = (key, name, desc, dirs) =>
            {
                long b = 0, c = 0;
                foreach (var d in dirs) if (Directory.Exists(d)) MeasureDir(d, ref b, ref c);
                rows.Add(new CleanRow { Checked = true, Key = key, Name = name, Desc = desc, Bytes = b, SizeStr = FmtSize(b), Count = c.ToString("N0") });
            };

            addDirs("temp_user", "User temporary files", "%TEMP% - leftovers from installers and programs", new[] { System.IO.Path.GetTempPath() });
            addDirs("temp_win", "System temporary files", @"C:\Windows\Temp", new[] { Environment.GetEnvironmentVariable("SystemRoot") + @"\Temp" });

            var rb = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
            long rbSize = 0, rbCount = 0;
            if (SHQueryRecycleBin(null, ref rb) == 0) { rbSize = rb.i64Size; rbCount = rb.i64NumItems; }
            rows.Add(new CleanRow { Checked = false, Key = "kosz", Name = "Recycle Bin", Desc = "Emptying the bin - deleted files are gone for good", Bytes = rbSize, SizeStr = FmtSize(rbSize), Count = rbCount.ToString("N0") });

            addDirs("wu", "Downloaded Windows Update packages", "Already-installed update packages - Windows re-downloads them if needed",
                new[] { Environment.GetEnvironmentVariable("SystemRoot") + @"\SoftwareDistribution\Download" });

            string explorer = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
            long tb = 0, tc = 0;
            try
            {
                foreach (var f in Directory.EnumerateFiles(explorer, "thumbcache_*.db"))
                { try { tb += new FileInfo(f).Length; tc++; } catch { } }
            }
            catch { }
            rows.Add(new CleanRow { Checked = true, Key = "thumbs", Name = "Explorer thumbnails", Desc = "Thumbnail cache - rebuilds itself", Bytes = tb, SizeStr = FmtSize(tb), Count = tc.ToString("N0") });

            addDirs("browsers", "Browser caches", "Chrome / Edge / Firefox - cache only; passwords, history and bookmarks are NOT touched",
                BrowserCacheDirs().ToArray());
            return rows;
        }

        private static long CleanDirContents(string dir, IProgress<string> status)
        {
            if (!Directory.Exists(dir) || IsReparsePoint(dir)) return 0;
            return CleanDirTree(dir, false);
        }

        private static long CleanDirTree(string dir, bool deleteSelf)
        {
            long freed = 0;
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir))
                {
                    try
                    {
                        long len = new FileInfo(f).Length;
                        File.SetAttributes(f, FileAttributes.Normal);
                        File.Delete(f);   // dla dowiazania plikowego usuwa sam link, nie cel
                        freed += len;
                    }
                    catch { /* zablokowany - pomijamy */ }
                }
                foreach (var d in Directory.GetDirectories(dir))
                {
                    if (IsReparsePoint(d))
                    {
                        try { Directory.Delete(d, false); } catch { }   // usuwamy samo dowiazanie, nigdy jego cel
                        continue;
                    }
                    freed += CleanDirTree(d, true);
                }
                if (deleteSelf) { try { Directory.Delete(dir, false); } catch { } }
            }
            catch { }
            return freed;
        }

        private static long CleanCategories(List<string> keys, IProgress<string> status)
        {
            long freed = 0;
            string root = Environment.GetEnvironmentVariable("SystemRoot");
            if (keys.Contains("temp_user")) { status.Report("Cleaning user temporary files..."); freed += CleanDirContents(System.IO.Path.GetTempPath(), status); }
            if (keys.Contains("temp_win")) { status.Report("Cleaning system temporary files..."); freed += CleanDirContents(root + @"\Temp", status); }
            if (keys.Contains("wu")) { status.Report("Cleaning downloaded Windows Update packages..."); freed += CleanDirContents(root + @"\SoftwareDistribution\Download", status); }
            if (keys.Contains("thumbs"))
            {
                status.Report("Cleaning thumbnails...");
                string explorer = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
                try
                {
                    foreach (var f in Directory.EnumerateFiles(explorer, "thumbcache_*.db"))
                    { try { long l = new FileInfo(f).Length; File.Delete(f); freed += l; } catch { } }
                }
                catch { }
            }
            if (keys.Contains("browsers"))
            {
                status.Report("Cleaning browser caches...");
                foreach (var d in BrowserCacheDirs()) freed += CleanDirContents(d, status);
            }
            if (keys.Contains("kosz"))
            {
                status.Report("Emptying the Recycle Bin...");
                var rb = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
                if (SHQueryRecycleBin(null, ref rb) == 0) freed += rb.i64Size;
                SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4);   // bez potwierdzenia, paska i dźwięku
            }
            return freed;
        }

        // ---------------------------------------------------------- autostart --
        private async Task RunStartScan()
        {
            Busy(true, "Collecting startup entries...");
            try
            {
                var rows = await Task.Run(() => ScanStartup());
                _startRows = rows;
                _lvStart.ItemsSource = _startRows;
                _tabHdr5.Text = "STARTUP (" + rows.Count + ")";
                Log("Startup: " + rows.Count + " entries (registry, folders, scheduled tasks; built-in Microsoft tasks excluded).");
            }
            catch (Exception ex) { Log("Startup ERROR: " + ex.Message); }
            Busy(false);
        }

        private async Task ToggleSelectedStart()
        {
            var r = _lvStart.SelectedItem as StartRow;
            if (r == null)
            {
                MessageBox.Show("Select an entry on the list.", "DECKHAND", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            bool target = !r.Enabled;
            Busy(true, (target ? "Enabling: " : "Disabling: ") + r.Name + "...");
            try
            {
                await Task.Run(() => SetStartupEnabled(r, target));
                Log((target ? "Enabled: " : "Disabled: ") + r.Name + " (reversible - the same mechanism Task Manager uses).");
            }
            catch (Exception ex) { Log("Toggle ERROR: " + ex.Message); }
            Busy(false);
            await RunStartScan();
        }

        private void OpenSelectedStart()
        {
            var r = _lvStart.SelectedItem as StartRow;
            if (r == null) return;
            try
            {
                string path = r.Kind.StartsWith("folder") ? r.RawPath : ExtractExePath(r.Command);
                if (path != null) path = Environment.ExpandEnvironmentVariables(path.Replace("\"", "").Trim());   // %ProgramFiles% itp.; zero cudzyslowow w argumentach explorera
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (!string.IsNullOrEmpty(path) && Directory.Exists(System.IO.Path.GetDirectoryName(path) ?? ""))
                    Process.Start("explorer.exe", "\"" + System.IO.Path.GetDirectoryName(path) + "\"");
                else Log("Could not resolve the file location for: " + r.Name);
            }
            catch (Exception ex) { Log("Open ERROR: " + ex.Message); }
        }

        private static string ExtractExePath(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int end = command.IndexOf('"', 1);
                return end > 1 ? command.Substring(1, end - 1) : null;
            }
            int exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            return exe > 0 ? command.Substring(0, exe + 4) : command.Split(' ')[0];
        }

        private const string ApprovedBase = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        private static bool ReadApproved(Microsoft.Win32.RegistryKey hive, string subkey, string valueName)
        {
            using (var k = hive.OpenSubKey(ApprovedBase + subkey))
            {
                var b = k != null ? k.GetValue(valueName) as byte[] : null;
                return b == null || b.Length == 0 || b[0] % 2 == 0;   // parzysty pierwszy bajt = wlaczony
            }
        }

        private static void WriteApproved(Microsoft.Win32.RegistryKey hive, string subkey, string valueName, bool enabled)
        {
            using (var k = hive.CreateSubKey(ApprovedBase + subkey))
            {
                var b = new byte[12];
                b[0] = (byte)(enabled ? 2 : 3);
                if (!enabled)
                {
                    var ft = BitConverter.GetBytes(DateTime.Now.ToFileTime());
                    Array.Copy(ft, 0, b, 4, 8);
                }
                k.SetValue(valueName, b, Microsoft.Win32.RegistryValueKind.Binary);
            }
        }

        private static void CollectRunKey(Microsoft.Win32.RegistryKey hive, string runPath, string approvedSub, string kind, string label, List<StartRow> rows)
        {
            using (var k = hive.OpenSubKey(runPath))
            {
                if (k == null) return;
                foreach (var name in k.GetValueNames())
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    bool on = ReadApproved(hive, approvedSub, name);
                    rows.Add(new StartRow
                    {
                        Name = name,
                        Command = Convert.ToString(k.GetValue(name)),
                        Source = label,
                        Kind = kind,
                        RawPath = name,
                        Enabled = on,
                        State = on ? "ENABLED" : "DISABLED",
                        StateColor = on ? "#2B8A3E" : "#C92A2A"
                    });
                }
            }
        }

        private static void CollectStartupFolder(string dir, Microsoft.Win32.RegistryKey hive, string kind, string label, List<StartRow> rows)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir))
            {
                string fn = System.IO.Path.GetFileName(f);
                if (fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                bool on = ReadApproved(hive, "StartupFolder", fn);
                rows.Add(new StartRow
                {
                    Name = System.IO.Path.GetFileNameWithoutExtension(f),
                    Command = f,
                    Source = label,
                    Kind = kind,
                    RawPath = f,
                    Enabled = on,
                    State = on ? "ENABLED" : "DISABLED",
                    StateColor = on ? "#2B8A3E" : "#C92A2A"
                });
            }
        }

        private static void CollectTasks(dynamic folder, List<StartRow> rows)
        {
            string path = (string)folder.Path;
            if (path.StartsWith(@"\Microsoft", StringComparison.OrdinalIgnoreCase)) return;   // wbudowane zadania systemu
            dynamic tasks = folder.GetTasks(1);
            int n = (int)tasks.Count;
            for (int i = 1; i <= n; i++)
            {
                dynamic t = tasks.Item(i);
                try
                {
                    bool logon = false;
                    dynamic trg = t.Definition.Triggers;
                    int tc = (int)trg.Count;
                    for (int j = 1; j <= tc; j++) { int type = (int)trg.Item(j).Type; if (type == 9 || type == 8) { logon = true; break; } }
                    if (!logon) continue;
                    string cmd = "";
                    try
                    {
                        dynamic act = t.Definition.Actions;
                        if ((int)act.Count >= 1 && (int)act.Item(1).Type == 0)
                            cmd = ((string)act.Item(1).Path + " " + (string)(act.Item(1).Arguments ?? "")).Trim();
                    }
                    catch { }
                    bool on = (bool)t.Enabled;
                    rows.Add(new StartRow
                    {
                        Name = (string)t.Name,
                        Command = cmd,
                        Source = "Task Scheduler",
                        Kind = "task",
                        RawPath = (string)t.Path,
                        Enabled = on,
                        State = on ? "ENABLED" : "DISABLED",
                        StateColor = on ? "#2B8A3E" : "#C92A2A"
                    });
                }
                catch { }
            }
            dynamic subs = folder.GetFolders(0);
            int sn = (int)subs.Count;
            for (int i = 1; i <= sn; i++) CollectTasks(subs.Item(i), rows);
        }

        private static List<StartRow> ScanStartup()
        {
            var rows = new List<StartRow>();
            const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
            CollectRunKey(Microsoft.Win32.Registry.CurrentUser, run, "Run", "reg-cu", "Registry (user)", rows);
            CollectRunKey(Microsoft.Win32.Registry.LocalMachine, run, "Run", "reg-lm", "Registry (machine)", rows);
            CollectRunKey(Microsoft.Win32.Registry.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32", "reg-lm32", "Registry (machine, 32-bit)", rows);
            CollectStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Microsoft.Win32.Registry.CurrentUser, "folder-user", "Startup folder (user)", rows);
            CollectStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), Microsoft.Win32.Registry.LocalMachine, "folder-common", "Startup folder (common)", rows);
            try
            {
                dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                svc.Connect();
                CollectTasks(svc.GetFolder("\\"), rows);
            }
            catch { }
            return rows.OrderBy(r => r.Source).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void SetStartupEnabled(StartRow r, bool enabled)
        {
            switch (r.Kind)
            {
                case "reg-cu": WriteApproved(Microsoft.Win32.Registry.CurrentUser, "Run", r.RawPath, enabled); break;
                case "reg-lm": WriteApproved(Microsoft.Win32.Registry.LocalMachine, "Run", r.RawPath, enabled); break;
                case "reg-lm32": WriteApproved(Microsoft.Win32.Registry.LocalMachine, "Run32", r.RawPath, enabled); break;
                case "folder-user": WriteApproved(Microsoft.Win32.Registry.CurrentUser, "StartupFolder", System.IO.Path.GetFileName(r.RawPath), enabled); break;
                case "folder-common": WriteApproved(Microsoft.Win32.Registry.LocalMachine, "StartupFolder", System.IO.Path.GetFileName(r.RawPath), enabled); break;
                case "task":
                    dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                    svc.Connect();
                    string dir = r.RawPath.Substring(0, r.RawPath.LastIndexOf('\\'));
                    if (dir.Length == 0) dir = "\\";
                    dynamic task = svc.GetFolder(dir).GetTask(r.RawPath.Substring(r.RawPath.LastIndexOf('\\') + 1));
                    task.Enabled = enabled;
                    break;
            }
        }

        // ----------------------------------------------------- zestaw startowy --
        // Kazde id zweryfikowane w repozytorium winget (winget show --id X -e).
        private static readonly List<PackRow> PackApps = new List<PackRow>
        {
            new PackRow { Cat="Browsers", Name="Google Chrome",      Id="Google.Chrome",                    AltIds="Google.Chrome.EXE", Desc="The world's most popular browser" },
            new PackRow { Cat="Browsers", Name="Mozilla Firefox",    Id="Mozilla.Firefox",                  Desc="The independent browser from Mozilla" },
            new PackRow { Cat="Browsers", Name="Brave",              Id="Brave.Brave",                      Desc="Browser with built-in ad blocking" },
            new PackRow { Cat="Browsers", Name="Opera",              Id="Opera.Opera",                      Desc="Browser with a free VPN and battery saver" },
            new PackRow { Cat="Communication",  Name="Discord",            Id="Discord.Discord",                  Desc="Voice and text chat - gaming and communities" },
            new PackRow { Cat="Communication",  Name="Telegram",           Id="Telegram.TelegramDesktop",         Desc="Fast messenger with channels" },
            new PackRow { Cat="Communication",  Name="Zoom",               Id="Zoom.Zoom",                        Desc="Video conferencing" },
            new PackRow { Cat="Communication",  Name="Thunderbird",        Id="Mozilla.Thunderbird",              Desc="Mozilla's email client" },
            new PackRow { Cat="Media",   Name="VLC",                Id="VideoLAN.VLC",                     Desc="The player that opens every video and audio file" },
            new PackRow { Cat="Media",   Name="Spotify",            Id="Spotify.Spotify",                  Desc="Music streaming" },
            new PackRow { Cat="Media",   Name="OBS Studio",         Id="OBSProject.OBSStudio",             Desc="Screen recording and streaming" },
            new PackRow { Cat="Media",   Name="Audacity",           Id="Audacity.Audacity",                Desc="Audio editor" },
            new PackRow { Cat="Graphics",      Name="GIMP",               Id="GIMP.GIMP",                        Desc="Free image editor (the Photoshop alternative)" },
            new PackRow { Cat="Graphics",      Name="IrfanView",          Id="IrfanSkiljan.IrfanView",           Desc="Lightning-fast image viewer" },
            new PackRow { Cat="Graphics",      Name="ShareX",             Id="ShareX.ShareX",                    Desc="Screenshots and GIF recording" },
            new PackRow { Cat="Utilities",    Name="7-Zip",              Id="7zip.7zip",                        Desc="Archiver - ZIP, RAR, 7z" },
            new PackRow { Cat="Utilities",    Name="Notepad++",          Id="Notepad++.Notepad++",              Desc="Lightweight text and code editor" },
            new PackRow { Cat="Utilities",    Name="Everything",         Id="voidtools.Everything",             Desc="Instant file search (better than the built-in one)" },
            new PackRow { Cat="Utilities",    Name="qBittorrent",        Id="qBittorrent.qBittorrent",          Desc="Ad-free torrent client" },
            new PackRow { Cat="Office",        Name="LibreOffice",        Id="TheDocumentFoundation.LibreOffice", Desc="Free office suite (Word, Excel, PowerPoint)" },
            new PackRow { Cat="Office",        Name="Adobe Acrobat Reader", Id="Adobe.Acrobat.Reader.64-bit",    AltIds="Adobe.Acrobat.Reader.32-bit", Desc="The standard PDF reader" },
            new PackRow { Cat="Office",        Name="Sumatra PDF",        Id="SumatraPDF.SumatraPDF",            Desc="The lightest PDF reader - opens instantly" },
            new PackRow { Cat="Development", Name="Visual Studio Code", Id="Microsoft.VisualStudioCode",      Desc="The most popular code editor" },
            new PackRow { Cat="Development", Name="Git",               Id="Git.Git",                          Desc="Version control system" },
            new PackRow { Cat="Gaming",          Name="Steam",              Id="Valve.Steam",                      Desc="The biggest PC gaming platform" },
            new PackRow { Cat="Gaming",          Name="Epic Games",         Id="EpicGames.EpicGamesLauncher",      Desc="Epic's store - a free game every week" },
        };

        private async Task RunPackScan()
        {
            Busy(true, "Checking what is already installed (winget list)...");
            try
            {
                var installed = await Task.Run(() => ListInstalledIds());
                foreach (var p in PackApps)
                {
                    bool has = installed.Contains(p.Id.ToLowerInvariant());
                    if (!has && !string.IsNullOrEmpty(p.AltIds))
                        has = p.AltIds.Split('|').Any(a => installed.Contains(a.Trim().ToLowerInvariant()));
                    p.State = has ? "INSTALLED" : "";
                    p.StateColor = has ? "#2B8A3E" : "#9B958A";
                    if (has) p.Checked = false;
                }
                _lvPack.Items.Refresh();
                int cnt = PackApps.Count(p => p.State == "INSTALLED");
                _tabHdr7.Text = "STARTER PACK (" + cnt + "/" + PackApps.Count + ")";
                Log("Starter pack: " + cnt + " of " + PackApps.Count + " recommended apps already installed.");
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Log("winget is not available - the starter pack needs the \"App Installer\" from the Microsoft Store.");
            }
            catch (Exception ex) { Log("Starter pack ERROR: " + ex.Message); }
            Busy(false);
        }

        private static HashSet<string> ListInstalledIds()
        {
            int code;
            string outp = RunProcess("winget.exe", "list --accept-source-agreements --disable-interactivity", null, out code);
            var ids = new HashSet<string>();
            var lines = outp.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int idCol = lines[i].IndexOf(" Id ", StringComparison.Ordinal);
                if (idCol < 0) continue;
                idCol++;
                int verCol = IndexOfAny(lines[i], "Version", "Wersja");
                if (verCol < 0) continue;
                for (int j = i + 1; j < lines.Length; j++)
                {
                    string l = lines[j];
                    if (l.TrimStart().StartsWith("-")) continue;
                    if (l.Trim().Length == 0) break;
                    if (l.Length < idCol + 1) continue;
                    string id = Cut(l, idCol, Math.Min(verCol, l.Length));
                    if (id.Length > 0) ids.Add(id.ToLowerInvariant());
                }
                break;
            }
            return ids;
        }

        private async Task RunPackInstall()
        {
            var sel = PackApps.Where(p => p.Checked && p.State != "INSTALLED").ToList();
            if (sel.Count == 0)
            {
                MessageBox.Show("Select at least one app you do not have yet.", "DECKHAND", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var lista = string.Join("\n", sel.Select(p => "  • " + p.Name + "  (" + p.Id + ")"));
            if (MessageBox.Show("Install " + sel.Count + " apps?\n\n" + lista +
                    "\n\nInstallers come from the official Microsoft winget repository, each verified against its checksum.",
                    "DECKHAND - confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            Busy(true, "Installing the pack...");
            var progress = new Progress<string>(Log);
            int ok = 0, fail = 0;
            foreach (var p in sel)
            {
                SetStatus("Installing: " + p.Name + " (" + (ok + fail + 1) + "/" + sel.Count + ")...");
                bool success = await Task.Run(() => InstallPackApp(p, progress));
                if (success) ok++; else fail++;
            }
            Log("Starter pack: " + ok + " installed, " + fail + " failed.");
            Busy(false);
            await RunPackScan();
        }

        private static bool InstallPackApp(PackRow p, IProgress<string> log)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(p.Id ?? "", @"^[A-Za-z0-9][A-Za-z0-9.+_-]*$"))
            { log.Report("SKIPPED (invalid id): " + p.Name); return false; }
            log.Report("winget: installing " + p.Name + " (" + p.Id + ")...");
            int code;
            RunProcess("winget.exe",
                "install --id " + p.Id + " --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity",
                line =>
                {
                    string t = line.Trim();
                    if (t.Length > 3 && !t.Contains("█") && !t.Contains("▒") && !t.All(c => "-\\|/ .".Contains(c)))
                        log.Report("  " + (t.Length > 160 ? t.Substring(0, 160) : t));
                }, out code);
            bool okRes = code == 0;
            log.Report(okRes ? "OK: " + p.Name : "FAILED (code " + code + "): " + p.Name);
            return okRes;
        }

        // ----------------------------------------------------------- narzedzia --
        private static readonly List<ToolRow> Tools = new List<ToolRow>
        {
            new ToolRow { Key="dyski",    Name="Drive health",               Desc="S.M.A.R.T. status, wear and temperature - a warning before a drive dies",
                          Cmd="Get-PhysicalDisk + Get-StorageReliabilityCounter" },
            new ToolRow { Key="naprawa",  Name="Repair system files",        Desc="DISM repairs the component store, then SFC verifies Windows files. Takes 10-30 minutes",
                          Cmd="DISM /Online /Cleanup-Image /RestoreHealth + sfc /scannow" },
            new ToolRow { Key="siec",     Name="Network reset",              Desc="Flushes the DNS cache and resets the Winsock stack - the classic \"internet is broken\" fix",
                          Cmd="ipconfig /flushdns + netsh winsock reset" },
            new ToolRow { Key="ping",     Name="Connection test",            Desc="Latency and packet loss to 1.1.1.1, 8.8.8.8 and microsoft.com",
                          Cmd="ping x4 to three targets (built-in)" },
            new ToolRow { Key="bateria",  Name="Battery report",             Desc="Detailed battery wear report saved to your Desktop (laptops)",
                          Cmd="powercfg /batteryreport" },
            new ToolRow { Key="raport",   Name="System report",              Desc="Full system information saved to a text file on your Desktop",
                          Cmd="systeminfo" },
            new ToolRow { Key="pliki",    Name="Largest files",              Desc="The 20 largest files in your profile - see what eats your disk",
                          Cmd="user profile scan (built-in)" },
            new ToolRow { Key="explorer", Name="Restart Explorer",           Desc="Fixes a frozen taskbar and windows without rebooting",
                          Cmd="taskkill /f /im explorer.exe + start explorer" },
            new ToolRow { Key="procesy",  Name="Top processes",              Desc="What eats your memory right now - a snapshot of the 15 heaviest processes",
                          Cmd="process list by memory (built-in)" },
            new ToolRow { Key="bledy",    Name="Recent system errors",       Desc="Critical entries from the System event log, last 24 hours",
                          Cmd="Get-WinEvent LogName=System, Level 1-2" },
            new ToolRow { Key="foldery",  Name="Largest folders",            Desc="Which folders in your profile take the most space",
                          Cmd="user profile scan (built-in)" },
        };

        private async Task RunSelectedTool()
        {
            var t = _lvTools.SelectedItem as ToolRow;
            if (t == null)
            {
                MessageBox.Show("Select a tool on the list.", "DECKHAND", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (t.Key == "siec" || t.Key == "naprawa" || t.Key == "explorer")
            {
                if (MessageBox.Show("Run: " + t.Name + "?\n\nThis will execute exactly:\n" + t.Cmd,
                        "DECKHAND - confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            }
            Busy(true, t.Name + "...");
            Log("TOOL: " + t.Name + "  [" + t.Cmd + "]");
            var progress = new Progress<string>(Log);
            var statusP = new Progress<string>(SetStatus);
            try { await Task.Run(() => ExecuteTool(t.Key, progress, statusP)); }
            catch (Exception ex) { Log("Tool ERROR: " + ex.Message); }
            Busy(false);
        }

        private static void ToolProc(string file, string args, IProgress<string> log, Encoding enc = null)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = enc ?? Encoding.UTF8
            };
            using (var p = Process.Start(psi))
            {
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    string s = line.Trim();
                    if (s.Length > 1 && !s.All(c => "[= ]%.0123456789".Contains(c)))
                        log.Report("  " + (s.Length > 180 ? s.Substring(0, 180) : s));
                }
                p.WaitForExit();
                log.Report("  (exit code: " + p.ExitCode + ")");
            }
        }

        private static void ExecuteTool(string key, IProgress<string> log, IProgress<string> status)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            switch (key)
            {
                case "dyski":
                    ToolProc("powershell.exe",
                        "-NoProfile -Command \"Get-PhysicalDisk | Select-Object FriendlyName, MediaType, BusType, HealthStatus, @{n='SizeGB';e={[math]::Round($_.Size/1GB)}} | Format-Table -AutoSize | Out-String -Width 200; " +
                        "try { Get-PhysicalDisk | Get-StorageReliabilityCounter -ErrorAction Stop | Select-Object DeviceId, Temperature, Wear, ReadErrorsTotal, WriteErrorsTotal | Format-Table -AutoSize | Out-String -Width 200 } catch { 'Reliability counters unavailable on this system.' }\"", log);
                    log.Report("HealthStatus other than Healthy, or growing read/write errors = back up your data and plan a replacement.");
                    break;

                case "naprawa":
                    status.Report("DISM is repairing the component store (this can take a while)...");
                    ToolProc("DISM.exe", "/Online /Cleanup-Image /RestoreHealth", log);
                    status.Report("SFC is verifying system files...");
                    ToolProc("sfc.exe", "/scannow", log, Encoding.Unicode);   // sfc pisze UTF-16
                    log.Report("Repair finished - details above. If SFC fixed files, a restart is a good idea.");
                    break;

                case "siec":
                    ToolProc("ipconfig.exe", "/flushdns", log);
                    ToolProc("netsh.exe", "winsock reset", log);
                    log.Report("Network reset done. Changes fully apply after a restart.");
                    break;

                case "ping":
                    foreach (var host in new[] { "1.1.1.1", "8.8.8.8", "microsoft.com" })
                    {
                        var ping = new System.Net.NetworkInformation.Ping();
                        var times = new List<long>();
                        int lost = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            try
                            {
                                var r = ping.Send(host, 3000);
                                if (r.Status == System.Net.NetworkInformation.IPStatus.Success) times.Add(r.RoundtripTime);
                                else lost++;
                            }
                            catch { lost++; }
                        }
                        log.Report(times.Count > 0
                            ? "  " + host + ": avg " + Math.Round(times.Average()) + " ms (min " + times.Min() + ", max " + times.Max() + "), loss " + lost + "/4"
                            : "  " + host + ": no reply (loss 4/4)");
                    }
                    log.Report("Below ~30 ms = very good; packet loss on a healthy connection should be 0.");
                    break;

                case "bateria":
                    string outFile = System.IO.Path.Combine(desktop, "battery-report.html");
                    ToolProc("powercfg.exe", "/batteryreport /output \"" + outFile + "\"", log);
                    if (File.Exists(outFile))
                    {
                        log.Report("Report saved: " + outFile);
                        Process.Start(new ProcessStartInfo(outFile) { UseShellExecute = true });
                    }
                    else log.Report("No report - this machine probably has no battery (this tool is for laptops).");
                    break;

                case "raport":
                    string sysFile = System.IO.Path.Combine(desktop, "system-report.txt");
                    var psi = new ProcessStartInfo("systeminfo.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                    using (var p = Process.Start(psi))
                    {
                        File.WriteAllText(sysFile, p.StandardOutput.ReadToEnd());
                        p.WaitForExit();
                    }
                    log.Report("Report saved: " + sysFile);
                    Process.Start(new ProcessStartInfo(sysFile) { UseShellExecute = true });
                    break;

                case "pliki":
                    status.Report("Scanning your profile (this can take a moment)...");
                    var top = new List<FileInfo>();
                    ScanBigFiles(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), top);
                    foreach (var f in top.OrderByDescending(f => f.Length).Take(20))
                        log.Report("  " + FmtSize(f.Length).PadLeft(10) + "  " + f.FullName);
                    log.Report("This is a preview only - DECKHAND deletes nothing here. Remove what you do not need manually.");
                    break;

                case "explorer":
                    ToolProc("taskkill.exe", "/f /im explorer.exe", log);
                    Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
                    log.Report("Explorer restarted.");
                    break;

                case "procesy":
                    var procs = Process.GetProcesses()
                        .Select(p => { try { return new { p.ProcessName, Ram = p.WorkingSet64 }; } catch { return null; } })
                        .Where(x => x != null)
                        .GroupBy(x => x.ProcessName)
                        .Select(g => new { Name = g.Key, Ram = g.Sum(x => x.Ram), Count = g.Count() })
                        .OrderByDescending(x => x.Ram)
                        .Take(15);
                    foreach (var p in procs)
                        log.Report("  " + FmtSize(p.Ram).PadLeft(10) + "  " + p.Name + (p.Count > 1 ? " (processes: " + p.Count + ")" : ""));
                    log.Report("Heavy use by a browser or a game is normal - unknown names at the top are the suspicious ones.");
                    break;

                case "bledy":
                    ToolProc("powershell.exe",
                        "-NoProfile -Command \"try { Get-WinEvent -FilterHashtable @{LogName='System'; Level=1,2; StartTime=(Get-Date).AddDays(-1)} -MaxEvents 12 -ErrorAction Stop | Select-Object TimeCreated, ProviderName, Id | Format-Table -AutoSize | Out-String -Width 200 } catch { 'No critical errors in the last 24 hours - a good sign.' }\"", log);
                    log.Report("A repeating ProviderName points to the culprit - e.g. disk = a drive, DriverFrameworks = a driver.");
                    break;

                case "foldery":
                    status.Report("Measuring profile folders (this can take a moment)...");
                    string prof = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    var sizes = new List<Tuple<string, long>>();
                    try
                    {
                        foreach (var d in Directory.GetDirectories(prof))
                        {
                            if (IsReparsePoint(d)) continue;
                            long b = 0, c = 0;
                            MeasureDir(d, ref b, ref c);
                            sizes.Add(Tuple.Create(d, b));
                        }
                    }
                    catch { }
                    foreach (var s in sizes.OrderByDescending(x => x.Item2).Take(12))
                        log.Report("  " + FmtSize(s.Item2).PadLeft(10) + "  " + s.Item1);
                    log.Report("This is a measurement only - DECKHAND deletes nothing here.");
                    break;
            }
        }

        private static void ScanBigFiles(string dir, List<FileInfo> top)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir))
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        if (fi.Length > 50 * 1048576L) top.Add(fi);   // prog 50 MB, zeby lista nie puchla
                    }
                    catch { }
                }
                foreach (var d in Directory.EnumerateDirectories(dir))
                {
                    if (IsReparsePoint(d)) continue;
                    ScanBigFiles(d, top);
                }
            }
            catch { }
        }

        // ------------------------------------------- strony producentow sprzetu --
        private async Task ShowVendorPages()
        {
            Busy(true, "Detecting hardware...");
            List<Tuple<string, string, string>> links = null;
            try { links = await Task.Run(() => DetectVendorLinks()); }
            catch (Exception ex) { Log("Hardware detection ERROR: " + ex.Message); }
            Busy(false);
            if (links == null || links.Count == 0) { Log("Could not match any hardware vendors."); return; }

            var panel = new StackPanel { Margin = new Thickness(22) };
            panel.Children.Add(new TextBlock
            {
                Text = "The freshest GPU and chipset drivers always live at the vendor - often newer than the Microsoft Update catalog. " +
                       "These are the official pages for your detected hardware. DECKHAND downloads nothing from them - it opens them in your browser.",
                TextWrapping = TextWrapping.Wrap,
                Foreground = (Brush)new BrushConverter().ConvertFromString("#6E695F"),
                FontSize = 12.5,
                Margin = new Thickness(0, 0, 0, 16)
            });
            foreach (var l in links)
            {
                var row = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
                var open = new Button { Content = "OPEN", Padding = new Thickness(14, 6, 14, 6), FontSize = 11 };
                string url = l.Item3;
                open.Click += (s, e) => { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { } };
                DockPanel.SetDock(open, Dock.Right);
                row.Children.Add(open);
                var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                txt.Children.Add(new TextBlock { Text = l.Item1, FontWeight = FontWeights.SemiBold, Foreground = (Brush)new BrushConverter().ConvertFromString("#201E1A"), FontSize = 13 });
                txt.Children.Add(new TextBlock { Text = l.Item2, Foreground = (Brush)new BrushConverter().ConvertFromString("#9B958A"), FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis });
                row.Children.Add(txt);
                panel.Children.Add(row);
            }
            var dlg = new Window
            {
                Title = "DECKHAND - official vendor pages",
                Owner = Window,
                Width = 660,
                SizeToContent = SizeToContent.Height,
                Background = (Brush)new BrushConverter().ConvertFromString("#F6F5F1"),
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                Content = panel
            };
            dlg.Resources = Window.Resources;   // te same style przyciskow
            dlg.ShowDialog();
        }

        private static List<Tuple<string, string, string>> DetectVendorLinks()
        {
            var links = new List<Tuple<string, string, string>>();
            Action<string, string, string> add = (label, detail, url) =>
            { if (!links.Any(x => x.Item3 == url)) links.Add(Tuple.Create(label, detail, url)); };

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                foreach (ManagementObject mo in s.Get())
                {
                    string n = (mo["Name"] as string) ?? "";
                    if (n.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                        add("NVIDIA graphics card", n, "https://www.nvidia.com/en-us/drivers/");
                    else if (n.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0)
                        add("AMD graphics card", n, "https://www.amd.com/en/support");
                    else if (n.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0)
                        add("Intel graphics", n, "https://www.intel.com/content/www/us/en/support/detect.html");
                }
            }
            catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, Manufacturer FROM Win32_Processor"))
                foreach (ManagementObject mo in s.Get())
                {
                    string m = (mo["Manufacturer"] as string) ?? "";
                    string n = (mo["Name"] as string) ?? "";
                    if (m.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0)
                        add("Intel CPU and chipset", n.Trim(), "https://www.intel.com/content/www/us/en/support/detect.html");
                    else if (m.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0)
                        add("AMD CPU and chipset", n.Trim(), "https://www.amd.com/en/support");
                }
            }
            catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard"))
                foreach (ManagementObject mo in s.Get())
                {
                    string m = (mo["Manufacturer"] as string) ?? "";
                    string p = (mo["Product"] as string) ?? "";
                    string url = VendorSupportUrl(m);
                    if (url != null) add("Motherboard: " + m.Trim(), p, url);
                }
            }
            catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
                foreach (ManagementObject mo in s.Get())
                {
                    string m = (mo["Manufacturer"] as string) ?? "";
                    string model = (mo["Model"] as string) ?? "";
                    string url = VendorSupportUrl(m);
                    if (url != null) add("Computer: " + m.Trim(), model, url);
                }
            }
            catch { }
            return links;
        }

        private static string VendorSupportUrl(string manufacturer)
        {
            string m = (manufacturer ?? "").ToLowerInvariant();
            if (m.Contains("asus")) return "https://www.asus.com/support/";
            if (m.Contains("msi") || m.Contains("micro-star")) return "https://www.msi.com/support";
            if (m.Contains("gigabyte")) return "https://www.gigabyte.com/Support";
            if (m.Contains("asrock")) return "https://www.asrock.com/support/";
            if (m.Contains("dell")) return "https://www.dell.com/support";
            if (m.Contains("hewlett") || m == "hp" || m.StartsWith("hp ")) return "https://support.hp.com";
            if (m.Contains("lenovo")) return "https://support.lenovo.com";
            if (m.Contains("acer")) return "https://www.acer.com/support";
            return null;
        }

        // ------------------------------------------------------------ winget --
        private static string RunProcess(string file, string args, Action<string> onLine, out int exitCode)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            var sb = new StringBuilder();
            using (var p = Process.Start(psi))
            {
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    sb.AppendLine(line);
                    if (onLine != null) onLine(line);
                }
                p.WaitForExit();
                exitCode = p.ExitCode;
            }
            return sb.ToString();
        }

        public static List<AppRow> ParseWingetUpgrades(string output)
        {
            var rows = new List<AppRow>();
            var lines = output.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string h = lines[i];
                // naglowek tabeli: zawiera kolumne Id oraz Version/Wersja
                int idCol = h.IndexOf(" Id ", StringComparison.Ordinal);
                if (idCol < 0) continue;
                idCol++;
                int verCol = IndexOfAny(h, "Version", "Wersja");
                int availCol = IndexOfAny(h, "Available", "Dostępna", "Dostepna");
                int srcCol = IndexOfAny(h, "Source", "Źródło", "Zrodlo");
                if (verCol < 0 || availCol < 0) continue;

                for (int j = i + 1; j < lines.Length; j++)
                {
                    string l = lines[j];
                    if (l.TrimStart().StartsWith("-")) continue;          // separator
                    if (l.Trim().Length == 0) break;                       // koniec sekcji
                    if (l.Length < availCol + 1) break;                    // stopka ("N upgrades available.")
                    string name = Cut(l, 0, idCol);
                    string id = Cut(l, idCol, verCol);
                    string cur = Cut(l, verCol, availCol);
                    string avail = Cut(l, availCol, srcCol > 0 ? srcCol : l.Length);
                    string src = srcCol > 0 ? Cut(l, srcCol, l.Length) : "";
                    if (id.Length == 0 || avail.Length == 0) continue;
                    // tylko poprawne identyfikatory winget (Wydawca.Nazwa) - id trafia potem do linii polecen,
                    // wiec wszystko spoza bialej listy znakow odrzucamy (uciete "…", spacje, cudzyslowy itd.)
                    if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"^[A-Za-z0-9][A-Za-z0-9.+_-]*$")) continue;
                    rows.Add(new AppRow { Checked = true, Name = name, Id = id, Current = cur, Available = avail, Source = src });
                }
            }
            return rows;
        }

        private static int IndexOfAny(string s, params string[] needles)
        {
            foreach (var n in needles)
            {
                int i = s.IndexOf(n, StringComparison.Ordinal);
                if (i >= 0) return i;
            }
            return -1;
        }

        private static string Cut(string line, int start, int end)
        {
            if (start >= line.Length) return "";
            if (end > line.Length) end = line.Length;
            return line.Substring(start, end - start).Trim();
        }

        private static List<AppRow> SearchAppUpdates()
        {
            int code;
            string outp = RunProcess("winget.exe",
                "upgrade --include-unknown --accept-source-agreements --disable-interactivity", null, out code);
            return ParseWingetUpgrades(outp);
        }

        private static bool UpgradeApp(AppRow a, IProgress<string> log)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(a.Id ?? "", @"^[A-Za-z0-9][A-Za-z0-9.+_-]*$"))
            {
                log.Report("SKIPPED (invalid package id): " + a.Name);
                return false;
            }
            log.Report("winget: updating " + a.Name + " (" + a.Id + ") " + a.Current + " -> " + a.Available + "...");
            int code;
            RunProcess("winget.exe",
                "upgrade --id " + a.Id + " --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity",
                line =>
                {
                    string t = line.Trim();
                    if (t.Length > 3 && !t.Contains("█") && !t.Contains("▒") && !t.All(c => "-\\|/ .".Contains(c)))
                        log.Report("  " + (t.Length > 160 ? t.Substring(0, 160) : t));
                }, out code);
            bool ok = code == 0;
            log.Report(ok ? "OK: " + a.Name : "FAILED (code " + code + "): " + a.Name);
            return ok;
        }

        // -------------------------------------------------------------- XAML --
        private const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='DECKHAND' Width='1160' Height='760' MinWidth='900' MinHeight='560'
        Background='#F6F5F1' FontFamily='Segoe UI' Foreground='#201E1A'
        WindowStartupLocation='CenterScreen'>
  <Window.Resources>
    <Style TargetType='Button'>
      <Setter Property='Foreground' Value='#201E1A'/>
      <Setter Property='Background' Value='#FFFFFF'/>
      <Setter Property='BorderBrush' Value='#C7C2B6'/>
      <Setter Property='BorderThickness' Value='1'/>
      <Setter Property='Padding' Value='16,9'/>
      <Setter Property='FontSize' Value='12'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                    BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Background' Value='#EFEDE6'/>
                <Setter Property='BorderBrush' Value='#ABA598'/>
              </Trigger>
              <Trigger Property='IsEnabled' Value='False'>
                <Setter Property='Foreground' Value='#9B958A'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='AccentButton' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
      <Setter Property='Background' Value='#D9480F'/>
      <Setter Property='BorderBrush' Value='#D9480F'/>
      <Setter Property='Foreground' Value='#FFFFFF'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                    BorderThickness='1' Padding='{TemplateBinding Padding}'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Background' Value='#F76707'/>
                <Setter Property='BorderBrush' Value='#F76707'/>
              </Trigger>
              <Trigger Property='IsEnabled' Value='False'>
                <Setter Property='Background' Value='#EFEDE6'/>
                <Setter Property='BorderBrush' Value='#C7C2B6'/>
                <Setter Property='Foreground' Value='#9B958A'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='CheckBox'>
      <Setter Property='Foreground' Value='#201E1A'/>
      <Setter Property='VerticalAlignment' Value='Center'/>
    </Style>
    <Style x:Key='DarkHeader' TargetType='GridViewColumnHeader'>
      <Setter Property='Foreground' Value='#6E695F'/>
      <Setter Property='FontSize' Value='11'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='HorizontalContentAlignment' Value='Left'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='GridViewColumnHeader'>
            <Border Background='#ECEAE3' BorderBrush='#D9D5CB' BorderThickness='0,0,0,1' Padding='10,8'>
              <ContentPresenter/>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='ListViewItem'>
      <Setter Property='Foreground' Value='#201E1A'/>
      <Setter Property='Background' Value='#F6F5F1'/>
      <Setter Property='BorderThickness' Value='0'/>
      <Setter Property='Padding' Value='10,7'/>
      <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='ListViewItem'>
            <Border Background='{TemplateBinding Background}' BorderBrush='#E6E2D8'
                    BorderThickness='0,0,0,1' Padding='0,1'>
              <GridViewRowPresenter Margin='0,5'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Background' Value='#EFEDE6'/>
              </Trigger>
              <Trigger Property='IsSelected' Value='True'>
                <Setter Property='Background' Value='#EDE4D3'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='ListView'>
      <Setter Property='Background' Value='#F6F5F1'/>
      <Setter Property='BorderThickness' Value='0'/>
      <Setter Property='Foreground' Value='#201E1A'/>
    </Style>
    <Style TargetType='TabControl'>
      <Setter Property='Background' Value='Transparent'/>
      <Setter Property='BorderThickness' Value='0'/>
    </Style>
    <Style TargetType='TabItem'>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='TabItem'>
            <Border Name='Bd' Background='Transparent' BorderBrush='Transparent'
                    BorderThickness='0,0,0,2' Padding='4,10,4,10' Margin='0,0,28,0'>
              <ContentPresenter ContentSource='Header'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsSelected' Value='True'>
                <Setter TargetName='Bd' Property='BorderBrush' Value='#D9480F'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='TextBox'>
      <Setter Property='Background' Value='#FFFFFF'/>
      <Setter Property='Foreground' Value='#201E1A'/>
      <Setter Property='BorderBrush' Value='#C7C2B6'/>
      <Setter Property='BorderThickness' Value='1'/>
      <Setter Property='Padding' Value='8,6'/>
      <Setter Property='CaretBrush' Value='#D9480F'/>
    </Style>
  </Window.Resources>

  <Grid>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>

    <Border Grid.Row='0' Background='#ECEAE3' BorderBrush='#D9D5CB' BorderThickness='0,0,0,1' Padding='24,18'>
      <Grid>
        <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
          <TextBlock Text='DECKHAND' FontSize='22' FontWeight='Bold' Foreground='#201E1A'/>
          <TextBlock Text='1.0' FontSize='11' Foreground='#9B958A' Margin='6,4,0,0' VerticalAlignment='Top'/>
          <Rectangle Width='1' Fill='#C7C2B6' Margin='18,4'/>
          <TextBlock Text='KEEP YOUR WINDOWS SHIPSHAPE' FontSize='11' Foreground='#6E695F'
                     VerticalAlignment='Center' FontWeight='SemiBold'/>
        </StackPanel>
        <TextBlock Name='txtCounts' HorizontalAlignment='Right' VerticalAlignment='Center'
                   FontSize='12' Foreground='#6E695F'/>
      </Grid>
    </Border>

    <Border Grid.Row='1' Padding='24,16,24,8'>
      <Grid>
        <StackPanel Orientation='Horizontal'>
          <Button Name='btnScan' Content='SCAN SYSTEM' Margin='0,0,10,0'/>
          <Button Name='btnSearch' Content='CHECK FOR UPDATES' Style='{StaticResource AccentButton}' Margin='0,0,10,0'/>
          <Button Name='btnInstall' Content='INSTALL SELECTED' IsEnabled='False' Margin='0,0,10,0'/>
          <Button Name='btnBackup' Content='BACK UP DRIVERS' Margin='0,0,10,0'/>
        </StackPanel>
        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
          <CheckBox Name='chkRestore' IsChecked='True' Content='Create restore point before installing' Foreground='#6E695F'/>
        </StackPanel>
      </Grid>
    </Border>

    <TabControl Grid.Row='2' Name='tabs' Margin='24,4,24,0'>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr1' Text='INSTALLED' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <TextBox Name='txtFilter' Width='320' ToolTip='Filter by name, class or vendor' Margin='0,0,10,0'/>
            <Button Name='btnVendors' Content='VENDOR PAGES' Padding='10,5' FontSize='11'
                    ToolTip='Official driver pages for your detected hardware (GPU, CPU, motherboard)'/>
          </StackPanel>
          <ListView Name='lvDrivers' Grid.Row='1' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Header='DEVICE' Width='380'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Device}' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='CLASS' Width='120'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Cls}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='VENDOR' Width='180'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Maker}' TextTrimming='CharacterEllipsis' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='VERSION' Width='140'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Version}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='DATE' Width='100'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding DateStr}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='AGE' Width='110'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Age}' Foreground='{Binding AgeColor}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr2' Text='DRIVERS' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <Button Name='btnCheckAll' Content='SELECT ALL' Padding='10,5' FontSize='11' Margin='0,0,8,0'/>
            <Button Name='btnCheckNone' Content='CLEAR' Padding='10,5' FontSize='11'/>
          </StackPanel>
          <Grid Grid.Row='1'>
            <ListView Name='lvUpdates' VirtualizingPanel.IsVirtualizing='True'
                      ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
              <ListView.View>
                <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                  <GridViewColumn Width='40'>
                    <GridViewColumn.CellTemplate>
                      <DataTemplate><CheckBox IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>
                    </GridViewColumn.CellTemplate>
                  </GridViewColumn>
                  <GridViewColumn Header='DRIVER' Width='560'>
                    <GridViewColumn.CellTemplate>
                      <DataTemplate><TextBlock Text='{Binding Title}' TextTrimming='CharacterEllipsis'/></DataTemplate>
                    </GridViewColumn.CellTemplate>
                  </GridViewColumn>
                  <GridViewColumn Header='VENDOR' Width='180'>
                    <GridViewColumn.CellTemplate>
                      <DataTemplate><TextBlock Text='{Binding Maker}' Foreground='#6E695F'/></DataTemplate>
                    </GridViewColumn.CellTemplate>
                  </GridViewColumn>
                  <GridViewColumn Header='DATE' Width='110'>
                    <GridViewColumn.CellTemplate>
                      <DataTemplate><TextBlock Text='{Binding DateStr}'/></DataTemplate>
                    </GridViewColumn.CellTemplate>
                  </GridViewColumn>
                  <GridViewColumn Header='SIZE' Width='100'>
                    <GridViewColumn.CellTemplate>
                      <DataTemplate><TextBlock Text='{Binding Size}'/></DataTemplate>
                    </GridViewColumn.CellTemplate>
                  </GridViewColumn>
                </GridView>
              </ListView.View>
            </ListView>
            <StackPanel Name='pnlNoUpdates' VerticalAlignment='Center' HorizontalAlignment='Center' Visibility='Collapsed'>
              <TextBlock Text='DRIVERS UP TO DATE' FontSize='16' FontWeight='Bold' Foreground='#D9480F' HorizontalAlignment='Center'/>
              <TextBlock Text='Microsoft Update has no newer drivers for this hardware.'
                         FontSize='12' Foreground='#6E695F' Margin='0,6,0,0' HorizontalAlignment='Center'/>
            </StackPanel>
          </Grid>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr3' Text='APPS' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <ListView Name='lvApps' Margin='0,10,0,0' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Width='40'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><CheckBox IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='APP' Width='300'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Name}' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='PACKAGE ID' Width='280'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Id}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='CURRENT' Width='140'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Current}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='AVAILABLE' Width='140'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Available}' Foreground='#2B8A3E'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='SOURCE' Width='100'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Source}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr4' Text='CLEANUP' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <Button Name='btnCleanCalc' Content='RECALCULATE' Padding='10,5' FontSize='11' Margin='0,0,8,0'/>
            <Button Name='btnCleanRun' Content='CLEAN SELECTED' Padding='10,5' FontSize='11' Margin='0,0,12,0'/>
            <TextBlock Text='Only temporary files and caches are removed. No registry cleaning - that is marketing, not maintenance.'
                       FontSize='11' Foreground='#9B958A' VerticalAlignment='Center'/>
          </StackPanel>
          <ListView Name='lvClean' Grid.Row='1' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Width='40'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><CheckBox IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='CATEGORY' Width='260'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Name}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='WHAT EXACTLY' Width='500'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Desc}' Foreground='#6E695F' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='FILES' Width='100'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Count}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='SIZE' Width='110'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding SizeStr}' Foreground='#D9480F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr5' Text='STARTUP' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <Button Name='btnStartToggle' Content='DISABLE' Padding='10,5' FontSize='11' Margin='0,0,8,0'/>
            <Button Name='btnStartOpen' Content='SHOW FILE' Padding='10,5' FontSize='11' Margin='0,0,8,0'/>
            <Button Name='btnStartRefresh' Content='REFRESH' Padding='10,5' FontSize='11' Margin='0,0,12,0'/>
            <TextBlock Text='Disabling is fully reversible - the same mechanism Task Manager uses. Nothing gets deleted.'
                       FontSize='11' Foreground='#9B958A' VerticalAlignment='Center'/>
          </StackPanel>
          <ListView Name='lvStart' Grid.Row='1' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Header='ENTRY' Width='240'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Name}' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='COMMAND' Width='430'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Command}' Foreground='#6E695F' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='SOURCE' Width='210'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Source}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='STATE' Width='110'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding State}' Foreground='{Binding StateColor}' FontWeight='SemiBold'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr6' Text='TOOLBOX' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <Button Name='btnToolRun' Content='RUN' Padding='10,5' FontSize='11' Margin='0,0,12,0'/>
            <TextBlock Text='Every tool shows the exact command it runs - no magic. Output goes to the log below.'
                       FontSize='11' Foreground='#9B958A' VerticalAlignment='Center'/>
          </StackPanel>
          <ListView Name='lvTools' Grid.Row='1' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Header='TOOL' Width='230'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Name}' FontWeight='SemiBold'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='WHAT IT DOES' Width='480'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Desc}' Foreground='#6E695F' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='EXACT COMMAND' Width='330'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Cmd}' Foreground='#D9480F' FontFamily='Consolas' FontSize='11.5' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
      <TabItem>
        <TabItem.Header>
          <TextBlock Name='tabHdr7' Text='STARTER PACK' FontSize='12' FontWeight='SemiBold' Foreground='#201E1A'/>
        </TabItem.Header>
        <Grid Background='#F6F5F1'>
          <Grid.RowDefinitions>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row='0' Orientation='Horizontal' Margin='0,10,0,8'>
            <Button Name='btnPackInstall' Content='INSTALL SELECTED' Padding='10,5' FontSize='11' Margin='0,0,8,0'/>
            <Button Name='btnPackRefresh' Content='REFRESH' Padding='10,5' FontSize='11' Margin='0,0,12,0'/>
            <TextBlock Text='Recommended free apps for a fresh Windows - bulk silent install via winget, no wizards, no toolbars.'
                       FontSize='11' Foreground='#9B958A' VerticalAlignment='Center'/>
          </StackPanel>
          <ListView Name='lvPack' Grid.Row='1' VirtualizingPanel.IsVirtualizing='True'
                    ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListView.View>
              <GridView ColumnHeaderContainerStyle='{StaticResource DarkHeader}'>
                <GridViewColumn Width='40'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><CheckBox IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='APP' Width='200'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Name}' FontWeight='SemiBold'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='CATEGORY' Width='130'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Cat}' Foreground='#6E695F'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='DESCRIPTION' Width='420'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding Desc}' Foreground='#6E695F' TextTrimming='CharacterEllipsis'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
                <GridViewColumn Header='STATE' Width='150'>
                  <GridViewColumn.CellTemplate>
                    <DataTemplate><TextBlock Text='{Binding State}' Foreground='{Binding StateColor}' FontWeight='SemiBold' FontSize='11'/></DataTemplate>
                  </GridViewColumn.CellTemplate>
                </GridViewColumn>
              </GridView>
            </ListView.View>
          </ListView>
        </Grid>
      </TabItem>
    </TabControl>

    <Border Grid.Row='3' Margin='24,12,24,0' Background='#ECEAE3' BorderBrush='#D9D5CB' BorderThickness='1'>
      <TextBox Name='txtLog' Height='96' IsReadOnly='True' BorderThickness='0' Background='Transparent'
               Foreground='#6E695F' FontFamily='Consolas' FontSize='11' VerticalScrollBarVisibility='Auto'
               TextWrapping='Wrap'/>
    </Border>

    <Border Grid.Row='4' Padding='24,10,24,14'>
      <Grid>
        <StackPanel Orientation='Horizontal'>
          <Ellipse Name='dotBusy' Width='8' Height='8' Fill='#2B8A3E' VerticalAlignment='Center' Margin='0,0,8,0'/>
          <TextBlock Name='txtStatus' Text='Ready.' FontSize='12' Foreground='#201E1A' VerticalAlignment='Center'/>
        </StackPanel>
        <TextBlock HorizontalAlignment='Right' FontSize='11' Foreground='#9B958A'
                   Text='SOURCES: MICROSOFT UPDATE (WHQL) + WINGET &#8226; NO ADS &#8226; NO TELEMETRY &#8226; OPEN SOURCE CODE'/>
      </Grid>
    </Border>
  </Grid>
</Window>";
    }
}
