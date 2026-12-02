// ============================================================
// GameManager.cs —— 总控（MonoBehaviour 单例），连接逻辑与 UI
// 负责：状态机、6 循环、出牌交互（点击/拖拽）、敌人回合协程、
// 奖励、商店（局外/Boss前）、背包、简介切换、Esc 暂停、结算。
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public GameDatabase database;
        public BattleManager Battle { get { return _battle; } }

        UIManager _ui;
        SfxManager _sfx;
        FxManager _fx;

        BattleManager _battle;
        SaveData _save;
        Rng _rng;

        int _loop;
        CardView _pendingCard;
        EnemyView _selectedTarget;
        bool _detailMode;
        bool _busy;
        bool _bossJustKilled;
        bool _runEnded;

        readonly List<EnemyView> _enemyViews = new List<EnemyView>();
        readonly List<CardView> _handViews = new List<CardView>();
        PlayerView _playerView;

        // 拖拽临时状态
        RectTransform _dragOriginal;
        int _dragIndex;
        EnemyView _dragTarget;

        void Awake()
        {
            I = this;
            EnsureSystems();
        }

        void Start()
        {
            SettingsManager.Load();
            _ui.Build();
            _fx.SetShakeRoot(_ui.shakeRoot);
            _fx.fxLayer = _ui.fxLayer;
            _save = SaveManager.Load();
            BindButtons();
            UpdateAsh();
            _ui.ShowOnly(_ui.menuScreen);
        }

        void EnsureSystems()
        {
            _sfx = gameObject.GetComponent<SfxManager>();
            if (_sfx == null) _sfx = gameObject.AddComponent<SfxManager>();
            _fx = gameObject.GetComponent<FxManager>();
            if (_fx == null) _fx = gameObject.AddComponent<FxManager>();
            _ui = gameObject.GetComponent<UIManager>();
            if (_ui == null) _ui = gameObject.AddComponent<UIManager>();
        }

        // ===== 按钮绑定 =====
        void BindButtons()
        {
            _ui.menuStartButton.onClick.AddListener(OpenPick);
            _ui.menuShopButton.onClick.AddListener(OpenMetaShop);
            _ui.menuSettingsButton.onClick.AddListener(OpenSettings);

            _ui.settingsBackButton.onClick.AddListener(CloseSettings);
            _ui.settingsFullscreenButton.onClick.AddListener(ToggleFullscreen);
            _ui.settingsMuteButton.onClick.AddListener(ToggleMute);
            _ui.settingsResolutionDropdown.onValueChanged.AddListener(ChangeResolution);
            _ui.settingsVolumeMinus.onClick.AddListener(() => ChangeVolume(-0.1f));
            _ui.settingsVolumePlus.onClick.AddListener(() => ChangeVolume(0.1f));
            _ui.settingsFontMinus.onClick.AddListener(() => ChangeFont(-0.05f));
            _ui.settingsFontPlus.onClick.AddListener(() => ChangeFont(0.05f));
            _ui.settingsEnemyMinus.onClick.AddListener(() => ChangeEnemyScale(-0.05f));
            _ui.settingsEnemyPlus.onClick.AddListener(() => ChangeEnemyScale(0.05f));
            _ui.settingsPlayerMinus.onClick.AddListener(() => ChangePlayerScale(-0.05f));
            _ui.settingsPlayerPlus.onClick.AddListener(() => ChangePlayerScale(0.05f));
            _ui.settingsLayoutDropdown.onValueChanged.AddListener(SelectUILayout);
            _ui.settingsLayoutSaveButton.onClick.AddListener(SaveUILayout);
            _ui.settingsLayoutResetButton.onClick.AddListener(ResetUILayout);
            _ui.settingsLayoutPlayerLeft.onClick.AddListener(() => NudgeUILayout(0, new Vector2(-0.02f, 0f)));
            _ui.settingsLayoutPlayerRight.onClick.AddListener(() => NudgeUILayout(0, new Vector2(0.02f, 0f)));
            _ui.settingsLayoutEnemyLeft.onClick.AddListener(() => NudgeUILayout(1, new Vector2(-0.02f, 0f)));
            _ui.settingsLayoutEnemyRight.onClick.AddListener(() => NudgeUILayout(1, new Vector2(0.02f, 0f)));
            _ui.settingsLayoutHandLeft.onClick.AddListener(() => NudgeUILayout(2, new Vector2(-0.02f, 0f)));
            _ui.settingsLayoutHandRight.onClick.AddListener(() => NudgeUILayout(2, new Vector2(0.02f, 0f)));

            _ui.endTurnButton.onClick.AddListener(OnEndTurn);
            _ui.bagButton.onClick.AddListener(OpenBag);
            _ui.descToggleButton.onClick.AddListener(ToggleDesc);
            _ui.shopLeaveButton.onClick.AddListener(LeaveShop);

            _ui.endRestartButton.onClick.AddListener(Restart);
            _ui.endMenuButton.onClick.AddListener(BackToMenu);

            _ui.pauseContinueButton.onClick.AddListener(ClosePause);
            _ui.pauseSettingsButton.onClick.AddListener(OpenSettingsFromPause);
            _ui.pauseRestartButton.onClick.AddListener(Restart);
            _ui.pauseMenuButton.onClick.AddListener(BackToMenu);
            _ui.pauseQuitButton.onClick.AddListener(QuitGame);
        }

        // ===== 选元素 =====
        void OpenPick()
        {
            _sfx.Click();
            ClearContainer(_ui.pickChoices);
            string[] basics = { "火·焚尽", "冰·凛冬", "毒·蚀咬" };
            foreach (var name in basics)
            {
                var card = database.FindCard(name);
                var go = new GameObject("pick_" + name, typeof(RectTransform));
                go.transform.SetParent(_ui.pickChoices, false);
                var cv = go.AddComponent<CardView>();
                // 选元素界面用简短描述，避免长文本溢出卡面
                cv.Init(this, card, true, false);
                var captured = card;
                var btn = go.AddComponent<Button>();
                go.AddComponent<UiInteractionFeedback>();
                btn.onClick.AddListener(() => StartRun(captured));
            }
            _ui.ShowOnly(_ui.pickScreen);
        }

        // ===== 开始一局 =====
        void StartRun(CardData basicCard)
        {
            _sfx.Card();
            _loop = 0;
            _runEnded = false;
            _rng = new Rng((uint)Random.Range(1, int.MaxValue));
            _battle = new BattleManager(database, _rng);
            _battle.loop = 0;
            _battle.SetWorld(database.GetWorld(0));
            SubscribeBattle(_battle);

            _battle.InitPlayer(
                _save.upgrades.life, _save.upgrades.ap,
                _save.upgrades.dmg, _save.upgrades.draw);

            var start = new List<CardData>();
            for (int i = 0; i < 5; i++) start.Add(basicCard);
            _battle.deck.ResetDeck(start);

            _battle.StartRoom(0);
            _ui.ShowOnly(_ui.battleScreen);
            RefreshBattle();
        }

        // ===== 战斗事件订阅 =====
        void SubscribeBattle(BattleManager b)
        {
            b.Damage += (target, dmg, el) =>
            {
                ElementType dEl = el == ElementType.None ? ElementType.Fire : el;
                Vector3 p = ViewOf(target).transform.position;
                ViewOf(target).PlayHit();
                _fx.Impact(ToFx(p), ElementMeta.GetColor(dEl), 2.4f);
                _fx.Burst(ToFx(p), ElementMeta.GetColor(dEl), 12, 1.4f);
                _fx.FloatText(ToFx(p) + Ui.V(0, 20), "-" + dmg, ElementMeta.GetColor(dEl));
                _sfx.Hit();
            };
            b.MarkApplied += (target, el) => _sfx.Mark(el);
            b.Reaction += OnReactionFx;
            b.Shield += s => _sfx.Shield();
            b.Heal += h => _sfx.Heal();
            b.PlayerHit += OnPlayerHit;
            b.EnemyHeal += (e, h) => _sfx.Heal();
            b.EnemyFortify += (e, amt) =>
            {
                _sfx.Shield();
                Vector3 p = ViewOf(e).transform.position;
                _fx.FloatText(ToFx(p), "护甲+" + amt, new Color(0.6f, 0.8f, 1f));
            };
            b.EnemyBuff += (e, amt) =>
            {
                _sfx.Mark(ElementType.Fire);
                Vector3 p = ViewOf(e).transform.position;
                _fx.FloatText(ToFx(p), "攻击+" + amt, new Color(1f, 0.6f, 0.4f));
            };
            b.EnemyEvaded += e =>
            {
                Vector3 p = ViewOf(e).transform.position;
                _fx.FloatText(ToFx(p), "闪避", new Color(0.65f, 0.95f, 0.85f));
            };
            b.BossPhase += (e, text) =>
            {
                _sfx.Reaction("阶段");
                _fx.Shake(16f, 0.45f);
                Vector3 p = ViewOf(e).transform.position;
                _fx.FloatText(ToFx(p), text, new Color(1f, 0.45f, 0.85f), true);
            };
            b.PlayerDied += OnPlayerDied;
        }

        void OnReactionFx(ReactionResult r)
        {
            _sfx.Reaction(r.name);
            _fx.Shake(14f, 0.4f);
            foreach (var e in r.affected)
            {
                Vector3 p = ViewOf(e).transform.position;
                _fx.Burst(ToFx(p), ElementMeta.GetColor(r.triggerElement), 22, 2.2f);
            }
            Vector3 mp = _playerView.transform.position;
            _fx.FloatText(ToFx(mp), r.name, new Color(0.96f, 0.78f, 0.42f), true);
        }

        void OnPlayerHit(int dmg, bool heavy)
        {
            _sfx.EnemyHit();
            _fx.Shake(heavy ? 18f : 8f, heavy ? 0.45f : 0.25f);
            if (_playerView != null) _playerView.PlayHit();
            Vector3 p = _playerView.transform.position;
            _fx.Impact(ToFx(p), new Color(1f, 0.4f, 0.4f), heavy ? 2.6f : 1.8f);
            _fx.FloatText(ToFx(p) + Ui.V(0, 60), "-" + dmg,
                heavy ? new Color(1f, 0.4f, 0.4f) : Color.white, heavy);
        }

        void OnPlayerDied()
        {
            if (_runEnded) return;
            _runEnded = true;
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            yield return new WaitForSeconds(0.6f);
            int gained = 5;
            _save.ash += gained;
            SaveManager.Save(_save);
            ShowEnd(false, "回廊吞噬了你", "本次获得余烬 " + gained + "，余烬总计 " + _save.ash);
        }

        // ===== 刷新战斗视图 =====
        void RefreshBattle()
        {
            BuildEnemies();
            if (_ui.battleEnvironment != null)
                _ui.battleEnvironment.SetWorld(_battle.world, _battle.isBossRoom);
            BuildHand();
            BuildPlayer();
            UpdateTopbar();
            _pendingCard = null;
            _selectedTarget = null;
        }

        void BuildEnemies()
        {
            ClearContainer(_ui.enemyContainer);
            _enemyViews.Clear();
            foreach (var e in _battle.enemies)
            {
                var go = new GameObject("enemy_" + e.name, typeof(RectTransform));
                go.transform.SetParent(_ui.enemyContainer, false);
                var ev = go.AddComponent<EnemyView>();
                var data = e.source != null
                    ? e.source
                    : (e.isBoss ? database.bossData : database.FindEnemy(e.name));
                ev.Init(this, e, data);
                _enemyViews.Add(ev);
            }
            LayoutEnemiesOnGround();
        }

        void LayoutEnemiesOnGround()
        {
            if (_ui.enemyContainer == null || _enemyViews.Count == 0) return;

            // Anchors are design pixels inside the right-side battlefield strip.
            // Lower y means closer to the viewer: larger, lower silhouettes read as foreground.
            int count = _enemyViews.Count;
            float[] xSlots;
            if (count == 1) xSlots = new[] { 0.68f };
            else if (count == 2) xSlots = new[] { 0.43f, 0.77f };
            else if (count == 3) xSlots = new[] { 0.25f, 0.55f, 0.83f };
            else xSlots = new[] { 0.16f, 0.38f, 0.60f, 0.82f };

            float width = _ui.enemyContainer.rect.width / Mathf.Max(Ui.S, 0.01f);
            float height = _ui.enemyContainer.rect.height / Mathf.Max(Ui.S, 0.01f);
            for (int i = 0; i < count; i++)
            {
                float slot = xSlots[Mathf.Min(i, xSlots.Length - 1)];
                float depth = count == 1 ? 0.98f : (i % 2 == 0 ? 0.78f : 0.96f);
                float y = Mathf.Lerp(height * 0.57f, height * 0.08f, depth);
                float x = Mathf.Lerp(-width * 0.42f, width * 0.42f, slot);
                float scale = Mathf.Lerp(0.70f, 1.02f, depth);
                _enemyViews[i].SetBattlePlacement(new Vector2(x, y), scale);
            }
        }

        void BuildHand()
        {
            ClearContainer(_ui.handContainer);
            _handViews.Clear();
            foreach (var c in _battle.deck.hand)
            {
                var go = new GameObject("hand_" + c.cardName, typeof(RectTransform));
                go.transform.SetParent(_ui.handContainer, false);
                var cardRt = (RectTransform)go.transform;
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                var cv = go.AddComponent<CardView>();
                bool avail = _battle.CanPlay(c) && !_busy;
                cv.Init(this, c, avail, _detailMode);
                _handViews.Add(cv);
            }
            var fan = _ui.handContainer.GetComponent<HandFanLayout>();
            if (fan != null) fan.SetCards(_handViews, _pendingCard);
        }

        void BuildPlayer()
        {
            if (_playerView == null)
            {
                var go = new GameObject("player", typeof(RectTransform));
                go.transform.SetParent(_ui.playerAnchor, false);
                _playerView = go.AddComponent<PlayerView>();
                _playerView.Init(_battle.player);
                var playerRt = (RectTransform)_playerView.transform;
                playerRt.anchorMin = new Vector2(0.5f, 0f);
                playerRt.anchorMax = new Vector2(0.5f, 0f);
                playerRt.pivot = new Vector2(0.5f, 0f);
                playerRt.anchoredPosition = Vector2.zero;
                if (database.playerPortrait != null)
                    _playerView.SetPortrait(database.playerPortrait);
            }
            _playerView.Refresh(_battle.player);
        }

        void UpdateTopbar()
        {
            if (_battle == null) return;
            string worldName = _battle.world != null ? _battle.world.worldName : "元素回廊";
            if (_ui.worldLabel != null)
            {
                if (_battle.world != null)
                {
                    _ui.worldLabel.text = _battle.world.worldName + " · " + _battle.world.subtitle;
                    _ui.worldLabel.color = EnemyMeta.FactionColor(_battle.world.faction);
                }
                else
                {
                    _ui.worldLabel.text = "";
                }
            }
            if (_battle.isBossRoom)
            {
                string bossName = _battle.world != null && _battle.world.boss != null
                    ? _battle.world.boss.enemyName : "元素领主";
                _ui.roomText.text = "BOSS " + bossName + " · 回合 " + _battle.turn;
            }
            else
            {
                _ui.roomText.text = worldName + " · 房间 "
                    + (_battle.roomIndex + 1) + "/" + _battle.RoomCount
                    + " · 回合 " + _battle.turn;
            }
        }

        void UpdateAsh()
        {
            _ui.ashText.text = "局外余烬 " + _save.ash;
        }

        // ===== 手牌点击 =====
        public void OnCardClick(CardView view)
        {
            if (_busy) return;
            if (!view.data.NeedsTarget())
            {
                DoPlayCard(view, null);
                return;
            }
            if (_pendingCard == view)
            {
                _pendingCard.SetSelected(false);
                _pendingCard = null;
                return;
            }
            ClearSelection();
            _pendingCard = view;
            view.SetSelected(true);
            RefreshHandFanFocus();
            _sfx.Click();
        }

        // ===== 敌人点击 =====
        public void OnEnemyClick(EnemyView view)
        {
            if (_busy) return;
            if (_pendingCard != null)
            {
                var card = _pendingCard;
                _pendingCard.SetSelected(false);
                _pendingCard = null;
                DoPlayCard(card, view);
                return;
            }
            bool wasSelected = _selectedTarget == view;
            ClearSelection();
            if (!wasSelected)
            {
                _selectedTarget = view;
                view.SetSelected(true);
            }
            _sfx.Click();
        }

        // ===== 拖拽 =====
        public void OnCardDragBegin(CardView view)
        {
            if (_busy) return;
            if (_pendingCard != null) { _pendingCard.SetSelected(false); _pendingCard = null; }
            _dragOriginal = view.transform.parent as RectTransform;
            _dragIndex = view.transform.GetSiblingIndex();
            view.transform.SetParent(_ui.fxLayer, true);
            view.transform.localScale = Vector3.one * 1.12f;
            _dragTarget = null;
            var cg = view.GetComponent<CanvasGroup>();
            if (cg != null) cg.blocksRaycasts = false;
        }

        public void OnCardDragMove(CardView view, PointerEventData e)
        {
            var rt = view.transform as RectTransform;
            Vector2 pos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _ui.fxLayer, e.position, null, out pos);
            rt.anchoredPosition = pos;
            EnemyView nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (var enemy in _enemyViews)
            {
                if (enemy == null || !enemy.state.IsAlive()) continue;
                float distance = Vector2.Distance(e.position, RectTransformUtility.WorldToScreenPoint(_ui.canvas.worldCamera, enemy.transform.position));
                if (distance < nearestDistance) { nearestDistance = distance; nearest = enemy; }
            }
            if (nearestDistance <= Ui.Px(190f))
            {
                _dragTarget = nearest;
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, ScreenToFxPosition(nearest.transform.position), 0.22f);
                nearest.SetSelected(true);
            }
            else if (_dragTarget != null)
            {
                _dragTarget.SetSelected(false);
                _dragTarget = null;
            }
        }

        Vector2 ScreenToFxPosition(Vector3 world)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_ui.fxLayer,
                RectTransformUtility.WorldToScreenPoint(_ui.canvas.worldCamera, world), null, out local);
            return local;
        }

        public void OnCardDragEnd(CardView view, PointerEventData e)
        {
            var cg = view.GetComponent<CanvasGroup>();
            if (cg != null) cg.blocksRaycasts = true;
            view.transform.localScale = Vector3.one * UILayoutSettings.Active.handScale;
            if (_dragTarget != null && _dragTarget.state.IsAlive())
            {
                var target = _dragTarget;
                _dragTarget = null;
                target.SetSelected(false);
                DoPlayCard(view, target);
                return;
            }

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, results);
            foreach (var r in results)
            {
                var ev = r.gameObject.GetComponentInParent<EnemyView>();
                if (ev != null && ev.state.IsAlive())
                {
                    DoPlayCard(view, ev);
                    return;
                }
            }
            // 未命中 → 复位
            view.transform.SetParent(_ui.handContainer, false);
            view.transform.localScale = Vector3.one * UILayoutSettings.Active.handScale;
            view.transform.SetSiblingIndex(Mathf.Min(_dragIndex, _ui.handContainer.childCount - 1));
        }

        // ===== 出牌 =====
        void DoPlayCard(CardView view, EnemyView target)
        {
            bool ok = _battle.PlayCard(view.data, target != null ? target.state : null);
            if (!ok)
            {
                RefreshBattle();
                return;
            }
            if (_playerView != null) _playerView.PlayCast();
            RefreshDynamic();
            if (_battle.AllEnemiesDead())
            {
                StartCoroutine(RoomClearRoutine());
            }
        }

        void RefreshDynamic()
        {
            foreach (var ev in _enemyViews)
            {
                if (ev == null) continue;
                if (!ev.state.IsAlive()) ev.ShowDead();
                else ev.Refresh();
            }
            BuildHand();
            if (_playerView != null) _playerView.Refresh(_battle.player);
            UpdateTopbar();
        }

        // ===== 结束回合 =====
        void OnEndTurn()
        {
            if (_busy || _battle == null) return;
            StartCoroutine(EnemyTurnRoutine());
        }

        IEnumerator EnemyTurnRoutine()
        {
            _busy = true;
            ClearSelection();
            _battle.EndPlayerTurn();
            RefreshDynamic();
            yield return new WaitForSeconds(0.25f);

            var marks = _battle.SettleMarks();
            foreach (var kv in marks)
            {
                Vector3 p = ViewOf(kv.Key).transform.position;
                _fx.Burst(ToFx(p), new Color(1f, 0.72f, 0.47f), 10, 1.2f);
                _fx.FloatText(ToFx(p), "-" + kv.Value, new Color(1f, 0.72f, 0.47f));
            }
            RefreshDynamic();
            yield return new WaitForSeconds(0.4f);

            if (_battle.AllEnemiesDead())
            {
                _busy = false;
                yield return RoomClearRoutine();
                yield break;
            }

            var alive = new List<EnemyState>();
            foreach (var e in _battle.enemies) if (e.IsAlive()) alive.Add(e);

            foreach (var e in alive)
            {
                if (!e.IsAlive()) continue;
                var view = ViewOf(e);
                if (view == null) continue;
                // 记录完整的 world position（含 z 深度）：若转成 Vector2 会丢掉 z，
                // 把视图推到相机成像平面之外，表现为“怪物攻击后消失且无法点选”。
                Vector3 startPos = view.transform.position;
                _battle.EnemyAct(e);
                // 敌人前冲动画（内部会精确复位）
                yield return Lunge(view.transform, startPos, _playerView.transform.position, 0.18f);
                view.transform.position = startPos;
                RefreshDynamic();
                if (_runEnded) { _busy = false; yield break; }
                if (_battle.AllEnemiesDead()) break;
                yield return new WaitForSeconds(0.25f);
            }

            if (_battle.AllEnemiesDead())
            {
                _busy = false;
                yield return RoomClearRoutine();
                yield break;
            }

            _battle.AdvanceTurn();
            UpdateTopbar();
            if (_playerView != null) _playerView.Refresh(_battle.player);
            _busy = false;
            BuildHand();
        }

        IEnumerator Lunge(Transform t, Vector3 from, Vector3 target, float dur)
        {
            Vector3 to = Vector3.MoveTowards(from, target, 60f * Ui.S);
            to.z = from.z;   // 保持画布深度，避免视图跑出相机平面
            float tt = 0;
            while (tt < dur)
            {
                tt += Time.deltaTime;
                t.position = Vector3.Lerp(from, to, tt / dur);
                yield return null;
            }
            t.position = from;
        }

        // ===== 房间清理 =====
        IEnumerator RoomClearRoutine()
        {
            _busy = true;
            yield return new WaitForSeconds(0.5f);

            if (_battle.isBossRoom)
            {
                HandleBossKilled();
                yield break;
            }

            // 普通房间：回血 + 余烬
            int heal = (int)(_battle.player.maxHp * database.healAfterRoomPct);
            _battle.player.hp = Mathf.Min(_battle.player.maxHp, _battle.player.hp + heal);
            int gained = 5 + _battle.roomIndex * 3;
            _save.ash += gained;
            SaveManager.Save(_save);
            UpdateAsh();
            _sfx.Win();

            if (_battle.roomIndex >= _battle.RoomCount - 1)
            {
                OpenBossShop();
            }
            else
            {
                OpenCardReward("房间完成");
            }
            _busy = false;
        }

        // ===== Boss 击杀 =====
        void HandleBossKilled()
        {
            int gained = 30 + _loop * 10;
            _save.ash += gained;
            SaveManager.Save(_save);
            UpdateAsh();

            if (_loop >= 5)
            {
                _sfx.Win();
                ShowEnd(true, "通关！你走完了六面世界",
                    "余烬总计 " + _save.ash + "，回廊归于平静。");
                _busy = false;
                return;
            }

            _bossJustKilled = true;
            OpenCardReward("第 " + (_loop + 1) + " 轮 Boss 已击败 · 余烬 +" + gained);
            _busy = false;
        }

        // ===== 卡牌奖励（3 选 1）=====
        void OpenCardReward(string title)
        {
            _ui.rewardTitle.text = title;
            ClearContainer(_ui.rewardChoices);
            var picks = RandomRewardCards(3);
            foreach (var card in picks)
            {
                var go = new GameObject("reward_" + card.cardName, typeof(RectTransform));
                go.transform.SetParent(_ui.rewardChoices, false);
                var cv = go.AddComponent<CardView>();
                cv.Init(this, card, true, _detailMode);
                var captured = card;
                var btn = go.AddComponent<Button>();
                go.AddComponent<UiInteractionFeedback>();
                btn.onClick.AddListener(() => OnRewardChosen(captured));
            }
            _ui.ShowOnly(_ui.rewardScreen);
        }

        void OnRewardChosen(CardData card)
        {
            _sfx.Buy();
            _battle.deck.AddToDeck(card);
            if (_bossJustKilled)
            {
                _bossJustKilled = false;
                AdvanceLoop();
                return;
            }
            NextRoom();
        }

        void NextRoom()
        {
            _battle.StartRoom(_battle.roomIndex + 1);
            _ui.ShowOnly(_ui.battleScreen);
            RefreshBattle();
        }

        // ===== 进入下一轮 =====
        void AdvanceLoop()
        {
            _loop++;
            _battle.loop = _loop;
            _battle.SetWorld(database.GetWorld(_loop));
            int heal = (int)(_battle.player.maxHp * database.healAfterRoomPct);
            _battle.player.hp = Mathf.Min(_battle.player.maxHp, _battle.player.hp + heal);
            _battle.StartRoom(0);
            _ui.ShowOnly(_ui.battleScreen);
            RefreshBattle();
        }

        // ===== 奖励卡池 =====
        List<CardData> RandomRewardCards(int n)
        {
            var pool = new List<CardData>();
            string[] defaults = { "火·焚尽", "冰·凛冬", "毒·蚀咬", "雷·电弧", "风·疾掠" };
            foreach (var name in defaults)
            {
                var c = database.FindCard(name);
                if (c != null) pool.Add(c);
            }
            foreach (var entry in database.unlockCards)
            {
                if (SaveManager.IsCardUnlocked(_save, entry.card.cardName) && !pool.Contains(entry.card))
                    pool.Add(entry.card);
            }
            // 洗牌
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = _rng.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var result = new List<CardData>();
            for (int i = 0; i < Mathf.Min(n, pool.Count); i++) result.Add(pool[i]);
            return result;
        }

        // ===== Boss 前临时商店 =====
        void OpenBossShop()
        {
            _ui.shopTitle.text = "Boss 前补给";
            FillShop(bossShop: true);
            _ui.shopLeaveButton.GetComponentInChildren<Text>().text = "挑战 Boss";
            _ui.ShowOnly(_ui.shopScreen);
        }

        // ===== 局外商店 =====
        void OpenMetaShop()
        {
            _sfx.Click();
            _ui.shopTitle.text = "商店";
            FillShop(bossShop: false);
            _ui.shopLeaveButton.GetComponentInChildren<Text>().text = "返回";
            _ui.ShowOnly(_ui.shopScreen);
        }

        void FillShop(bool bossShop)
        {
            ClearContainer(_ui.shopChoices);
            _ui.shopAsh.text = "余烬 " + _save.ash + (bossShop ? " · 卡池 " + _battle.deck.Count() + "/" + database.deckCap : "");

            if (bossShop)
            {
                // 本局增益
                foreach (var boost in database.bossShopBoosts)
                {
                    AddShopItem(boost.boostName, boost.desc, boost.cost,
                        _save.ash >= boost.cost, () => BuyBoost(boost.key));
                }
                // 可购卡牌
                int slots = database.deckCap - _battle.deck.Count();
                var cards = RandomRewardCards(Mathf.Min(6, slots + 2));
                foreach (var card in cards)
                {
                    bool can = slots > 0 && _save.ash >= card.cost;
                    var captured = card;
                    AddShopItem(card.cardName, card.desc, card.cost, can, () => BuyCard(captured));
                }
            }
            else
            {
                // 天赋
                foreach (var u in database.shopUpgrades)
                {
                    int lv = SaveManager.GetUpgradeLevel(_save, u.key);
                    bool maxed = lv >= u.max;
                    int cost = u.cost * (lv + 1);
                    var captured = u;
                    AddShopItem(u.upgradeName + " Lv" + lv + "/" + u.max, u.desc,
                        maxed ? 0 : cost, !maxed && _save.ash >= cost, () => BuyUpgrade(captured));
                }
                // 解锁卡牌
                foreach (var entry in database.unlockCards)
                {
                    bool have = SaveManager.IsCardUnlocked(_save, entry.card.cardName);
                    var captured = entry;
                    AddShopItem(entry.card.cardName, entry.card.desc, entry.cost,
                        !have && _save.ash >= entry.cost, () => BuyUnlock(captured), have ? "已解锁" : null);
                }
            }
        }

        void AddShopItem(string title, string desc, int cost, bool can,
                         System.Action onBuy, string overrideTag = null)
        {
            var go = new GameObject("item", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_ui.shopChoices, false);
            go.GetComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 1f);
            var btn = go.GetComponent<Button>();
            btn.interactable = can;
            go.AddComponent<UiInteractionFeedback>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = Ui.V(270, 120);

            var t = TextChild(go.transform, title, Ui.V(8, 92), Ui.V(-8, -6), 16, TextAnchor.UpperLeft);
            t.color = Color.white;
            TextChild(go.transform, desc, Ui.V(8, 48), Ui.V(-8, -32), 12, TextAnchor.UpperLeft)
                .color = new Color(0.62f, 0.69f, 0.79f);
            string tag = overrideTag ?? (cost + " 余烬");
            TextChild(go.transform, tag, Ui.V(8, 8), Ui.V(-8, -80), 13, TextAnchor.LowerLeft)
                .color = can ? new Color(0.96f, 0.78f, 0.42f) : new Color(0.5f, 0.5f, 0.5f);

            if (can)
            {
                btn.onClick.AddListener(() => { _sfx.Buy(); onBuy(); });
            }
        }

        static Text TextChild(Transform parent, string text, Vector2 min, Vector2 max,
                             int size, TextAnchor anchor)
        {
            var go = new GameObject("t", typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            Ui.TagFont(t, size);
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = min; rt.offsetMax = max;
            return t;
        }

        // ===== 购买行为 =====
        void BuyBoost(string key)
        {
            var b = database.bossShopBoosts.Find(x => x.key == key);
            _save.ash -= b.cost;
            SaveManager.Save(_save);
            if (key == "hp") { _battle.player.hp = _battle.player.maxHp; _sfx.Heal(); }
            else if (key == "dmg") { _battle.player.tempDmgMult += 0.25f; _sfx.Card(); }
            else if (key == "draw") { _battle.player.tempDraw += 1; _sfx.Card(); }
            SaveManager.Save(_save);
            FillShop(true);
        }

        void BuyCard(CardData card)
        {
            _save.ash -= card.cost;
            SaveManager.Save(_save);
            _battle.deck.AddToDeck(card);
            _sfx.Card();
            FillShop(true);
        }

        void BuyUpgrade(UpgradeConfig u)
        {
            int lv = SaveManager.GetUpgradeLevel(_save, u.key);
            int cost = u.cost * (lv + 1);
            _save.ash -= cost;
            SaveManager.SetUpgradeLevel(_save, u.key, lv + 1);
            SaveManager.Save(_save);
            _sfx.Heal();
            FillShop(false);
        }

        void BuyUnlock(UnlockEntry entry)
        {
            _save.ash -= entry.cost;
            if (!_save.unlockedCards.Contains(entry.card.cardName))
                _save.unlockedCards.Add(entry.card.cardName);
            SaveManager.Save(_save);
            _sfx.Heal();
            FillShop(false);
        }

        void LeaveShop()
        {
            _sfx.Click();
            SaveManager.Save(_save);
            UpdateAsh();
            if (_battle != null && _battle.isBossRoom == false)
            {
                // Boss 前临时商店离开 → 挑战 Boss
                _battle.StartBoss();
                _ui.ShowOnly(_ui.battleScreen);
                RefreshBattle();
            }
            else
            {
                BackToMenu();
            }
        }

        // ===== 背包 =====
        void OpenBag()
        {
            if (_battle == null || _busy || DeckBagView.IsOpen) return;
            _sfx.Click();
            ClearSelection();
            DeckBagView.Open(_battle.deck.deck, database, _ui.canvas.transform);
        }

        // ===== 简介切换 =====
        void ToggleDesc()
        {
            _detailMode = !_detailMode;
            _ui.descToggleLabel.text = _detailMode ? "详细" : "简介";
            _sfx.Click();
            BuildHand();
        }

        // ===== 设置 =====
        void OpenSettings()
        {
            _sfx.Click();
            UpdateSettingsLabels();
            _ui.ShowOnly(_ui.settingsScreen);
        }

        void OpenSettingsFromPause()
        {
            _sfx.Click();
            _ui.HideOverlay(_ui.pauseScreen);
            UpdateSettingsLabels();
            _ui.ShowOnly(_ui.settingsScreen);
        }

        void CloseSettings()
        {
            _sfx.Click();
            if (_battle != null && !_runEnded)
            {
                _ui.ShowOnly(_ui.pauseScreen);
                return;
            }
            _ui.ShowOnly(_ui.menuScreen);
        }

        void ToggleFullscreen()
        {
            SettingsManager.SetFullscreen(!SettingsManager.Fullscreen);
            StartCoroutine(RebuildUIRoutine());
        }

        void ChangeResolution(int index)
        {
            if (!SettingsManager.SetResolutionIndex(index)) return;
            _sfx.Click();
            StartCoroutine(RebuildUIRoutine());
        }

        void ChangeVolume(float delta)
        {
            SettingsManager.SetVolume(SettingsManager.Volume + delta);
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ToggleMute()
        {
            SettingsManager.SetMuted(!SettingsManager.Muted);
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ChangeFont(float delta)
        {
            SettingsManager.SetFontScale(SettingsManager.FontScale + delta);
            Ui.ApplyFontScale(_ui.canvas.transform);
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ChangeEnemyScale(float delta)
        {
            SettingsManager.SetEnemyScale(SettingsManager.EnemyScale + delta);
            if (_enemyViews != null)
                foreach (var v in _enemyViews) if (v != null) v.ApplyScale(SettingsManager.EnemyScale);
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ChangePlayerScale(float delta)
        {
            SettingsManager.SetPlayerScale(SettingsManager.PlayerScale + delta);
            if (_playerView != null) _playerView.ApplyScale(SettingsManager.PlayerScale);
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void SelectUILayout(int index)
        {
            UILayoutSettings.Select(index);
            ApplyUILayout();
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void SaveUILayout()
        {
            var current = UILayoutSettings.Active;
            string name = _ui.settingsLayoutNameInput != null ? _ui.settingsLayoutNameInput.text : current.name;
            UILayoutSettings.SaveCurrent(name, current.player, current.enemies, current.hand);
            ApplyUILayout();
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ResetUILayout()
        {
            UILayoutSettings.Reset();
            ApplyUILayout();
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void NudgeUILayout(int slot, Vector2 delta)
        {
            UILayoutSettings.NudgeActive(slot, delta);
            ApplyUILayout();
            _sfx.Click();
            UpdateSettingsLabels();
        }

        void ApplyUILayout()
        {
            var layout = UILayoutSettings.Active;
            if (_ui != null && _ui.handContainer != null)
            {
                var hand = _ui.handContainer;
                hand.anchorMin = new Vector2(0.05f, 0f);
                hand.anchorMax = new Vector2(0.95f, 0.30f);
                hand.pivot = new Vector2(layout.hand.x, 0f);
                hand.anchoredPosition = new Vector2(0f, Ui.Px((layout.hand.y - 0.13f) * 720f));
            }
            if (_ui != null && _playerView != null && _ui.playerAnchor != null)
            {
                _ui.playerAnchor.anchorMin = new Vector2(Mathf.Clamp(layout.player.x - 0.16f, 0f, 0.55f), Mathf.Clamp(layout.player.y - 0.22f, 0f, 0.45f));
                _ui.playerAnchor.anchorMax = new Vector2(Mathf.Clamp(layout.player.x + 0.16f, 0.3f, 0.9f), Mathf.Clamp(layout.player.y + 0.21f, 0.45f, 0.95f));
                _ui.playerAnchor.offsetMin = _ui.playerAnchor.offsetMax = Vector2.zero;
            }
            BuildHand();
            LayoutEnemiesOnGround();
        }

        void UpdateSettingsLabels()
        {
            if (_ui == null) return;
            if (_ui.settingsFullscreenLabel != null) _ui.settingsFullscreenLabel.text = SettingsManager.Fullscreen ? "全屏" : "窗口";
            if (_ui.settingsVolumeText != null) _ui.settingsVolumeText.text = SettingsManager.VolumeText;
            if (_ui.settingsMuteLabel != null) _ui.settingsMuteLabel.text = SettingsManager.Muted ? "取消静音" : "静音";
            if (_ui.settingsFontText != null) _ui.settingsFontText.text = SettingsManager.FontText;
            if (_ui.settingsEnemyText != null) _ui.settingsEnemyText.text = SettingsManager.EnemyText;
            if (_ui.settingsPlayerText != null) _ui.settingsPlayerText.text = SettingsManager.PlayerText;
            _ui.RefreshSettingsControls();
        }

        IEnumerator RebuildUIRoutine()
        {
            // 等一帧，让 Screen.SetResolution 生效后再按新屏幕尺寸换算。
            yield return null;
            _ui.RebuildAll();
            _fx.SetShakeRoot(_ui.shakeRoot);
            _fx.fxLayer = _ui.fxLayer;
            BindButtons();
            _ui.ShowOnly(_ui.settingsScreen);
            UpdateSettingsLabels();
        }

        public void ShowEnemyTooltip(EnemyView view)
        {
            if (view == null || _ui == null || _ui.enemyTooltip == null || _ui.battleScreen == null || !_ui.battleScreen.activeInHierarchy) return;
            var panel = _ui.enemyTooltip.GetComponent<RectTransform>();
            _ui.enemyTooltipTitle.text = view.state.name + "  ·  " + EnemyMeta.Tag(view.state);
            _ui.enemyTooltipIntent.text = "下次行动  " + EnemyIntentText(view.state);
            var state = view.state;
            string passive = EnemyMeta.PassiveDesc(state);
            var lines = new List<string>
            {
                "生命  " + state.hp + " / " + state.maxHp,
                "攻击  " + state.atk + "    护甲  " + state.armor,
                "阵营  " + EnemyMeta.FactionName(state.faction) + (state.phase2 ? "    二阶段" : "")
            };
            if (!string.IsNullOrEmpty(passive)) lines.Add("被动  " + EnemyMeta.PassiveName(state.passive) + "：" + passive);
            if (state.stunned > 0) lines.Add("状态  冻结（跳过下次行动）");
            _ui.enemyTooltipStats.text = string.Join("\n", lines);

            var nameRect = view.transform.Find("name") as RectTransform;
            var battleRect = _ui.battleScreen.transform as RectTransform;
            if (nameRect == null || battleRect == null) return;
            Vector3[] corners = new Vector3[4];
            nameRect.GetWorldCorners(corners);
            Vector3 nameCenter = (corners[0] + corners[2]) * 0.5f;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                battleRect, RectTransformUtility.WorldToScreenPoint(_ui.canvas.worldCamera, nameCenter),
                _ui.canvas.worldCamera, out local);
            Vector2 size = Ui.V(260, 174);
            Rect rect = battleRect.rect;
            float preferredX = local.x + (Ui.V(190, 260).x * 0.5f) + size.x * 0.5f + Ui.Px(12f);
            float minX = rect.xMin + size.x * 0.5f + Ui.Px(8f);
            float maxX = rect.xMax - size.x * 0.5f - Ui.Px(8f);
            float x = preferredX <= maxX ? Mathf.Max(preferredX, minX) : local.x - Ui.V(190, 260).x * 0.5f - size.x * 0.5f - Ui.Px(12f);
            x = Mathf.Clamp(x, minX, maxX);
            float y = Mathf.Clamp(local.y, rect.yMin + size.y * 0.5f + Ui.Px(8f), rect.yMax - size.y * 0.5f - Ui.Px(8f));
            panel.anchoredPosition = new Vector2(x, y);
            _ui.enemyTooltip.SetActive(true);
            _ui.enemyTooltip.transform.SetAsLastSibling();
        }

        public void HideEnemyTooltip(EnemyView view)
        {
            if (_ui != null && _ui.enemyTooltip != null && _ui.enemyTooltip.activeSelf)
                _ui.enemyTooltip.SetActive(false);
        }

        static string EnemyIntentText(EnemyState state)
        {
            if (state.stunned > 0) return "冻结，本回合无法行动";
            bool special = state.specialTimer >= state.specialInterval && state.specialIntent != IntentType.Attack;
            if (!special) return "普通攻击  " + state.atk + " 伤害";
            switch (state.specialIntent)
            {
                case IntentType.MultiStrike: return "连击 ×" + Mathf.Max(1, state.specialValue) + "，约 " + Mathf.RoundToInt(state.atk * 0.6f) + " 每击";
                case IntentType.Heal: return "治疗 " + state.specialValue;
                case IntentType.Charge: return (state.isBoss ? "湮灭波 " : "重击 ") + Mathf.RoundToInt(state.atk * (state.specialMultPct / 100f)) + " 伤害";
                case IntentType.Fortify: return "获得 " + state.specialValue + " 护甲";
                case IntentType.Buff: return "攻击提升 " + state.specialValue;
                default: return "攻击 " + state.atk;
            }
        }

        void HandleBattleKeyboard()
        {
            if (_ui.pauseScreen.activeSelf || _ui.settingsScreen.activeSelf) return;

            int cardStep = 0;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) cardStep = -1;
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) cardStep = 1;
            if (cardStep != 0)
            {
                SelectHandCard(cardStep);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClearSelection();
                return;
            }

            int keyNumber = ReadPressedNumberKey();
            if (keyNumber > 0)
            {
                if (_pendingCard == null) SelectHandCardByIndex(keyNumber - 1);
                else SelectEnemyByIndex(keyNumber - 1);
                return;
            }

            if (_pendingCard != null &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
            {
                if (_selectedTarget != null) PlaySelectedCardOnTarget();
                else SelectNextEnemy();
            }
            else if (_pendingCard == null && _selectedTarget != null &&
                     (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
            {
                if (_selectedTarget != null) _selectedTarget.SetSelected(false);
                _selectedTarget = null;
            }
        }

        int ReadPressedNumberKey()
        {
            for (int i = 1; i <= 9; i++)
            {
                KeyCode topRow = (KeyCode)((int)KeyCode.Alpha0 + i);
                KeyCode keypad = (KeyCode)((int)KeyCode.Keypad0 + i);
                if (Input.GetKeyDown(topRow) || Input.GetKeyDown(keypad)) return i;
            }
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) return 10;
            return 0;
        }

        void SelectHandCard(int direction)
        {
            if (_handViews.Count == 0) return;
            int current = _pendingCard != null && _pendingCard.data.NeedsTarget() ? _handViews.IndexOf(_pendingCard) : -1;
            int start = current < 0 ? (direction > 0 ? -1 : 0) : current;
            for (int step = 1; step <= _handViews.Count; step++)
            {
                int index = (start + direction * step) % _handViews.Count;
                if (index < 0) index += _handViews.Count;
                var card = _handViews[index];
                if (card.available && card.data.NeedsTarget())
                {
                    SelectCardForTarget(card);
                    return;
                }
            }
        }

        void SelectHandCardByIndex(int index)
        {
            if (index < 0 || index >= _handViews.Count) return;
            var card = _handViews[index];
            if (!card.available) return;
            if (!card.data.NeedsTarget())
            {
                ClearSelection();
                DoPlayCard(card, null);
                return;
            }
            SelectCardForTarget(card);
        }

        void SelectCardForTarget(CardView card)
        {
            if (_pendingCard == card)
            {
                _pendingCard.SetSelected(false);
                _pendingCard = null;
                _sfx.Click();
                return;
            }
            ClearSelection();
            _pendingCard = card;
            card.SetSelected(true);
            RefreshHandFanFocus();
            _sfx.Click();
        }

        void RefreshHandFanFocus()
        {
            var fan = _ui != null && _ui.handContainer != null
                ? _ui.handContainer.GetComponent<HandFanLayout>() : null;
            if (fan != null) fan.SetCards(_handViews, _pendingCard);
        }

        void SelectEnemyByIndex(int index)
        {
            var alive = new List<EnemyView>();
            foreach (var enemy in _enemyViews)
                if (enemy != null && enemy.state != null && enemy.state.IsAlive()) alive.Add(enemy);
            if (index < 0 || index >= alive.Count) return;
            var target = alive[index];
            if (_selectedTarget == target) PlaySelectedCardOnTarget();
            else
            {
                if (_selectedTarget != null) _selectedTarget.SetSelected(false);
                _selectedTarget = target;
                target.SetSelected(true);
                _sfx.Click();
            }
        }

        void SelectNextEnemy()
        {
            var alive = new List<EnemyView>();
            foreach (var enemy in _enemyViews)
                if (enemy != null && enemy.state != null && enemy.state.IsAlive()) alive.Add(enemy);
            if (alive.Count == 0) return;
            int current = alive.IndexOf(_selectedTarget);
            int next = (current + 1) % alive.Count;
            if (_selectedTarget != null) _selectedTarget.SetSelected(false);
            _selectedTarget = alive[next];
            _selectedTarget.SetSelected(true);
        }

        void PlaySelectedCardOnTarget()
        {
            if (_pendingCard == null || _selectedTarget == null || !_selectedTarget.state.IsAlive()) return;
            var card = _pendingCard;
            var target = _selectedTarget;
            ClearSelection();
            DoPlayCard(card, target);
        }

        // ===== Esc 暂停 =====
        void LateUpdate()
        {
            if (_battle == null || _ui.battleScreen == null || !_ui.battleScreen.activeInHierarchy) return;
            if (_ui.pauseScreen.activeSelf || _ui.settingsScreen.activeSelf) return;
            if (Input.GetMouseButtonDown(1)) { ClearSelection(); return; }
            if (!Input.GetMouseButtonDown(0) || (_selectedTarget == null && _pendingCard == null)) return;

            ClearSelectionOutside(Input.mousePosition);
        }

        void ClearSelectionOutside(Vector2 position)
        {
            // Run after EventSystem.Update; retain target/card clicks, clear on everything else.
            var system = EventSystem.current;
            if (system != null)
            {
                var pointer = new PointerEventData(system) { position = position };
                var hits = new List<RaycastResult>();
                system.RaycastAll(pointer, hits);
                if (hits.Count > 0)
                {
                    var hit = hits[0].gameObject;
                    if (hit.GetComponentInParent<EnemyView>() != null ||
                        hit.GetComponentInParent<CardView>() != null) return;
                }
            }
            ClearSelection();
        }

        void Update()
        {
            if (_battle != null && _ui != null && _ui.battleScreen != null
                && _ui.battleScreen.activeInHierarchy && !_busy)
            {
                HandleBattleKeyboard();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_ui.settingsScreen != null && _ui.settingsScreen.activeSelf) { CloseSettings(); return; }
                if (_ui.pauseScreen.activeSelf) { ClosePause(); }
                else if (_battle != null && !_busy && _ui.battleScreen.activeSelf)
                {
                    _sfx.Click();
                    _ui.ShowOverlay(_ui.pauseScreen);
                }
            }
        }

        void ClosePause()
        {
            _sfx.Click();
            _ui.HideOverlay(_ui.pauseScreen);
        }

        // ===== 退出游戏（试玩版打包后可用）=====
        void QuitGame()
        {
            _sfx.Click();
            if (_save != null) SaveManager.Save(_save);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ===== 结算界面 =====
        void ShowEnd(bool win, string title, string sub)
        {
            _busy = false;
            _runEnded = true;
            _ui.endTitle.text = title;
            _ui.endSub.text = sub;
            UpdateAsh();
            _ui.ShowOnly(_ui.endScreen);
        }

        void Restart()
        {
            _sfx.Click();
            OpenPick();
        }

        void BackToMenu()
        {
            _sfx.Click();
            StopAllCoroutines();
            _battle = null;
            _loop = 0;
            _runEnded = false;
            _busy = false;
            _bossJustKilled = false;
            _pendingCard = null;
            _selectedTarget = null;
            _enemyViews.Clear();
            _handViews.Clear();
            ClearContainer(_ui.enemyContainer);
            ClearContainer(_ui.handContainer);
            if (_ui.roomText != null) _ui.roomText.text = "";
            UpdateAsh();
            _ui.ShowOnly(_ui.menuScreen);
        }

        void ClearSelection()
        {
            bool handFocusChanged = _pendingCard != null;
            if (_pendingCard != null) { _pendingCard.SetSelected(false); _pendingCard = null; }
            if (_selectedTarget != null) { _selectedTarget.SetSelected(false); _selectedTarget = null; }
            if (handFocusChanged) RefreshHandFanFocus();
        }

        // ===== 工具 =====
        EnemyView ViewOf(EnemyState e)
        {
            return _enemyViews.Find(v => v.state == e);
        }

        Vector2 ToFx(Vector3 worldPos)
        {
            var cam = _ui.canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
            Vector2 pos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _ui.fxLayer, screen, cam, out pos);
            return pos;
        }

        void ClearContainer(RectTransform c)
        {
            for (int i = c.childCount - 1; i >= 0; i--)
                Destroy(c.GetChild(i).gameObject);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
