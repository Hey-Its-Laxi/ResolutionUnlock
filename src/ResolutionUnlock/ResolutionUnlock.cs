using System;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ResolutionUnlock
{
    /// <summary>
    /// Replaces the fixed window sizes a Unity game asks for.
    /// Scale = 0 fits the biggest size to the screen. Scale = 2 doubles it.
    /// The game's own size keys keep their difference.
    /// </summary>
    [BepInPlugin(PluginGuid, "Resolution Unlock", "1.3.0")]
    public sealed class ResolutionUnlockPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "resolutionunlock";

        internal static ManualLogSource Log;
        internal static ConfigEntry<float> CfgScale;
        internal static ConfigEntry<int> CfgBaseW;
        internal static ConfigEntry<int> CfgBaseH;
        internal static ConfigEntry<int> CfgWidth;
        internal static ConfigEntry<int> CfgHeight;
        internal static ConfigEntry<FullScreenMode> CfgMode;
        internal static ConfigEntry<bool> CfgOverrideGame;
        internal static ConfigEntry<bool> CfgLock;
        internal static ConfigEntry<bool> CfgDump;

        private static int _workW;
        private static int _workH;
        private static int _baseW;
        private static int _baseH;
        private static int _targetW;
        private static int _targetH;
        private static float _usedScale = 1f;

        private float _nextCheck;
        private float _firstCheck;
        private float _dumpAt;
        private int _corrections;
        private bool _dumpDone;
        private bool _reported;
        private bool _modeChecked;

        private void Awake()
        {
            Log = Logger;

            var desktop = Screen.currentResolution;
            GetWorkArea(out _workW, out _workH);
            if (_workW <= 0)
            {
                _workW = desktop.width > 0 ? desktop.width : 1920;
            }

            if (_workH <= 0)
            {
                _workH = desktop.height > 0 ? desktop.height : 1080;
            }

            CfgScale = Config.Bind("Display", "Scale", 0f,
                "0 = fit the screen. 2 = double the game's size. 3 = triple. A value that does not fit is reduced.");
            CfgBaseW = Config.Bind("Display", "BaseWidth", 0, "Learned automatically. Leave at 0.");
            CfgBaseH = Config.Bind("Display", "BaseHeight", 0, "Learned automatically. Leave at 0.");
            CfgWidth = Config.Bind("Display", "Width", 0,
                "0 = automatic. Exact width for the biggest size. If Height is also set, the smaller of the two wins and the shape is kept.");
            CfgHeight = Config.Bind("Display", "Height", 0,
                "0 = automatic. Exact height for the biggest size. Smaller sizes keep their ratio.");
            CfgMode = Config.Bind("Display", "Mode", FullScreenMode.Windowed,
                "Windowed, FullScreenWindow (borderless), ExclusiveFullScreen or MaximizedWindow.");
            CfgOverrideGame = Config.Bind("Display", "OverrideGameResolution", true,
                "Replace the sizes the game asks for, including the F1 and F2 keys.");
            CfgLock = Config.Bind("Display", "LockResolution", true,
                "Put the window back if something changes its size. Stops after 10 tries.");
            CfgDump = Config.Bind("Debug", "LogGraphicsInfo", true,
                "Log cameras and render textures 3 seconds after start.");

            _baseW = Mathf.Max(0, CfgBaseW.Value);
            _baseH = Mathf.Max(0, CfgBaseH.Value);

            _firstCheck = Time.unscaledTime + 2f;
            _dumpAt = Time.unscaledTime + 3f;

            Log.LogInfo($"Work area {_workW}x{_workH}. Game window at start: {Screen.width}x{Screen.height}.");

            PatchScreenMethods();
        }

        private static void PatchScreenMethods()
        {
            var harmony = new Harmony(PluginGuid);
            int patched = 0;

            patched += TryPatch(harmony, new[] { typeof(int), typeof(int), typeof(bool) }, nameof(PrefixBool));
            patched += TryPatch(harmony, new[] { typeof(int), typeof(int), typeof(FullScreenMode) }, nameof(PrefixMode));

            if (patched == 0)
            {
                Log.LogWarning("Screen.SetResolution is not patchable in this build. The lock loop will still apply the size.");
            }
        }

        private static int TryPatch(Harmony harmony, Type[] signature, string prefixName)
        {
            try
            {
                var original = AccessTools.Method(typeof(Screen), "SetResolution", signature);
                if (original == null)
                {
                    return 0;
                }

                harmony.Patch(original, prefix: new HarmonyMethod(
                    AccessTools.Method(typeof(ResolutionUnlockPlugin), prefixName)));
                return 1;
            }
            catch (Exception e)
            {
                Log.LogWarning($"Patch skipped for SetResolution({string.Join(",", Array.ConvertAll(signature, t => t.Name))}): {e.Message}");
                return 0;
            }
        }

        private static void PrefixMode(ref int width, ref int height, ref FullScreenMode fullscreenMode)
        {
            Force(ref width, ref height);

            // The bool overload chains into this one, so the mode must be set on both calls.
            if (CfgOverrideGame.Value)
            {
                fullscreenMode = CfgMode.Value;
            }
        }

        private static void PrefixBool(ref int width, ref int height, ref bool fullscreen)
        {
            if (!Force(ref width, ref height))
            {
                return;
            }

            fullscreen = CfgMode.Value != FullScreenMode.Windowed;
        }

        /// <summary>Rewrite a game request to the wanted size. Returns false when the call must stay as it is.</summary>
        private static bool Force(ref int width, ref int height)
        {
            if (!CfgOverrideGame.Value || width <= 0 || height <= 0)
            {
                return false;
            }

            // The bool overload calls the FullScreenMode overload with the values we just set.
            if (width == _targetW && height == _targetH)
            {
                return false;
            }

            int askedW = width;
            int askedH = height;
            ComputeTarget(askedW, askedH);

            width = _targetW;
            height = _targetH;

            Log.LogInfo($"Game asked {askedW}x{askedH}. Using {_targetW}x{_targetH} (x{_usedScale:0.00}).");
            return true;
        }

        private static void ComputeTarget(int reqW, int reqH)
        {
            // Remember the biggest size the game asks for. F1 and F2 are 540x960 and 360x640 here.
            if (reqW > _baseW || reqH > _baseH)
            {
                _baseW = reqW;
                _baseH = reqH;

                try
                {
                    CfgBaseW.Value = _baseW;
                    CfgBaseH.Value = _baseH;
                }
                catch (Exception e)
                {
                    Log.LogWarning("Could not save the learned base size: " + e.Message);
                }
            }

            // Scale that makes the biggest size fit the work area, with room for the title bar.
            float fit = Mathf.Min((_workW - 32f) / _baseW, (_workH - 96f) / _baseH);
            fit = Mathf.Max(fit, 0.05f);

            float scale;
            if (CfgScale.Value > 0f)
            {
                scale = CfgScale.Value;
            }
            else if (CfgWidth.Value > 0 || CfgHeight.Value > 0)
            {
                scale = float.MaxValue;

                if (CfgWidth.Value > 0)
                {
                    scale = Mathf.Min(scale, CfgWidth.Value / (float)_baseW);
                }

                if (CfgHeight.Value > 0)
                {
                    scale = Mathf.Min(scale, CfgHeight.Value / (float)_baseH);
                }
            }
            else
            {
                scale = fit;
            }

            scale = Mathf.Min(scale, fit);

            // Keep the window shape and a usable minimum when the setting is tiny or very wide.
            float minScale = Mathf.Max(64f / reqW, 64f / reqH);
            scale = Mathf.Max(scale, minScale);

            // The screen wins over the minimum. An extreme shape can still be small.
            if (reqW * scale > _workW - 32f || reqH * scale > _workH - 96f)
            {
                scale = fit;
            }

            _usedScale = scale;
            _targetW = Mathf.Max(64, Mathf.RoundToInt(reqW * scale));
            _targetH = Mathf.Max(64, Mathf.RoundToInt(reqH * scale));
        }

        private void Update()
        {
            if (CfgDump.Value && !_dumpDone && Time.unscaledTime >= _dumpAt)
            {
                _dumpDone = true;
                DumpGraphics();
            }

            // Unity can keep the old fullscreen state when the size does not change.
            if (!_modeChecked && Time.unscaledTime >= _firstCheck)
            {
                _modeChecked = true;

                if (Screen.fullScreenMode != CfgMode.Value)
                {
                    Log.LogInfo($"Mode is {Screen.fullScreenMode}. Setting {CfgMode.Value}.");
                    Screen.fullScreenMode = CfgMode.Value;
                }
            }

            if (!CfgLock.Value || _corrections >= 10)
            {
                return;
            }

            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.unscaledTime + 0.5f;

            if (_targetW == 0)
            {
                // No game request seen yet (the patch may not have attached). Use the current window.
                if (Time.unscaledTime < _firstCheck || Screen.width <= 0 || Screen.height <= 0)
                {
                    return;
                }

                ComputeTarget(Screen.width, Screen.height);
            }

            if (Screen.width == _targetW && Screen.height == _targetH)
            {
                if (!_reported)
                {
                    _reported = true;
                    Log.LogInfo($"Window is now {Screen.width}x{Screen.height}, mode {Screen.fullScreenMode}.");
                }

                return;
            }

            _corrections++;
            Log.LogInfo($"[lock {_corrections}/10] SetResolution({_targetW}, {_targetH}, {CfgMode.Value})");
            Screen.SetResolution(_targetW, _targetH, CfgMode.Value);
        }

        private const uint SpiGetWorkArea = 0x0030;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint action, uint param, out NativeRect rect, uint winIni);

        private static void GetWorkArea(out int width, out int height)
        {
            width = 0;
            height = 0;

            try
            {
                if (SystemParametersInfo(SpiGetWorkArea, 0, out var rect, 0))
                {
                    width = rect.Right - rect.Left;
                    height = rect.Bottom - rect.Top;
                }
            }
            catch
            {
                // Fall back to the display size in Awake.
            }
        }

        private static void DumpGraphics()
        {
            try
            {
                Log.LogInfo($"Window {Screen.width}x{Screen.height}, display {Screen.currentResolution.width}x{Screen.currentResolution.height}, mode {Screen.fullScreenMode}.");
                Log.LogInfo($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.graphicsMemorySize} MB");

                var cameras = Camera.allCameras;
                Log.LogInfo($"Cameras: {cameras.Length}");
                foreach (var cam in cameras)
                {
                    string target = cam.targetTexture == null
                        ? "screen"
                        : $"{cam.targetTexture.name} {cam.targetTexture.width}x{cam.targetTexture.height}";
                    Log.LogInfo($"  {cam.name}: {cam.pixelWidth}x{cam.pixelHeight} -> {target}, orthographic {cam.orthographic}");
                }

                var textures = Resources.FindObjectsOfTypeAll<RenderTexture>();
                Log.LogInfo($"Render textures: {textures.Length}");
                for (int i = 0; i < textures.Length && i < 20; i++)
                {
                    Log.LogInfo($"  {textures[i].name}: {textures[i].width}x{textures[i].height} {textures[i].format}");
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("Graphics dump failed: " + e.Message);
            }
        }
    }
}
