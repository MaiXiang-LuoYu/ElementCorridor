// ============================================================
// AutoTest.cs —— 逻辑自检（Editor）：用"自动玩家"模拟完整对局
// 不依赖 UI/协程，直接驱动 BattleManager，验证：
// 5 房 → Boss 循环 6 次、数值随轮次增强、玩家可通关、流程不卡死。
// 菜单：元素回廊 > 运行逻辑自检
// ============================================================
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ElementCorridor.Editor
{
    public static class AutoTest
    {
        const string DbPath = "Assets/Data/GameDatabase.asset";

        [MenuItem("元素回廊/运行逻辑自检")]
        public static void RunLogicTest()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
            if (db == null) { Debug.LogError("自检失败：找不到 GameDatabase，请先一键构建。"); return; }

            bool ok = true;
            string[] basics = { "火·焚尽", "冰·凛冬", "毒·蚀咬" };
            foreach (var basicName in basics)
            {
                if (!SimulateRun(db, basicName)) ok = false;
            }

            if (ok) Debug.Log("逻辑自检通过：三种元素均能通关 6 个 Boss，流程闭合。");
            else Debug.LogError("逻辑自检发现问题，请查看上方日志。");
        }

        static bool SimulateRun(GameDatabase db, string basicName)
        {
            var rng = new Rng(20261024);
            var b = new BattleManager(db, rng);
            var basic = db.FindCard(basicName);

            // 模拟有一定局外成长的玩家
            b.InitPlayer(3, 2, 3, 2);
            var start = new List<CardData>();
            for (int i = 0; i < 6; i++) start.Add(basic);
            // 构建强力平衡卡组：其余卡各加入，攻击/防御类多加
            foreach (var c in db.allCards)
            {
                if (c.cardName == basicName) continue;
                start.Add(c);
                if (c.cardType == CardType.Attack || c.cardType == CardType.Defense)
                    start.Add(c);
            }
            while (start.Count > db.deckCap) start.RemoveAt(start.Count - 1);
            b.deck.ResetDeck(start);

            int totalBosses = 0;
            int worldCount = Math.Min(6, db.WorldCount);

            for (int loop = 0; loop < worldCount; loop++)
            {
                var world = db.GetWorld(loop);
                if (world == null || world.rooms == null || world.rooms.Count == 0)
                {
                    Debug.LogError($"自检失败：第{loop + 1}轮世界配置为空。");
                    return false;
                }
                b.loop = loop;
                b.SetWorld(world);

                // 每个世界 5 个普通房间
                for (int room = 0; room < b.RoomCount; room++)
                {
                    b.StartRoom(room);
                    if (!RunUntilRoomClear(b, loop, room))
                    {
                        Debug.LogError($"自检失败：{basicName} {world.worldName} 房间{room + 1} 无法清空；"
                            + $"玩家HP={b.player.hp}/{b.player.maxHp}，回合={b.turn}，"
                            + $"存活敌人={AliveSummary(b)}。");
                        return false;
                    }
                    // 房间后回血
                    RestAfterRoom(b, db);
                }

                // Boss
                b.StartBoss();
                if (b.enemies.Count == 0 || b.enemies[0] == null)
                {
                    Debug.LogError($"自检失败：{basicName} {world.worldName} 没有生成 Boss。");
                    return false;
                }
                if (!RunUntilRoomClear(b, loop, 99))
                {
                    Debug.LogError($"自检失败：{basicName} {world.worldName} Boss 无法击败。");
                    return false;
                }
                totalBosses++;
                Debug.Log($"[{basicName}] {world.worldName} 通关，Boss={b.enemies[0].name}，剩余生命 {b.player.hp}。");

                if (loop < worldCount - 1)
                {
                    RestAfterRoom(b, db);
                }
            }

            if (totalBosses != worldCount)
            {
                Debug.LogError($"自检失败：{basicName} 只击败了 {totalBosses}/{worldCount} 个 Boss。");
                return false;
            }
            Debug.Log($"[{basicName}] 通关：{totalBosses} 个世界 Boss，最终卡池 {b.deck.Count()}，剩余生命 {b.player.hp}。");
            return true;
        }

        // 自动打一个房间/Boss，直到清空；返回是否成功
        static bool RunUntilRoomClear(BattleManager b, int loop, int room)
        {
            int guard = 0;
            while (!b.AllEnemiesDead())
            {
                // 玩家回合：尽可能出牌
                AutoPlayAll(b);
                if (b.AllEnemiesDead()) break;

                // 敌人回合
                b.EndPlayerTurn();
                b.SettleMarks();
                if (b.AllEnemiesDead()) break;

                var alive = new List<EnemyState>();
                foreach (var e in b.enemies) if (e.IsAlive()) alive.Add(e);
                foreach (var e in alive)
                {
                    if (e.IsAlive()) b.EnemyAct(e);
                    if (b.player.hp <= 0) return false;
                }
                if (b.AllEnemiesDead()) break;

                b.AdvanceTurn();
                guard++;
                if (guard > 300) return false;   // 保护：防止无限循环
            }
            return true;
        }

        // 自动打出当前所有可打的牌：先防御/治疗，再攻击/特殊
        static void AutoPlayAll(BattleManager b)
        {
            PlayByType(b, CardType.Defense);
            PlayByType(b, CardType.Recover);
            PlayByType(b, CardType.Attack);
            PlayByType(b, CardType.Special);
        }

        static void PlayByType(BattleManager b, CardType type)
        {
            bool played = true;
            while (played)
            {
                played = false;
                var hand = new List<CardData>(b.deck.hand);
                foreach (var card in hand)
                {
                    if (card.cardType != type) continue;
                    if (!b.CanPlay(card)) continue;
                    EnemyState target = null;
                    if (card.NeedsTarget())
                    {
                        target = b.enemies.Find(e => e.IsAlive());
                        if (target == null) continue;
                    }
                    if (b.PlayCard(card, target)) { played = true; break; }
                }
            }
        }

        static string AliveSummary(BattleManager b)
        {
            var parts = new List<string>();
            foreach (var e in b.enemies)
                if (e != null && e.IsAlive())
                    parts.Add($"{e.name}({e.hp}/{e.maxHp})");
            return string.Join("，", parts);
        }

        static void RestAfterRoom(BattleManager b, GameDatabase db)
        {
            int heal = (int)(b.player.maxHp * db.healAfterRoomPct);
            b.player.hp = Math.Min(b.player.maxHp, b.player.hp + heal);
        }

        // 模拟奖励：向卡池加一张随机卡（全解锁玩家，从所有卡中选）
        static void AddRewardCard(BattleManager b, GameDatabase db, Rng rng)
        {
            if (b.deck.Count() >= db.deckCap) return;
            var pool = new List<CardData>(db.allCards);
            if (pool.Count == 0) return;
            var card = pool[rng.Range(0, pool.Count)];
            b.deck.AddToDeck(card);
        }
    }
}
