using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MonitorSwitch
{
    internal static class NativeCcd
    {
        public const uint QDC_ALL_PATHS = 0x00000001;
        public const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;

        public const uint DISPLAYCONFIG_PATH_ACTIVE = 0x00000001;
        public const uint DISPLAYCONFIG_PATH_MODE_IDX_INVALID = 0xFFFFFFFF;
        public const int DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE = 1;
        public const int DISPLAYCONFIG_PIXELFORMAT_32BPP = 4;
        public const int DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;

        public const uint SDC_APPLY = 0x00000080;
        public const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
        public const uint SDC_ALLOW_CHANGES = 0x00000400;
        public const uint SDC_SAVE_TO_DATABASE = 0x00000200;

        [StructLayout(LayoutKind.Sequential)]
        public struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINTL { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_RATIONAL { public uint Numerator; public uint Denominator; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public int outputTechnology;
            public int rotation;
            public int scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public int scanLineOrdering;
            [MarshalAs(UnmanagedType.Bool)] public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_SOURCE_MODE
        {
            public uint width;
            public uint height;
            public int pixelFormat;
            public POINTL position;
        }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        public struct DISPLAYCONFIG_MODE_INFO
        {
            [FieldOffset(0)] public int infoType;
            [FieldOffset(4)] public uint id;
            [FieldOffset(8)] public LUID adapterId;
            [FieldOffset(16)] public DISPLAYCONFIG_SOURCE_MODE sourceMode;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public int type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public int outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
        }

        [DllImport("user32.dll")]
        public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        public static extern int QueryDisplayConfig(
            uint flags,
            ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
            ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        public static extern int SetDisplayConfig(
            uint numPathArrayElements,
            [In] DISPLAYCONFIG_PATH_INFO[] pathArray,
            uint numModeInfoArrayElements,
            [In] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            uint flags);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME deviceName);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

        public const int SW_RESTORE = 9;
        public const int SW_MAXIMIZE = 3;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOZORDER = 0x0004;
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
        public string HardwareId;   // Immutable EDID hardware tag (e.g., GSM778B, SAM0E25, ITE9320)
        public string FriendlyHint; // e.g., LG ULTRAGEAR, C34H89x, HDMI-CAPTURE
        public uint Width;
        public uint Height;
        public int NormalX;
        public int NormalY;
    }

    internal class TargetMatch
    {
        public NativeCcd.DISPLAYCONFIG_PATH_INFO Path;
        public bool IsActive;
        public string FriendlyName;
    }

    public static class DisplayController
    {
        // Identified by immutable EDID hardware IDs so Windows DISPLAY1/2/3 renumbering never breaks switching
        public static readonly MonitorSpec Mon1 = new MonitorSpec
        {
            HardwareId = "GSM778B", FriendlyHint = "LG ULTRAGEAR", Width = 2560, Height = 1440, NormalX = 0, NormalY = 0
        };
        public static readonly MonitorSpec Mon2 = new MonitorSpec
        {
            HardwareId = "SAM0E25", FriendlyHint = "C34H89x", Width = 3440, Height = 1440, NormalX = 0, NormalY = 1440
        };
        public static readonly MonitorSpec Mon3 = new MonitorSpec
        {
            HardwareId = "ITE9320", FriendlyHint = "HDMI-CAPTURE", Width = 1920, Height = 1080, NormalX = -1920, NormalY = 1440
        };

        private static Dictionary<string, TargetMatch> QueryAllTargets()
        {
            var result = new Dictionary<string, TargetMatch>(StringComparer.OrdinalIgnoreCase);
            uint np, nm;
            if (NativeCcd.GetDisplayConfigBufferSizes(NativeCcd.QDC_ALL_PATHS, out np, out nm) != 0)
                return result;

            var paths = new NativeCcd.DISPLAYCONFIG_PATH_INFO[np];
            var modes = new NativeCcd.DISPLAYCONFIG_MODE_INFO[nm];
            if (NativeCcd.QueryDisplayConfig(NativeCcd.QDC_ALL_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero) != 0)
                return result;

            var specs = new[] { Mon1, Mon2, Mon3 };
            for (int i = 0; i < np; i++)
            {
                var p = paths[i];
                if (!p.targetInfo.targetAvailable) continue;

                var td = new NativeCcd.DISPLAYCONFIG_TARGET_DEVICE_NAME();
                td.header.type = NativeCcd.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
                td.header.size = (uint)Marshal.SizeOf(td);
                td.header.adapterId = p.targetInfo.adapterId;
                td.header.id = p.targetInfo.id;
                if (NativeCcd.DisplayConfigGetDeviceInfo(ref td) != 0) continue;

                string devPath = td.monitorDevicePath ?? "";
                string friendly = td.monitorFriendlyDeviceName ?? "";
                bool isActive = (p.flags & NativeCcd.DISPLAYCONFIG_PATH_ACTIVE) != 0;

                foreach (var spec in specs)
                {
                    if (devPath.IndexOf(spec.HardwareId, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        TargetMatch existing;
                        if (!result.TryGetValue(spec.HardwareId, out existing) || (!existing.IsActive && isActive))
                        {
                            result[spec.HardwareId] = new TargetMatch
                            {
                                Path = p,
                                IsActive = isActive,
                                FriendlyName = friendly
                            };
                        }
                    }
                }
            }
            return result;
        }

        public static void GetActiveStates(out bool on1, out bool on2, out bool on3)
        {
            var map = QueryAllTargets();
            TargetMatch m;
            on1 = map.TryGetValue(Mon1.HardwareId, out m) && m.IsActive;
            on2 = map.TryGetValue(Mon2.HardwareId, out m) && m.IsActive;
            on3 = map.TryGetValue(Mon3.HardwareId, out m) && m.IsActive;
        }

        private static string ApplyTargets(List<Tuple<MonitorSpec, int, int>> desired)
        {
            var map = QueryAllTargets();
            var newPaths = new List<NativeCcd.DISPLAYCONFIG_PATH_INFO>();
            var newModes = new List<NativeCcd.DISPLAYCONFIG_MODE_INFO>();

            for (int i = 0; i < desired.Count; i++)
            {
                var spec = desired[i].Item1;
                int posX = desired[i].Item2;
                int posY = desired[i].Item3;

                TargetMatch match;
                if (!map.TryGetValue(spec.HardwareId, out match))
                {
                    return L10n.T(
                        spec.FriendlyHint + " 모니터를 찾을 수 없습니다. 전원이나 케이블을 확인해 주세요.",
                        "Cannot find display " + spec.FriendlyHint + ". Please check power or cable.");
                }

                uint srcId = (uint)i;
                uint modeIdx = (uint)newModes.Count;

                var srcMode = new NativeCcd.DISPLAYCONFIG_MODE_INFO();
                srcMode.infoType = NativeCcd.DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE;
                srcMode.id = srcId;
                srcMode.adapterId = match.Path.sourceInfo.adapterId;
                srcMode.sourceMode.width = spec.Width;
                srcMode.sourceMode.height = spec.Height;
                srcMode.sourceMode.pixelFormat = NativeCcd.DISPLAYCONFIG_PIXELFORMAT_32BPP;
                srcMode.sourceMode.position.x = posX;
                srcMode.sourceMode.position.y = posY;
                newModes.Add(srcMode);

                var path = match.Path;
                path.flags = NativeCcd.DISPLAYCONFIG_PATH_ACTIVE;
                path.sourceInfo.id = srcId;
                path.sourceInfo.modeInfoIdx = modeIdx;
                path.targetInfo.modeInfoIdx = NativeCcd.DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
                newPaths.Add(path);
            }

            uint sdcFlags = NativeCcd.SDC_APPLY | NativeCcd.SDC_USE_SUPPLIED_DISPLAY_CONFIG | NativeCcd.SDC_ALLOW_CHANGES | NativeCcd.SDC_SAVE_TO_DATABASE;
            int hr = NativeCcd.SetDisplayConfig((uint)newPaths.Count, newPaths.ToArray(), (uint)newModes.Count, newModes.ToArray(), sdcFlags);
            if (hr != 0)
            {
                return L10n.T("디스플레이 전환 실패 (오류 코드: " + hr + ")", "Display switch failed (error code: " + hr + ")");
            }
            return null;
        }

        public static string SwitchToNormalMode()
        {
            string err = ApplyTargets(new List<Tuple<MonitorSpec, int, int>>
            {
                Tuple.Create(Mon1, Mon1.NormalX, Mon1.NormalY),
                Tuple.Create(Mon2, Mon2.NormalX, Mon2.NormalY)
            });
            if (err == null)
            {
                Thread.Sleep(550);
                RescueStrayWindowsToPrimary(false);
            }
            return err;
        }

        public static int RescueStrayWindowsToPrimary(bool gatherAll)
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int moved = 0;

            NativeCcd.EnumWindows((hwnd, lParam) =>
            {
                bool visible = NativeCcd.IsWindowVisible(hwnd);
                bool iconic = NativeCcd.IsIconic(hwnd);
                if (!visible && !iconic) return true;

                var sb = new StringBuilder(256);
                NativeCcd.GetWindowText(hwnd, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (string.IsNullOrEmpty(title) || title == "Program Manager" || title == "Windows Input Experience") return true;

                NativeCcd.RECT r;
                if (!NativeCcd.GetWindowRect(hwnd, out r)) return true;
                int w = r.Right - r.Left;
                int h = r.Bottom - r.Top;
                if (!iconic && (w < 100 || h < 60)) return true;

                // Determine if window is off-screen or on Display 3 (left of X=0 beyond shadow border)
                int cx = (r.Left + r.Right) / 2;
                int cy = (r.Top + r.Bottom) / 2;
                bool onAnyScreen = false;
                foreach (var sc in Screen.AllScreens)
                {
                    if (sc.Bounds.Contains(cx, cy)) { onAnyScreen = true; break; }
                }

                bool isStray = (!onAnyScreen) || (r.Right < 40) || (cx < -20);
                if (gatherAll || isStray || iconic)
                {
                    // On automatic Normal switch, only restore/pull stray windows (not intentionally minimized ones unless off-screen)
                    if (!gatherAll && !isStray) return true;

                    NativeCcd.ShowWindow(hwnd, NativeCcd.SW_RESTORE);
                    int nw = Math.Min(Math.Max(w, 900), wa.Width - 80);
                    int nh = Math.Min(Math.Max(h, 600), wa.Height - 80);
                    int nx = wa.Left + 40 + (moved % 6) * 28;
                    int ny = wa.Top + 40 + (moved % 6) * 28;
                    NativeCcd.SetWindowPos(hwnd, IntPtr.Zero, nx, ny, nw, nh, NativeCcd.SWP_NOZORDER | NativeCcd.SWP_SHOWWINDOW);
                    moved++;
                }
                return true;
            }, IntPtr.Zero);

            return moved;
        }

        public static string SwitchToMovieMode()
        {
            string err = ApplyTargets(new List<Tuple<MonitorSpec, int, int>>
            {
                Tuple.Create(Mon3, 0, 0)
            });
            if (err == null)
            {
                // Give Windows a moment to settle monitor bounds, then restore & move Chrome movie window to Display 3
                Thread.Sleep(550);
                MoveChromeToPrimary();
            }
            return err;
        }

        public static string SwitchToAllMode()
        {
            return ApplyTargets(new List<Tuple<MonitorSpec, int, int>>
            {
                Tuple.Create(Mon1, Mon1.NormalX, Mon1.NormalY),
                Tuple.Create(Mon2, Mon2.NormalX, Mon2.NormalY),
                Tuple.Create(Mon3, Mon3.NormalX, Mon3.NormalY)
            });
        }

        private static readonly string[] MediaKeywords = new[]
        {
            "youtube", "netflix", "disney", "coupang", "wavve", "tving", "watcha",
            "plex", "prime video", "apple tv", "twitch", "chzzk", "soop", "afreeca",
            "movie", "영화", "드라마", "재생", "플레이어"
        };

        public static void MoveChromeToPrimary()
        {
            var chromePids = new HashSet<uint>();
            try
            {
                foreach (var proc in Process.GetProcessesByName("chrome"))
                {
                    chromePids.Add((uint)proc.Id);
                }
            }
            catch { return; }

            if (chromePids.Count == 0) return;

            var candidates = new List<Tuple<IntPtr, string, int>>(); // hwnd, title, score
            NativeCcd.EnumWindows((hwnd, lParam) =>
            {
                if (!NativeCcd.IsWindowVisible(hwnd) && !NativeCcd.IsIconic(hwnd)) return true;

                uint pid;
                NativeCcd.GetWindowThreadProcessId(hwnd, out pid);
                if (!chromePids.Contains(pid)) return true;

                var sb = new StringBuilder(256);
                NativeCcd.GetWindowText(hwnd, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (string.IsNullOrEmpty(title)) return true;

                int score = 1;
                string lower = title.ToLowerInvariant();
                foreach (var kw in MediaKeywords)
                {
                    if (lower.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        score = 10;
                        break;
                    }
                }
                candidates.Add(Tuple.Create(hwnd, title, score));
                return true;
            }, IntPtr.Zero);

            if (candidates.Count == 0) return;

            candidates.Sort((a, b) => b.Item3.CompareTo(a.Item3));
            var wa = Screen.PrimaryScreen.WorkingArea;

            // Move the best-matching Chrome window (or all video-matched ones) onto Display 3 and bring to front
            IntPtr target = candidates[0].Item1;
            NativeCcd.ShowWindow(target, NativeCcd.SW_RESTORE);
            NativeCcd.SetWindowPos(target, IntPtr.Zero, wa.Left, wa.Top, wa.Width, wa.Height, NativeCcd.SWP_NOZORDER | NativeCcd.SWP_SHOWWINDOW);
            NativeCcd.ShowWindow(target, NativeCcd.SW_MAXIMIZE);
            NativeCcd.SetForegroundWindow(target);
        }
    }

    public class MainForm : Form
    {
        private Panel _diagram;
        private Button _btnNormal, _btnMovie, _btnAll, _btnGather, _btnHide, _btnLang;
        private Label _lblStatus;
        private NotifyIcon _tray;
        private ToolStripMenuItem _miOpen, _miNormal, _miMovie, _miAll, _miGather, _miLang, _miExit;
        private System.Windows.Forms.Timer _pollTimer;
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

            _pollTimer = new System.Windows.Forms.Timer { Interval = 1500 };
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
            _btnAll = MakeBtn("", 18, 290, 132, 32, Color.FromArgb(60, 66, 82));
            _btnGather = MakeBtn("", 156, 290, 132, 32, Color.FromArgb(120, 88, 165));
            _btnHide = MakeBtn("", 294, 290, 132, 32, Color.FromArgb(60, 66, 82));

            _btnNormal.Click += (s, e) => ApplyMode("normal");
            _btnMovie.Click += (s, e) => ApplyMode("movie");
            _btnAll.Click += (s, e) => ApplyMode("all");
            _btnGather.Click += (s, e) => GatherWindows();
            _btnHide.Click += (s, e) => Hide();

            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(18, 334),
                Size = new Size(408, 28),
                ForeColor = Color.FromArgb(175, 190, 215),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Controls.AddRange(new Control[] { _btnLang, _diagram, _btnNormal, _btnMovie, _btnAll, _btnGather, _btnHide, _lblStatus });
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
            _miGather = new ToolStripMenuItem("", null, (s, e) => GatherWindows());
            _miLang = new ToolStripMenuItem("", null, (s, e) => ToggleLanguage());
            _miExit = new ToolStripMenuItem("", null, (s, e) => { _reallyExit = true; _tray.Visible = false; Application.Exit(); });

            menu.Items.Add(_miOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miNormal);
            menu.Items.Add(_miMovie);
            menu.Items.Add(_miAll);
            menu.Items.Add(_miGather);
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
            _btnMovie.Text = L10n.T("영화 모드  (3번만 ON + 크롬 이동)", "Movie Mode  (3 Only + Move Chrome)");
            _btnAll.Text = L10n.T("3대 모두 켜기", "All 3 Displays");
            _btnGather.Text = L10n.T("창 1번으로 모으기", "Gather to #1");
            _btnHide.Text = L10n.T("트레이로 숨기기", "Hide to Tray");

            _miOpen.Text = L10n.T("창 열기", "Open Window");
            _miNormal.Text = L10n.T("평소 모드 (1 + 2번)", "Normal Mode (1 + 2)");
            _miMovie.Text = L10n.T("영화 모드 (3번만 + 크롬)", "Movie Mode (3 Only + Chrome)");
            _miAll.Text = L10n.T("3대 모두 켜기 (1+2+3)", "All Displays (1+2+3)");
            _miGather.Text = L10n.T("모든 창 1번으로 모으기", "Gather All Windows to #1");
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

            DrawMonitorBox(g, new Rectangle(175, 16, 120, 56), "1", "LG 2560", _on1, Color.FromArgb(52, 130, 210));
            DrawMonitorBox(g, new Rectangle(175, 78, 165, 56), "2", "C34H89x", _on2, Color.FromArgb(52, 130, 210));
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
            DisplayController.GetActiveStates(out _on1, out _on2, out _on3);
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

        private void GatherWindows()
        {
            int count = DisplayController.RescueStrayWindowsToPrimary(true);
            _lblStatus.Text = L10n.T(
                string.Format("{0}개 창을 1번 주 모니터로 모았습니다.", count),
                string.Format("Gathered {0} window(s) to Primary Display #1.", count));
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
            NativeCcd.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
