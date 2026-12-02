// ============================================================
// SaveManager.cs —— 本地存档，替代 HTML 版 localStorage
// 用 JSON 存到 Application.persistentDataPath/save.json。
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElementCorridor
{
    [Serializable]
    public class UpgradeLevels
    {
        public int life;
        public int ap;
        public int dmg;
        public int draw;
    }

    [Serializable]
    public class SaveData
    {
        public int ash;
        public UpgradeLevels upgrades = new UpgradeLevels();
        public List<string> unlockedCards = new List<string>();
    }

    public static class SaveManager
    {
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(Path))
                {
                    string json = File.ReadAllText(Path);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null) return data;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("读取存档失败：" + e.Message);
            }
            return new SaveData();
        }

        public static void Save(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(Path, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("写入存档失败：" + e.Message);
            }
        }

        public static int GetUpgradeLevel(SaveData data, string key)
        {
            switch (key)
            {
                case "life": return data.upgrades.life;
                case "ap": return data.upgrades.ap;
                case "dmg": return data.upgrades.dmg;
                case "draw": return data.upgrades.draw;
                default: return 0;
            }
        }

        public static void SetUpgradeLevel(SaveData data, string key, int level)
        {
            switch (key)
            {
                case "life": data.upgrades.life = level; break;
                case "ap": data.upgrades.ap = level; break;
                case "dmg": data.upgrades.dmg = level; break;
                case "draw": data.upgrades.draw = level; break;
            }
        }

        public static bool IsCardUnlocked(SaveData data, string cardName)
        {
            return data.unlockedCards.Contains(cardName);
        }
    }
}
