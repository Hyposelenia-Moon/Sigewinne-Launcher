using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MengxinLauncher
{
    internal static class Injector
    {
        private const uint CREATE_SUSPENDED = 0x00000004;
        private const uint MEM_COMMIT = 0x00001000;
        private const uint MEM_RESERVE = 0x00002000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint MEM_RELEASE = 0x8000;
        private const uint INFINITE = 0xFFFFFFFF;
        private const uint WAIT_TIMEOUT = 0x00000102;
        private const uint PROCESS_TERMINATE = 0x0001;

        [StructLayout(LayoutKind.Sequential)]
        private struct STARTUPINFOW
        {
            public uint cb;
            public IntPtr lpReserved;
            public IntPtr lpDesktop;
            public IntPtr lpTitle;
            public uint dwX;
            public uint dwY;
            public uint dwXSize;
            public uint dwYSize;
            public uint dwXCountChars;
            public uint dwYCountChars;
            public uint dwFillAttribute;
            public uint dwFlags;
            public ushort wShowWindow;
            public ushort cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public uint dwProcessId;
            public uint dwThreadId;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcessW(
            string lpApplicationName,
            StringBuilder lpCommandLine,
            IntPtr lpProcessAttributes,
            IntPtr lpThreadAttributes,
            bool bInheritHandles,
            uint dwCreationFlags,
            IntPtr lpEnvironment,
            string lpCurrentDirectory,
            ref STARTUPINFOW lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, UIntPtr nSize, out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, UIntPtr dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, out uint lpThreadId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeThread(IntPtr hThread, out uint lpExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint ResumeThread(IntPtr hThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetShortPathNameW(string lpszLongPath, StringBuilder lpszShortPath, uint cchBuffer);

        private static readonly object LogLock = new object();
        private static string _baseDir;

        public static string BaseDirectory
        {
            get
            {
                if (string.IsNullOrEmpty(_baseDir)) _baseDir = AppDomain.CurrentDomain.BaseDirectory;
                return _baseDir;
            }
            set { _baseDir = value; }
        }

        public static string CoreDirectory
        {
            get { return Path.Combine(BaseDirectory, "Core"); }
        }

        public static string HeartbeatPath
        {
            get { return Path.Combine(CoreDirectory, "heartbeat.log"); }
        }

        public static void Log(string message)
        {
            try
            {
                string dir = Path.Combine(BaseDirectory, "logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + "\r\n";
                lock (LogLock)
                {
                    File.AppendAllText(Path.Combine(dir, "launcher.log"), line, new UTF8Encoding(false));
                }
            }
            catch { }
        }

        public static List<string> FindPluginDlls(string coreDir)
        {
            List<string> result = new List<string>();
            if (!Directory.Exists(coreDir)) return result;

            string[] iniFiles = Directory.GetFiles(coreDir, "config.ini", SearchOption.AllDirectories);
            foreach (string iniPath in iniFiles)
            {
                string dir = Path.GetDirectoryName(iniPath);
                foreach (string line in File.ReadAllLines(iniPath, Encoding.UTF8))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("#") || t.StartsWith(";")) continue;
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = t.Substring(0, eq).Trim();
                    if (!string.Equals(key, "File", StringComparison.OrdinalIgnoreCase)) continue;
                    string value = t.Substring(eq + 1).Trim().Trim('"', '\'');
                    if (!value.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                    string dllPath = Path.GetFullPath(Path.Combine(dir, value));
                    bool duplicate = false;
                    foreach (string existing in result)
                    {
                        if (string.Equals(existing, dllPath, StringComparison.OrdinalIgnoreCase)) { duplicate = true; break; }
                    }
                    if (duplicate) continue;
                    if (File.Exists(dllPath)) result.Add(dllPath);
                    else Log("[WARN] config.ini 指向的核心文件不存在：" + dllPath);
                }
            }
            return result;
        }

        public static bool ValidateCore(out string error)
        {
            error = null;
            string coreDir = CoreDirectory;
            if (!Directory.Exists(coreDir)) { error = "缺少 Core 文件夹：" + coreDir; return false; }
            if (!File.Exists(Path.Combine(coreDir, "config.ini"))) { error = "缺少 Core\\config.ini"; return false; }
            List<string> dlls = FindPluginDlls(coreDir);
            if (dlls.Count == 0) { error = "Core 目录中没有找到可注入的功能核心（DLL）"; return false; }
            return true;
        }

        private static string GetShortPathSafe(string path)
        {
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                uint len = GetShortPathNameW(path, sb, (uint)sb.Capacity);
                if (len > 0 && len < sb.Capacity) return sb.ToString();
            }
            catch { }
            return path;
        }

        private static bool InjectDll(IntPtr hProcess, string dllPath, IntPtr loadLibraryAddress, out string error)
        {
            error = null;
            string fullPath = Path.GetFullPath(dllPath);
            byte[] bytes = Encoding.Unicode.GetBytes(fullPath + "\0");
            IntPtr remoteMem = VirtualAllocEx(hProcess, IntPtr.Zero, (UIntPtr)bytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
            if (remoteMem == IntPtr.Zero)
            {
                error = "VirtualAllocEx 失败，错误码 " + Marshal.GetLastWin32Error();
                return false;
            }

            UIntPtr written;
            if (!WriteProcessMemory(hProcess, remoteMem, bytes, (UIntPtr)bytes.Length, out written) || written.ToUInt64() != (ulong)bytes.Length)
            {
                int code = Marshal.GetLastWin32Error();
                VirtualFreeEx(hProcess, remoteMem, UIntPtr.Zero, MEM_RELEASE);
                error = "WriteProcessMemory 失败，错误码 " + code;
                return false;
            }

            uint threadId;
            IntPtr remoteThread = CreateRemoteThread(hProcess, IntPtr.Zero, UIntPtr.Zero, loadLibraryAddress, remoteMem, 0, out threadId);
            if (remoteThread == IntPtr.Zero)
            {
                int code = Marshal.GetLastWin32Error();
                VirtualFreeEx(hProcess, remoteMem, UIntPtr.Zero, MEM_RELEASE);
                error = "CreateRemoteThread 失败，错误码 " + code;
                return false;
            }

            try
            {
                uint wait = WaitForSingleObject(remoteThread, 8000);
                if (wait != 0)
                {
                    error = wait == WAIT_TIMEOUT
                        ? "等待核心 DLL 加载超时"
                        : "等待核心 DLL 加载失败，等待结果=" + wait;
                    return false;
                }

                uint moduleBase;
                if (!GetExitCodeThread(remoteThread, out moduleBase))
                {
                    error = "GetExitCodeThread 失败，错误码 " + Marshal.GetLastWin32Error();
                    return false;
                }
                if (moduleBase == 0)
                {
                    error = "LoadLibraryW 在目标进程中加载失败（模块句柄为 0）";
                    return false;
                }
                Log("[Launch] 核心已加载：" + fullPath + "；模块句柄=0x" + moduleBase.ToString("X8"));
                return true;
            }
            finally
            {
                VirtualFreeEx(hProcess, remoteMem, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(remoteThread);
            }
        }

        public static int LaunchAndInject(string gamePath, string coreDir)
        {
            return LaunchAndInject(gamePath, coreDir, string.Empty);
        }

        public static int LaunchAndInject(string gamePath, string coreDir, string extraArgs)
        {
            if (string.IsNullOrEmpty(gamePath) || !File.Exists(gamePath)) throw new FileNotFoundException("找不到游戏程序", gamePath);
            if (!GameLocator.IsSupportedExe(gamePath)) throw new InvalidOperationException("请选择 YuanShen.exe 或 GenshinImpact.exe");
            List<string> dlls = FindPluginDlls(coreDir);
            if (dlls.Count == 0) throw new FileNotFoundException("在 Core 目录中没有找到可注入的功能核心");

            string workingDir = Path.GetDirectoryName(gamePath);
            Log("[Launch] 准备启动：" + gamePath + "；核心：" + string.Join("; ", dlls.ToArray()));

            STARTUPINFOW si = new STARTUPINFOW();
            si.cb = (uint)Marshal.SizeOf(typeof(STARTUPINFOW));
            PROCESS_INFORMATION pi;
            StringBuilder cmd = new StringBuilder();
            cmd.Append('"').Append(gamePath).Append('"');
            if (!string.IsNullOrEmpty(extraArgs))
            {
                string cleanArgs = extraArgs.Replace("\r", " ").Replace("\n", " ").Trim();
                if (cleanArgs.Length > 0)
                {
                    cmd.Append(' ').Append(cleanArgs);
                    Log("[Launch] 额外参数：" + cleanArgs);
                }
            }

            if (!CreateProcessW(gamePath, cmd, IntPtr.Zero, IntPtr.Zero, false, CREATE_SUSPENDED, IntPtr.Zero, workingDir, ref si, out pi))
            {
                int code = Marshal.GetLastWin32Error();
                Log("[Launch] CreateProcessW 失败，错误码 " + code);
                throw new Win32Exception(code, "创建游戏进程失败（错误码 " + code + "）");
            }

            bool queuedAll = true;
            string failure = null;
            try
            {
                IntPtr k32 = GetModuleHandleW("kernel32.dll");
                IntPtr loadLibrary = GetProcAddress(k32, "LoadLibraryW");
                if (loadLibrary == IntPtr.Zero)
                {
                    queuedAll = false;
                    failure = "无法定位 LoadLibraryW";
                }
                else
                {
                    foreach (string dll in dlls)
                    {
                        string err;
                        if (InjectDll(pi.hProcess, dll, loadLibrary, out err))
                        {
                            Log("[Launch] 已注入：" + dll);
                        }
                        else
                        {
                            queuedAll = false;
                            failure = err;
                            Log("[Launch] 注入失败：" + err);
                            break;
                        }
                    }
                }

                if (!queuedAll)
                {
                    TerminateProcess(pi.hProcess, 1);
                    CloseHandle(pi.hThread);
                    CloseHandle(pi.hProcess);
                    throw new InvalidOperationException("注入准备失败：" + (failure ?? "未知错误"));
                }

                uint resumeResult = ResumeThread(pi.hThread);
                if (resumeResult == 0xFFFFFFFF)
                {
                    int code = Marshal.GetLastWin32Error();
                    TerminateProcess(pi.hProcess, 1);
                    CloseHandle(pi.hThread);
                    CloseHandle(pi.hProcess);
                    Log("[Launch] ResumeThread 失败，错误码 " + code);
                    throw new Win32Exception(code, "恢复游戏进程失败（错误码 " + code + "）");
                }

                uint wait = WaitForSingleObject(pi.hProcess, 350);
                Log("[Launch] 游戏主线程已恢复，PID=" + pi.dwProcessId + "，等待状态=" + wait);
                CloseHandle(pi.hThread);
                CloseHandle(pi.hProcess);
                return (int)pi.dwProcessId;
            }
            catch
            {
                throw;
            }
        }
    }
}