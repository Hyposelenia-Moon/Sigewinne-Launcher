using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace MengxinLauncher
{
    /// <summary>
    /// 连点器：按住触发键（键盘模式）或按住鼠标左键 / 右键（对应鼠标模式）时，
    /// 以约 50ms 的间隔通过 SendInput 模拟点击；按下停止快捷键会立即停止并关闭连点器。
    /// 逻辑参考 FocalorsLauncher 的 AutoClickerService（MIT）。
    /// </summary>
    internal sealed class AutoClickerService
    {
        public const int ModeKeyboard = 0;
        public const int ModeMouseLeft = 1;
        public const int ModeMouseRight = 2;

        private volatile bool _enabled;
        private volatile int _mode = ModeKeyboard;
        private volatile int _triggerKey = 0x77; // F8
        private volatile int _clickKey = 0x46;   // F
        private volatile int _stopKey;
        private volatile bool _clicking;
        private int _generation;
        private readonly object _stateLock = new object();

        private bool _isTriggerKeyPressed;
        private bool _isMouseTriggerPressed;

        private Thread _hookThread;
        private uint _hookThreadId;
        private IntPtr _kbHook;
        private IntPtr _mouseHook;
        private LowLevelKeyboardProc _kbProc;
        private LowLevelMouseProc _mouseProc;

        /// <summary>在钩子线程触发（已通过停止快捷键关闭连点器）。订阅方需自行切回 UI 线程。</summary>
        public event Action StoppedByHotkey;

        public void ApplyConfig(QuickToolsConfig cfg)
        {
            if (cfg == null)
            {
                SetEnabled(false);
                return;
            }
            int mode = cfg.AutoClickerMode;
            if (mode < 0 || mode > 2) mode = ModeKeyboard;
            int stop = cfg.StopKey;
            if (stop < 0 || stop > 255) stop = 0;
            if (mode != ModeKeyboard && stop == 0) mode = ModeKeyboard;

            _mode = mode;
            _triggerKey = cfg.TriggerKey > 0 ? cfg.TriggerKey : 0x77;
            _clickKey = cfg.ClickKey > 0 ? cfg.ClickKey : 0x46;
            _stopKey = stop;
            StopClicking();
            _isTriggerKeyPressed = false;
            _isMouseTriggerPressed = false;
            SetEnabled(cfg.AutoClickerEnabled);
        }

        public void Shutdown()
        {
            SetEnabled(false);
        }

        private void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                if (_enabled) return;
                _enabled = true;
                _isTriggerKeyPressed = false;
                _isMouseTriggerPressed = false;
                StartHooks();
            }
            else
            {
                _enabled = false;
                _isTriggerKeyPressed = false;
                _isMouseTriggerPressed = false;
                StopClicking();
                StopHooks();
            }
        }

        private void StartHooks()
        {
            if (_hookThread != null && _hookThread.IsAlive) return;
            try
            {
                _kbProc = KeyboardHookCallback;
                _mouseProc = MouseHookCallback;
                _hookThread = new Thread(HookThreadProc);
                _hookThread.IsBackground = true;
                _hookThread.Name = "MengxinAutoClickerHooks";
                _hookThread.Start();
            }
            catch (Exception ex)
            {
                _enabled = false;
                Injector.Log("[AutoClicker] 启动输入监听失败：" + ex.Message);
            }
        }

        private void StopHooks()
        {
            Thread thread = _hookThread;
            if (thread == null) return;
            try
            {
                uint id = _hookThreadId;
                for (int i = 0; i < 40 && id == 0 && thread.IsAlive; i++)
                {
                    Thread.Sleep(10);
                    id = _hookThreadId;
                }
                if (id != 0) PostThreadMessage(id, 0x0012, IntPtr.Zero, IntPtr.Zero); // WM_QUIT
                bool exited = thread.Join(1500);
                if (!exited)
                {
                    if (_kbHook != IntPtr.Zero) { UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
                    if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
                }
            }
            catch { }
            _hookThread = null;
            _hookThreadId = 0;
        }

        private void HookThreadProc()
        {
            try
            {
                MSG msg;
                PeekMessage(out msg, IntPtr.Zero, 0, 0, 0); // 先创建线程消息队列，保证 StopHooks 的 PostThreadMessage 可用
                _hookThreadId = GetCurrentThreadId();

                IntPtr moduleHandle = IntPtr.Zero;
                try
                {
                    Process cur = Process.GetCurrentProcess();
                    ProcessModule mod = cur.MainModule;
                    if (mod != null) moduleHandle = GetModuleHandle(mod.ModuleName);
                }
                catch { moduleHandle = IntPtr.Zero; }

                _kbHook = SetWindowsHookEx(13, _kbProc, moduleHandle, 0);  // WH_KEYBOARD_LL
                _mouseHook = SetWindowsHookEx(14, _mouseProc, moduleHandle, 0); // WH_MOUSE_LL

                if (_kbHook != IntPtr.Zero || _mouseHook != IntPtr.Zero)
                {
                    while (GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
                    {
                        TranslateMessage(ref msg);
                        DispatchMessage(ref msg);
                    }
                }
            }
            catch (Exception ex)
            {
                Injector.Log("[AutoClicker] 钩子线程异常：" + ex.Message);
            }
            finally
            {
                if (_kbHook != IntPtr.Zero) { UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
                if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
                _hookThreadId = 0;
            }
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && _enabled)
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    int flags = Marshal.ReadInt32(lParam, 8);
                    bool isInjected = (flags & 0x10) != 0; // LLKHF_INJECTED
                    if (!isInjected)
                    {
                        int wp = wParam.ToInt32();
                        bool down = wp == 0x0100 || wp == 0x0104; // WM_KEYDOWN / WM_SYSKEYDOWN
                        bool up = wp == 0x0101 || wp == 0x0105;

                        int stopKey = _stopKey;
                        if (down && stopKey != 0 && vkCode == stopKey)
                        {
                            DisableFromHook();
                            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
                        }

                        if (_mode == ModeKeyboard && vkCode == _triggerKey)
                        {
                            if (down && !_isTriggerKeyPressed)
                            {
                                _isTriggerKeyPressed = true;
                                StartClicking();
                            }
                            else if (up)
                            {
                                _isTriggerKeyPressed = false;
                                StopClicking();
                            }
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                int mode = _mode;
                if (nCode >= 0 && _enabled && mode != ModeKeyboard)
                {
                    MSLLHOOKSTRUCT mouseData = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    bool isInjected = (mouseData.flags & 0x1) != 0; // LLMHF_INJECTED
                    if (!isInjected)
                    {
                        int message = wParam.ToInt32();
                        bool targetDown = (mode == ModeMouseLeft && message == 0x0201) || (mode == ModeMouseRight && message == 0x0204);
                        bool targetUp = (mode == ModeMouseLeft && message == 0x0202) || (mode == ModeMouseRight && message == 0x0205);

                        if (targetDown && !_isMouseTriggerPressed)
                        {
                            _isMouseTriggerPressed = true;
                            StartClicking();
                        }
                        else if (targetUp)
                        {
                            _isMouseTriggerPressed = false;
                            StopClicking();
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        private void DisableFromHook()
        {
            _enabled = false;
            _isTriggerKeyPressed = false;
            _isMouseTriggerPressed = false;
            StopClicking();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Action h = StoppedByHotkey;
                    if (h != null) h();
                }
                catch { }
            });
        }

        private void StartClicking()
        {
            lock (_stateLock)
            {
                if (_clicking) return;
                _clicking = true;
                _generation++;
                int gen = _generation;
                Thread t = new Thread(delegate() { ClickLoop(gen); });
                t.IsBackground = true;
                t.Name = "MengxinAutoClicker";
                t.Start();
            }
        }

        private void StopClicking()
        {
            lock (_stateLock)
            {
                if (!_clicking) return;
                _clicking = false;
                _generation++;
            }
        }

        private void ClickLoop(int generation)
        {
            int mode = _mode;
            int clickKey = _clickKey;
            try
            {
                ushort scanCode = (ushort)MapVirtualKey((uint)clickKey, 0);
                bool extended = IsExtendedKey(clickKey);
                while (_clicking && generation == _generation)
                {
                    if (mode == ModeKeyboard)
                    {
                        SendKeyboardInput(clickKey, scanCode, extended);
                    }
                    else
                    {
                        SendMouseInput(mode == ModeMouseLeft);
                    }
                    Thread.Sleep(50);
                }
            }
            catch { }
        }

        private static bool IsExtendedKey(int vk)
        {
            switch (vk)
            {
                case 0x21: case 0x22: case 0x23: case 0x24: case 0x25: case 0x26: case 0x27: case 0x28:
                case 0x2D: case 0x2E: case 0x2C: case 0x90:
                    return true;
            }
            return false;
        }

        private static void SendKeyboardInput(int vk, ushort scanCode, bool extended)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = 1; // INPUT_KEYBOARD
            inputs[1].type = 1;
            uint baseFlags = 0;
            if (scanCode != 0)
            {
                inputs[0].u.ki.wScan = scanCode;
                inputs[1].u.ki.wScan = scanCode;
                baseFlags = 0x0008; // KEYEVENTF_SCANCODE
            }
            else
            {
                inputs[0].u.ki.wVk = (ushort)vk;
                inputs[1].u.ki.wVk = (ushort)vk;
            }
            if (extended) baseFlags |= 0x0001; // KEYEVENTF_EXTENDEDKEY
            inputs[0].u.ki.dwFlags = baseFlags;
            inputs[1].u.ki.dwFlags = baseFlags | 0x0002; // KEYEVENTF_KEYUP
            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void SendMouseInput(bool leftButton)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = 0; // INPUT_MOUSE
            inputs[1].type = 0;
            inputs[0].u.mi.dwFlags = leftButton ? 0x0002u : 0x0008u; // LEFTDOWN / RIGHTDOWN
            inputs[1].u.mi.dwFlags = leftButton ? 0x0004u : 0x0010u; // LEFTUP / RIGHTUP
            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        #region P/Invoke

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public POINT pt;
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

        [DllImport("user32.dll")]
        private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        private static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        #endregion
    }
}