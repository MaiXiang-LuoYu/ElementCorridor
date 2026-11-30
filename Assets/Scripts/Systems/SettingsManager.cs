// ============================================================
// SettingsManager.cs —— 本地设置（窗口/音量/字体/卡面大小）
// 使用 PlayerPrefs 持久化；不写入存档，不影响局外进度。
// ============================================================
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ElementCorridor
{
    public static class SettingsManager
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        struct DesktopRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        static extern System.IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        static extern bool GetClientRect(System.IntPtr hWnd, out DesktopRect rect);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint parameter, out DesktopRect rect, uint flags);
#endif

        // Windows 优先采用工作区（排除任务栏），并保留窗口边框/标题栏的余量。
        // 原生调用仅在 Windows 编译，其他平台回退到 Unity 的桌面尺寸。
        static void DesktopSize(out int width, out int height)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            const uint SpiGetWorkArea = 0x0030;
            if (SystemParametersInfo(SpiGetWorkArea, 0, out var work, 0) &&
                work.Right > work.Left && work.Bottom > work.Top)
            {
                width = work.Right - work.Left;
                height = work.Bottom - work.Top;
                return;
            }
            if (GetClientRect(GetDesktopWindow(), out var desktop) &&
                desktop.Right > desktop.Left && desktop.Bottom > desktop.Top)
            {
                width = desktop.Right - desktop.Left;
                height = desktop.Bottom - desktop.Top;
                return;
            }
