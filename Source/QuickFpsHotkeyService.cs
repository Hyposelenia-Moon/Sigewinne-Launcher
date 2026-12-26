using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MengxinLauncher
{
    /// <summary>
    /// 快捷操作模式的按键监听：只在游戏运行时响应；
    /// 预设槽位快捷键直接切换目标帧率，加/减键按步长调整且结果不低于 60 FPS。
    /// </summary>
    internal sealed class QuickFpsHotkeyService
    {
        private readonly Timer _timer;
        private QuickToolsConfig _cfg = new QuickToolsConfig();
        private readonly Dictionary<int, bool> _down = new Dictionary<int, bool>();
        private bool _gameRunning;
        private int _pollCount;
        private bool _started;
        private bool _paused;

        public event Action<int, int> SlotTriggered; // slotIndex, fps
        public event Action<int> AdjustRequested;    // delta（带符号的步长）

        public QuickFpsHotkeyService()
        {
            _timer = new Timer();
            _timer.Interval = 30;
            _timer.Tick += OnTick;
        }

        public void ApplyConfig(QuickToolsConfig cfg)
        {
            _cfg = cfg != null ? cfg.Clone() : new QuickToolsConfig();
            _down.Clear();
        }

        public bool Paused
        {
            get { return _paused; }
            set
            {
                _paused = value;
                _down.Clear();
            }
        }

        public void Start()
        {
            if (_started) return;
            _started = true;
            _pollCount = 0;
            _timer.Start();
        }

        public void Stop()
        {
            _started = false;
            _timer.Stop();
            _down.Clear();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_paused || !_cfg.QuickFpsEnabled)
            {
                _down.Clear();
                return;
            }
            if (_pollCount <= 0)
            {
                _pollCount = 26; // 约 0.8 秒检查一次游戏进程
                bool running = false;
                try
                {
                    System.Diagnostics.Process p = GameLocator.FindRunningGame();
                    if (p != null) { running = true; p.Dispose(); }
                }
                catch { running = false; }
                _gameRunning = running;
                if (!running) _down.Clear();
            }
            _pollCount--;
            if (!_gameRunning) return;

            bool fired = false;
            if (_cfg.SwitchPresetsEnabled)
            {
                for (int i = 0; i < QuickToolsConfig.SlotCount; i++)
                {
                    int key = _cfg.SlotKeys[i];
                    if (key <= 0) continue;
                    if (ConsumeEdge(key))
                    {
                        int fps = Math.Max(QuickToolsConfig.MinSlotFps, Math.Min(QuickToolsConfig.MaxFps, _cfg.SlotFps[i]));
                        Action<int, int> h = SlotTriggered;
                        if (h != null) h(i, fps);
                        fired = true;
                    }
                }
            }
            if (_cfg.AdjustEnabled)
            {
                int step = Math.Max(1, _cfg.AdjustStep);
                if (_cfg.IncreaseKey > 0 && ConsumeEdge(_cfg.IncreaseKey))
                {
                    Action<int> h = AdjustRequested;
                    if (h != null) h(step);
                    fired = true;
                }
                if (_cfg.DecreaseKey > 0 && ConsumeEdge(_cfg.DecreaseKey))
                {
                    Action<int> h = AdjustRequested;
                    if (h != null) h(-step);
                    fired = true;
                }
            }
            if (fired) { /* 保留按下状态，避免按住不放时连续触发 */ }
        }

        private bool ConsumeEdge(int vk)
        {
            bool now = (GetAsyncKeyState(vk) & 0x8000) != 0;
            bool was;
            if (!_down.TryGetValue(vk, out was)) was = false;
            _down[vk] = now;
            return now && !was;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
    }
}