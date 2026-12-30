using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MonitorSwitch
{
    internal static class NativeDisplay
    {
        public const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x1;
        public const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x4;

        public const int DM_POSITION = 0x00000020;
        public const int DM_BITSPERPEL = 0x00040000;
        public const int DM_PELSWIDTH = 0x00080000;
        public const int DM_PELSHEIGHT = 0x00100000;
        public const int DM_DISPLAYFREQUENCY = 0x00400000;

        public const int CDS_UPDATEREGISTRY = 0x00000001;
        public const int CDS_SET_PRIMARY = 0x00000010;
        public const int CDS_NORESET = 0x10000000;

        public const int DISP_CHANGE_SUCCESSFUL = 0;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int ChangeDisplaySettingsEx(string lpszDeviceName, IntPtr lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);
    }

    public static class L10n
    {
        public static bool IsKorean { get; private set; }

        private static string ConfigPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lang.cfg"); }
        }

        public static void Init()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string saved = File.ReadAllText(ConfigPath).Trim().ToLowerInvariant();
                    if (saved == "ko") { IsKorean = true; return; }
                    if (saved == "en") { IsKorean = false; return; }
                }
            }
            catch { }

            IsKorean = string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "ko", StringComparison.OrdinalIgnoreCase);
        }

        public static void SetLanguage(bool korean)
        {
            IsKorean = korean;
            try { File.WriteAllText(ConfigPath, korean ? "ko" : "en"); } catch { }
        }

        public static string T(string ko, string en) { return IsKorean ? ko : en; }
    }

    public class MonitorSpec
    {
        public string DeviceName;
        public int Width;
        public int Height;
        public int Freq;
        public int NormalX;
        public int NormalY;
    }

    public static class DisplayController
    {
        public static readonly MonitorSpec Mon1 = new MonitorSpec
        {
            DeviceName = @"\\.\DISPLAY1", Width = 2560, Height = 1440, Freq = 59, NormalX = 0, NormalY = 0
        };
        public static readonly MonitorSpec Mon2 = new MonitorSpec
        {
            DeviceName = @"\\.\DISPLAY2", Width = 3440, Height = 1440, Freq = 60, NormalX = 0, NormalY = 1440
        };
        public static readonly MonitorSpec Mon3 = new MonitorSpec
        {
            DeviceName = @"\\.\DISPLAY3", Width = 1920, Height = 1080, Freq = 60, NormalX = -1920, NormalY = 1440
        };

        public static bool IsAttached(string deviceName)
        {
            for (uint i = 0; i < 16; i++)
            {
                var dd = new NativeDisplay.DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(dd);
                if (!NativeDisplay.EnumDisplayDevices(null, i, ref dd, 0)) break;
                if (string.Equals(dd.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return (dd.StateFlags & NativeDisplay.DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0;
                }
            }
            return false;
        }

        private static int StageAttach(MonitorSpec m, int x, int y, bool primary)
        {
            var dm = new NativeDisplay.DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(dm);
            dm.dmFields = NativeDisplay.DM_POSITION | NativeDisplay.DM_PELSWIDTH | NativeDisplay.DM_PELSHEIGHT | NativeDisplay.DM_BITSPERPEL | NativeDisplay.DM_DISPLAYFREQUENCY;
            dm.dmPositionX = x;
            dm.dmPositionY = y;
            dm.dmPelsWidth = m.Width;
            dm.dmPelsHeight = m.Height;
            dm.dmBitsPerPel = 32;
            dm.dmDisplayFrequency = m.Freq;

            int flags = NativeDisplay.CDS_UPDATEREGISTRY | NativeDisplay.CDS_NORESET;
            if (primary) flags |= NativeDisplay.CDS_SET_PRIMARY;
            return NativeDisplay.ChangeDisplaySettingsEx(m.DeviceName, ref dm, IntPtr.Zero, flags, IntPtr.Zero);
        }

        private static int StageDetach(MonitorSpec m)
        {
            var dm = new NativeDisplay.DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(dm);
            dm.dmFields = NativeDisplay.DM_POSITION | NativeDisplay.DM_PELSWIDTH | NativeDisplay.DM_PELSHEIGHT;
            dm.dmPositionX = 0;
            dm.dmPositionY = 0;
            dm.dmPelsWidth = 0;
            dm.dmPelsHeight = 0;
            return NativeDisplay.ChangeDisplaySettingsEx(m.DeviceName, ref dm, IntPtr.Zero, NativeDisplay.CDS_UPDATEREGISTRY | NativeDisplay.CDS_NORESET, IntPtr.Zero);
        }

        private static int Commit()
        {
            return NativeDisplay.ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
        }

        public static string SwitchToMovieMode()
        {
            if (!IsAttached(Mon3.DeviceName))
            {
                StageAttach(Mon3, Mon3.NormalX, Mon3.NormalY, false);
                int r1 = Commit();
                if (r1 != NativeDisplay.DISP_CHANGE_SUCCESSFUL || !IsAttached(Mon3.DeviceName))
                {
                    return L10n.T(
                        "3번 모니터를 켤 수 없습니다. 전원이나 케이블 연결을 확인해 주세요. (1·2번 유지됨)",
                        "Cannot enable Display 3. Please check its power or cable. (Displays 1 & 2 kept active)");
                }
            }

            StageAttach(Mon3, 0, 0, true);
            StageDetach(Mon1);
            StageDetach(Mon2);
            int r2 = Commit();
            if (r2 != NativeDisplay.DISP_CHANGE_SUCCESSFUL)
            {
                return L10n.T("영화 모드 전환 실패 (코드: " + r2 + ")", "Failed to switch to Movie Mode (code: " + r2 + ")");
            }
            return null;
        }

        public static string SwitchToNormalMode()
        {
            if (!IsAttached(Mon1.DeviceName) || !IsAttached(Mon2.DeviceName))
            {
                int offsetX = IsAttached(Mon3.DeviceName) ? 1920 : 0;
                StageAttach(Mon1, offsetX, 0, false);
                StageAttach(Mon2, offsetX, 1440, false);
                int r1 = Commit();
                if (r1 != NativeDisplay.DISP_CHANGE_SUCCESSFUL || !IsAttached(Mon1.DeviceName))
                {
                    return L10n.T(
                        "1·2번 모니터를 켤 수 없습니다. 전원이나 케이블 연결을 확인해 주세요. (현재 화면 유지됨)",
                        "Cannot enable Displays 1 & 2. Please check power or cables. (Current display kept active)");
                }
            }

            StageAttach(Mon1, Mon1.NormalX, Mon1.NormalY, true);
            StageAttach(Mon2, Mon2.NormalX, Mon2.NormalY, false);
            StageDetach(Mon3);
            int r2 = Commit();
            if (r2 != NativeDisplay.DISP_CHANGE_SUCCESSFUL)
            {
                return L10n.T("평소 모드 전환 실패 (코드: " + r2 + ")", "Failed to switch to Normal Mode (code: " + r2 + ")");
            }
            return null;
        }

        public static string SwitchToAllMode()
        {
            StageAttach(Mon1, Mon1.NormalX, Mon1.NormalY, true);
            StageAttach(Mon2, Mon2.NormalX, Mon2.NormalY, false);
            StageAttach(Mon3, Mon3.NormalX, Mon3.NormalY, false);
            int r = Commit();
            if (r != NativeDisplay.DISP_CHANGE_SUCCESSFUL)
            {
                return L10n.T("전체 모드 전환 실패 (코드: " + r + ")", "Failed to switch to All Displays Mode (code: " + r + ")");
            }
            return null;
        }
    }

    public class MainForm : Form
    {
        private Panel _diagram;
        private Button _btnNormal, _btnMovie, _btnAll, _btnHide, _btnLang;
        private Label _lblStatus;
        private NotifyIcon _tray;
        private ToolStripMenuItem _miOpen, _miNormal, _miMovie, _miAll, _miLang, _miExit;
        private Timer _pollTimer;
        private bool _reallyExit = false;

        private bool _on1, _on2, _on3;

        public MainForm()
        {
            L10n.Init();
            Size = new Size(460, 412);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.FromArgb(235, 238, 245);
            Font = new Font("Malgun Gothic", 9.5f);

            BuildUI();
            BuildTray();
            ApplyLanguageText();
            RefreshState();

            _pollTimer = new Timer { Interval = 1500 };
            _pollTimer.Tick += (s, e) => RefreshState();
            _pollTimer.Start();

            FormClosing += (s, e) =>
            {
                if (!_reallyExit && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                    _tray.ShowBalloonTip(
                        1500,
                        L10n.T("모니터 전환", "MonitorSwitch"),
                        L10n.T("트레이(시계 옆)에서 언제든 다시 열 수 있습니다.", "Running in the system tray. Double-click to reopen."),
                        ToolTipIcon.Info);
                }
            };
        }

        private void BuildUI()
        {
            _diagram = new Panel
            {
                Location = new Point(18, 16),
                Size = new Size(408, 150),
                BackColor = Color.FromArgb(30, 33, 42)
            };
            _diagram.Paint += (s, e) => DrawDiagram(e.Graphics);

            _btnLang = MakeBtn("EN", 358, 24, 60, 24, Color.FromArgb(52, 58, 74));
            _btnLang.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnLang.Click += (s, e) => ToggleLanguage();

            _btnNormal = MakeBtn("", 18, 180, 408, 46, Color.FromArgb(46, 118, 186));
            _btnMovie = MakeBtn("", 18, 234, 408, 46, Color.FromArgb(42, 145, 96));
            _btnAll = MakeBtn("", 18, 290, 200, 32, Color.FromArgb(60, 66, 82));
            _btnHide = MakeBtn("", 226, 290, 200, 32, Color.FromArgb(60, 66, 82));

            _btnNormal.Click += (s, e) => ApplyMode("normal");
            _btnMovie.Click += (s, e) => ApplyMode("movie");
            _btnAll.Click += (s, e) => ApplyMode("all");
            _btnHide.Click += (s, e) => Hide();

            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(18, 334),
                Size = new Size(408, 28),
                ForeColor = Color.FromArgb(175, 190, 215),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Controls.AddRange(new Control[] { _btnLang, _diagram, _btnNormal, _btnMovie, _btnAll, _btnHide, _lblStatus });
            _btnLang.BringToFront();
        }

        private Button MakeBtn(string text, int x, int y, int w, int h, Color bg)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", h > 40 ? 10.5f : 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void BuildTray()
        {
            var menu = new ContextMenuStrip();
            _miOpen = new ToolStripMenuItem("", null, (s, e) => ShowAndFocus());
            _miNormal = new ToolStripMenuItem("", null, (s, e) => ApplyMode("normal"));
            _miMovie = new ToolStripMenuItem("", null, (s, e) => ApplyMode("movie"));
            _miAll = new ToolStripMenuItem("", null, (s, e) => ApplyMode("all"));
            _miLang = new ToolStripMenuItem("", null, (s, e) => ToggleLanguage());
            _miExit = new ToolStripMenuItem("", null, (s, e) => { _reallyExit = true; _tray.Visible = false; Application.Exit(); });

            menu.Items.Add(_miOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miNormal);
            menu.Items.Add(_miMovie);
            menu.Items.Add(_miAll);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miLang);
            menu.Items.Add(_miExit);

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                ContextMenuStrip = menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => ShowAndFocus();
        }

        private void ToggleLanguage()
        {
            L10n.SetLanguage(!L10n.IsKorean);
            ApplyLanguageText();
            RefreshState();
        }

        private void ApplyLanguageText()
        {
            Text = L10n.T("모니터 전환 (평소 1+2 / 영화 3)", "MonitorSwitch (Normal 1+2 / Movie 3)");
            _btnLang.Text = L10n.IsKorean ? "EN" : "한국어";

            _btnNormal.Text = L10n.T("평소 모드  (1번 + 2번 ON, 3번 OFF)", "Normal Mode  (1 + 2 ON, 3 OFF)");
            _btnMovie.Text = L10n.T("영화 모드  (3번만 ON, 1·2번 OFF)", "Movie Mode  (3 Only ON, 1 & 2 OFF)");
            _btnAll.Text = L10n.T("3대 모두 켜기 (1+2+3)", "All Displays (1+2+3)");
            _btnHide.Text = L10n.T("트레이로 숨기기", "Hide to Tray");

            _miOpen.Text = L10n.T("창 열기", "Open Window");
            _miNormal.Text = L10n.T("평소 모드 (1 + 2번)", "Normal Mode (1 + 2)");
            _miMovie.Text = L10n.T("영화 모드 (3번만)", "Movie Mode (3 Only)");
            _miAll.Text = L10n.T("3대 모두 켜기 (1+2+3)", "All Displays (1+2+3)");
            _miLang.Text = L10n.T("Language: English", "언어: 한국어");
            _miExit.Text = L10n.T("종료", "Exit");

            _tray.Text = L10n.T("모니터 전환 (평소 1+2 / 영화 3)", "MonitorSwitch (Normal 1+2 / Movie 3)");
            _diagram.Invalidate();
        }

        private void ShowAndFocus()
        {
            Show();
            WindowState = FormWindowState.Normal;
            CenterOnPrimary();
            Activate();
        }

        private void CenterOnPrimary()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
        }

        private void DrawDiagram(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Color.FromArgb(52, 58, 74)))
                g.DrawRectangle(pen, 0, 0, _diagram.Width - 1, _diagram.Height - 1);

            DrawMonitorBox(g, new Rectangle(175, 16, 120, 56), "1", "2560x1440", _on1, Color.FromArgb(52, 130, 210));
            DrawMonitorBox(g, new Rectangle(175, 78, 165, 56), "2", "3440x1440", _on2, Color.FromArgb(52, 130, 210));
            DrawMonitorBox(g, new Rectangle(68, 78, 100, 56), "3", L10n.T("영화용", "Movie"), _on3, Color.FromArgb(46, 168, 108));
        }

        private void DrawMonitorBox(Graphics g, Rectangle r, string num, string sub, bool isOn, Color onColor)
        {
            Color fill = isOn ? onColor : Color.FromArgb(42, 45, 54);
            Color border = isOn ? Color.White : Color.FromArgb(75, 80, 92);
            Color textCol = isOn ? Color.White : Color.FromArgb(120, 125, 135);

            using (var b = new SolidBrush(fill)) g.FillRectangle(b, r);
            using (var p = new Pen(border, isOn ? 2f : 1f)) g.DrawRectangle(p, r);

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var fNum = new Font("Malgun Gothic", 12f, FontStyle.Bold))
            using (var fSub = new Font("Malgun Gothic", 8f))
            using (var bTxt = new SolidBrush(textCol))
            {
                g.DrawString(num, fNum, bTxt, new Rectangle(r.X, r.Y + 4, r.Width, 26), sf);
                g.DrawString(isOn ? sub + " (ON)" : "OFF", fSub, bTxt, new Rectangle(r.X, r.Y + 30, r.Width, 20), sf);
            }
        }

        private void RefreshState()
        {
            _on1 = DisplayController.IsAttached(DisplayController.Mon1.DeviceName);
            _on2 = DisplayController.IsAttached(DisplayController.Mon2.DeviceName);
            _on3 = DisplayController.IsAttached(DisplayController.Mon3.DeviceName);
            _diagram.Invalidate();

            if (_on1 && _on2 && !_on3)
                _lblStatus.Text = L10n.T("현재 상태: 평소 모드 (1번 + 2번 ON, 3번 OFF)", "Current: Normal Mode (1 + 2 ON, 3 OFF)");
            else if (!_on1 && !_on2 && _on3)
                _lblStatus.Text = L10n.T("현재 상태: 영화 모드 (3번만 ON, 1·2번 OFF)", "Current: Movie Mode (3 Only ON, 1 & 2 OFF)");
            else if (_on1 && _on2 && _on3)
                _lblStatus.Text = L10n.T("현재 상태: 전체 켜짐 (1 + 2 + 3번 ON)", "Current: All Displays (1 + 2 + 3 ON)");
            else
                _lblStatus.Text = string.Format(
                    L10n.T("현재 상태: 1({0}) 2({1}) 3({2})", "Current: 1({0}) 2({1}) 3({2})"),
                    _on1 ? "ON" : "OFF", _on2 ? "ON" : "OFF", _on3 ? "ON" : "OFF");
        }

        private void ApplyMode(string mode)
        {
            string err = null;
            if (mode == "normal") err = DisplayController.SwitchToNormalMode();
            else if (mode == "movie") err = DisplayController.SwitchToMovieMode();
            else if (mode == "all") err = DisplayController.SwitchToAllMode();

            RefreshState();
            if (Visible) CenterOnPrimary();

            if (!string.IsNullOrEmpty(err))
            {
                _lblStatus.Text = err;
                MessageBox.Show(err, L10n.T("모니터 전환", "MonitorSwitch"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