#endif
            width = Mathf.Max(1, Display.main.systemWidth);
            height = Mathf.Max(1, Display.main.systemHeight);
        }

        const string KVolume = "settings.volume";
        const string KMuted = "settings.muted";
        const string KFullscreen = "settings.fullscreen";
        const string KResolution = "settings.resolution";
        const string KResolutionWidth = "settings.resolution.width";
        const string KResolutionHeight = "settings.resolution.height";
        const string KFont = "settings.font";
        const string KEnemy = "settings.enemy";
        const string KPlayer = "settings.player";

        // 只用于迁移旧 PlayerPrefs，绝不可用新列表的索引覆盖其含义。
        static readonly Vector2Int[] LegacyResolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
        };

        static readonly Vector2Int[] CommonWindowResolutions =
        {
            new Vector2Int(3840, 2160),
            new Vector2Int(3440, 1440),
            new Vector2Int(3200, 1800),
            new Vector2Int(2560, 1600),
            new Vector2Int(2560, 1440),
            new Vector2Int(2560, 1080),
            new Vector2Int(2304, 1296),
            new Vector2Int(2048, 1152),
            new Vector2Int(1920, 1200),
            new Vector2Int(1920, 1080),
            new Vector2Int(1680, 1050),
            new Vector2Int(1600, 1000),
            new Vector2Int(1600, 900),
            new Vector2Int(1440, 900),
            new Vector2Int(1366, 768),
            new Vector2Int(1360, 768),
            new Vector2Int(1280, 1024),
            new Vector2Int(1280, 960),
            new Vector2Int(1280, 800),
            new Vector2Int(1280, 768),
            new Vector2Int(1280, 720),
            new Vector2Int(1152, 864),
            new Vector2Int(1024, 768),
            new Vector2Int(960, 600),
            new Vector2Int(960, 540),
            new Vector2Int(854, 480),
            new Vector2Int(800, 600),
            new Vector2Int(800, 450),
            new Vector2Int(640, 480),
            new Vector2Int(640, 360),
        };

        static readonly List<Vector2Int> _availableWindowResolutions = new List<Vector2Int>();
        static readonly IReadOnlyList<Vector2Int> _availableWindowResolutionView = _availableWindowResolutions.AsReadOnly();

        /// <summary>可适配桌面的窗口尺寸，按像素面积降序；索引直接对应 Dropdown.value。</summary>
        public static IReadOnlyList<Vector2Int> AvailableWindowResolutions
        {
            get
            {
                EnsureWindowResolutions();
                return _availableWindowResolutionView;
            }
        }

        public static float Volume { get; private set; } = 0.7f;
        public static bool Muted { get; private set; }
        public static bool Fullscreen { get; private set; }
        public static int ResolutionIndex { get; private set; }
        public static float FontScale { get; private set; } = 1f;
        public static float EnemyScale { get; private set; } = 1f;
        public static float PlayerScale { get; private set; } = 1f;

        public static int Width => AvailableWindowResolutions[ResolutionIndex].x;
        public static int Height => AvailableWindowResolutions[ResolutionIndex].y;
        public static string ResolutionText => Width + "×" + Height;
        public static string VolumeText => Muted ? "静音" : Mathf.RoundToInt(Volume * 100f) + "%";
        public static string FontText => Mathf.RoundToInt(FontScale * 100f) + "%";
        public static string EnemyText => Mathf.RoundToInt(EnemyScale * 100f) + "%";
        public static string PlayerText => Mathf.RoundToInt(PlayerScale * 100f) + "%";

        static bool _loaded;

        static void EnsureWindowResolutions()
        {
            if (_availableWindowResolutions.Count > 0) return;
            DesktopSize(out int desktopWidth, out int desktopHeight);
            int maxWidth = Mathf.Max(1, Mathf.FloorToInt(desktopWidth * 0.92f));
            int maxHeight = Mathf.Max(1, Mathf.FloorToInt(desktopHeight * 0.92f));
            foreach (var resolution in CommonWindowResolutions)
            {
                if (resolution.x <= maxWidth && resolution.y <= maxHeight)
                    _availableWindowResolutions.Add(resolution);
            }
            // 极小的远程桌面等环境也必须有一个不会超出工作区的选项。
            if (_availableWindowResolutions.Count == 0)
                _availableWindowResolutions.Add(new Vector2Int(maxWidth, maxHeight));
            _availableWindowResolutions.Sort((a, b) =>
            {
                int areaOrder = ((long)b.x * b.y).CompareTo((long)a.x * a.y);
                return areaOrder != 0 ? areaOrder : b.x.CompareTo(a.x);
            });
        }

        static int FindResolutionIndex(int requestedWidth, int requestedHeight)
        {
            EnsureWindowResolutions();
            for (int i = 0; i < _availableWindowResolutions.Count; i++)
            {
                var resolution = _availableWindowResolutions[i];
                if (resolution.x == requestedWidth && resolution.y == requestedHeight) return i;
            }
            // 已保存的尺寸不能适配当前桌面时，使用不超过其宽高的最大可用档位。
            for (int i = 0; i < _availableWindowResolutions.Count; i++)
            {
                var resolution = _availableWindowResolutions[i];
                if (resolution.x <= requestedWidth && resolution.y <= requestedHeight) return i;
            }
            return _availableWindowResolutions.Count - 1;
        }

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;

            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(KVolume, 0.7f));
            Muted = PlayerPrefs.GetInt(KMuted, 0) == 1;
            Fullscreen = PlayerPrefs.GetInt(KFullscreen, 0) == 1;

            int width = PlayerPrefs.GetInt(KResolutionWidth, 0);
            int height = PlayerPrefs.GetInt(KResolutionHeight, 0);
            // 完整且有效的新宽高键优先；缺失/损坏才读取旧的固定四档索引。
            if (!PlayerPrefs.HasKey(KResolutionWidth) || !PlayerPrefs.HasKey(KResolutionHeight) ||
                width <= 0 || height <= 0)
            {
                int legacyIndex = Mathf.Clamp(PlayerPrefs.GetInt(KResolution, 0), 0, LegacyResolutions.Length - 1);
                width = LegacyResolutions[legacyIndex].x;
                height = LegacyResolutions[legacyIndex].y;
            }
            ResolutionIndex = FindResolutionIndex(width, height);
            FontScale = Mathf.Clamp(PlayerPrefs.GetFloat(KFont, 1f), 0.85f, 1.3f);
            EnemyScale = Mathf.Clamp(PlayerPrefs.GetFloat(KEnemy, 1f), 0.8f, 1.15f);
            PlayerScale = Mathf.Clamp(PlayerPrefs.GetFloat(KPlayer, 1f), 0.8f, 1.2f);

            Ui.FontScale = FontScale;
            Ui.EnemyScale = EnemyScale;
            Ui.PlayerScale = PlayerScale;
            ApplyAudio();
            ApplyDisplay();
            Save(); // 将旧档位迁移到稳定的宽高键；以后列表增删/排序不会改变所选尺寸。
        }

        static void Save()
        {
            PlayerPrefs.SetFloat(KVolume, Volume);
            PlayerPrefs.SetInt(KMuted, Muted ? 1 : 0);
            PlayerPrefs.SetInt(KFullscreen, Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(KResolutionWidth, Width);
            PlayerPrefs.SetInt(KResolutionHeight, Height);
            // settings.resolution 为只读迁移来源，不写入重排后的 ResolutionIndex。
            PlayerPrefs.SetFloat(KFont, FontScale);
            PlayerPrefs.SetFloat(KEnemy, EnemyScale);
            PlayerPrefs.SetFloat(KPlayer, PlayerScale);
            PlayerPrefs.Save();
        }

        public static void ApplyAudio()
        {
            if (SfxManager.I == null) return;
            SfxManager.I.volume = Volume;
            SfxManager.I.muted = Muted;
        }

        public static void ApplyDisplay()
        {
            if (Fullscreen)
            {
                // 独占全屏避免高 DPI 下无边框全屏使用更大的后台画布。
                Screen.SetResolution(Width, Height, FullScreenMode.ExclusiveFullScreen);
            }
            else
            {
                Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
            }
        }

        public static void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            Muted = false;
            ApplyAudio();
            Save();
        }

        public static void SetMuted(bool muted)
        {
            Muted = muted;
            ApplyAudio();
            Save();
        }

        public static void SetFontScale(float value)
        {
            FontScale = Mathf.Clamp(value, 0.85f, 1.3f);
            Ui.FontScale = FontScale;
            Save();
        }

        public static void SetEnemyScale(float value)
        {
            EnemyScale = Mathf.Clamp(value, 0.8f, 1.15f);
            Ui.EnemyScale = EnemyScale;
            Save();
        }

        public static void SetPlayerScale(float value)
        {
            PlayerScale = Mathf.Clamp(value, 0.8f, 1.2f);
            Ui.PlayerScale = PlayerScale;
            Save();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            Fullscreen = fullscreen;
            ApplyDisplay();
            Save();
        }

        /// <summary>设置下拉列表索引；全屏/越界/未改变时返回 false，否则应用并保存后返回 true。</summary>
        public static bool SetResolutionIndex(int index)
        {
            Load();
            if (Fullscreen || index < 0 || index >= AvailableWindowResolutions.Count || index == ResolutionIndex)
                return false;
            ResolutionIndex = index;
            ApplyDisplay();
            Save();
            return true;
        }

        // 保留旧调用的兼容入口；列表降序，因此增加窗口尺寸要向前移动。
        public static void CycleResolution(int direction)
        {
            if (direction == 0) return;
            Load();
            int count = AvailableWindowResolutions.Count;
            int step = direction > 0 ? -1 : 1;
            SetResolutionIndex((ResolutionIndex + step + count) % count);
        }
    }
}
