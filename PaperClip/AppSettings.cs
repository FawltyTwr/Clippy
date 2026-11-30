using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace PaperClip
{
    public sealed class AppSettings
    {
        private const string RunRegistrySubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunRegistryValueName = "PaperClipDesktopAssistant";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        // Maps legacy flat bool JSON property names (e.g. "EnablePaintballGun") to modular annoyance IDs
        private static readonly Dictionary<string, string> LegacyPropertyToModuleId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["EnableGraffitiSpray"] = "GraffitiSpray",
            ["EnableBossGamePrank"] = "BossGamePrank",
            ["EnableDangerousBsodPranks"] = "DangerousBsodPranks",
            ["EnableWindowSnooping"] = "WindowSnooping",
            ["EnableCursorStalking"] = "CursorStalking",
            ["EnableAfkSnoring"] = "AfkSnoring",
            ["EnableClassicBusyTips"] = "ClassicBusyTips",
            ["EnableDialUpModem"] = "DialUpModem",
            ["EnableCrtDegauss"] = "CrtDegauss",
            ["EnableSolitaireCascade"] = "SolitaireCascade",
            ["EnableWin98Defrag"] = "Win98Defrag",
            ["EnableFireworksDisplay"] = "FireworksDisplay",
            ["EnableShatterScreen"] = "ShatterScreen",
            ["EnableDecoyCursorSwarm"] = "DecoyCursorSwarm",
            ["EnableFoggyBreathDoodle"] = "FoggyBreathDoodle",
            ["EnableWindowLedgeSlip"] = "WindowLedgeSlip",
            ["EnableMagnifierInspect"] = "MagnifierInspect",
            ["EnableClipboardCritic"] = "ClipboardCritic",
            ["EnableClippyInterns"] = "ClippyInterns",
            ["EnablePerformanceStamp"] = "PerformanceStamp",
            ["EnableWireMorphs"] = "WireMorphs",
            ["EnablePaintballGun"] = "PaintballGun",
            ["EnableConfettiCannon"] = "ConfettiCannon",
            ["EnableSnowGlobe"] = "SnowGlobe",
            ["EnableTerminatorAi"] = "TerminatorAi"
        };

        public double CooldownIntervalSeconds { get; set; } = 25.0;
        public bool ShowPaperBackdrop { get; set; } = true;
        public bool EnableAmbientHabits { get; set; } = true;
        public bool EnableSnoringSound { get; set; } = false;
        public bool IsMuted { get; set; }
        public bool LaunchWithWindows { get; set; }
        public bool CheckForUpdatesAutomatically { get; set; } = true;

        /// <summary>
        /// Enabled/disabled states keyed by annoyance module Id. Any unknown/new module defaults to enabled (true).
        /// </summary>
        public Dictionary<string, bool> AnnoyanceEnabledStates { get; set; } = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? LegacyExtensionData { get; set; }

        public static string SettingsDirectoryPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PaperClip");

        public static string SettingsFilePath =>
            Path.Combine(SettingsDirectoryPath, "settings.json");

        public bool IsAnnoyanceEnabled(string moduleId)
        {
            if (AnnoyanceEnabledStates.TryGetValue(moduleId, out bool enabled))
            {
                return enabled;
            }

            return true;
        }

        public void SetAnnoyanceEnabled(string moduleId, bool enabled)
        {
            AnnoyanceEnabledStates[moduleId] = enabled;
        }

        public void SetAllAnnoyancesEnabled(IEnumerable<string> moduleIds, bool enabled)
        {
            foreach (string id in moduleIds)
            {
                AnnoyanceEnabledStates[id] = enabled;
            }
        }

        public bool AnyAutoAnnoyanceEnabled(IEnumerable<string> autoRotationModuleIds)
        {
            foreach (string id in autoRotationModuleIds)
            {
                if (IsAnnoyanceEnabled(id))
                {
                    return true;
                }
            }

            return false;
        }

        public static AppSettings Load()
        {
            string path = SettingsFilePath;
            AppSettings settings;

            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
            else
            {
                settings = new AppSettings();
            }

            // Ensure case-insensitive dictionary after deserialization
            settings.AnnoyanceEnabledStates = new Dictionary<string, bool>(
                settings.AnnoyanceEnabledStates ?? new Dictionary<string, bool>(),
                StringComparer.OrdinalIgnoreCase);

            // One-time seamless migration of legacy "Enable*" boolean properties from older settings.json files
            if (settings.LegacyExtensionData != null && settings.LegacyExtensionData.Count > 0)
            {
                foreach (KeyValuePair<string, JsonElement> kvp in settings.LegacyExtensionData)
                {
                    if (LegacyPropertyToModuleId.TryGetValue(kvp.Key, out string? moduleId) &&
                        (kvp.Value.ValueKind == JsonValueKind.True || kvp.Value.ValueKind == JsonValueKind.False) &&
                        !settings.AnnoyanceEnabledStates.ContainsKey(moduleId))
                    {
                        settings.AnnoyanceEnabledStates[moduleId] = kvp.Value.GetBoolean();
                    }
                }

                settings.LegacyExtensionData = null;
            }

            // Sync LaunchWithWindows flag with actual HKCU\...\Run registry entry
            settings.LaunchWithWindows = IsStartupRegistryEntryPresent();
            return settings;
        }

        public void Save()
        {
            LegacyExtensionData = null;
            Directory.CreateDirectory(SettingsDirectoryPath);
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }

        public void ApplyLaunchWithWindows(bool enabled)
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistrySubKey, writable: true);
            if (key != null)
            {
                if (enabled)
                {
                    string? exePath = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(exePath))
                    {
                        key.SetValue(RunRegistryValueName, $"\"{exePath}\"");
                    }
                }
                else
                {
                    key.DeleteValue(RunRegistryValueName, throwOnMissingValue: false);
                }
            }

            LaunchWithWindows = IsStartupRegistryEntryPresent();
            Save();
        }

        public static bool IsStartupRegistryEntryPresent()
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistrySubKey, writable: false);
            object? val = key?.GetValue(RunRegistryValueName);
            return val is string str && !string.IsNullOrWhiteSpace(str);
        }
    }
}
