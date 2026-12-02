using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementCorridor
{
    [Serializable]
    public class UILayoutPresetData
    {
        public string name = "初始设置";
        public Vector2 player = new Vector2(0.19f, 0.39f);
        public Vector2 enemies = new Vector2(0.71f, 0.42f);
        public Vector2 hand = new Vector2(0.5f, 0.13f);
        public float handScale = 0.78f;
    }

    [Serializable]
    class UILayoutPresetList { public List<UILayoutPresetData> items = new List<UILayoutPresetData>(); }

    public static class UILayoutSettings
    {
        const string Key = "settings.ui.layout.presets";
        const string ActiveKey = "settings.ui.layout.active";
        static List<UILayoutPresetData> _items;
        public static IReadOnlyList<UILayoutPresetData> Items { get { Ensure(); return _items.AsReadOnly(); } }
        public static int ActiveIndex { get { Ensure(); return Mathf.Clamp(PlayerPrefs.GetInt(ActiveKey, 0), 0, _items.Count - 1); } }
        public static UILayoutPresetData Active { get { Ensure(); return _items[ActiveIndex]; } }

        static void Ensure()
        {
            if (_items != null) return;
            _items = new List<UILayoutPresetData>();
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { var parsed = JsonUtility.FromJson<UILayoutPresetList>(json); if (parsed != null && parsed.items != null) _items = parsed.items; } catch { }
            }
            if (_items.Count == 0) _items.Add(new UILayoutPresetData());
        }

        static void Save()
        {
            Ensure();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new UILayoutPresetList { items = _items }));
            PlayerPrefs.Save();
        }

        public static void Select(int index)
        {
            Ensure();
            if (index < 0 || index >= _items.Count) return;
            PlayerPrefs.SetInt(ActiveKey, index); PlayerPrefs.Save();
        }

        public static void SaveCurrent(string name, Vector2 player, Vector2 enemies, Vector2 hand)
        {
            Ensure();
            int index = ActiveIndex;
            _items[index] = new UILayoutPresetData { name = string.IsNullOrEmpty(name) ? "界面方案" : name.Trim(), player = player, enemies = enemies, hand = hand };
            Save();
        }

        public static void NudgeActive(int slot, Vector2 delta)
        {
            Ensure();
            var item = Active;
            if (slot == 0) item.player += delta;
            else if (slot == 1) item.enemies += delta;
            else item.hand += delta;
            item.player = new Vector2(Mathf.Clamp(item.player.x, 0.08f, 0.42f), Mathf.Clamp(item.player.y, 0.2f, 0.72f));
            item.enemies = new Vector2(Mathf.Clamp(item.enemies.x, 0.52f, 0.9f), Mathf.Clamp(item.enemies.y, 0.25f, 0.72f));
            item.hand = new Vector2(Mathf.Clamp(item.hand.x, 0.2f, 0.8f), Mathf.Clamp(item.hand.y, 0.06f, 0.24f));
        }

        public static void Reset()
        {
            Ensure();
            _items[ActiveIndex] = new UILayoutPresetData();
            Save();
        }
    }
}
