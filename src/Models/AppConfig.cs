using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CrosshairMaster.Models
{
    [DataContract]
    public class CrosshairGroup
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public List<CrosshairLayer> Layers { get; set; }

        public CrosshairGroup()
        {
            InitDefaults();
        }

        private void InitDefaults()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "新准星方案组";
            Layers = new List<CrosshairLayer>();
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            InitDefaults();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (string.IsNullOrEmpty(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(Name)) Name = "新准星方案组";
            if (Layers == null) Layers = new List<CrosshairLayer>();
        }

        public CrosshairGroup Clone()
        {
            CrosshairGroup copy = new CrosshairGroup();
            copy.Id = Guid.NewGuid().ToString("N");
            copy.Name = this.Name + " (副本)";
            if (this.Layers != null)
            {
                foreach (CrosshairLayer layer in this.Layers)
                {
                    if (layer != null) copy.Layers.Add(layer.Clone());
                }
            }
            return copy;
        }
    }

    [DataContract]
    public class AppConfig
    {
        public const string AppVersion = "v7.5";

        [DataMember]
        public bool OverlayEnabled { get; set; }

        [DataMember]
        public List<CrosshairLayer> Layers { get; set; }

        [DataMember]
        public string SelectedLayerId { get; set; }

        [DataMember]
        public List<CrosshairGroup> Groups { get; set; }

        [DataMember]
        public string SelectedGroupId { get; set; }

        [DataMember]
        public bool IsPositionLocked { get; set; }

        [DataMember]
        public bool AutoRefreshOnResolutionChange { get; set; }

        [DataMember]
        public int TargetMonitorIndex { get; set; }

        [DataMember]
        public int ToggleHotKeyVK { get; set; }

        [DataMember]
        public string ToggleHotKeyName { get; set; }

        [DataMember]
        public int ToggleHotKeyMod { get; set; }

        [DataMember]
        public int SettingsHotKeyVK { get; set; }

        [DataMember]
        public string SettingsHotKeyName { get; set; }

        [DataMember]
        public int SettingsHotKeyMod { get; set; }

        [DataMember]
        public string ThemePreset { get; set; }

        [DataMember]
        public string ThemeAccentHex { get; set; }

        [DataMember]
        public string UiBgColorHex { get; set; }

        [DataMember]
        public string UiCardColorHex { get; set; }

        [DataMember]
        public string UiHeaderColorHex { get; set; }

        [DataMember]
        public string UiBorderColorHex { get; set; }

        [DataMember]
        public string UiInputBgColorHex { get; set; }

        [DataMember]
        public string UiInputTextColorHex { get; set; }

        [DataMember]
        public string UiButtonBgColorHex { get; set; }

        [DataMember]
        public string UiDangerColorHex { get; set; }

        [DataMember]
        public string UiTextColorHex { get; set; }

        [DataMember]
        public string UiSubTextColorHex { get; set; }

        [DataMember]
        public string PreviewBackground { get; set; }

        [DataMember]
        public string CustomBgImagePath { get; set; }

        [DataMember]
        public string WindowBgImagePath { get; set; }

        [DataMember]
        public double WindowBgOpacity { get; set; }

        [DataMember]
        public bool ShowPixelGrid { get; set; }

        [DataMember]
        public bool PreviewOnlySelected { get; set; }

        [DataMember]
        public int PreviewZoom { get; set; }

        [DataMember]
        public double ColumnLeftRatio { get; set; }

        [DataMember]
        public double ColumnCenterRatio { get; set; }

        [DataMember]
        public double ColumnRightRatio { get; set; }

        [DataMember]
        public bool StartWithWindows { get; set; }

        [DataMember]
        public bool EnableLegacyLowLevelMouseHook { get; set; }

        [DataMember]
        public bool RightMouseHideToggleMode { get; set; }

        [DataMember]
        public bool AutoElevateOnStart { get; set; }

        [DataMember]
        public List<string> RecentColors { get; set; }

        internal static string ConfigDirectoryOverride = null;

        private static string _lastSaveError = "";
        public static string LastSaveError
        {
            get { return _lastSaveError; }
            private set { _lastSaveError = value ?? ""; }
        }

        [DataMember]
        public List<string> FavoriteColors { get; set; }

        public AppConfig()
        {
            InitDefaults();
        }

        private void InitDefaults()
        {
            OverlayEnabled = true;
            Layers = new List<CrosshairLayer>();
            SelectedLayerId = "";
            Groups = new List<CrosshairGroup>();
            SelectedGroupId = "";
            IsPositionLocked = false;
            AutoRefreshOnResolutionChange = true;
            TargetMonitorIndex = 0;

            ToggleHotKeyVK = 0x77; // F8
            ToggleHotKeyName = "F8";
            ToggleHotKeyMod = 0;

            SettingsHotKeyVK = 0x79; // F10
            SettingsHotKeyName = "F10";
            SettingsHotKeyMod = 0;

            ThemePreset = "AppleDark";
            ThemeAccentHex = "#0A84FF";

            UiBgColorHex = "#1C1C1E";
            UiCardColorHex = "#2C2C2E";
            UiHeaderColorHex = "#242426";
            UiBorderColorHex = "#38383A";
            UiInputBgColorHex = "#161618";
            UiInputTextColorHex = "#FFFFFF";
            UiButtonBgColorHex = "#0A84FF";
            UiDangerColorHex = "#FF453A";
            UiTextColorHex = "#FFFFFF";
            UiSubTextColorHex = "#8E8E93";

            PreviewBackground = "Dark";
            CustomBgImagePath = "";
            WindowBgImagePath = "";
            WindowBgOpacity = 0.35;
            ShowPixelGrid = true;
            PreviewOnlySelected = true;
            PreviewZoom = 10;

            ColumnLeftRatio = 290.0;
            ColumnCenterRatio = 380.0;
            ColumnRightRatio = 480.0;

            StartWithWindows = false;
            EnableLegacyLowLevelMouseHook = false;
            RightMouseHideToggleMode = false;
            AutoElevateOnStart = false;
            RecentColors = new List<string>();
            FavoriteColors = new List<string>();
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            InitDefaults();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            Normalize();
        }

        private static string OrDefault(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static double SanitizeFinite(double value, double fallback, double min, double max)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return fallback;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private void Normalize()
        {
            if (Layers == null) Layers = new List<CrosshairLayer>();
            Layers.RemoveAll(l => l == null);
            foreach (CrosshairLayer l in Layers) l.Sanitize();

            if (Groups == null) Groups = new List<CrosshairGroup>();
            Groups.RemoveAll(g => g == null);
            foreach (CrosshairGroup g in Groups)
            {
                if (g.Layers != null)
                {
                    g.Layers.RemoveAll(l => l == null);
                    foreach (CrosshairLayer l in g.Layers) l.Sanitize();
                }
            }

            SelectedLayerId = Layers.Count > 0 ? OrDefault(SelectedLayerId, Layers[0].Id) : "";
            ToggleHotKeyName = OrDefault(ToggleHotKeyName, "F8");
            SettingsHotKeyName = OrDefault(SettingsHotKeyName, "F10");
            ThemePreset = OrDefault(ThemePreset, "AppleDark");
            ThemeAccentHex = OrDefault(ThemeAccentHex, "#0A84FF");
            UiBgColorHex = OrDefault(UiBgColorHex, "#1C1C1E");
            UiCardColorHex = OrDefault(UiCardColorHex, "#2C2C2E");
            UiHeaderColorHex = OrDefault(UiHeaderColorHex, "#242426");
            UiBorderColorHex = OrDefault(UiBorderColorHex, "#38383A");
            UiInputBgColorHex = OrDefault(UiInputBgColorHex, "#161618");
            UiInputTextColorHex = OrDefault(UiInputTextColorHex, "#FFFFFF");
            UiButtonBgColorHex = OrDefault(UiButtonBgColorHex, "#0A84FF");
            UiDangerColorHex = OrDefault(UiDangerColorHex, "#FF453A");
            UiTextColorHex = OrDefault(UiTextColorHex, "#FFFFFF");
            UiSubTextColorHex = OrDefault(UiSubTextColorHex, "#8E8E93");
            PreviewBackground = OrDefault(PreviewBackground, "Dark");

            WindowBgOpacity = SanitizeFinite(WindowBgOpacity, 0.35, 0.05, 1.0);
            if (PreviewZoom <= 0) PreviewZoom = 10;
            ColumnLeftRatio = SanitizeFinite(ColumnLeftRatio, 290.0, 50.0, 2000.0);
            ColumnCenterRatio = SanitizeFinite(ColumnCenterRatio, 380.0, 50.0, 2000.0);
            ColumnRightRatio = SanitizeFinite(ColumnRightRatio, 480.0, 50.0, 2000.0);
            if (TargetMonitorIndex < 0) TargetMonitorIndex = 0;

            if (RecentColors == null) RecentColors = new List<string>();
            RecentColors.RemoveAll(c => string.IsNullOrEmpty(c));
            if (RecentColors.Count > 10) RecentColors.RemoveRange(10, RecentColors.Count - 10);

            if (FavoriteColors == null) FavoriteColors = new List<string>();
            FavoriteColors.RemoveAll(c => string.IsNullOrEmpty(c));
            if (FavoriteColors.Count > 16) FavoriteColors.RemoveRange(16, FavoriteColors.Count - 16);
        }

        private static CrosshairLayer CreateDefaultLayer()
        {
            return new CrosshairLayer
            {
                Name = "默认十字准星",
                LineMode = "Both",
                Length = 10,
                Thickness = 2,
                Gap = 4,
                ColorHex = "#00FF00",
                ShowOutline = true,
                OutlineThickness = 1,
                ShowDot = false
            };
        }

        private static string ResolveConfigFolder(bool createIfMissing)
        {
            string folder = !string.IsNullOrEmpty(ConfigDirectoryOverride)
                ? ConfigDirectoryOverride
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScreenCrosshair");
            if (createIfMissing && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        public static void ReadHotKeyNamesOrDefault(out string settingsKeyName, out string toggleKeyName)
        {
            settingsKeyName = "F10";
            toggleKeyName = "F8";
            try
            {
                string path = Path.Combine(ResolveConfigFolder(false), "config.json");
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path);
                    AppConfig cfg = FromJson(raw);
                    settingsKeyName = OrDefault(cfg.SettingsHotKeyName, "F10");
                    toggleKeyName = OrDefault(cfg.ToggleHotKeyName, "F8");
                }
            }
            catch { }
        }

        public static string GetConfigPath()
        {
            return Path.Combine(ResolveConfigFolder(true), "config.json");
        }

        public static AppConfig FromJson(string json)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(json.Trim()))
            {
                throw new InvalidOperationException("配置文件内容为空。");
            }

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
            using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                AppConfig cfg = (AppConfig)serializer.ReadObject(ms);
                if (cfg == null)
                {
                    throw new InvalidOperationException("无法解析 JSON 配置结构。");
                }
                cfg.Normalize();
                return cfg;
            }
        }

        public static AppConfig Load()
        {
            string path = GetConfigPath();
            string bakPath = path + ".bak";

            // 1. Try loading primary config.json
            if (File.Exists(path))
            {
                try
                {
                    string rawJson = File.ReadAllText(path);
                    if (!string.IsNullOrEmpty(rawJson) && !string.IsNullOrEmpty(rawJson.Trim()))
                    {
                        AppConfig cfg = FromJson(rawJson);
                        if (cfg != null && cfg.Layers != null)
                        {
                            return cfg;
                        }
                    }
                }
                catch { }
            }

            // 2. Try loading backup config.json.bak if primary failed/corrupted
            if (File.Exists(bakPath))
            {
                try
                {
                    string bakJson = File.ReadAllText(bakPath);
                    if (!string.IsNullOrEmpty(bakJson) && !string.IsNullOrEmpty(bakJson.Trim()))
                    {
                        AppConfig cfg = FromJson(bakJson);
                        if (cfg != null && cfg.Layers != null)
                        {
                            cfg.Save();
                            return cfg;
                        }
                    }
                }
                catch { }
            }

            // 3. Fallback to default config without tainting .bak with corrupted primary file
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if (File.Exists(path))
            {
                string corruptedPrimary = path + ".corrupted." + stamp;
                try
                {
                    if (File.Exists(corruptedPrimary)) File.Delete(corruptedPrimary);
                    File.Move(path, corruptedPrimary);
                }
                catch
                {
                    try { File.Copy(path, corruptedPrimary, true); File.Delete(path); } catch { }
                }
            }
            if (File.Exists(bakPath))
            {
                try { File.Delete(bakPath); } catch { }
            }

            AppConfig defaultCfg = CreateDefaultConfig();
            defaultCfg.Save();
            return defaultCfg;
        }

        public void Save()
        {
            string tempPath = null;
            try
            {
                string path = GetConfigPath();
                tempPath = path + ".tmp";
                string bakPath = path + ".bak";

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                using (MemoryStream ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, this);
                    byte[] jsonBytes = ms.ToArray();
                    File.WriteAllBytes(tempPath, jsonBytes);

                    if (File.Exists(path))
                    {
                        File.Replace(tempPath, path, bakPath, true);
                    }
                    else
                    {
                        File.Move(tempPath, path);
                    }
                }
                LastSaveError = "";
            }
            catch (Exception ex)
            {
                LastSaveError = ex.Message;
                if (!string.IsNullOrEmpty(tempPath) && File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }
        }

        public static AppConfig CreateDefaultConfig()
        {
            AppConfig config = new AppConfig();
            config.Groups = new List<CrosshairGroup>();
            config.SelectedGroupId = "";

            CrosshairLayer defaultCrosshair = CreateDefaultLayer();
            config.Layers.Add(defaultCrosshair);
            config.SelectedLayerId = defaultCrosshair.Id;
            return config;
        }
    }
}
