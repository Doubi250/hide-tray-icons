using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HideTrayIcons
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct INPUT
    {
        [FieldOffset(0)]
        public uint type;
        [FieldOffset(8)]
        public MOUSEINPUT mi;
    }

    [ComImport, Guid("618736e0-3c3d-11cf-810c-00aa00389b71"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IAccessible
    {
        [DispId(-5000)] object accParent { get; }
        [DispId(-5001)] int accChildCount { get; }
        [DispId(-5002)] object get_accChild(object varChild);
        [DispId(-5003)] string get_accName(object varChild);
    }

    internal class TrayEntry
    {
        public IntPtr Hwnd;
        public uint UID;
        public string ProcName;
        public string ExePath;
        public string Tooltip;
        public uint Pid;
        public bool InMain;
        public bool InOver;
        public byte FsMain;
        public byte FsOver;

        public bool HiddenMain
        {
            get { return !InMain || (FsMain & 0x08) != 0; }
        }

        public bool HiddenOver
        {
            get { return !InOver || (FsOver & 0x08) != 0; }
        }

        public bool BothHidden
        {
            get { return HiddenMain && HiddenOver; }
        }
    }

    internal static class NativeMethods
    {
        public const uint DESKTOP_READOBJECTS = 0x0001;
        public const uint DESKTOP_CREATEWINDOW = 0x0002;
        public const uint DESKTOP_ENUMERATE = 0x0040;
        public const int UOI_NAME = 2;

        public const uint PROCESS_VM_OPERATION = 0x0008;
        public const uint PROCESS_VM_READ = 0x0010;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_RESERVE = 0x2000;
        public const uint MEM_RELEASE = 0x8000;
        public const uint PAGE_READWRITE = 0x04;

        public const uint TB_GETBUTTON = 0x0417;
        public const uint TB_BUTTONCOUNT = 0x0418;
        public const byte TBSTATE_HIDDEN = 0x08;

        public const uint NIM_MODIFY = 0x00000001;
        public const uint NIF_STATE = 0x00000008;
        public const uint NIS_HIDDEN = 0x00000001;

        public const int WH_MOUSE_LL = 14;
        public const uint WM_QUIT = 0x0012;
        public const uint WM_LBUTTONDOWN = 0x0201;
        public const uint WM_LBUTTONUP = 0x0202;
        public const uint WM_MBUTTONDOWN = 0x0207;
        public const uint WM_MBUTTONUP = 0x0208;
        public const uint BM_CLICK = 0x00F5;
        public const int VK_CONTROL = 0x11;

        public const int WM_APP_TOGGLE_REVEAL = 0x8001;
        public const int WM_APP_OPEN_SETTINGS = 0x8002;
        public const int WM_APP_EXIT_DAEMON = 0x8003;
        public const int WM_APP_PRE_REVEAL = 0x8004;
        public const int WM_APP_REVEAL_DONE = 0x8005;
        public const uint WM_APP_REHOOK = 0x8010;

        public const uint PM_NOREMOVE = 0x0000;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const uint INPUT_MOUSE = 0;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint OBJID_CLIENT = 0xFFFFFFFC;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern IntPtr GetThreadDesktop(uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetUserObjectInformation(IntPtr hObj, int nIndex, StringBuilder pvInfo, uint nLength, out uint lpnLengthNeeded);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr OpenDesktop(string lpszDesktop, uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetThreadDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetDlgCtrlID(IntPtr hwndCtl);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        public static extern bool PeekMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

        [DllImport("user32.dll")]
        public static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        public static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out UIntPtr lpNumberOfBytesRead);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

        [DllImport("oleacc.dll")]
        public static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint dwId, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppvObject);
    }

    internal class HostMessageWindow : NativeWindow
    {
        private readonly Action _onPreReveal;
        private readonly Action _onToggleReveal;
        private readonly Action<IntPtr, IntPtr> _onRevealDone;
        private readonly Action _onOpenSettings;
        private readonly Action _onExitDaemon;

        public HostMessageWindow(
            Action onPreReveal,
            Action onToggleReveal,
            Action<IntPtr, IntPtr> onRevealDone,
            Action onOpenSettings,
            Action onExitDaemon)
        {
            _onPreReveal = onPreReveal;
            _onToggleReveal = onToggleReveal;
            _onRevealDone = onRevealDone;
            _onOpenSettings = onOpenSettings;
            _onExitDaemon = onExitDaemon;

            CreateParams cp = new CreateParams();
            cp.Caption = "HideTrayIcons_HostWindow";
            cp.Parent = new IntPtr(-3); // HWND_MESSAGE
            CreateHandle(cp);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_APP_PRE_REVEAL)
            {
                if (_onPreReveal != null) _onPreReveal();
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_TOGGLE_REVEAL)
            {
                if (_onToggleReveal != null) _onToggleReveal();
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_REVEAL_DONE)
            {
                if (_onRevealDone != null) _onRevealDone(m.WParam, m.LParam);
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_OPEN_SETTINGS)
            {
                if (_onOpenSettings != null) _onOpenSettings();
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_EXIT_DAEMON)
            {
                if (_onExitDaemon != null) _onExitDaemon();
                return;
            }
            base.WndProc(ref m);
        }
    }

    internal class TargetGroup
    {
        public string DisplayKey;
        public string RuleToToggle;
        public string MatchedRule;
        public string ExePath;
        public string Tooltip;
        public List<TrayEntry> Entries = new List<TrayEntry>();
        public bool IsConfigured;
    }

    internal class SettingsForm : Form
    {
        private readonly float _scale;
        private readonly ListView _listView;
        private readonly ImageList _imageList;
        private readonly CheckBox _chkAutostart;
        private readonly Label _lblHint;
        private readonly Label _lblFooterNote;
        private readonly Button _btnRefresh;
        private readonly Button _btnReveal;
        private readonly Button _btnExit;
        private readonly Button _btnClose;
        private bool _populating = false;

        public SettingsForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }
            if (_scale < 1f) _scale = 1f;

            AutoScaleMode = AutoScaleMode.None;
            Text = "托盘图标隐藏设置";
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = true;
            ShowInTaskbar = true;
            Size = new Size(S(640), S(480));
            MinimumSize = new Size(S(540), S(380));
            StartPosition = FormStartPosition.Manual;

            try
            {
                Icon selfIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (selfIcon != null) Icon = selfIcon;
            }
            catch
            {
            }

            _lblHint = new Label();
            _lblHint.Text = "勾选要隐藏的托盘图标（即时生效）。中键“^”临时显示，Ctrl+中键“^”打开设置。";
            _lblHint.Location = new Point(S(14), S(12));
            _lblHint.Size = new Size(S(600), S(24));
            _lblHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_lblHint);

            _imageList = new ImageList();
            _imageList.ColorDepth = ColorDepth.Depth32Bit;
            _imageList.ImageSize = new Size(S(16), S(16));

            _listView = new ListView();
            _listView.View = View.Details;
            _listView.CheckBoxes = true;
            _listView.FullRowSelect = true;
            _listView.GridLines = true;
            _listView.HideSelection = false;
            _listView.SmallImageList = _imageList;
            _listView.Location = new Point(S(14), S(42));
            _listView.Size = new Size(S(596), S(320));
            _listView.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _listView.Columns.Add("应用 / 进程", S(200));
            _listView.Columns.Add("托盘提示", S(265));
            _listView.Columns.Add("状态", S(115));
            _listView.ItemChecked += OnListViewItemChecked;
            Controls.Add(_listView);

            _lblFooterNote = new Label();
            _lblFooterNote.Text = "注：已自动排除 explorer 系统托盘（音量/网络/电池）；可直接编辑同目录 targets.txt 添加通配符规则。";
            _lblFooterNote.ForeColor = SystemColors.GrayText;
            _lblFooterNote.Location = new Point(S(14), S(368));
            _lblFooterNote.Size = new Size(S(596), S(20));
            _lblFooterNote.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_lblFooterNote);

            _chkAutostart = new CheckBox();
            _chkAutostart.Text = "开机自动启动";
            _chkAutostart.AutoSize = true;
            _chkAutostart.Location = new Point(S(14), S(399));
            _chkAutostart.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _chkAutostart.Checked = Program.IsAutostartEnabled();
            _chkAutostart.CheckedChanged += OnAutostartCheckedChanged;
            Controls.Add(_chkAutostart);

            int btnY = S(394);
            int btnH = S(30);

            _btnRefresh = new Button();
            _btnRefresh.Text = "刷新";
            _btnRefresh.Size = new Size(S(74), btnH);
            _btnRefresh.Location = new Point(S(248), btnY);
            _btnRefresh.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnRefresh.Click += delegate { RefreshList(); };
            Controls.Add(_btnRefresh);

            _btnReveal = new Button();
            _btnReveal.Text = "临时显示全部";
            _btnReveal.Size = new Size(S(106), btnH);
            _btnReveal.Location = new Point(S(328), btnY);
            _btnReveal.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnReveal.Click += delegate { Program.TriggerRevealFromUI(); };
            Controls.Add(_btnReveal);

            _btnExit = new Button();
            _btnExit.Text = "退出程序";
            _btnExit.Size = new Size(S(86), btnH);
            _btnExit.Location = new Point(S(440), btnY);
            _btnExit.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnExit.Click += OnExitClicked;
            Controls.Add(_btnExit);

            _btnClose = new Button();
            _btnClose.Text = "关闭";
            _btnClose.Size = new Size(S(78), btnH);
            _btnClose.Location = new Point(S(532), btnY);
            _btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnClose.Click += delegate { Close(); };
            Controls.Add(_btnClose);

            CancelButton = _btnClose;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                Math.Max(wa.Left, wa.Right - Width - S(16)),
                Math.Max(wa.Top, wa.Bottom - Height - S(16)));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RefreshList();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        public void BringToFrontSafe()
        {
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            Show();
            TopMost = true;
            Activate();
            TopMost = false;
        }

        public void RefreshList()
        {
            _populating = true;
            _listView.BeginUpdate();
            try
            {
                _listView.Items.Clear();
                for (int i = 0; i < _imageList.Images.Count; i++)
                {
                    _imageList.Images[i].Dispose();
                }
                _imageList.Images.Clear();

                _chkAutostart.Checked = Program.IsAutostartEnabled();

                List<string> rules = Program.GetCurrentRulesCopy();
                List<TrayEntry> liveEntries = Program.CollectTrayEntriesPublic(true);

                Dictionary<string, TargetGroup> groups = new Dictionary<string, TargetGroup>(StringComparer.OrdinalIgnoreCase);
                List<string> order = new List<string>();

                for (int i = 0; i < liveEntries.Count; i++)
                {
                    TrayEntry e = liveEntries[i];
                    if (string.IsNullOrEmpty(e.ProcName)) continue;
                    if (e.ProcName.Equals("explorer", StringComparison.OrdinalIgnoreCase)) continue;

                    TargetGroup g;
                    if (!groups.TryGetValue(e.ProcName, out g))
                    {
                        g = new TargetGroup();
                        g.DisplayKey = e.ProcName;
                        g.RuleToToggle = e.ProcName;
                        g.ExePath = e.ExePath;
                        g.Tooltip = e.Tooltip;
                        groups[e.ProcName] = g;
                        order.Add(e.ProcName);
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(g.ExePath) && !string.IsNullOrEmpty(e.ExePath)) g.ExePath = e.ExePath;
                        if (string.IsNullOrEmpty(g.Tooltip) && !string.IsNullOrEmpty(e.Tooltip)) g.Tooltip = e.Tooltip;
                    }
                    g.Entries.Add(e);
                }

                // Match live groups against rules
                HashSet<string> matchedRules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < order.Count; i++)
                {
                    TargetGroup g = groups[order[i]];
                    string rule = Program.FindFirstMatchingRule(g.DisplayKey, rules);
                    if (!string.IsNullOrEmpty(rule))
                    {
                        g.IsConfigured = true;
                        g.MatchedRule = rule;
                        g.RuleToToggle = rule;
                        matchedRules.Add(rule);
                    }
                }

                // Append configured rules that currently have no tray icon
                for (int i = 0; i < rules.Count; i++)
                {
                    string rule = rules[i];
                    if (matchedRules.Contains(rule)) continue;
                    TargetGroup g = new TargetGroup();
                    g.DisplayKey = rule;
                    g.RuleToToggle = rule;
                    g.MatchedRule = rule;
                    g.IsConfigured = true;
                    g.Tooltip = "未在当前托盘中（已启用自动隐藏）";
                    order.Add("rule:" + rule);
                    groups["rule:" + rule] = g;
                }

                for (int i = 0; i < order.Count; i++)
                {
                    TargetGroup g = groups[order[i]];
                    int imgIdx = AddIconForGroup(g);

                    string col1 = g.DisplayKey;
                    if (!string.IsNullOrEmpty(g.MatchedRule) &&
                        !g.MatchedRule.Equals(g.DisplayKey, StringComparison.OrdinalIgnoreCase))
                    {
                        col1 = string.Format("{0} ({1})", g.DisplayKey, g.MatchedRule);
                    }

                    string col2 = string.IsNullOrEmpty(g.Tooltip) ? "-" : g.Tooltip;
                    string col3 = ComputeGroupStatusText(g);

                    ListViewItem item = new ListViewItem(col1, imgIdx);
                    item.SubItems.Add(col2);
                    item.SubItems.Add(col3);
                    item.Checked = g.IsConfigured;
                    item.Tag = g;
                    _listView.Items.Add(item);
                }
            }
            finally
            {
                _listView.EndUpdate();
                _populating = false;
            }
        }

        private int AddIconForGroup(TargetGroup g)
        {
            Icon ic = null;
            try
            {
                if (!string.IsNullOrEmpty(g.ExePath) && File.Exists(g.ExePath))
                {
                    ic = Icon.ExtractAssociatedIcon(g.ExePath);
                }
            }
            catch
            {
                ic = null;
            }

            if (ic != null)
            {
                try
                {
                    _imageList.Images.Add(ic);
                    return _imageList.Images.Count - 1;
                }
                finally
                {
                    ic.Dispose();
                }
            }

            _imageList.Images.Add(SystemIcons.Application);
            return _imageList.Images.Count - 1;
        }

        private static string ComputeGroupStatusText(TargetGroup g)
        {
            if (g.Entries.Count == 0)
            {
                return g.IsConfigured ? "已配置（未在托盘）" : "已移除配置";
            }

            bool allHidden = true;
            for (int i = 0; i < g.Entries.Count; i++)
            {
                if (!g.Entries[i].BothHidden)
                {
                    allHidden = false;
                    break;
                }
            }

            if (allHidden) return "已隐藏";
            return g.IsConfigured ? "临时显示中" : "可见";
        }

        private void OnListViewItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_populating) return;
            TargetGroup g = e.Item.Tag as TargetGroup;
            if (g == null) return;

            bool wantHide = e.Item.Checked;
            g.IsConfigured = wantHide;

            if (wantHide)
            {
                string ruleToAdd = !string.IsNullOrEmpty(g.RuleToToggle) ? g.RuleToToggle : g.DisplayKey;
                Program.AddRule(ruleToAdd);
                g.MatchedRule = ruleToAdd;
                for (int i = 0; i < g.Entries.Count; i++)
                {
                    int err;
                    if (Program.SetTrayHiddenPublic(g.Entries[i], true, out err))
                    {
                        g.Entries[i].FsMain |= NativeMethods.TBSTATE_HIDDEN;
                        g.Entries[i].FsOver |= NativeMethods.TBSTATE_HIDDEN;
                    }
                }
            }
            else
            {
                Program.RemoveMatchingRules(g.DisplayKey, g.RuleToToggle);
                for (int i = 0; i < g.Entries.Count; i++)
                {
                    int err;
                    if (Program.SetTrayHiddenPublic(g.Entries[i], false, out err))
                    {
                        g.Entries[i].FsMain = (byte)(g.Entries[i].FsMain & ~NativeMethods.TBSTATE_HIDDEN);
                        g.Entries[i].FsOver = (byte)(g.Entries[i].FsOver & ~NativeMethods.TBSTATE_HIDDEN);
                    }
                }
            }

            e.Item.SubItems[2].Text = ComputeGroupStatusText(g);
        }

        private void OnAutostartCheckedChanged(object sender, EventArgs e)
        {
            if (_populating) return;
            bool ok = Program.SetAutostartEnabled(_chkAutostart.Checked);
            if (!ok)
            {
                _populating = true;
                _chkAutostart.Checked = Program.IsAutostartEnabled();
                _populating = false;
                MessageBox.Show(this, "更新开机自启注册表失败。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnExitClicked(object sender, EventArgs e)
        {
            DialogResult dr = MessageBox.Show(
                this,
                "确定停止自动隐藏并恢复当前被隐藏的图标吗？",
                "退出托盘隐藏工具",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                Program.ExitDaemonAndRestoreFromUI();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_imageList != null) _imageList.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        private const string MutexName = "Local\\HideTrayIcons_SingleInstance_Mutex";
        private const string StopEventName = "Local\\HideTrayIcons_StopEvent";
        private const string RevealEventName = "Local\\HideTrayIcons_ToggleRevealEvent";
        private const string OpenSettingsEventName = "Local\\HideTrayIcons_OpenSettingsEvent";
        private const string RunRegSubKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
        private const string RunRegValueName = "HideTrayIcons";
        private const long MaxLogBytes = 256 * 1024;
        private const int RevealWatchIntervalMs = 250;
        private const uint OverflowCloseDelayMs = 1000;
        private const uint NeverOpenedTimeoutMs = 15000;
        private const uint MaxRevealDurationMs = 120000;

        private static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string TargetsPath = Path.Combine(BaseDir, "targets.txt");
        private static readonly string LogPath = Path.Combine(BaseDir, "hide-tray.log");
        private static readonly object LogLock = new object();
        private static readonly object ConfigLock = new object();

        private static DateTime _lastTargetsWriteUtc = DateTime.MinValue;
        private static List<string> _cachedPatterns = new List<string>();

        private static NativeMethods.LowLevelMouseProc _mouseProc;
        private static IntPtr _mouseHook = IntPtr.Zero;
        private static volatile IntPtr _hChevron = IntPtr.Zero;
        private static bool _suppressNextMButtonUp = false;
        private static volatile bool _pendingRevealOnUp = false;
        private static volatile uint _hookThreadId = 0;
        private static volatile int _lastHookAliveTick = 0;
        private static int _hookInstallErr = 0;

        private static ApplicationContext _appContext;
        private static HostMessageWindow _hostWindow;
        private static SettingsForm _settingsForm;
        private static System.Windows.Forms.Timer _scanTimer;
        private static System.Windows.Forms.Timer _revealWatchTimer;
        private static System.Windows.Forms.Timer _preRevealFallbackTimer;

        private static bool _tempRevealActive = false;
        private static bool _overflowWasVisible = false;
        private static int _overflowClosedTick = 0;
        private static int _revealStartedTick = 0;
        private static int _lastToggleTick = 0;
        private static int _revealBusy = 0;
        private static int _preRestoreBusy = 0;
        private static POINT _prevCursor;
        private static bool _hasPrevCursor = false;

        [STAThread]
        private static int Main(string[] args)
        {
            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string mode = "doubleclick";
            string restorePattern = null;
            int intervalSec = 5;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                if (a.Equals("--once", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "once";
                }
                else if (a.Equals("--status", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "status";
                }
                else if (a.Equals("--stop", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "stop";
                }
                else if (a.Equals("--reveal", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "reveal";
                }
                else if (a.Equals("--settings", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "settings";
                }
                else if (a.Equals("--version", StringComparison.OrdinalIgnoreCase) ||
                         a.Equals("-v", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "version";
                }
                else if (a.Equals("--autostart", StringComparison.OrdinalIgnoreCase) ||
                         a.Equals("--daemon", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "autostart";
                }
                else if (a.Equals("--restore", StringComparison.OrdinalIgnoreCase))
                {
                    mode = "restore";
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        restorePattern = args[++i].Trim();
                    }
                }
                else if (a.Equals("--interval", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    int parsed;
                    if (int.TryParse(args[++i], out parsed) && parsed >= 1 && parsed <= 3600)
                    {
                        intervalSec = parsed;
                    }
                }
            }

            if (mode == "version")
            {
                Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                Console.WriteLine(string.Format("HideTrayIcons {0}.{1}.{2}", v.Major, v.Minor, v.Build));
                return 0;
            }
            if (mode == "stop")
            {
                return SignalNamedEvent(StopEventName, "Stop signal sent.");
            }
            if (mode == "reveal")
            {
                return SignalNamedEvent(RevealEventName, "Reveal toggle signal sent.");
            }
            if (mode == "settings")
            {
                return SignalNamedEvent(OpenSettingsEventName, "Open settings signal sent.");
            }
            if (mode == "once")
            {
                List<string> lines = RunOnDefaultDesktop(delegate { return HideOnce(true); });
                WriteLines(lines);
                return 0;
            }
            if (mode == "status")
            {
                List<string> lines = RunOnDefaultDesktop(delegate { return GetStatusLines(); });
                WriteLines(lines);
                return 0;
            }
            if (mode == "restore")
            {
                int unused;
                List<string> lines = RunOnDefaultDesktop(delegate { return RestoreIconsInternal(restorePattern, out unused); });
                WriteLines(lines);
                return 0;
            }

            bool isAutostart = (mode == "autostart");
            return RunDaemon(intervalSec, isAutostart);
        }

        private static void EnableDpiAwareness()
        {
            try
            {
                if (NativeMethods.SetProcessDpiAwarenessContext((IntPtr)(-4)))
                {
                    return;
                }
            }
            catch
            {
            }
            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch
            {
            }
        }

        private static void WriteLines(List<string> lines)
        {
            if (lines == null) return;
            for (int i = 0; i < lines.Count; i++)
            {
                Console.WriteLine(lines[i]);
            }
        }

        private static int SignalNamedEvent(string eventName, string okMsg)
        {
            try
            {
                EventWaitHandle ev = new EventWaitHandle(false, EventResetMode.ManualReset, eventName);
                try
                {
                    ev.Set();
                }
                finally
                {
                    ev.Close();
                }
                Console.WriteLine(okMsg);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Signal failed (" + eventName + "): " + ex.Message);
                return 1;
            }
        }

        private static int RunDaemon(int intervalSec, bool isAutostart)
        {
            bool createdNew;
            Mutex mutex = new Mutex(true, MutexName, out createdNew);
            if (!createdNew)
            {
                mutex.Close();
                if (!isAutostart)
                {
                    SignalNamedEvent(OpenSettingsEventName, "Already running; opening settings.");
                }
                return 0;
            }

            bool firstRunNoTargets = false;
            if (!File.Exists(TargetsPath))
            {
                firstRunNoTargets = true;
                SaveRulesToFile(new List<string>());
            }

            bool openSettingsOnStart = (!isAutostart && firstRunNoTargets);

            try
            {
                return RunOnDefaultDesktop(delegate { return RunDaemonLoop(intervalSec, openSettingsOnStart); });
            }
            catch (Exception ex)
            {
                WriteLog("Daemon fatal error: " + ex.Message);
                return 1;
            }
            finally
            {
                try
                {
                    mutex.ReleaseMutex();
                }
                catch
                {
                }
                mutex.Close();
            }
        }

        private static int RunDaemonLoop(int intervalSec, bool openSettingsOnStart)
        {
            EventWaitHandle stopEvent = null;
            EventWaitHandle revealEvent = null;
            EventWaitHandle settingsEvent = null;
            ManualResetEvent watcherQuit = null;
            ManualResetEvent hookReadyEvent = null;
            Thread watcherThread = null;
            Thread hookThread = null;
            bool powerSubscribed = false;

            try
            {
                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, StopEventName);
                stopEvent.Reset();
                revealEvent = new EventWaitHandle(false, EventResetMode.ManualReset, RevealEventName);
                revealEvent.Reset();
                settingsEvent = new EventWaitHandle(false, EventResetMode.ManualReset, OpenSettingsEventName);
                settingsEvent.Reset();
                watcherQuit = new ManualResetEvent(false);
                hookReadyEvent = new ManualResetEvent(false);

                _appContext = new ApplicationContext();
                _hostWindow = new HostMessageWindow(
                    HandlePreReveal,
                    HandleToggleReveal,
                    HandleRevealDone,
                    HandleOpenSettings,
                    HandleExitDaemon);

                ReloadTargetsIfNeeded(false);
                RefreshChevronHandle();
                WriteLog(string.Format("Daemon started (interval={0}s, targets={1})", intervalSec, FormatPatterns(_cachedPatterns)));

                _mouseProc = LowLevelMouseCallback;
                _lastHookAliveTick = Environment.TickCount;
                _hookInstallErr = 0;
                _hookThreadId = 0;

                hookThread = new Thread(delegate() { RunMouseHookThread(hookReadyEvent); });
                hookThread.IsBackground = true;
                hookThread.Start();
                hookReadyEvent.WaitOne(3000);

                if (_mouseHook == IntPtr.Zero)
                {
                    WriteLog("Mouse hook failed: err=" + _hookInstallErr);
                }
                else
                {
                    string rectStr = "(not found)";
                    RECT rc;
                    if (_hChevron != IntPtr.Zero && NativeMethods.GetWindowRect(_hChevron, out rc))
                    {
                        rectStr = string.Format("({0},{1})-({2},{3})", rc.Left, rc.Top, rc.Right, rc.Bottom);
                    }
                    WriteLog(string.Format("Mouse hook installed (chevron=0x{0:X}, rect={1}, hookTid={2})", _hChevron.ToInt64(), rectStr, _hookThreadId));
                }

                try
                {
                    HideOnce(false);
                }
                catch (Exception ex)
                {
                    WriteLog("Initial scan error: " + ex.Message);
                }

                _scanTimer = new System.Windows.Forms.Timer();
                _scanTimer.Interval = intervalSec * 1000;
                _scanTimer.Tick += delegate { OnScanTimer(); };
                _scanTimer.Start();

                _revealWatchTimer = new System.Windows.Forms.Timer();
                _revealWatchTimer.Interval = RevealWatchIntervalMs;
                _revealWatchTimer.Tick += delegate { OnRevealWatchTimer(); };

                _preRevealFallbackTimer = new System.Windows.Forms.Timer();
                _preRevealFallbackTimer.Interval = 300;
                _preRevealFallbackTimer.Tick += delegate { OnPreRevealFallbackTimer(); };

                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                powerSubscribed = true;

                IntPtr hostHwnd = _hostWindow.Handle;
                watcherThread = new Thread(delegate()
                {
                    WaitHandle[] handles = new WaitHandle[] { watcherQuit, stopEvent, revealEvent, settingsEvent };
                    while (true)
                    {
                        int idx = WaitHandle.WaitAny(handles);
                        if (idx == 0)
                        {
                            break;
                        }
                        if (idx == 1)
                        {
                            NativeMethods.PostMessage(hostHwnd, NativeMethods.WM_APP_EXIT_DAEMON, IntPtr.Zero, IntPtr.Zero);
                            break;
                        }
                        if (idx == 2)
                        {
                            revealEvent.Reset();
                            NativeMethods.PostMessage(hostHwnd, NativeMethods.WM_APP_TOGGLE_REVEAL, IntPtr.Zero, IntPtr.Zero);
                        }
                        if (idx == 3)
                        {
                            settingsEvent.Reset();
                            NativeMethods.PostMessage(hostHwnd, NativeMethods.WM_APP_OPEN_SETTINGS, IntPtr.Zero, IntPtr.Zero);
                        }
                    }
                });
                watcherThread.IsBackground = true;
                watcherThread.Start();

                if (openSettingsOnStart)
                {
                    NativeMethods.PostMessage(hostHwnd, NativeMethods.WM_APP_OPEN_SETTINGS, IntPtr.Zero, IntPtr.Zero);
                }

                Application.Run(_appContext);
                WriteLog("Daemon exiting.");
                return 0;
            }
            finally
            {
                if (powerSubscribed)
                {
                    SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                }
                if (_preRevealFallbackTimer != null)
                {
                    _preRevealFallbackTimer.Stop();
                    _preRevealFallbackTimer.Dispose();
                    _preRevealFallbackTimer = null;
                }
                if (_revealWatchTimer != null)
                {
                    _revealWatchTimer.Stop();
                    _revealWatchTimer.Dispose();
                    _revealWatchTimer = null;
                }
                if (_scanTimer != null)
                {
                    _scanTimer.Stop();
                    _scanTimer.Dispose();
                    _scanTimer = null;
                }
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.Close();
                    _settingsForm.Dispose();
                    _settingsForm = null;
                }
                if (_hookThreadId != 0)
                {
                    NativeMethods.PostThreadMessage(_hookThreadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                    if (hookThread != null && hookThread.IsAlive)
                    {
                        hookThread.Join(1500);
                    }
                    _hookThreadId = 0;
                }
                if (_mouseHook != IntPtr.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_mouseHook);
                    _mouseHook = IntPtr.Zero;
                }
                if (watcherQuit != null)
                {
                    watcherQuit.Set();
                    if (watcherThread != null && watcherThread.IsAlive)
                    {
                        watcherThread.Join(1000);
                    }
                    watcherQuit.Close();
                }
                if (_hostWindow != null)
                {
                    _hostWindow.DestroyHandle();
                    _hostWindow = null;
                }
                if (hookReadyEvent != null) hookReadyEvent.Close();
                if (stopEvent != null) stopEvent.Close();
                if (revealEvent != null) revealEvent.Close();
                if (settingsEvent != null) settingsEvent.Close();
            }
        }

        private static void RunMouseHookThread(ManualResetEvent readyEvent)
        {
            IntPtr hDesk = IntPtr.Zero;
            try
            {
                string deskName = GetCurrentDesktopName();
                if (!deskName.Equals("Default", StringComparison.OrdinalIgnoreCase))
                {
                    hDesk = NativeMethods.OpenDesktop(
                        "Default",
                        0,
                        false,
                        NativeMethods.DESKTOP_READOBJECTS | NativeMethods.DESKTOP_ENUMERATE | NativeMethods.DESKTOP_CREATEWINDOW);
                    if (hDesk != IntPtr.Zero)
                    {
                        NativeMethods.SetThreadDesktop(hDesk);
                    }
                }

                _hookThreadId = NativeMethods.GetCurrentThreadId();
                MSG dummy;
                NativeMethods.PeekMessage(out dummy, IntPtr.Zero, 0, 0, NativeMethods.PM_NOREMOVE);

                _mouseHook = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_MOUSE_LL,
                    _mouseProc,
                    NativeMethods.GetModuleHandle(null),
                    0);
                if (_mouseHook == IntPtr.Zero)
                {
                    _hookInstallErr = Marshal.GetLastWin32Error();
                }
                _lastHookAliveTick = Environment.TickCount;
                readyEvent.Set();

                MSG msg;
                while (NativeMethods.GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
                {
                    if (msg.hwnd == IntPtr.Zero && msg.message == NativeMethods.WM_APP_REHOOK)
                    {
                        if (_mouseHook != IntPtr.Zero)
                        {
                            NativeMethods.UnhookWindowsHookEx(_mouseHook);
                            _mouseHook = IntPtr.Zero;
                        }
                        _mouseHook = NativeMethods.SetWindowsHookEx(
                            NativeMethods.WH_MOUSE_LL,
                            _mouseProc,
                            NativeMethods.GetModuleHandle(null),
                            0);
                        if (_mouseHook == IntPtr.Zero)
                        {
                            _hookInstallErr = Marshal.GetLastWin32Error();
                        }
                        _lastHookAliveTick = Environment.TickCount;
                    }
                    else
                    {
                        NativeMethods.TranslateMessage(ref msg);
                        NativeMethods.DispatchMessage(ref msg);
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (_mouseHook != IntPtr.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_mouseHook);
                    _mouseHook = IntPtr.Zero;
                }
                if (hDesk != IntPtr.Zero)
                {
                    NativeMethods.CloseDesktop(hDesk);
                }
            }
        }

        private static IntPtr LowLevelMouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            _lastHookAliveTick = Environment.TickCount;

            if (nCode >= 0)
            {
                uint msg = (uint)wParam.ToInt64();
                if (msg == NativeMethods.WM_MBUTTONDOWN)
                {
                    IntPtr hChev = _hChevron;
                    HostMessageWindow host = _hostWindow;
                    if (hChev != IntPtr.Zero && host != null && NativeMethods.IsWindow(hChev))
                    {
                        int x = Marshal.ReadInt32(lParam, 0);
                        int y = Marshal.ReadInt32(lParam, 4);
                        RECT rc;
                        if (NativeMethods.GetWindowRect(hChev, out rc) &&
                            x >= rc.Left && x < rc.Right && y >= rc.Top && y < rc.Bottom)
                        {
                            bool ctrlDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) != 0;
                            _suppressNextMButtonUp = true;
                            if (ctrlDown)
                            {
                                _pendingRevealOnUp = false;
                                NativeMethods.PostMessage(host.Handle, NativeMethods.WM_APP_OPEN_SETTINGS, IntPtr.Zero, IntPtr.Zero);
                            }
                            else
                            {
                                _pendingRevealOnUp = true;
                                NativeMethods.PostMessage(host.Handle, NativeMethods.WM_APP_PRE_REVEAL, IntPtr.Zero, IntPtr.Zero);
                            }
                            return (IntPtr)1;
                        }
                    }
                }
                else if (msg == NativeMethods.WM_MBUTTONUP)
                {
                    if (_suppressNextMButtonUp)
                    {
                        _suppressNextMButtonUp = false;
                        if (_pendingRevealOnUp)
                        {
                            _pendingRevealOnUp = false;
                            HostMessageWindow host = _hostWindow;
                            if (host != null)
                            {
                                NativeMethods.PostMessage(host.Handle, NativeMethods.WM_APP_TOGGLE_REVEAL, IntPtr.Zero, IntPtr.Zero);
                            }
                        }
                        return (IntPtr)1;
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private static void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                WriteLog("Power resume: refreshing chevron and mouse hook.");
                try
                {
                    RunOnDefaultDesktop(delegate
                    {
                        RefreshChevronHandle();
                        return true;
                    });
                }
                catch
                {
                }
                uint tid = _hookThreadId;
                if (tid != 0)
                {
                    NativeMethods.PostThreadMessage(tid, NativeMethods.WM_APP_REHOOK, IntPtr.Zero, IntPtr.Zero);
                }
            }
        }

        private static void OnScanTimer()
        {
            if (_hChevron == IntPtr.Zero || !NativeMethods.IsWindow(_hChevron))
            {
                RefreshChevronHandle();
            }

            POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                if (_hasPrevCursor && (pt.X != _prevCursor.X || pt.Y != _prevCursor.Y))
                {
                    int alive = _lastHookAliveTick;
                    if (alive != 0 && unchecked((uint)(Environment.TickCount - alive)) > 10000)
                    {
                        uint tid = _hookThreadId;
                        if (tid != 0)
                        {
                            WriteLog("Mouse hook watchdog triggered rehook.");
                            NativeMethods.PostThreadMessage(tid, NativeMethods.WM_APP_REHOOK, IntPtr.Zero, IntPtr.Zero);
                        }
                    }
                }
                _prevCursor = pt;
                _hasPrevCursor = true;
            }

            if (!_tempRevealActive && _revealBusy == 0)
            {
                try
                {
                    HideOnce(false);
                }
                catch (Exception ex)
                {
                    WriteLog("Daemon scan error: " + ex.Message);
                }
            }
        }

        private static void OnRevealWatchTimer()
        {
            if (!_tempRevealActive)
            {
                if (_revealWatchTimer != null) _revealWatchTimer.Stop();
                return;
            }
            if (_revealBusy != 0)
            {
                return;
            }

            int now = Environment.TickCount;
            bool visible = IsOverflowVisible();

            if (visible)
            {
                _overflowWasVisible = true;
                _overflowClosedTick = 0;
            }
            else if (_overflowWasVisible)
            {
                if (_overflowClosedTick == 0)
                {
                    _overflowClosedTick = now;
                }
                else if (unchecked((uint)(now - _overflowClosedTick)) >= OverflowCloseDelayMs)
                {
                    EndTempReveal("overflow closed");
                    return;
                }
            }
            else if (unchecked((uint)(now - _revealStartedTick)) >= NeverOpenedTimeoutMs)
            {
                EndTempReveal("timeout (overflow not visible)");
                return;
            }

            if (unchecked((uint)(now - _revealStartedTick)) >= MaxRevealDurationMs)
            {
                EndTempReveal("timeout (max duration)");
            }
        }

        private static void EndTempReveal(string reason)
        {
            _tempRevealActive = false;
            _overflowWasVisible = false;
            _overflowClosedTick = 0;
            if (_revealWatchTimer != null) _revealWatchTimer.Stop();
            try
            {
                HideOnce(false);
            }
            catch (Exception ex)
            {
                WriteLog("EndTempReveal hide error: " + ex.Message);
            }
            WriteLog("Temp reveal OFF (" + reason + ")");
        }

        private static void HandlePreReveal()
        {
            if (!_tempRevealActive && !IsOverflowVisible() && _revealBusy == 0)
            {
                if (Interlocked.CompareExchange(ref _preRestoreBusy, 1, 0) == 0)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            RunOnDefaultDesktop(delegate
                            {
                                int unused;
                                RestoreIconsInternal(null, out unused);
                                return true;
                            });
                        }
                        catch (Exception ex)
                        {
                            WriteLog("Pre-reveal restore error: " + ex.Message);
                        }
                        finally
                        {
                            Interlocked.Exchange(ref _preRestoreBusy, 0);
                        }
                    });
                }
            }

            if (_preRevealFallbackTimer != null)
            {
                _preRevealFallbackTimer.Stop();
                _preRevealFallbackTimer.Start();
            }
        }

        private static void OnPreRevealFallbackTimer()
        {
            if (_preRevealFallbackTimer != null)
            {
                _preRevealFallbackTimer.Stop();
            }
            if (_pendingRevealOnUp)
            {
                _pendingRevealOnUp = false;
                HandleToggleReveal();
            }
        }

        private static void HandleToggleReveal()
        {
            if (_preRevealFallbackTimer != null)
            {
                _preRevealFallbackTimer.Stop();
            }
            _pendingRevealOnUp = false;

            int now = Environment.TickCount;
            if (_lastToggleTick != 0 && unchecked((uint)(now - _lastToggleTick)) < 220)
            {
                return;
            }
            _lastToggleTick = now;

            if (Interlocked.CompareExchange(ref _revealBusy, 1, 0) != 0)
            {
                return;
            }

            bool currentActive = _tempRevealActive;
            ThreadPool.QueueUserWorkItem(delegate { ExecuteToggleRevealWorker(currentActive); });
        }

        private static void ExecuteToggleRevealWorker(bool wasTempRevealActive)
        {
            bool targetOn = false;
            bool openResult = false;
            try
            {
                RunOnDefaultDesktop(delegate
                {
                    if (_hChevron == IntPtr.Zero || !NativeMethods.IsWindow(_hChevron))
                    {
                        RefreshChevronHandle();
                    }

                    bool currentlyOpen = IsOverflowVisible();
                    if (!wasTempRevealActive || !currentlyOpen)
                    {
                        targetOn = true;
                        int startTick = Environment.TickCount;
                        int restoredCount = 0;
                        try
                        {
                            RestoreIconsInternal(null, out restoredCount);
                        }
                        catch (Exception ex)
                        {
                            WriteLog("Temp reveal restore error: " + ex.Message);
                        }

                        if (restoredCount > 0)
                        {
                            Thread.Sleep(35);
                        }

                        string method = "already-open";
                        openResult = IsOverflowVisible();
                        if (!openResult)
                        {
                            openResult = SetOverflowOpenSingleAttempt(true, out method);
                        }

                        int elapsed = unchecked((int)(uint)(Environment.TickCount - startTick));
                        WriteLog(string.Format(
                            "Temp reveal ON (restored={0}, overflowVisible={1}, method={2}, elapsed={3}ms)",
                            restoredCount, openResult, method, elapsed));
                    }
                    else
                    {
                        targetOn = false;
                        string unusedMethod;
                        if (currentlyOpen)
                        {
                            SetOverflowOpenSingleAttempt(false, out unusedMethod);
                        }
                        try
                        {
                            HideOnce(false);
                        }
                        catch (Exception ex)
                        {
                            WriteLog("Temp reveal hide error: " + ex.Message);
                        }
                        WriteLog("Temp reveal OFF (manual toggle)");
                    }
                    return true;
                });
            }
            catch (Exception ex)
            {
                WriteLog("Toggle reveal worker error: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _revealBusy, 0);
                HostMessageWindow host = _hostWindow;
                if (host != null)
                {
                    try
                    {
                        NativeMethods.PostMessage(
                            host.Handle,
                            NativeMethods.WM_APP_REVEAL_DONE,
                            targetOn ? (IntPtr)1 : IntPtr.Zero,
                            openResult ? (IntPtr)1 : IntPtr.Zero);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static void HandleRevealDone(IntPtr wParam, IntPtr lParam)
        {
            if (wParam != IntPtr.Zero)
            {
                _tempRevealActive = true;
                _revealStartedTick = Environment.TickCount;
                _overflowClosedTick = 0;
                _overflowWasVisible = (lParam != IntPtr.Zero);
                if (_revealWatchTimer != null) _revealWatchTimer.Start();
            }
            else
            {
                _tempRevealActive = false;
                _overflowWasVisible = false;
                _overflowClosedTick = 0;
                if (_revealWatchTimer != null) _revealWatchTimer.Stop();
            }
        }

        private static bool IsOverflowVisible()
        {
            IntPtr hOver = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
            return (hOver != IntPtr.Zero && NativeMethods.IsWindowVisible(hOver));
        }

        private static bool SetOverflowOpenSingleAttempt(bool wantOpen, out string method)
        {
            method = "none";
            if (_hChevron == IntPtr.Zero || !NativeMethods.IsWindow(_hChevron))
            {
                RefreshChevronHandle();
            }
            if (_hChevron == IntPtr.Zero)
            {
                return IsOverflowVisible();
            }

            if (ClickChevronViaSendInput(_hChevron))
            {
                method = "SendInput";
                int maxChecks = wantOpen ? 12 : 10; // up to 300ms / 250ms
                for (int i = 0; i < maxChecks; i++)
                {
                    Thread.Sleep(25);
                    if (IsOverflowVisible() == wantOpen)
                    {
                        return wantOpen;
                    }
                }
                return IsOverflowVisible();
            }

            method = "PostMessage";
            ClickChevronViaMessage(_hChevron);
            for (int i = 0; i < 10; i++)
            {
                Thread.Sleep(25);
                if (IsOverflowVisible() == wantOpen)
                {
                    return wantOpen;
                }
            }
            return IsOverflowVisible();
        }

        private static void HandleOpenSettings()
        {
            try
            {
                if (_settingsForm == null || _settingsForm.IsDisposed)
                {
                    _settingsForm = new SettingsForm();
                    _settingsForm.FormClosed += delegate
                    {
                        _settingsForm = null;
                    };
                }
                else
                {
                    _settingsForm.RefreshList();
                }
                _settingsForm.BringToFrontSafe();
                WriteLog("Settings window opened.");
            }
            catch (Exception ex)
            {
                WriteLog("Open settings failed: " + ex.Message);
            }
        }

        private static void HandleExitDaemon()
        {
            if (_appContext != null)
            {
                _appContext.ExitThread();
            }
        }

        public static void TriggerRevealFromUI()
        {
            HandleToggleReveal();
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshList();
            }
        }

        public static void ExitDaemonAndRestoreFromUI()
        {
            try
            {
                int unused;
                RestoreIconsInternal(null, out unused);
            }
            catch (Exception ex)
            {
                WriteLog("Restore on exit failed: " + ex.Message);
            }
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Close();
            }
            HandleExitDaemon();
        }

        public static bool IsAutostartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegSubKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunRegValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutostartEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegSubKey, true) ??
                                         Registry.CurrentUser.CreateSubKey(RunRegSubKey))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        string cmd = string.Format("\"{0}\" --autostart", Application.ExecutablePath);
                        key.SetValue(RunRegValueName, cmd, RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(RunRegValueName, false);
                    }
                }
                WriteLog("Autostart set to " + enable);
                return true;
            }
            catch (Exception ex)
            {
                WriteLog("SetAutostartEnabled failed: " + ex.Message);
                return false;
            }
        }

        public static List<string> GetCurrentRulesCopy()
        {
            List<string> cur = ReloadTargetsIfNeeded(false);
            return new List<string>(cur);
        }

        public static string FindFirstMatchingRule(string procName, List<string> rules)
        {
            for (int i = 0; i < rules.Count; i++)
            {
                if (IsMatch(procName, rules[i])) return rules[i];
            }
            return null;
        }

        public static void AddRule(string rule)
        {
            if (string.IsNullOrEmpty(rule)) return;
            List<string> rules = GetCurrentRulesCopy();
            for (int i = 0; i < rules.Count; i++)
            {
                if (rules[i].Equals(rule, StringComparison.OrdinalIgnoreCase)) return;
            }
            rules.Add(rule);
            SaveRulesToFile(rules);
            WriteLog("Added rule via UI: " + rule);
        }

        public static void RemoveMatchingRules(string procName, string specificRule)
        {
            List<string> rules = GetCurrentRulesCopy();
            List<string> next = new List<string>();
            bool changed = false;

            for (int i = 0; i < rules.Count; i++)
            {
                string r = rules[i];
                bool matchProc = !string.IsNullOrEmpty(procName) && IsMatch(procName, r);
                bool matchRule = !string.IsNullOrEmpty(specificRule) && r.Equals(specificRule, StringComparison.OrdinalIgnoreCase);
                if (matchProc || matchRule)
                {
                    changed = true;
                }
                else
                {
                    next.Add(r);
                }
            }

            if (changed)
            {
                SaveRulesToFile(next);
                WriteLog("Removed rule(s) via UI for: " + (string.IsNullOrEmpty(procName) ? specificRule : procName));
            }
        }

        private static void SaveRulesToFile(List<string> rules)
        {
            lock (ConfigLock)
            {
                List<string> headerComments = new List<string>();
                if (File.Exists(TargetsPath))
                {
                    string[] existing = File.ReadAllLines(TargetsPath, Encoding.UTF8);
                    for (int i = 0; i < existing.Length; i++)
                    {
                        string t = existing[i].Trim();
                        if (t.StartsWith("#", StringComparison.Ordinal))
                        {
                            headerComments.Add(existing[i]);
                        }
                        else if (t.Length > 0)
                        {
                            break;
                        }
                    }
                }

                if (headerComments.Count == 0)
                {
                    headerComments.Add("# 每行一个要自动隐藏托盘图标的进程名（不含 .exe，不区分大小写）");
                    headerComments.Add("# 支持末尾通配符 *，例如 SomeApp* 匹配以 SomeApp 开头的进程");
                    headerComments.Add("# 可直接通过 Ctrl+中键点击“显示隐藏的图标”打开设置窗口管理");
                }

                List<string> output = new List<string>(headerComments);
                for (int i = 0; i < rules.Count; i++)
                {
                    output.Add(rules[i]);
                }

                File.WriteAllLines(TargetsPath, output.ToArray(), new UTF8Encoding(false));
                _lastTargetsWriteUtc = File.GetLastWriteTimeUtc(TargetsPath);
                _cachedPatterns = new List<string>(rules);
            }
        }

        public static List<TrayEntry> CollectTrayEntriesPublic(bool includeDetails)
        {
            return CollectTrayEntries(includeDetails);
        }

        public static bool SetTrayHiddenPublic(TrayEntry entry, bool hide, out int win32Err)
        {
            return SetTrayHidden(entry, hide, out win32Err);
        }

        private static bool ClickChevronViaSendInput(IntPtr hChev)
        {
            RECT rc;
            if (!NativeMethods.GetWindowRect(hChev, out rc))
            {
                return false;
            }
            POINT origPt;
            bool hasOrig = NativeMethods.GetCursorPos(out origPt);
            bool inside = hasOrig &&
                origPt.X >= rc.Left && origPt.X < rc.Right &&
                origPt.Y >= rc.Top && origPt.Y < rc.Bottom;

            if (!inside)
            {
                int cx = (rc.Left + rc.Right) / 2;
                int cy = (rc.Top + rc.Bottom) / 2;
                NativeMethods.SetCursorPos(cx, cy);
                Thread.Sleep(20);
            }

            INPUT[] inputs = new INPUT[2];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].mi.dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN;
            inputs[1].type = NativeMethods.INPUT_MOUSE;
            inputs[1].mi.dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP;

            uint sent = NativeMethods.SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
            if (!inside && hasOrig)
            {
                Thread.Sleep(40);
                NativeMethods.SetCursorPos(origPt.X, origPt.Y);
            }
            return sent == 2;
        }

        private static void ClickChevronViaMessage(IntPtr hChev)
        {
            RECT rc;
            int cx = 8;
            int cy = 8;
            if (NativeMethods.GetWindowRect(hChev, out rc))
            {
                cx = Math.Max(1, (rc.Right - rc.Left) / 2);
                cy = Math.Max(1, (rc.Bottom - rc.Top) / 2);
            }
            IntPtr lp = (IntPtr)((cy << 16) | (cx & 0xFFFF));
            NativeMethods.PostMessage(hChev, NativeMethods.WM_LBUTTONDOWN, (IntPtr)1, lp);
            NativeMethods.PostMessage(hChev, NativeMethods.WM_LBUTTONUP, IntPtr.Zero, lp);
        }

        private static void RefreshChevronHandle()
        {
            _hChevron = FindChevronButton();
        }

        private static IntPtr FindChevronButton()
        {
            IntPtr hTray = NativeMethods.FindWindow("Shell_TrayWnd", null);
            if (hTray == IntPtr.Zero) return IntPtr.Zero;

            IntPtr foundById = IntPtr.Zero;
            IntPtr foundByText = IntPtr.Zero;

            NativeMethods.EnumChildWindows(hTray, delegate(IntPtr ch, IntPtr lp)
            {
                if (NativeMethods.GetDlgCtrlID(ch) == 1502)
                {
                    foundById = ch;
                    return false;
                }
                StringBuilder cls = new StringBuilder(128);
                NativeMethods.GetClassName(ch, cls, 128);
                if (cls.ToString() == "SIBTrayButton")
                {
                    StringBuilder txt = new StringBuilder(128);
                    NativeMethods.GetWindowText(ch, txt, 128);
                    string t = txt.ToString();
                    if (t.IndexOf("V 形", StringComparison.Ordinal) >= 0 ||
                        t.IndexOf("隐藏", StringComparison.Ordinal) >= 0 ||
                        t.IndexOf("chevron", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        foundByText = ch;
                    }
                }
                return true;
            }, IntPtr.Zero);

            return foundById != IntPtr.Zero ? foundById : foundByText;
        }

        private static string GetCurrentDesktopName()
        {
            try
            {
                IntPtr hDesk = NativeMethods.GetThreadDesktop(NativeMethods.GetCurrentThreadId());
                if (hDesk == IntPtr.Zero) return "";
                StringBuilder sb = new StringBuilder(256);
                uint needed;
                if (NativeMethods.GetUserObjectInformation(hDesk, NativeMethods.UOI_NAME, sb, 512, out needed))
                {
                    return sb.ToString();
                }
            }
            catch
            {
            }
            return "";
        }

        private static T RunOnDefaultDesktop<T>(Func<T> action)
        {
            string deskName = GetCurrentDesktopName();
            if (deskName.Equals("Default", StringComparison.OrdinalIgnoreCase))
            {
                return action();
            }

            T result = default(T);
            Exception captured = null;
            Thread t = new Thread(delegate()
            {
                IntPtr hDesk = NativeMethods.OpenDesktop(
                    "Default",
                    0,
                    false,
                    NativeMethods.DESKTOP_READOBJECTS | NativeMethods.DESKTOP_ENUMERATE | NativeMethods.DESKTOP_CREATEWINDOW);
                if (hDesk == IntPtr.Zero)
                {
                    captured = new InvalidOperationException("OpenDesktop(Default) failed: " + Marshal.GetLastWin32Error());
                    return;
                }
                if (!NativeMethods.SetThreadDesktop(hDesk))
                {
                    int err = Marshal.GetLastWin32Error();
                    NativeMethods.CloseDesktop(hDesk);
                    captured = new InvalidOperationException("SetThreadDesktop(Default) failed: " + err);
                    return;
                }
                try
                {
                    result = action();
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
                finally
                {
                    NativeMethods.CloseDesktop(hDesk);
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();

            if (captured != null)
            {
                throw captured;
            }
            return result;
        }

        private static List<string> ReloadTargetsIfNeeded(bool logChange)
        {
            lock (ConfigLock)
            {
                try
                {
                    if (!File.Exists(TargetsPath))
                    {
                        if (_cachedPatterns.Count > 0)
                        {
                            _cachedPatterns = new List<string>();
                            _lastTargetsWriteUtc = DateTime.MinValue;
                            if (logChange) WriteLog("targets.txt missing; cleared target patterns.");
                        }
                        return new List<string>(_cachedPatterns);
                    }

                    DateTime mtime = File.GetLastWriteTimeUtc(TargetsPath);
                    if (mtime != _lastTargetsWriteUtc)
                    {
                        string[] rawLines = File.ReadAllLines(TargetsPath, Encoding.UTF8);
                        List<string> next = new List<string>();
                        for (int i = 0; i < rawLines.Length; i++)
                        {
                            string line = rawLines[i].Trim();
                            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            if (line.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                line = line.Substring(0, line.Length - 4);
                            }
                            if (line.Length > 0)
                            {
                                next.Add(line);
                            }
                        }

                        bool firstLoad = (_lastTargetsWriteUtc == DateTime.MinValue);
                        _lastTargetsWriteUtc = mtime;
                        _cachedPatterns = next;
                        if (logChange && !firstLoad)
                        {
                            WriteLog("Reloaded targets.txt: " + FormatPatterns(_cachedPatterns));
                        }
                    }
                }
                catch (Exception ex)
                {
                    WriteLog("Failed to read targets.txt: " + ex.Message);
                }

                return new List<string>(_cachedPatterns);
            }
        }

        private static string FormatPatterns(List<string> patterns)
        {
            if (patterns == null || patterns.Count == 0) return "(none)";
            return string.Join(", ", patterns.ToArray());
        }

        private static bool IsMatch(string procName, string pattern)
        {
            if (string.IsNullOrEmpty(procName) || string.IsNullOrEmpty(pattern)) return false;
            string p = pattern;
            if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                p = p.Substring(0, p.Length - 4);
            }
            if (p.EndsWith("*", StringComparison.Ordinal))
            {
                string prefix = p.Substring(0, p.Length - 1);
                return procName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            }
            return procName.Equals(p, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesAny(string procName, List<string> patterns)
        {
            for (int i = 0; i < patterns.Count; i++)
            {
                if (IsMatch(procName, patterns[i])) return true;
            }
            return false;
        }

        private static IntPtr FindToolbarChild(IntPtr parent)
        {
            if (parent == IntPtr.Zero) return IntPtr.Zero;
            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumChildWindows(parent, delegate(IntPtr ch, IntPtr lp)
            {
                StringBuilder sb = new StringBuilder(256);
                NativeMethods.GetClassName(ch, sb, 256);
                if (sb.ToString() == "ToolbarWindow32")
                {
                    found = ch;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static string GetProcessPathSafe(uint pid)
        {
            if (pid == 0) return "";
            IntPtr hProc = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero) return "";
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                uint size = (uint)sb.Capacity;
                if (NativeMethods.QueryFullProcessImageNameW(hProc, 0, sb, ref size))
                {
                    return sb.ToString();
                }
            }
            finally
            {
                NativeMethods.CloseHandle(hProc);
            }
            return "";
        }

        private static IAccessible GetToolbarAccessible(IntPtr hTb)
        {
            try
            {
                Guid iid = new Guid("618736e0-3c3d-11cf-810c-00aa00389b71");
                object obj;
                int hr = NativeMethods.AccessibleObjectFromWindow(hTb, NativeMethods.OBJID_CLIENT, ref iid, out obj);
                if (hr == 0 && obj != null)
                {
                    return obj as IAccessible;
                }
            }
            catch
            {
            }
            return null;
        }

        private static string CleanTooltip(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] lines = raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return "";
            string first = lines[0].Trim();
            if (first.Length > 60)
            {
                first = first.Substring(0, 57) + "...";
            }
            return first;
        }

        private static void ScanToolbar(
            IntPtr hTb,
            bool isMain,
            bool includeDetails,
            Dictionary<string, TrayEntry> map,
            Dictionary<uint, string> pathCache)
        {
            if (hTb == IntPtr.Zero) return;

            uint expPid;
            NativeMethods.GetWindowThreadProcessId(hTb, out expPid);
            if (expPid == 0) return;

            IntPtr hProc = NativeMethods.OpenProcess(NativeMethods.PROCESS_VM_READ | NativeMethods.PROCESS_VM_OPERATION, false, expPid);
            if (hProc == IntPtr.Zero) return;

            IntPtr remoteBuf = NativeMethods.VirtualAllocEx(
                hProc,
                IntPtr.Zero,
                64,
                NativeMethods.MEM_COMMIT | NativeMethods.MEM_RESERVE,
                NativeMethods.PAGE_READWRITE);

            if (remoteBuf == IntPtr.Zero)
            {
                NativeMethods.CloseHandle(hProc);
                return;
            }

            IAccessible acc = includeDetails ? GetToolbarAccessible(hTb) : null;

            try
            {
                int cnt = (int)NativeMethods.SendMessage(hTb, NativeMethods.TB_BUTTONCOUNT, IntPtr.Zero, IntPtr.Zero);
                if (cnt <= 0 || cnt > 1000) return;

                byte[] tb = new byte[32];
                byte[] td = new byte[16];

                for (int i = 0; i < cnt; i++)
                {
                    IntPtr okMsg = NativeMethods.SendMessage(hTb, NativeMethods.TB_GETBUTTON, (IntPtr)i, remoteBuf);
                    if (okMsg == IntPtr.Zero) continue;

                    UIntPtr read;
                    if (!NativeMethods.ReadProcessMemory(hProc, remoteBuf, tb, 32, out read)) continue;

                    byte fsState = tb[8];
                    long dwData = BitConverter.ToInt64(tb, 16);
                    if (dwData == 0) continue;

                    if (!NativeMethods.ReadProcessMemory(hProc, (IntPtr)dwData, td, 16, out read)) continue;

                    IntPtr ownerHwnd = (IntPtr)BitConverter.ToInt64(td, 0);
                    uint uID = BitConverter.ToUInt32(td, 8);
                    if (ownerHwnd == IntPtr.Zero || !NativeMethods.IsWindow(ownerHwnd)) continue;

                    uint opid;
                    NativeMethods.GetWindowThreadProcessId(ownerHwnd, out opid);
                    if (opid == 0) continue;

                    string exePath;
                    if (!pathCache.TryGetValue(opid, out exePath))
                    {
                        exePath = GetProcessPathSafe(opid);
                        pathCache[opid] = exePath;
                    }
                    string pname = string.IsNullOrEmpty(exePath) ? "" : (Path.GetFileNameWithoutExtension(exePath) ?? "");

                    string key = ownerHwnd.ToInt64().ToString() + ":" + uID.ToString();
                    TrayEntry entry;
                    if (!map.TryGetValue(key, out entry))
                    {
                        entry = new TrayEntry();
                        entry.Hwnd = ownerHwnd;
                        entry.UID = uID;
                        entry.Pid = opid;
                        entry.ProcName = pname;
                        entry.ExePath = exePath;
                        map[key] = entry;
                    }

                    if (includeDetails && acc != null && string.IsNullOrEmpty(entry.Tooltip))
                    {
                        try
                        {
                            string rawTip = acc.get_accName(i + 1);
                            entry.Tooltip = CleanTooltip(rawTip);
                        }
                        catch
                        {
                        }
                    }

                    if (isMain)
                    {
                        entry.InMain = true;
                        entry.FsMain = fsState;
                    }
                    else
                    {
                        entry.InOver = true;
                        entry.FsOver = fsState;
                    }
                }
            }
            finally
            {
                NativeMethods.VirtualFreeEx(hProc, remoteBuf, 0, NativeMethods.MEM_RELEASE);
                NativeMethods.CloseHandle(hProc);
            }
        }

        private static List<TrayEntry> CollectTrayEntries(bool includeDetails)
        {
            Dictionary<string, TrayEntry> map = new Dictionary<string, TrayEntry>();
            Dictionary<uint, string> pathCache = new Dictionary<uint, string>();

            IntPtr hTray = NativeMethods.FindWindow("Shell_TrayWnd", null);
            IntPtr hOver = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
            IntPtr hTbMain = FindToolbarChild(hTray);
            IntPtr hTbOver = FindToolbarChild(hOver);

            ScanToolbar(hTbMain, true, includeDetails, map, pathCache);
            ScanToolbar(hTbOver, false, includeDetails, map, pathCache);

            return new List<TrayEntry>(map.Values);
        }

        private static bool SetTrayHidden(TrayEntry entry, bool hide, out int win32Err)
        {
            NOTIFYICONDATAW nid = new NOTIFYICONDATAW();
            nid.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATAW));
            nid.hWnd = entry.Hwnd;
            nid.uID = entry.UID;
            nid.uFlags = NativeMethods.NIF_STATE;
            nid.dwState = hide ? NativeMethods.NIS_HIDDEN : 0;
            nid.dwStateMask = NativeMethods.NIS_HIDDEN;
            bool ok = NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_MODIFY, ref nid);
            win32Err = Marshal.GetLastWin32Error();
            return ok;
        }

        private static List<string> HideOnce(bool interactiveOutput)
        {
            List<string> lines = new List<string>();
            List<string> patterns = ReloadTargetsIfNeeded(!interactiveOutput);
            if (patterns.Count == 0)
            {
                if (interactiveOutput) lines.Add("No target patterns configured.");
                return lines;
            }

            List<TrayEntry> entries = CollectTrayEntries(false);
            int hiddenCount = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                TrayEntry e = entries[i];
                if (string.IsNullOrEmpty(e.ProcName)) continue;
                if (!MatchesAny(e.ProcName, patterns)) continue;
                if (e.BothHidden) continue;

                int err;
                bool ok = SetTrayHidden(e, true, out err);
                string msg = string.Format("HIDE {0} (pid={1}, hWnd=0x{2:X}, uID={3}) => ok={4}, err={5}",
                    e.ProcName, e.Pid, e.Hwnd.ToInt64(), e.UID, ok, err);
                WriteLog(msg);
                lines.Add(msg);
                if (ok) hiddenCount++;
            }

            if (interactiveOutput && lines.Count == 0)
            {
                lines.Add("All matching tray icons are already hidden (or not currently present).");
            }
            else if (interactiveOutput)
            {
                lines.Add("Total newly hidden: " + hiddenCount);
            }

            return lines;
        }

        private static List<string> RestoreIconsInternal(string patternOverride, out int restoredCount)
        {
            restoredCount = 0;
            List<string> lines = new List<string>();
            List<string> patterns;
            if (!string.IsNullOrEmpty(patternOverride))
            {
                patterns = new List<string>();
                patterns.Add(patternOverride);
            }
            else
            {
                patterns = ReloadTargetsIfNeeded(false);
            }

            if (patterns.Count == 0)
            {
                lines.Add("No target patterns to restore.");
                return lines;
            }

            List<TrayEntry> entries = CollectTrayEntries(false);

            for (int i = 0; i < entries.Count; i++)
            {
                TrayEntry e = entries[i];
                if (string.IsNullOrEmpty(e.ProcName)) continue;
                if (!MatchesAny(e.ProcName, patterns)) continue;
                if (!e.BothHidden) continue;

                int err;
                bool ok = SetTrayHidden(e, false, out err);
                string msg = string.Format("RESTORE {0} (pid={1}, hWnd=0x{2:X}, uID={3}) => ok={4}, err={5}",
                    e.ProcName, e.Pid, e.Hwnd.ToInt64(), e.UID, ok, err);
                WriteLog(msg);
                lines.Add(msg);
                if (ok) restoredCount++;
            }

            if (lines.Count == 0)
            {
                lines.Add("No hidden matching tray icons found.");
            }
            else
            {
                lines.Add("Total restored: " + restoredCount);
            }

            return lines;
        }

        private static List<string> GetStatusLines()
        {
            List<string> lines = new List<string>();
            List<TrayEntry> entries = CollectTrayEntries(false);

            int visMain = 0;
            int visOver = 0;
            int hiddenBoth = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                TrayEntry e = entries[i];
                if (!e.HiddenMain && e.HiddenOver) visMain++;
                else if (e.HiddenMain && !e.HiddenOver) visOver++;
                else if (e.BothHidden) hiddenBoth++;
            }

            IntPtr hOver = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
            bool overflowVis = (hOver != IntPtr.Zero && NativeMethods.IsWindowVisible(hOver));

            lines.Add(string.Format("Tray Summary: VisibleMain={0}, VisibleOverflow={1}, TotalVisible={2}, HiddenSlots={3}, TotalSlots={4}, OverflowOpen={5}",
                visMain, visOver, visMain + visOver, hiddenBoth, entries.Count, overflowVis));

            for (int i = 0; i < entries.Count; i++)
            {
                TrayEntry e = entries[i];
                string loc = (!e.HiddenMain && e.HiddenOver) ? "VISIBLE_MAIN" :
                             (e.HiddenMain && !e.HiddenOver) ? "OVERFLOW" :
                             (e.BothHidden) ? "HIDDEN_BOTH" : "BOTH_VISIBLE";
                string pname = string.IsNullOrEmpty(e.ProcName) ? "<unknown>" : e.ProcName;
                lines.Add(string.Format("  [{0:D2}] {1,-12} proc={2,-18} pid={3,-6} uID={4,-3} fsMain=0x{5:X2} fsOver=0x{6:X2}",
                    i + 1, loc, pname, e.Pid, e.UID, e.FsMain, e.FsOver));
            }

            return lines;
        }

        private static void WriteLog(string text)
        {
            lock (LogLock)
            {
                try
                {
                    if (File.Exists(LogPath))
                    {
                        FileInfo fi = new FileInfo(LogPath);
                        if (fi.Length > MaxLogBytes)
                        {
                            File.WriteAllText(LogPath, "", Encoding.UTF8);
                        }
                    }
                    string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}", DateTime.Now, text, Environment.NewLine);
                    File.AppendAllText(LogPath, line, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }
    }
}
