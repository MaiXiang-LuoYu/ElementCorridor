// ============================================================
// BattleManager.cs —— 战斗主控（纯逻辑），对应 playCard / enemyTurn /
// runEnemyActions / startRoom / startBoss / hitPlayer 等。
// 时序由表现层（GameManager 协程）编排；本类只做即时结算并抛事件。
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor
{
    public class BattleManager
    {
        public GameDatabase db;
        public PlayerState player;
        public List<EnemyState> enemies = new List<EnemyState>();
        public DeckManager deck;
        public ReactionSystem reactions;
        public Rng rng;

        public int roomIndex;
        public int turn = 1;
        public bool isBossRoom;
        public int loop;          // 第几轮（0~5），用于数值增强
        public WorldConfig world; // 当前世界；为空时回退到 db.rooms / db.bossData

        public int RoomCount
        {
            get
            {
                if (world != null && world.rooms != null && world.rooms.Count > 0)
                    return world.rooms.Count;
                return db.rooms != null ? db.rooms.Count : 0;
            }
        }

        public void SetWorld(WorldConfig w)
        {
            world = w;
        }

        // ---- 表现层订阅的事件 ----
        public event Action<CardData, EnemyState> CardPlayed;
        public event Action<EnemyState, int, ElementType> Damage;
        public event Action<EnemyState, ElementType> MarkApplied;
        public event Action<ReactionResult> Reaction;
        public event Action<int> Shield;
        public event Action<int> Heal;
        public event Action<int, bool> PlayerHit;
        public event Action<EnemyState, int> EnemyHeal;
        public event Action<EnemyState, int> EnemyFortify;
        public event Action<EnemyState, int> EnemyBuff;
        public event Action<EnemyState, bool> BossActed;
        public event Action<EnemyState> EnemyEvaded;
        public event Action<EnemyState, string> BossPhase;
        public event Action PlayerDied;

        public BattleManager(GameDatabase db, Rng rng)
        {
            this.db = db;
            this.rng = rng;
            player = new PlayerState();
            deck = new DeckManager(db.deckCap);
            reactions = new ReactionSystem(enemies, db.imprintTurns, db.reactions);
        }

        // ===== 数值倍率（多轮增强）=====
        public float HpMult()
        {
            return 1f + 0.2f * loop;
        }

        public float AtkMult()
        {
            return 1f + 0.1f * loop;
        }

        // ===== 开局初始化玩家 =====
        public void InitPlayer(int life, int ap, int dmg, int draw)
        {
            player.Init(db, life, ap, dmg, draw);
        }

        // ===== 生成敌人 =====
        EnemyState BuildEnemy(EnemyData data, int hpOverride, float extraHpMult)
        {
            int baseHp = hpOverride > 0 ? hpOverride : data.hp;
            int hp = (int)Math.Round(baseHp * HpMult() * extraHpMult);
            int atk = (int)Math.Round(data.attack * AtkMult());
            return new EnemyState
            {
                name = data.enemyName,
                faction = data.faction,
                role = data.role,
                source = data,
                hp = hp,
                maxHp = hp,
                atk = atk,
                baseAtk = atk,
                def = data.defense,
                baseDef = data.defense,
                armor = data.armor,
                intent = data.intent,
                specialIntent = data.specialIntent,
                specialInterval = data.specialInterval > 0 ? data.specialInterval : 99,
                specialValue = data.specialValue,
                specialMultPct = data.specialMultPct,
                specialTimer = 0,
                passive = data.passive,
                passiveValue = data.passiveValue,
                phase2HpPct = data.phase2HpPct,
                phase2AtkBonus = data.phase2AtkBonus,
                phase2ArmorBonus = data.phase2ArmorBonus,
            };
        }

        // ===== 进入普通房间 =====
        public void StartRoom(int idx)
        {
            isBossRoom = false;
            List<RoomConfig> rooms = (world != null && world.rooms != null && world.rooms.Count > 0)
                ? world.rooms : db.rooms;
            if (rooms == null || rooms.Count == 0)
            {
                enemies.Clear();
                return;
            }
            idx = Math.Max(0, Math.Min(idx, rooms.Count - 1));
            RoomConfig room = rooms[idx];
            enemies.Clear();
            float eliteMult = room.elite ? 1.15f : 1f;
            foreach (var spawn in room.spawns)
            {
                if (spawn == null || spawn.enemy == null) continue;
                var e = BuildEnemy(spawn.enemy, spawn.hpOverride, eliteMult);
                if (room.elite) e.elite = true;
                enemies.Add(e);
            }
            roomIndex = idx;
            turn = 1;
            player.RefreshAp();
            deck.DrawHand(rng, player.DrawCount(db));
        }

        // ===== 进入 Boss 房 =====
        public void StartBoss()
        {
            isBossRoom = true;
            enemies.Clear();
            EnemyData data = world != null && world.boss != null ? world.boss : db.bossData;
            int baseHp = world != null && world.bossHp > 0
                ? world.bossHp
                : (data != null ? data.hp : db.bossHp);
            int hp = (int)Math.Round(baseHp * db.bossMult * HpMult());
            int atk = (int)Math.Round((data != null ? data.attack : db.bossAttack) * AtkMult());
            var boss = new EnemyState
            {
                name = data != null ? data.enemyName : "元素领主·灾厄",
                faction = data != null ? data.faction : EnemyFaction.Dark,
                role = EnemyRole.Boss,
                source = data,
                hp = hp,
                maxHp = hp,
                atk = atk,
                baseAtk = atk,
                def = data != null ? data.defense : db.bossDefense,
                baseDef = data != null ? data.defense : db.bossDefense,
                armor = data != null ? data.armor : db.bossArmor,
                intent = data != null ? data.intent : IntentType.Attack,
                elite = true,
                isBoss = true,
                specialIntent = data != null && data.specialIntent != IntentType.Attack
                    ? data.specialIntent : IntentType.Charge,
                specialInterval = data != null && data.specialInterval > 0
                    ? data.specialInterval
                    : db.bossWaveInterval,
                specialValue = data != null ? data.specialValue : 0,
                specialMultPct = data != null && data.specialMultPct > 0
                    ? data.specialMultPct : 200,
                specialTimer = 0,
                passive = data != null ? data.passive : EnemyPassive.None,
                passiveValue = data != null ? data.passiveValue : 0,
                phase2HpPct = data != null ? data.phase2HpPct : 50,
                phase2AtkBonus = data != null ? data.phase2AtkBonus : 0,
                phase2ArmorBonus = data != null ? data.phase2ArmorBonus : 0,
            };
            enemies.Add(boss);
            roomIndex = RoomCount;
            turn = 1;
            player.RefreshAp();
            deck.DrawHand(rng, player.DrawCount(db));
        }

        // ===== 是否可打出 =====
        public bool CanPlay(CardData card)
        {
            return card != null && player.ap >= card.ap;
        }

        // ===== 打出一张牌 =====
        public bool PlayCard(CardData card, EnemyState target)
        {
            if (!CanPlay(card)) return false;
            if (card.NeedsTarget() && target == null) return false;

            player.ap -= card.ap;
            float mult = player.DamageMult();

            // 伤害
            if (card.damage > 0 && target != null)
            {
                DealDamage(target, card.damage, mult, card.element);
                // 范围
                if (card.fullAoe)
                {
                    foreach (var o in AliveOthers(target))
                        DealDamage(o, card.damage, mult, card.element);
                }
                else if (card.extraTargets > 0)
                {
                    var others = AliveOthers(target);
                    int n = Math.Min(card.extraTargets, others.Count);
                    for (int i = 0; i < n; i++)
                        DealDamage(others[i], card.damage, mult, card.element);
                }
            }

            // 印记
            if (card.mark != ElementType.None && target != null)
            {
                target.AddMark(card.mark, db.imprintTurns);
                if (card.mark == ElementType.Ice)
                    target.stunned = Math.Max(target.stunned, 1);   // 冰印记立即冻结 1 次
                MarkApplied?.Invoke(target, card.mark);
            }

            // 中毒层数
            if (card.poisonStacks > 0 && target != null)
            {
                for (int i = 0; i < card.poisonStacks; i++)
                    target.AddMark(ElementType.Poison, db.imprintTurns);
                MarkApplied?.Invoke(target, ElementType.Poison);
            }

            // 引爆（雷/风）
            if (card.trigger && target != null)
            {
                var result = reactions.TryReaction(target, card.element);
                if (result != null)
                {
                    Reaction?.Invoke(result);
                }
                else
                {
                    // 无印记可引爆 → 给目标挂雷/风印记（如感电：之后受伤 +10%）
                    target.AddMark(card.element, db.imprintTurns);
                    MarkApplied?.Invoke(target, card.element);
                }
            }

            // 护盾
            if (card.shield > 0)
            {
                player.shield += card.shield;
                Shield?.Invoke(card.shield);
            }

            // 回复
            if (card.heal > 0)
            {
                player.hp = Math.Min(player.maxHp, player.hp + card.heal);
                Heal?.Invoke(card.heal);
            }

            deck.RemoveFromHand(card);
            CardPlayed?.Invoke(card, target);
            return true;
        }

        void DealDamage(EnemyState target, int baseDmg, float mult, ElementType el)
        {
            if (target == null || !target.IsAlive()) return;

            // 风：按概率完全闪避一张卡的这次命中
            if (target.passive == EnemyPassive.Gale
                && target.passiveValue > 0
                && rng.Range(0, 100) < target.passiveValue)
            {
                EnemyEvaded?.Invoke(target);
                return;
            }

            int dmg = (int)Math.Round(baseDmg * mult);
            if (target.HasMark(ElementType.Thunder)) dmg = (int)Math.Round(dmg * 1.1f); // 感电 +10%
            if (target.armor > 0)
            {
                int reduction = Math.Min(target.armor, dmg / 2);  // 护甲最多减伤一半
                dmg = Math.Max(1, dmg - reduction);
            }
            target.hp -= dmg;
            Damage?.Invoke(target, dmg, el);

            // 雷：被卡牌命中时反伤
            if (target.passive == EnemyPassive.Static && target.passiveValue > 0 && target.IsAlive())
            {
                HitPlayer(target.passiveValue, false);
            }

            CheckPhase(target);
        }

        List<EnemyState> AliveOthers(EnemyState self)
        {
            var list = new List<EnemyState>();
            foreach (var e in enemies)
                if (e != self && e.IsAlive()) list.Add(e);
            return list;
        }

        // ===== Boss 二阶段 =====
        public void CheckPhase(EnemyState e)
        {
            if (e == null || !e.isBoss || e.phase2 || !e.IsAlive()) return;
            if (e.phase2HpPct <= 0) return;
            if (e.hp > e.maxHp * e.phase2HpPct / 100f) return;

            e.phase2 = true;
            e.atk += e.phase2AtkBonus;
            e.armor += e.phase2ArmorBonus;
            if (e.specialInterval > 1) e.specialInterval--;
            BossPhase?.Invoke(e,
                "进入二阶段：攻击 +" + e.phase2AtkBonus
                + (e.phase2ArmorBonus > 0 ? "，护甲 +" + e.phase2ArmorBonus : ""));
        }

        void CheckAllPhases()
        {
            foreach (var e in enemies)
                CheckPhase(e);
        }

        // ===== 玩家结束回合：敌人印记先 -1 =====
        public void EndPlayerTurn()
        {
            foreach (var e in enemies)
                if (e.IsAlive()) e.TickMarks();
        }

        // ===== 敌人回合开始：结算灼烧 / 中毒，返回受影响敌人（供特效）=====
        public List<KeyValuePair<EnemyState, int>> SettleMarks()
        {
            var list = new List<KeyValuePair<EnemyState, int>>();
            foreach (var e in enemies)
            {
                if (!e.IsAlive()) continue;
                int dmg = 0;
                if (e.HasMark(ElementType.Fire)) dmg += e.fireMarkDamage;
                if (e.HasMark(ElementType.Poison))
                    dmg += (int)Math.Round(e.GetMark(ElementType.Poison).stacks
                        * ElementMeta.PoisonMarkDmgPerStack * e.poisonMarkMult);
                if (dmg > 0)
                {
                    e.hp -= dmg;
                    list.Add(new KeyValuePair<EnemyState, int>(e, dmg));
                }
            }
            CheckAllPhases();
            return list;
        }

        // ===== 单个敌人行动；返回它是否还活着 =====
        public bool EnemyAct(EnemyState e)
        {
            if (!e.IsAlive()) return false;

            if (e.stunned > 0)
            {
                e.stunned--;
                return true;  // 被冻结，跳过
            }

            e.specialTimer++;
            bool useSpecial = e.specialTimer >= e.specialInterval && e.specialIntent != IntentType.Attack;

            if (useSpecial)
            {
                e.specialTimer = 0;
                switch (e.specialIntent)
                {
                    case IntentType.MultiStrike:
                        int hits = Math.Max(1, e.specialValue);
                        for (int i = 0; i < hits; i++)
                        {
                            int md = (int)Math.Round(e.atk * 0.6f * rng.FloatRange(0.9f, 1.1f));
                            HitPlayerFrom(e, md, false);
                        }
                        break;
                    case IntentType.Heal:
                        e.hp = Math.Min(e.maxHp, e.hp + e.specialValue);
                        EnemyHeal?.Invoke(e, e.specialValue);
                        break;
                    case IntentType.Charge:
                        int cd = (int)Math.Round(e.atk * (e.specialMultPct / 100f));
                        HitPlayerFrom(e, cd, true);
                        if (e.isBoss) BossActed?.Invoke(e, true);
                        break;
                    case IntentType.Fortify:
                        e.armor += e.specialValue;
                        EnemyFortify?.Invoke(e, e.specialValue);
                        break;
                    case IntentType.Buff:
                        e.atk += e.specialValue;
                        EnemyBuff?.Invoke(e, e.specialValue);
                        break;
                    default:
                        NormalAttack(e);
                        break;
                }
            }
            else
            {
                NormalAttack(e);
                if (e.isBoss) BossActed?.Invoke(e, false);
            }

            ApplyPassiveAfterAct(e);
            return e.IsAlive();
        }

        // 火/水/岩的“行动后”被动；雷/风在受击时结算，暗在造成伤害时结算
        void ApplyPassiveAfterAct(EnemyState e)
        {
            if (!e.IsAlive()) return;
            switch (e.passive)
            {
                case EnemyPassive.Ember:
                    if (e.passiveValue > 0 && e.atk < e.baseAtk + 10)
                    {
                        e.atk += e.passiveValue;
                        EnemyBuff?.Invoke(e, e.passiveValue);
                    }
                    break;
                case EnemyPassive.Tide:
                    if (e.passiveValue > 0 && e.hp < e.maxHp * 0.6f)
                    {
                        int heal = Math.Max(1, e.maxHp * e.passiveValue / 100);
                        e.hp = Math.Min(e.maxHp, e.hp + heal);
                        EnemyHeal?.Invoke(e, heal);
                    }
                    break;
                case EnemyPassive.Bulwark:
                    if (e.passiveValue > 0 && e.armor < e.maxHp / 2)
                    {
                        e.armor += e.passiveValue;
                        EnemyFortify?.Invoke(e, e.passiveValue);
                    }
                    break;
            }
        }

        void NormalAttack(EnemyState e)
        {
            int dmg = (int)Math.Round(e.atk * rng.FloatRange(0.9f, 1.1f));
            HitPlayerFrom(e, dmg, false);
        }

        // 暗：对残血玩家伤害 +25%
        void HitPlayerFrom(EnemyState e, int dmg, bool heavy)
        {
            if (e != null && e.passive == EnemyPassive.Dread
                && player.hp < player.maxHp * 0.5f)
            {
                dmg = (int)Math.Round(dmg * 1.25f);
            }
            HitPlayer(dmg, heavy);
        }

        // ===== 玩家受击（护盾优先）=====
        void HitPlayer(int dmg, bool heavy)
        {
            int rem = dmg;
            if (player.shield > 0)
            {
                int absorbed = Math.Min(player.shield, rem);
                player.shield -= absorbed;
                rem -= absorbed;
            }
            player.hp -= rem;
            PlayerHit?.Invoke(dmg, heavy);
            if (player.hp <= 0)
            {
                player.hp = 0;
                PlayerDied?.Invoke();
            }
        }

        // ===== 进入下一回合 =====
        public void AdvanceTurn()
        {
            turn++;
            player.RefreshAp();
            deck.DrawHand(rng, player.DrawCount(db));
        }

        public bool AllEnemiesDead()
        {
            return enemies.TrueForAll(e => !e.IsAlive());
        }
    }
}
