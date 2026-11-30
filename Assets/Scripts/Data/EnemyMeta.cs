// ============================================================
// EnemyMeta.cs —— 六面世界敌人的显示名称与主题色
// ============================================================
using UnityEngine;

namespace ElementCorridor
{
    public static class EnemyMeta
    {
        public static string FactionName(EnemyFaction f)
        {
            switch (f)
            {
                case EnemyFaction.Fire: return "火";
                case EnemyFaction.Water: return "水";
                case EnemyFaction.Thunder: return "雷";
                case EnemyFaction.Wind: return "风";
                case EnemyFaction.Rock: return "岩";
                case EnemyFaction.Dark: return "暗";
                default: return "无";
            }
        }

        public static string WorldName(EnemyFaction f)
        {
            switch (f)
            {
                case EnemyFaction.Fire: return "火之回廊";
                case EnemyFaction.Water: return "水之回廊";
                case EnemyFaction.Thunder: return "雷之回廊";
                case EnemyFaction.Wind: return "风之回廊";
                case EnemyFaction.Rock: return "岩之回廊";
                case EnemyFaction.Dark: return "暗之回廊";
                default: return "回廊";
            }
        }

        public static string RoleName(EnemyRole r)
        {
            switch (r)
            {
                case EnemyRole.Elite: return "精英";
                case EnemyRole.Boss: return "BOSS";
                default: return "普通";
            }
        }

        public static string Tag(EnemyState e)
        {
            if (e == null) return "";
            string tag = FactionName(e.faction);
            if (e.isBoss) tag += "·BOSS";
            else if (e.elite) tag += "·精英";
            return tag;
        }

        public static Color FactionColor(EnemyFaction f)
        {
            switch (f)
            {
                case EnemyFaction.Fire: return new Color(1f, 0.38f, 0.22f);
                case EnemyFaction.Water: return new Color(0.28f, 0.72f, 1f);
                case EnemyFaction.Thunder: return new Color(0.82f, 0.55f, 1f);
                case EnemyFaction.Wind: return new Color(0.42f, 0.95f, 0.72f);
                case EnemyFaction.Rock: return new Color(0.86f, 0.68f, 0.36f);
                case EnemyFaction.Dark: return new Color(0.72f, 0.4f, 0.95f);
                default: return Color.gray;
            }
        }

        public static string PassiveName(EnemyPassive p)
        {
            switch (p)
            {
                case EnemyPassive.Ember: return "余烬";
                case EnemyPassive.Tide: return "潮汐";
                case EnemyPassive.Static: return "电场";
                case EnemyPassive.Gale: return "疾风";
                case EnemyPassive.Bulwark: return "壁垒";
                case EnemyPassive.Dread: return "恐惧";
                default: return "";
            }
        }

        public static string PassiveDesc(EnemyState e)
        {
            if (e == null || e.passive == EnemyPassive.None) return "";
            switch (e.passive)
            {
                case EnemyPassive.Ember: return "每次行动后攻击 +" + e.passiveValue;
                case EnemyPassive.Tide: return "行动后若生命低于60%，回复" + e.passiveValue + "%最大生命";
                case EnemyPassive.Static: return "被卡牌命中时反伤 " + e.passiveValue;
                case EnemyPassive.Gale: return e.passiveValue + "% 概率闪避卡牌伤害";
                case EnemyPassive.Bulwark: return "每次行动后获得 " + e.passiveValue + " 护甲";
                case EnemyPassive.Dread: return "对生命低于50%的玩家伤害 +25%";
                default: return "";
            }
        }
    }
}
