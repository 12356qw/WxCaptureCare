using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace WxCare
{
    internal static class Client
    {
        internal const string Target = "4.2.1.56";
        internal static string Exe = "";
        internal static PairStore Store;
        internal static string Settings
        {
            get
            {
                return Store == null ? "" : Store.Config;
            }
        }

        const string ProgramDigest = "7C7C69867A13C36E6E24C7BDB1AFEB83FC94F1A1E644778ABC07608C242BBD13";
        const string LibraryDigest = "E2759ADAD09473B0DED1DCC3156C2E616CED2EE318BEBC9E2AAA74A56C2431A0";
        internal static bool IsLocal(string location)
        {
            if (String.IsNullOrWhiteSpace(location) || location.Length < 3 || !Char.IsLetter(location[0]) || location[1] != ':' || location[2] != '\\')
                return false;
            try
            {
                return new DriveInfo(location.Substring(0, 3)).DriveType == DriveType.Fixed;
            }
            catch
            {
                return false;
            }
        }

        internal static string DataPath(string selected)
        {
            PairStore.Check(IsLocal(selected) && !selected.Substring(3).Contains(":"), "请选择本机固定磁盘上的 xwechat_files 目录。");
            string root = Path.GetFullPath(selected).TrimEnd('\\');
            PairStore.Check(String.Equals(Path.GetFileName(root), "xwechat_files", StringComparison.OrdinalIgnoreCase), "请直接选择名为 xwechat_files 的文件夹。");
            string path = Path.Combine(root, @"all_users\config");
            PairStore.CleanDir(path);
            PairStore.Check(new DriveInfo(Path.GetPathRoot(path)).DriveFormat == "NTFS", "当前版本仅支持本地 NTFS 数据目录。");
            return path;
        }

        internal static void SelectRoot(string root)
        {
            PairStore store = new PairStore(DataPath(root), RequireClosed);
            PairStore.Check(store.HasCurrent() || store.PairPresent(), "该目录没有完整配置或待恢复的备份。");
            Store = store;
        }

        internal static void CheckLocation()
        {
            PairStore.Check(Store != null, "请先核对微信存储位置并选择 xwechat_files。");
            string root = Directory.GetParent(Directory.GetParent(Settings).FullName).FullName;
            PairStore.Check(String.Equals(DataPath(root), Settings, StringComparison.OrdinalIgnoreCase), "数据位置异常，已中止。");
        }

        internal static void FindBuild()
        {
            Exe = "";
            var candidates = new List<string>();
            try
            {
                string dir = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Tencent\Weixin", "InstallPath", null) as string;
                if (IsLocal(dir))
                    candidates.Add(Path.Combine(dir, "Weixin.exe"));
            }
            catch (Exception)
            {
            }

            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Tencent\Weixin\Weixin.exe"));
            foreach (string file in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    SelectExe(file);
                    return;
                }
                catch (Exception)
                {
                }
            }
        }

        internal static void SelectExe(string path)
        {
            PairStore.Check(IsLocal(path) && string.Equals(Path.GetFileName(path), "Weixin.exe", StringComparison.OrdinalIgnoreCase), "请选择本机安装的 Weixin.exe。");
            path = Path.GetFullPath(path);
            CheckBuild(path);
            Exe = path;
        }

        internal static void CheckBuild(string path)
        {
            var directory = Path.GetDirectoryName(path);
            PairStore.CleanDir(directory);
            string dll = Path.Combine(directory, Target, "Weixin.dll");
            PairStore.CleanDir(Path.GetDirectoryName(dll));
            PairStore.Check(PairStore.FileHere(path) && FileVersionInfo.GetVersionInfo(path).ProductVersion == Target, "仅支持通过校验的 4.2.1.56。");
            PairStore.Check(PairStore.Digest(path, false) == ProgramDigest && PairStore.Digest(dll, false) == LibraryDigest, "文件与已验证版本不匹配，已停止。恢复备份不受影响。");
        }

        internal static void Validate()
        {
            PairStore.Check(!String.IsNullOrEmpty(Exe), "未识别到受支持的微信，请手动定位 Weixin.exe。");
            CheckBuild(Exe);
        }

        internal static bool Running()
        {
            Process[] ps = Process.GetProcessesByName("Weixin");
            foreach (Process p in ps)
                p.Dispose();
            return ps.Length != 0;
        }

        internal static void RequireClosed()
        {
            PairStore.Check(!Running(), "检测到个人微信仍在运行。请先保存草稿、结束传输或通话，右键托盘微信选「退出」，再重试。工具不会强行关闭它。");
        }

        internal static void Launch()
        {
            RequireClosed();
            Validate();
            RequireClosed();
            if (Store != null && Store.HasCurrent())
            {
                string parked = Path.Combine(Store.Current, "Parked");
                PairStore.CleanDir(parked);
                PairStore.Check(PairStore.Names.All(n => PairStore.FileHere(Path.Combine(parked, n))), "上次处理可能中断，请先恢复原配置。");
            }

            using (Process p = Process.Start(new ProcessStartInfo(Exe) { WorkingDirectory = Path.GetDirectoryName(Exe), UseShellExecute = false, WindowStyle = ProcessWindowStyle.Normal }))
            {
                PairStore.Check(p != null, "启动未成功，请手动打开已核对版本的个人微信。");
            }
        }

        internal class Row
        {
            internal int Id;
            internal long Hwnd;
            internal string Version;
            internal string Location;
            internal int Width, Height;
            internal bool InTarget, Minimized;
            internal uint? Flag;
            internal string Hex
            {
                get
                {
                    return Flag.HasValue ? "0x" + Flag.Value.ToString("X2") : "未读到";
                }
            }

            internal string Meaning
            {
                get
                {
                    return !Flag.HasValue ? "未能验证" : Flag.Value == 0 ? "未设置排除" : Flag.Value == 17 ? "从捕获中排除" : Flag.Value == 1 ? "仅显示器可见" : "其他状态";
                }
            }

            internal string Label
            {
                get
                {
                    return string.Format("{0}   ·   {1}    |    {2} × {3}    |    {4}    {5}{6}", Location, Version, Width, Height, Hex, Meaning, Minimized ? "    已最小化" : "");
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int x, y, r, b;
        }

        delegate bool WindowProc(IntPtr h, IntPtr p);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool EnumWindows(WindowProc cb, IntPtr extra);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out int id);
        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr h, out Rect r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr h, StringBuilder c, int max);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool GetWindowDisplayAffinity(IntPtr h, out uint f);
        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr h, int a, out uint val, int size);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int size);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        static string ReadPath(int pid)
        {
            IntPtr handle = OpenProcess(0x1000, false, pid);
            if (handle == IntPtr.Zero)
                return "";
            try
            {
                int size = 4096;
                var s = new StringBuilder(size);
                return QueryFullProcessImageName(handle, 0, s, ref size) ? s.ToString() : "";
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        internal static List<Row> Inspect(out bool running)
        {
            var paths = new Dictionary<int, string>();
            foreach (var p in Process.GetProcessesByName("Weixin"))
                using (p)
                {
                    paths[p.Id] = ReadPath(p.Id);
                }

            running = paths.Count > 0;
            var rows = new List<Row>();
            if (!running)
                return rows;
            bool ok = EnumWindows(delegate (IntPtr hwnd, IntPtr data)
            {
                int pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (!paths.ContainsKey(pid) || !IsWindowVisible(hwnd))
                    return true;
                var name = new StringBuilder(128);
                GetClassName(hwnd, name, 128);
                if (!name.ToString().EndsWith("QWindowIcon", StringComparison.Ordinal))
                    return true;
                Rect rc;
                uint cloaked;
                if (!GetWindowRect(hwnd, out rc) || (DwmGetWindowAttribute(hwnd, 14, out cloaked, 4) == 0 && cloaked != 0))
                    return true;
                int width = rc.r - rc.x, height = rc.b - rc.y;
                if (width < 200 || height < 160)
                    return true;
                string path = paths[pid], version = "版本未知";
                if (!IsLocal(path))
                    path = "";
                try
                {
                    version = FileVersionInfo.GetVersionInfo(path).ProductVersion ?? "版本未知";
                }
                catch
                {
                }

                uint f;
                var row = new Row
                {
                    Id = pid,
                    Hwnd = hwnd.ToInt64(),
                    Width = width,
                    Height = height,
                    Minimized = IsIconic(hwnd),
                    Version = version,
                    InTarget = String.Equals(Exe, path, StringComparison.OrdinalIgnoreCase) && version == Target,
                    Location = path.Length > 2 ? path.Substring(0, 1).ToUpperInvariant() + " 盘" : "未知位置"
                };
                if (GetWindowDisplayAffinity(hwnd, out f))
                    row.Flag = f;
                rows.Add(row);
                return true;
            }, IntPtr.Zero);
            PairStore.Check(ok, "无法枚举窗口，请在当前 Windows 桌面重试。");
            return rows.OrderByDescending(r => r.Flag == 17).ThenByDescending(r => r.Width * r.Height).ToList();
        }

        internal static string State(List<Row> rows, bool running)
        {
            if (rows.Count == 0)
                return running ? "微信在后台，请显示聊天主窗口" : "个人微信已退出";
            if (rows.Any(r => r.Flag == 17))
                return "仍有微信窗口被排除  ·  0x11";
            if (rows.Any(r => r.Flag == 1))
                return "窗口仅在显示器可见  ·  0x01";
            if (rows.Any(r => r.Flag != 0))
                return "窗口标记未能确认";
            return "可见窗口读数为 0x00，需实测";
        }
    }
}
