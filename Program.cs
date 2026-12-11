using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GamingNetTools
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--boost")
            {
                bool closeDocker = args.Contains("--docker");
                RunBoostSilent(closeDocker);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        public static bool IsAdmin()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public static string RunBoost(bool closeDocker)
        {
            var log = new List<string>();
            string[] servicesToStop = new string[]
            {
                "DoSvc",
                "BITS",
                "DiagTrack",
                "AdobeARMservice",
                "AsusUpdateCheck",
                "LGHUBUpdaterService",
                "CCleaner7",
                "ExitLagPmService"
            };

            foreach (string svcName in servicesToStop)
            {
                try
                {
                    ServiceController[] all = ServiceController.GetServices();
                    ServiceController svc = all.FirstOrDefault(s => string.Equals(s.ServiceName, svcName, StringComparison.OrdinalIgnoreCase));
                    if (svc != null && svc.Status == ServiceControllerStatus.Running)
                    {
                        svc.Stop();
                        svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5));
                        log.Add("[Stopped Service] " + svcName);
                    }
                }
                catch (Exception ex)
                {
                    log.Add("[Skipped Service] " + svcName + ": " + ex.Message);
                }
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("sc.exe", "config ExitLagPmService start= demand");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process p = Process.Start(psi);
                p.WaitForExit(3000);
                if (p.ExitCode == 0)
                    log.Add("[Set Manual] ExitLagPmService");
            }
            catch { }

            string[] procsToStop = new string[]
            {
                "OneDrive.Sync.Service",
                "OneDrive",
                "CCleaner",
                "CCleaner_service",
                "AsusUpdateCheck",
                "BraveCrashHandler",
                "BraveCrashHandler64"
            };

            foreach (string procName in procsToStop)
            {
                foreach (Process p in Process.GetProcessesByName(procName))
                {
                    try
                    {
                        p.Kill();
                        log.Add("[Closed App] " + procName);
                    }
                    catch { }
                }
            }

            if (closeDocker)
            {
                string[] dockerProcs = new string[] { "Docker Desktop", "com.docker.backend", "com.docker.build" };
                foreach (string dp in dockerProcs)
                {
                    foreach (Process p in Process.GetProcessesByName(dp))
                    {
                        try
                        {
                            p.Kill();
                            log.Add("[Closed App] " + dp);
                        }
                        catch { }
                    }
                }
            }

            if (log.Count == 0)
                log.Add("All target background services/apps are already stopped.");

            return string.Join(Environment.NewLine, log.ToArray());
        }

        private static void RunBoostSilent(bool closeDocker)
        {
            string result = RunBoost(closeDocker);
            string logPath = Path.Combine(Path.GetTempPath(), "gaming_boost_result.txt");
            File.WriteAllText(logPath, result);
        }
    }

    public class MainForm : Form
    {
        // Theme Colors
        private readonly Color BgDark = Color.FromArgb(17, 19, 25);
        private readonly Color SidebarBg = Color.FromArgb(23, 26, 35);
        private readonly Color CardBg = Color.FromArgb(29, 33, 44);
        private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        private readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        private readonly Color AccentPurple = Color.FromArgb(139, 92, 246);
        private readonly Color TextMuted = Color.FromArgb(156, 163, 175);
        private readonly Color ConsoleBg = Color.FromArgb(13, 15, 20);

        private Panel contentPanel;
        private Panel navIndicator;
        private List<Button> navButtons = new List<Button>();
        private Dictionary<string, Panel> pages = new Dictionary<string, Panel>();

        // Boost controls
        private CheckBox chkDocker;
        private TextBox boostLog;
        private Label lblAdminBadge;

        // LoL controls
        private Label lblLolSummary;
        private TextBox lolLog;

        // CS2 controls
        private DataGridView gridCs2;
        private Label lblCs2Status;
        private Button btnCs2Bench;
        private TextBox cs2ConsoleLog;

        // LAN controls
        private DataGridView gridDevices;
        private Label lblDeviceStatus;
        private Button btnScanLan;

        // Ping controls
        private ComboBox cmbPingTarget;
        private Button btnPingTest;
        private TextBox pingLog;

        public MainForm()
        {
            this.Text = "Gaming Net Tools  |  LoL & CS2 Network Suite";
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            this.Size = new Size(940, 620);
            this.MinimumSize = new Size(840, 540);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDark;
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f);

            BuildLayout();
            ShowPage("Boost");
        }

        private void BuildLayout()
        {
            // Sidebar
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 220;
            sidebar.BackColor = SidebarBg;

            Panel brandPanel = new Panel();
            brandPanel.Dock = DockStyle.Top;
            brandPanel.Height = 74;
            brandPanel.Padding = new Padding(16, 14, 12, 8);

            Label lblBrand = new Label();
            lblBrand.Text = "GAMING NET";
            lblBrand.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblBrand.ForeColor = Color.White;
            lblBrand.Dock = DockStyle.Top;
            lblBrand.Height = 26;

            Label lblSub = new Label();
            lblSub.Text = "LoL & CS2 Optimizer";
            lblSub.Font = new Font("Segoe UI", 8.5f);
            lblSub.ForeColor = AccentBlue;
            lblSub.Dock = DockStyle.Top;
            lblSub.Height = 18;

            brandPanel.Controls.Add(lblSub);
            brandPanel.Controls.Add(lblBrand);

            navIndicator = new Panel();
            navIndicator.Size = new Size(4, 44);
            navIndicator.BackColor = AccentBlue;
            sidebar.Controls.Add(navIndicator);

            // Admin badge at bottom of sidebar
            Panel bottomSide = new Panel();
            bottomSide.Dock = DockStyle.Bottom;
            bottomSide.Height = 46;
            bottomSide.Padding = new Padding(14, 8, 14, 8);

            lblAdminBadge = new Label();
            bool isAdmin = Program.IsAdmin();
            lblAdminBadge.Text = isAdmin ? "Status: Administrator" : "Status: Standard User";
            lblAdminBadge.ForeColor = isAdmin ? AccentGreen : TextMuted;
            lblAdminBadge.Font = new Font("Segoe UI", 8.5f);
            lblAdminBadge.Dock = DockStyle.Fill;
            bottomSide.Controls.Add(lblAdminBadge);

            sidebar.Controls.Add(bottomSide);
            sidebar.Controls.Add(brandPanel);

            // Nav items (added in reverse or positioned manually)
            int y = 84;
            AddNavButton(sidebar, "Boost", "Network Boost", y); y += 46;
            AddNavButton(sidebar, "LoL", "League of Legends", y); y += 46;
            AddNavButton(sidebar, "CS2", "Counter-Strike 2", y); y += 46;
            AddNavButton(sidebar, "LAN", "LAN & Modem", y); y += 46;
            AddNavButton(sidebar, "Ping", "Ping Diagnostics", y);

            // Main content area
            contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.BackColor = BgDark;
            contentPanel.Padding = new Padding(20);

            this.Controls.Add(contentPanel);
            this.Controls.Add(sidebar);

            pages["Boost"] = BuildBoostPage();
            pages["LoL"] = BuildLolPage();
            pages["CS2"] = BuildCs2Page();
            pages["LAN"] = BuildLanPage();
            pages["Ping"] = BuildPingPage();

            foreach (Panel p in pages.Values)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                contentPanel.Controls.Add(p);
            }
        }

        private void AddNavButton(Panel sidebar, string key, string text, int top)
        {
            Button btn = new Button();
            btn.Text = "   " + text;
            btn.Tag = key;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(34, 39, 52);
            btn.BackColor = SidebarBg;
            btn.ForeColor = TextMuted;
            btn.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            btn.TextAlign = ContentAlignment.MiddleLeft;
            btn.Location = new Point(0, top);
            btn.Size = new Size(220, 44);
            btn.Cursor = Cursors.Hand;
            btn.Click += delegate
            {
                ShowPage(key);
            };
            navButtons.Add(btn);
            sidebar.Controls.Add(btn);
        }

        private void ShowPage(string key)
        {
            foreach (KeyValuePair<string, Panel> kv in pages)
            {
                kv.Value.Visible = (kv.Key == key);
            }

            foreach (Button btn in navButtons)
            {
                bool active = ((string)btn.Tag == key);
                btn.BackColor = active ? Color.FromArgb(32, 37, 49) : SidebarBg;
                btn.ForeColor = active ? Color.White : TextMuted;
                btn.Font = new Font("Segoe UI", 10f, active ? FontStyle.Bold : FontStyle.Regular);
                if (active)
                {
                    navIndicator.Top = btn.Top;
                    navIndicator.BringToFront();
                }
            }
        }

        private Button MakeButton(string text, Color bg, int width)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(width, 36);
            b.BackColor = bg;
            b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void StyleGrid(DataGridView grid)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(42, 47, 60);
            grid.BackgroundColor = ConsoleBg;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 34;
            grid.RowTemplate.Height = 30;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            grid.ColumnHeadersDefaultCellStyle.BackColor = CardBg;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            grid.DefaultCellStyle.BackColor = ConsoleBg;
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(229, 231, 235);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(40, 58, 92);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private TextBox MakeConsoleBox()
        {
            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = ConsoleBg;
            tb.ForeColor = Color.FromArgb(167, 243, 208);
            tb.Font = new Font("Consolas", 9.5f);
            tb.Dock = DockStyle.Fill;
            return tb;
        }

        private Panel BuildBoostPage()
        {
            Panel p = new Panel();

            Label title = new Label();
            title.Text = "Network Boost & Background Cleanup";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 34;

            Label desc = new Label();
            desc.Text = "Safely stops background updaters & sync services (DoSvc, BITS, DiagTrack, OneDrive, CCleaner, ExitLagPmService) for your session.";
            desc.ForeColor = TextMuted;
            desc.Dock = DockStyle.Top;
            desc.Height = 36;

            Panel card = new Panel();
            card.BackColor = CardBg;
            card.Dock = DockStyle.Top;
            card.Height = 96;
            card.Padding = new Padding(14);

            chkDocker = new CheckBox();
            chkDocker.Text = "Also close Docker Desktop (frees ~700MB RAM & virtual switches)";
            chkDocker.ForeColor = Color.White;
            chkDocker.Location = new Point(14, 12);
            chkDocker.Size = new Size(500, 24);

            Button btnBoost = MakeButton("Boost Network Now", AccentGreen, 210);
            btnBoost.Location = new Point(14, 46);
            btnBoost.Click += BtnBoost_Click;

            card.Controls.Add(chkDocker);
            card.Controls.Add(btnBoost);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = 14;

            boostLog = MakeConsoleBox();

            p.Controls.Add(boostLog);
            p.Controls.Add(spacer);
            p.Controls.Add(card);
            p.Controls.Add(desc);
            p.Controls.Add(title);
            return p;
        }

        private Panel BuildLolPage()
        {
            Panel p = new Panel();

            Label title = new Label();
            title.Text = "League of Legends  |  Match Network Analyzer";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 34;

            Label desc = new Label();
            desc.Text = "Reads Riot's GameLogs (netstats.csv) to measure your real in-game ping, jitter, and UDP packet loss.";
            desc.ForeColor = TextMuted;
            desc.Dock = DockStyle.Top;
            desc.Height = 28;

            Panel card = new Panel();
            card.BackColor = CardBg;
            card.Dock = DockStyle.Top;
            card.Height = 64;

            Button btnCheck = MakeButton("Analyze Latest LoL Match", AccentBlue, 220);
            btnCheck.Location = new Point(14, 14);
            btnCheck.Click += BtnLolLog_Click;

            lblLolSummary = new Label();
            lblLolSummary.Text = "Click to inspect your latest League of Legends match.";
            lblLolSummary.ForeColor = TextMuted;
            lblLolSummary.Location = new Point(250, 22);
            lblLolSummary.Size = new Size(420, 24);

            card.Controls.Add(btnCheck);
            card.Controls.Add(lblLolSummary);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = 14;

            lolLog = MakeConsoleBox();

            p.Controls.Add(lolLog);
            p.Controls.Add(spacer);
            p.Controls.Add(card);
            p.Controls.Add(desc);
            p.Controls.Add(title);
            return p;
        }

        private Panel BuildCs2Page()
        {
            Panel p = new Panel();

            Label title = new Label();
            title.Text = "Counter-Strike 2  |  Server Ping & Console Analyzer";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 34;

            Label desc = new Label();
            desc.Text = "Benchmarks live Valve SDR relay servers for CS2 (Dubai, Frankfurt, Vienna, Warsaw, Stockholm) and checks CS2 console logs.";
            desc.ForeColor = TextMuted;
            desc.Dock = DockStyle.Top;
            desc.Height = 28;

            Panel card = new Panel();
            card.BackColor = CardBg;
            card.Dock = DockStyle.Top;
            card.Height = 64;

            btnCs2Bench = MakeButton("Test CS2 Servers (Live)", AccentPurple, 210);
            btnCs2Bench.Location = new Point(14, 14);
            btnCs2Bench.Click += BtnCs2Bench_Click;

            Button btnCs2Log = MakeButton("Check CS2 console.log", AccentBlue, 195);
            btnCs2Log.Location = new Point(236, 14);
            btnCs2Log.Click += BtnCs2Log_Click;

            lblCs2Status = new Label();
            lblCs2Status.Text = "Ready.";
            lblCs2Status.ForeColor = TextMuted;
            lblCs2Status.Location = new Point(445, 22);
            lblCs2Status.Size = new Size(240, 22);

            card.Controls.Add(btnCs2Bench);
            card.Controls.Add(btnCs2Log);
            card.Controls.Add(lblCs2Status);

            gridCs2 = new DataGridView();
            gridCs2.Dock = DockStyle.Top;
            gridCs2.Height = 240;
            StyleGrid(gridCs2);
            gridCs2.Columns.Add("Region", "CS2 Server Region");
            gridCs2.Columns.Add("IP", "Relay IP");
            gridCs2.Columns.Add("AvgPing", "Avg Ping");
            gridCs2.Columns.Add("Jitter", "Jitter");
            gridCs2.Columns.Add("Loss", "Packet Loss");

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = 12;

            cs2ConsoleLog = MakeConsoleBox();
            cs2ConsoleLog.Text = "Tip: Add '-condebug' to CS2 Launch Options in Steam to log in-game network warnings to console.log.";

            p.Controls.Add(cs2ConsoleLog);
            p.Controls.Add(spacer);
            p.Controls.Add(gridCs2);
            p.Controls.Add(card);
            p.Controls.Add(desc);
            p.Controls.Add(title);
            return p;
        }

        private Panel BuildLanPage()
        {
            Panel p = new Panel();

            Label title = new Label();
            title.Text = "LAN Devices & Modem Control";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 34;

            Panel card = new Panel();
            card.BackColor = CardBg;
            card.Dock = DockStyle.Top;
            card.Height = 64;

            btnScanLan = MakeButton("Scan Modem Devices (192.168.1.x)", AccentBlue, 250);
            btnScanLan.Location = new Point(14, 14);
            btnScanLan.Click += BtnScanLan_Click;

            Button btnOpenModem = MakeButton("Open Modem Panel", Color.FromArgb(75, 85, 99), 210);
            btnOpenModem.Location = new Point(276, 14);
            btnOpenModem.Click += delegate
            {
                string gw = GetDefaultGateway();
                Process.Start("http://" + gw);
            };

            card.Controls.Add(btnScanLan);
            card.Controls.Add(btnOpenModem);

            lblDeviceStatus = new Label();
            lblDeviceStatus.Text = "Scan to see all devices currently connected to your router.";
            lblDeviceStatus.ForeColor = TextMuted;
            lblDeviceStatus.Dock = DockStyle.Top;
            lblDeviceStatus.Height = 28;
            lblDeviceStatus.Padding = new Padding(0, 6, 0, 0);

            gridDevices = new DataGridView();
            gridDevices.Dock = DockStyle.Fill;
            StyleGrid(gridDevices);
            gridDevices.Columns.Add("IP", "IP Address");
            gridDevices.Columns.Add("MAC", "MAC Address");
            gridDevices.Columns.Add("Hostname", "Device Name");

            p.Controls.Add(gridDevices);
            p.Controls.Add(lblDeviceStatus);
            p.Controls.Add(card);
            p.Controls.Add(title);
            return p;
        }

        private Panel BuildPingPage()
        {
            Panel p = new Panel();

            Label title = new Label();
            title.Text = "Ping & Packet Loss Diagnostics";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 34;

            Panel card = new Panel();
            card.BackColor = CardBg;
            card.Dock = DockStyle.Top;
            card.Height = 64;

            cmbPingTarget = new ComboBox();
            cmbPingTarget.Items.AddRange(new object[] { "1.1.1.1", "8.8.8.8", "192.168.1.1" });
            cmbPingTarget.SelectedIndex = 0;
            cmbPingTarget.Location = new Point(14, 18);
            cmbPingTarget.Width = 200;
            cmbPingTarget.BackColor = ConsoleBg;
            cmbPingTarget.ForeColor = Color.White;

            btnPingTest = MakeButton("Run 30-Packet Test", AccentBlue, 190);
            btnPingTest.Location = new Point(228, 14);
            btnPingTest.Click += BtnPingTest_Click;

            card.Controls.Add(cmbPingTarget);
            card.Controls.Add(btnPingTest);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = 14;

            pingLog = MakeConsoleBox();

            p.Controls.Add(pingLog);
            p.Controls.Add(spacer);
            p.Controls.Add(card);
            p.Controls.Add(title);
            return p;
        }

        // --- Handlers ---

        private void BtnBoost_Click(object sender, EventArgs e)
        {
            boostLog.Text = "Running optimization..." + Environment.NewLine;
            if (Program.IsAdmin())
            {
                boostLog.Text = Program.RunBoost(chkDocker.Checked);
                return;
            }

            try
            {
                string tempFile = Path.Combine(Path.GetTempPath(), "gaming_boost_result.txt");
                if (File.Exists(tempFile)) File.Delete(tempFile);

                string args = chkDocker.Checked ? "--boost --docker" : "--boost";
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, args);
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process p = Process.Start(psi);
                p.WaitForExit();

                if (File.Exists(tempFile))
                    boostLog.Text = File.ReadAllText(tempFile);
                else
                    boostLog.Text = "Optimization completed.";
            }
            catch (Exception ex)
            {
                boostLog.Text = "Admin permission was cancelled or failed: " + ex.Message;
            }
        }

        private string GetDefaultGateway()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                    {
                        if (gw.Address != null && gw.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            string ip = gw.Address.ToString();
                            if (ip != "0.0.0.0") return ip;
                        }
                    }
                }
            }
            catch { }
            return "192.168.1.1";
        }

        private void BtnLolLog_Click(object sender, EventArgs e)
        {
            string[] lolCandidates = new string[]
            {
                @"C:\Riot Games\League of Legends\Logs\GameLogs",
                @"D:\Riot Games\League of Legends\Logs\GameLogs"
            };
            string baseDir = lolCandidates.FirstOrDefault(Directory.Exists);
            if (baseDir == null)
            {
                lolLog.Text = "League of Legends GameLogs folder not found in C:\\Riot Games or D:\\Riot Games.";
                return;
            }

            DirectoryInfo[] dirs = new DirectoryInfo(baseDir).GetDirectories();
            if (dirs.Length == 0)
            {
                lolLog.Text = "No game logs found yet.";
                return;
            }

            DirectoryInfo latest = dirs.OrderByDescending(d => d.LastWriteTime).First();
            string csvPath = Path.Combine(latest.FullName, latest.Name + "_netstats.csv");
            if (!File.Exists(csvPath))
            {
                lolLog.Text = "netstats.csv not found in " + latest.Name;
                return;
            }

            string[] lines = File.ReadAllLines(csvPath);
            if (lines.Length < 2)
            {
                lolLog.Text = "Game log is empty.";
                return;
            }

            string[] headers = lines[0].Split(',');
            int idxLost = Array.IndexOf(headers, "network.packets_lost");
            int idxSent = Array.IndexOf(headers, "network.packets_sent");
            int idxRtt = Array.IndexOf(headers, "network.rtt_average");

            long totalLost = 0;
            long totalSent = 0;
            double sumRtt = 0;
            int count = 0;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cols = lines[i].Split(',');
                if (cols.Length <= Math.Max(idxLost, Math.Max(idxSent, idxRtt))) continue;

                long lostVal, sentVal;
                double rttVal;
                if (long.TryParse(cols[idxLost], out lostVal)) totalLost += lostVal;
                if (long.TryParse(cols[idxSent], out sentVal)) totalSent += sentVal;
                if (double.TryParse(cols[idxRtt], NumberStyles.Any, CultureInfo.InvariantCulture, out rttVal))
                {
                    sumRtt += rttVal;
                    count++;
                }
            }

            double avgPing = count > 0 ? Math.Round((sumRtt / count) * 1000.0, 1) : 0;
            double lossPct = totalSent > 0 ? Math.Round((totalLost * 100.0) / totalSent, 2) : 0;

            lblLolSummary.Text = string.Format("Avg Ping: {0} ms  |  Packet Loss: {1}%", avgPing, lossPct);
            lblLolSummary.ForeColor = lossPct > 2.0 ? Color.Salmon : AccentGreen;

            lolLog.Text = string.Format(
                "Latest Match: {0}\r\nAverage Ping: {1} ms\r\nPackets Lost: {2} / {3} ({4}%)\r\nLog File: {5}",
                latest.Name, avgPing, totalLost, totalSent, lossPct, csvPath);
        }

        private async void BtnCs2Bench_Click(object sender, EventArgs e)
        {
            btnCs2Bench.Enabled = false;
            lblCs2Status.Text = "Fetching live Valve SDR relays...";
            gridCs2.Rows.Clear();

            // Fallback relays in case Steam API is unreachable
            var relays = new Dictionary<string, string[]>()
            {
                { "dxb", new string[] { "Dubai (UAE)", "185.25.183.163" } },
                { "fra", new string[] { "Frankfurt (Germany)", "155.133.226.68" } },
                { "vie", new string[] { "Vienna (Austria)", "146.66.155.66" } },
                { "waw", new string[] { "Warsaw (Poland)", "155.133.230.100" } },
                { "sto", new string[] { "Stockholm (Sweden)", "162.254.198.41" } },
                { "ams", new string[] { "Amsterdam (NL)", "155.133.248.36" } },
                { "par", new string[] { "Paris (France)", "185.25.182.18" } }
            };

            await Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    using (WebClient wc = new WebClient())
                    {
                        string json = wc.DownloadString("https://api.steampowered.com/ISteamApps/GetSDRConfig/v1?appid=730");
                        foreach (string code in relays.Keys.ToList())
                        {
                            Match m = Regex.Match(json, "\"" + code + "\"\\s*:\\s*\\{[^\\}]*?\"ipv4\"\\s*:\\s*\"([^\"]+)\"");
                            if (m.Success)
                            {
                                relays[code][1] = m.Groups[1].Value;
                            }
                        }
                    }
                }
                catch { }
            });

            lblCs2Status.Text = "Pinging CS2 regions (10 packets each)...";

            foreach (var kv in relays)
            {
                string regionName = kv.Value[0];
                string ip = kv.Value[1];
                int sent = 10;
                int lost = 0;
                List<long> times = new List<long>();

                for (int i = 0; i < sent; i++)
                {
                    using (Ping p = new Ping())
                    {
                        try
                        {
                            PingReply r = await p.SendPingAsync(ip, 1000);
                            if (r.Status == IPStatus.Success)
                                times.Add(r.RoundtripTime);
                            else
                                lost++;
                        }
                        catch
                        {
                            lost++;
                        }
                    }
                }

                string avgStr = times.Count > 0 ? Math.Round(times.Average(), 1) + " ms" : "Timeout";
                string jitStr = times.Count > 1 ? (times.Max() - times.Min()) + " ms" : "-";
                string lossStr = Math.Round((lost * 100.0) / sent, 0) + "%";
                gridCs2.Rows.Add(regionName, ip, avgStr, jitStr, lossStr);
            }

            lblCs2Status.Text = "Benchmark complete.";
            btnCs2Bench.Enabled = true;
        }

        private void BtnCs2Log_Click(object sender, EventArgs e)
        {
            string steamPath = @"D:\Steam";
            try
            {
                object val = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (val != null) steamPath = val.ToString().Replace('/', '\\');
            }
            catch { }

            string[] candidates = new string[]
            {
                Path.Combine(steamPath, @"steamapps\common\Counter-Strike Global Offensive\game\csgo\console.log"),
                @"D:\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\console.log",
                @"C:\Program Files (x86)\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\console.log"
            };

            string foundLog = candidates.FirstOrDefault(File.Exists);
            if (foundLog == null)
            {
                cs2ConsoleLog.Text = "CS2 console.log not found.\r\n\r\nTo enable network logging in CS2:\r\n1. Open Steam -> Right-click Counter-Strike 2 -> Properties\r\n2. In Launch Options add:  -condebug\r\n3. Play a match, then click this button again to analyze packet loss & SDR warnings.";
                return;
            }

            string[] allLines = File.ReadAllLines(foundLog);
            var netLines = allLines.Where(l =>
                l.IndexOf("NetSteamSockets", StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.IndexOf("packet loss", StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.IndexOf("SDR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.IndexOf("ping", StringComparison.OrdinalIgnoreCase) >= 0).Take(200).ToList();

            if (netLines.Count == 0)
            {
                cs2ConsoleLog.Text = "Found console.log (" + allLines.Length + " lines), no network/packet loss warnings logged.";
            }
            else
            {
                cs2ConsoleLog.Text = "Found " + netLines.Count + " network lines in " + foundLog + ":\r\n\r\n" +
                    string.Join(Environment.NewLine, netLines.Skip(Math.Max(0, netLines.Count - 40)).ToArray());
            }
        }

        private async void BtnScanLan_Click(object sender, EventArgs e)
        {
            string gw = GetDefaultGateway();
            string subnet = gw.Substring(0, gw.LastIndexOf('.') + 1);

            btnScanLan.Enabled = false;
            lblDeviceStatus.Text = "Scanning " + subnet + "1 - " + subnet + "254 ...";
            gridDevices.Rows.Clear();

            await Task.Run(() =>
            {
                List<Task> tasks = new List<Task>();
                for (int i = 1; i <= 254; i++)
                {
                    string ip = subnet + i;
                    tasks.Add(Task.Run(async () =>
                    {
                        using (Ping p = new Ping())
                        {
                            try { await p.SendPingAsync(ip, 300); } catch { }
                        }
                    }));
                }
                Task.WaitAll(tasks.ToArray());
            });

            ProcessStartInfo psi = new ProcessStartInfo("arp", "-a");
            psi.RedirectStandardOutput = true;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            Process proc = Process.Start(psi);
            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            string escapedSubnet = Regex.Escape(subnet);
            Regex rx = new Regex("(" + escapedSubnet + @"\d+)\s+([0-9a-fA-F-]+)\s+dynamic");
            int found = 0;
            foreach (Match m in rx.Matches(output))
            {
                string ip = m.Groups[1].Value;
                string mac = m.Groups[2].Value.ToUpper();
                string host = "";
                try { host = Dns.GetHostEntry(ip).HostName; } catch { }
                gridDevices.Rows.Add(ip, mac, host);
                found++;
            }

            lblDeviceStatus.Text = "Scan complete (" + subnet + "x). Active devices found: " + found;
            btnScanLan.Enabled = true;
        }

        private async void BtnPingTest_Click(object sender, EventArgs e)
        {
            string target = cmbPingTarget.Text.Trim();
            if (string.IsNullOrEmpty(target)) return;

            btnPingTest.Enabled = false;
            pingLog.Text = "Pinging " + target + " (30 packets)..." + Environment.NewLine;

            int sent = 30;
            int lost = 0;
            long min = long.MaxValue;
            long max = 0;
            long sum = 0;
            int ok = 0;

            for (int i = 0; i < sent; i++)
            {
                using (Ping p = new Ping())
                {
                    try
                    {
                        PingReply reply = await p.SendPingAsync(target, 1500);
                        if (reply.Status == IPStatus.Success)
                        {
                            long ms = reply.RoundtripTime;
                            if (ms < min) min = ms;
                            if (ms > max) max = ms;
                            sum += ms;
                            ok++;
                            pingLog.AppendText("Reply from " + target + ": time=" + ms + "ms" + Environment.NewLine);
                        }
                        else
                        {
                            lost++;
                            pingLog.AppendText("Request timed out (" + reply.Status + ")" + Environment.NewLine);
                        }
                    }
                    catch (Exception ex)
                    {
                        lost++;
                        pingLog.AppendText("Error: " + ex.Message + Environment.NewLine);
                    }
                }
                await Task.Delay(200);
            }

            double avg = ok > 0 ? Math.Round((double)sum / ok, 1) : 0;
            double lossPct = Math.Round((lost * 100.0) / sent, 1);
            pingLog.AppendText(string.Format(
                "\r\n--- Summary ---\r\nSent: {0}, Lost: {1} ({2}%)\r\nMin: {3}ms, Max: {4}ms, Avg: {5}ms\r\n",
                sent, lost, lossPct, ok > 0 ? min : 0, max, avg));

            btnPingTest.Enabled = true;
        }
    }
}
