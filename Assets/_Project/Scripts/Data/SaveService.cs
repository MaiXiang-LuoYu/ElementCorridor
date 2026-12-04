// ============================================================
// SaveService.cs -- Atomic Dual-File Persistence (v2)
// Separates permanent MetaSave from mid-run ActiveRunSave.
// Uses .tmp -> .bak -> replace to prevent corruption on crash.
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ElementCorridor.Data
{
    [Serializable]
    public sealed class RunRecordEntry
    {
        public string staffId;
        public uint seed;
        public int layer;
        public bool victory;
        public int actsCleared;
        public int turnsTotal;
        public string timestampUtc;
    }

    [Serializable]
    public sealed class MetaSaveData
    {
        public int schemaVersion = 1;
        public int ash;
        public int bestLayerReached;
        public bool corridorCoreObtained;
        public List<string> unlockedStaffIds = new List<string> { "staff_cinder_scepter", "staff_frost_prism" };
        public List<string> unlockedPackIds = new List<string>();
        public List<string> codexDiscoveredIds = new List<string>();
        public List<RunRecordEntry> recentRuns = new List<RunRecordEntry>();
    }

    [Serializable]
    public sealed class SavedCardEntry
    {
        public string cardId;
        public bool upgraded;
    }

    [Serializable]
    public sealed class ActiveRunSaveData
    {
        public int schemaVersion = 1;
        public string staffId;
        public uint seed;
        public uint rngState;
        public int layerIndex = 1;
        public List<string> talentIds = new List<string>();
        public int actIndex;
        public int stepIndex;
        public int coins;
        public int playerHp;
        public int playerMaxHp;
        public List<SavedCardEntry> deck = new List<SavedCardEntry>();
        public List<string> ownedCoreIds = new List<string>();
    }

    public static class SaveService
    {
        private static string MetaPath { get { return Path.Combine(Application.persistentDataPath, "meta_save.json"); } }
        private static string RunPath { get { return Path.Combine(Application.persistentDataPath, "active_run.json"); } }

        public static MetaSaveData LoadMeta()
        {
            MetaSaveData data = ReadAtomic<MetaSaveData>(MetaPath);
            if (data == null) data = new MetaSaveData();
            EnsureMetaDefaults(data);
            return data;
        }

        public static void SaveMeta(MetaSaveData data)
        {
            if (data == null) return;
            EnsureMetaDefaults(data);
            WriteAtomic(MetaPath, JsonUtility.ToJson(data, true));
        }

        public static bool HasActiveRun()
        {
            return File.Exists(RunPath);
        }

        public static ActiveRunSaveData LoadActiveRun()
        {
            return ReadAtomic<ActiveRunSaveData>(RunPath);
        }

        public static void SaveActiveRun(ActiveRunSaveData data)
        {
            if (data == null) return;
            WriteAtomic(RunPath, JsonUtility.ToJson(data, true));
        }

        public static void ClearActiveRun()
        {
            TryDelete(RunPath);
            TryDelete(RunPath + ".bak");
            TryDelete(RunPath + ".tmp");
        }

        private static void EnsureMetaDefaults(MetaSaveData data)
        {
            if (data.unlockedStaffIds == null) data.unlockedStaffIds = new List<string>();
            if (!data.unlockedStaffIds.Contains("staff_cinder_scepter")) data.unlockedStaffIds.Add("staff_cinder_scepter");
            if (!data.unlockedStaffIds.Contains("staff_frost_prism")) data.unlockedStaffIds.Add("staff_frost_prism");
            if (data.unlockedPackIds == null) data.unlockedPackIds = new List<string>();
            if (data.codexDiscoveredIds == null) data.codexDiscoveredIds = new List<string>();
            if (data.recentRuns == null) data.recentRuns = new List<RunRecordEntry>();
        }

        private static T ReadAtomic<T>(string path) where T : class
        {
            T primary = TryReadFile<T>(path);
            if (primary != null) return primary;
            return TryReadFile<T>(path + ".bak");
        }

        private static T TryReadFile<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrEmpty(json)) return null;
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveService] Failed to read " + path + ": " + ex.Message);
                return null;
            }
        }

        private static void WriteAtomic(string path, string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                string bak = path + ".bak";
                File.WriteAllText(tmp, content, Encoding.UTF8);
                if (File.Exists(path))
                {
                    File.Copy(path, bak, true);
                    File.Delete(path);
                }
                File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveService] Atomic write failed for " + path + ": " + ex.Message);
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }
    }
}
