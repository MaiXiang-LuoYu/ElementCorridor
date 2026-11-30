// ============================================================
// RuntimeAutoPlayer.cs —— 运行时自动对局（仅 Editor）
// 进入 Play 模式后自动模拟真实点击：选元素 → 出牌 → 结束回合
// → 奖励 → Boss 商店 → 直到 6 Boss 通关或失败，记录结果。
// ============================================================
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class RuntimeAutoPlayer : MonoBehaviour
    {
        public bool run;
        const string FlagPath = "F:/Unity/shots/auto.flag";
        const string ResultPath = "F:/Unity/shots/auto_result.txt";
        StreamWriter _log;
        int _iter;
        bool _done;

        IEnumerator Start()
        {
            if (!run && File.Exists(FlagPath)) run = true;
            if (!run) yield break;

            _log = new StreamWriter(ResultPath, false);
            Log("auto play start");

            var gm = GameManager.I;
            var ui = FindFirstObjectByType<UIManager>();

            // 主菜单 → 开始
            ui.menuStartButton.onClick.Invoke();
            yield return Wait(0.4f);

            // 选元素：第一张（火）
            PickFirst(ui.pickChoices);
            yield return Wait(0.8f);

            while (!_done && _iter < 4000)
            {
                _iter++;
                yield return AutoStep(gm, ui);
                yield return null;
            }

            yield return Wait(0.5f);
            Log("auto play end, done=" + _done + " iterations=" + _iter);
            _log.Close();
            File.WriteAllText("F:/Unity/shots/auto_done.flag", _done ? "done" : "incomplete");
            EditorApplication.ExitPlaymode();
        }

        IEnumerator AutoStep(GameManager gm, UIManager ui)
        {
            // 结算界面
            if (ui.endScreen.activeSelf)
            {
                Log("end screen reached: " + ui.endTitle.text);
                _done = true;
                yield break;
            }

            // 奖励界面：选第一张
            if (ui.rewardScreen.activeSelf)
            {
                Log("reward: pick first");
                PickFirst(ui.rewardChoices);
                yield return Wait(0.5f);
                yield break;
            }

            // 商店界面（Boss 前临时商店）：直接离开
            if (ui.shopScreen.activeSelf)
            {
                Log("shop: leave");
                ui.shopLeaveButton.onClick.Invoke();
                yield return Wait(0.5f);
                yield break;
            }

            // 战斗界面
            if (ui.battleScreen.activeSelf)
            {
                if (IsBusy(gm)) { yield return Wait(0.1f); yield break; }

                int enemyCount = 0;
                foreach (var e in ui.enemyContainer.GetComponentsInChildren<EnemyView>())
                    if (e.state.IsAlive()) enemyCount++;
                float hpRatio = (float)gm.Battle.player.hp / gm.Battle.player.maxHp;

                CardView card = ChooseCard(ui, hpRatio, enemyCount);

                if (card == null)
                {
                    // 无可用卡：结束回合
                    Log("end turn (room " + ui.roomText.text + ")");
                    ui.endTurnButton.onClick.Invoke();
                    yield return Wait(0.6f);
                    yield break;
                }

                if (!card.data.NeedsTarget())
                {
                    Log("play " + card.data.cardName + " (no target)");
                    gm.OnCardClick(card);
                }
                else
                {
                    // 优先攻击 hp 最低的敌人（快速减员，减少受击次数）
                    EnemyView enemy = null;
                    foreach (var e in ui.enemyContainer.GetComponentsInChildren<EnemyView>())
                        if (e.state.IsAlive() && (enemy == null || e.state.hp < enemy.state.hp))
                            enemy = e;
                    if (enemy == null) { yield break; }
                    Log("play " + card.data.cardName + " -> " + enemy.state.name +
                        " hp=" + enemy.state.hp + " handCount=" + ui.handContainer.childCount);
                    gm.OnCardClick(card);
                    yield return Wait(0.15f);
                    gm.OnEnemyClick(enemy);
                }
                yield return Wait(0.2f);
            }
        }

        static void PickFirst(RectTransform container)
        {
            var btn = container.GetComponentInChildren<Button>();
            if (btn != null) btn.onClick.Invoke();
        }

        static CardView ChooseCard(UIManager ui, float hpRatio, int enemyCount)
        {
            CardView best = null;
            int bestScore = -1;
            foreach (var c in ui.handContainer.GetComponentsInChildren<CardView>())
            {
                if (!c.available) continue;
                int score = 10;
                if (c.data.cardType == CardType.Defense || c.data.cardType == CardType.Recover)
                    score = hpRatio < 0.5f ? 100 : 4;
                else if (c.data.fullAoe && enemyCount >= 2)
                    score = 80;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        static bool IsBusy(GameManager gm)
        {
            var f = typeof(GameManager).GetField("_busy",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return f != null && (bool)f.GetValue(gm);
        }

        IEnumerator Wait(float s)
        {
            float t = 0;
            while (t < s) { t += Time.deltaTime; yield return null; }
        }

        void Log(string s)
        {
            _log?.WriteLine(_iter + ": " + s);
        }
    }
}
#endif
