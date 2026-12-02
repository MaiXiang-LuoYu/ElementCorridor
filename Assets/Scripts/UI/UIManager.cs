// ============================================================
// UIManager.cs —— UI 总构建器（UGUI），对应所有 overlay 与 HUD
// 启动时动态构建 Canvas/EventSystem/各界面，暴露容器与按钮，
// 动态内容（敌人/手牌/奖励/商店）由 GameManager 填充。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ElementCorridor
{
    public class UIManager : MonoBehaviour
    {
        public Canvas canvas;
        public RectTransform shakeRoot;

        // 界面
        public GameObject menuScreen, pickScreen, battleScreen, rewardScreen, shopScreen, endScreen, pauseScreen, settingsScreen;

        // 战斗容器
        public RectTransform enemyContainer, playerAnchor, handContainer, fxLayer;
        public GameObject enemyTooltip;
        public Text enemyTooltipTitle, enemyTooltipIntent, enemyTooltipStats;

        // 顶栏文本
        public Text ashText, roomText;
        public Text worldLabel;
        public BattleEnvironment battleEnvironment;

        // 战斗按钮
        public Button endTurnButton, bagButton, descToggleButton;
        public Text descToggleLabel;

        // 选元素 / 奖励 / 商店 / 结算
        public RectTransform pickChoices, rewardChoices, shopChoices, endChoices;
        public Text rewardTitle, shopTitle, shopAsh, endTitle, endSub;

        public Button shopLeaveButton;

        // 主菜单 / 结算 / 暂停按钮（直接引用，避免 GameObject.Find 找不到非激活界面）
        public Button menuStartButton, menuShopButton, menuSettingsButton;
        public Button endRestartButton, endMenuButton;
        public Button pauseContinueButton, pauseRestartButton, pauseMenuButton, pauseQuitButton;
        public Button pauseSettingsButton;

        // 设置界面
        public Button settingsBackButton;
        public Button settingsFullscreenButton, settingsMuteButton;
        public Dropdown settingsResolutionDropdown;
        public Button settingsVolumeMinus, settingsVolumePlus;
        public Button settingsFontMinus, settingsFontPlus;
        public Button settingsEnemyMinus, settingsEnemyPlus;
        public Button settingsPlayerMinus, settingsPlayerPlus;
        public Text settingsFullscreenLabel, settingsMuteLabel;
        public Text settingsVolumeText, settingsFontText, settingsEnemyText, settingsPlayerText;
        public Dropdown settingsLayoutDropdown;
        public InputField settingsLayoutNameInput;
        public Button settingsLayoutSaveButton, settingsLayoutResetButton;
        public Button settingsLayoutPlayerLeft, settingsLayoutPlayerRight;
        public Button settingsLayoutEnemyLeft, settingsLayoutEnemyRight;
        public Button settingsLayoutHandLeft, settingsLayoutHandRight;
        public Text settingsLayoutHint;

        public void Build()
        {
            Ui.Refresh();
            BuildCanvas();
            BuildTopbar();
            BuildBattle();
            BuildMenu();
            BuildPick();
            BuildReward();
            BuildShop();
            BuildEnd();
            BuildPause();
            BuildSettings();
            ShowOnly(menuScreen);
        }

        /// <summary>分辨率/全屏变化后重建界面，使 Ui.S 重新按屏幕换算。</summary>
        public void RebuildAll()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            shakeRoot = null;
            Build();
        }

        // ===== Canvas / EventSystem =====
        void BuildCanvas()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.pixelPerfect = true;
            var uiCam = FindFirstObjectByType<Camera>();
            if (uiCam != null)
            {
                canvas.worldCamera = uiCam;
                canvas.planeDistance = 10;
            }
            // 关键：画布不做整体缩放（否则文字/立绘被二次采样而发糊）。
            // 所有尺寸与字号由 Ui 类按屏幕高度换算，保证 1:1 像素渲染。
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = 100f;

            var root = new GameObject("ShakeRoot", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            shakeRoot = (RectTransform)root.transform;
            Stretch(shakeRoot);
        }

        // ===== 顶栏 =====
        void BuildTopbar()
        {
            var bar = NewPanel("Topbar", shakeRoot);
            SetRect(bar, 0, 1, 1, 1, new Vector2(0, -56), new Vector2(0, 0));
            bar.GetComponent<Image>().color = new Color(0.1f, 0.14f, 0.2f, 1f);

            var logo = MakeText("logo", bar, 16);
            SetRect(logo.rectTransform, 0, 0, 0, 0, new Vector2(16, 10), new Vector2(220, 36));
            logo.text = "元素回廊";
            logo.color = new Color(0.96f, 0.78f, 0.42f);
            logo.alignment = TextAnchor.MiddleLeft;

            var info = MakeText("info", bar, 14);
            SetRect(info.rectTransform, 1, 1, 1, 1, new Vector2(-360, -48), new Vector2(-16, -16));
            info.alignment = TextAnchor.MiddleRight;
            roomText = info;

            var ash = MakeText("ash", bar, 14);
            SetRect(ash.rectTransform, 0, 0, 0, 0, new Vector2(240, 8), new Vector2(460, 40));
            ash.alignment = TextAnchor.MiddleLeft;
            ashText = ash;
        }

        // ===== 战斗界面 =====
        void BuildBattle()
        {
            var battle = NewPanel("BattleScreen", shakeRoot);
            battleScreen = battle.gameObject;
            Stretch(battle, new Vector2(0, 0), new Vector2(0, -56));
            battle.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 1f);

            var environmentGo = new GameObject("BattleEnvironment", typeof(RectTransform), typeof(BattleEnvironment));
            environmentGo.transform.SetParent(battle, false);
            battleEnvironment = environmentGo.GetComponent<BattleEnvironment>();
            Stretch(battleEnvironment.rectTransform);
            battleEnvironment.transform.SetAsFirstSibling();

            worldLabel = MakeText("world", battle, 16);
            SetRect(worldLabel.rectTransform, 0, 1, 0, 1,
                new Vector2(20, -62), new Vector2(620, -10));
            worldLabel.alignment = TextAnchor.MiddleLeft;
            worldLabel.color = new Color(0.96f, 0.78f, 0.42f);
            worldLabel.text = "";

            // 敌人区域：右侧背景的地面带。敌人由 GameManager 按远近手动排布，
            // 不使用 HorizontalLayoutGroup，否则模型无法落到透视地面线上。
            var ec = NewPanel("Enemies", battle);
            enemyContainer = ec;
            var layout = UILayoutSettings.Active;
            SetRectStretch(ec,
                new Vector2(Mathf.Clamp(layout.enemies.x - 0.28f, 0.05f, 0.7f), Mathf.Clamp(layout.enemies.y - 0.22f, 0.05f, 0.45f)),
                new Vector2(Mathf.Clamp(layout.enemies.x + 0.29f, 0.55f, 1f), Mathf.Clamp(layout.enemies.y + 0.22f, 0.5f, 0.95f)),
                Vector2.zero, new Vector2(-24f, 0f));
            ec.GetComponent<Image>().enabled = false;

            // 玩家区域：左侧背景的前景地面。
            var pa = NewPanel("PlayerAnchor", battle);
            playerAnchor = pa;
            SetRectStretch(pa,
                new Vector2(Mathf.Clamp(layout.player.x - 0.16f, 0f, 0.55f), Mathf.Clamp(layout.player.y - 0.22f, 0f, 0.45f)),
                new Vector2(Mathf.Clamp(layout.player.x + 0.16f, 0.3f, 0.9f), Mathf.Clamp(layout.player.y + 0.21f, 0.45f, 0.95f)),
                Vector2.zero, Vector2.zero);
            pa.GetComponent<Image>().enabled = false;

            endTurnButton = MakeButton("结束回合", battle);
            SetRect(endTurnButton.GetComponent<RectTransform>(), 1, 1, 1, 1, new Vector2(-200, -144), new Vector2(-24, -84));

            bagButton = MakeButton("卡池背包", battle);
            SetRect(bagButton.GetComponent<RectTransform>(), 0, 0, 0, 0, new Vector2(16, 16), new Vector2(180, 56));

            descToggleButton = MakeButton("简介", battle);
            descToggleLabel = descToggleButton.GetComponentInChildren<Text>();
            SetRect(descToggleButton.GetComponent<RectTransform>(), 1, 1, 1, 1, new Vector2(-200, -56), new Vector2(-24, -16));

            var hc = NewPanel("Hand", battle);
            handContainer = hc;
            SetRectStretch(hc,
                new Vector2(0.05f, 0f), new Vector2(0.95f, 0.30f),
                new Vector2(0f, -Ui.Px(8f)), new Vector2(0f, Ui.Px(40f)));
            hc.GetComponent<RectTransform>().pivot = new Vector2(layout.hand.x, 0f);
            hc.GetComponent<Image>().enabled = false;
            hc.gameObject.AddComponent<HandFanLayout>();

            // 特效层放在最上层（粒子/飘字不被敌人立绘遮挡；raycastTarget=false 不挡点击）
            var fx = NewPanel("FxLayer", battle);
            fxLayer = fx;
            Stretch(fx);
            fx.GetComponent<Image>().enabled = false;
            BuildEnemyTooltip();
        }

        void BuildEnemyTooltip()
        {
            var panel = NewPanel("EnemyTooltip", battleScreen.transform);
            enemyTooltip = panel.gameObject;
            panel.SetAsLastSibling();
            var tooltipCanvas = panel.gameObject.AddComponent<Canvas>();
            tooltipCanvas.overrideSorting = true;
            tooltipCanvas.sortingOrder = 120;
            var tooltipImage = panel.GetComponent<Image>();
            tooltipImage.color = new Color(0.025f, 0.035f, 0.06f, 0.98f);
            tooltipImage.raycastTarget = false;
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.78f, 0.42f, 0.9f);
            outline.effectDistance = Ui.V(2f, 2f);
            SetRect(panel, 0f, 0f, 0f, 0f, new Vector2(18f, 78f), new Vector2(278f, 252f));
            enemyTooltipTitle = MakeText("title", panel, 16);
            SetRect(enemyTooltipTitle.rectTransform, 0f, 1f, 1f, 1f,
                new Vector2(12f, -34f), new Vector2(-12f, -8f));
            enemyTooltipTitle.alignment = TextAnchor.MiddleLeft;
            enemyTooltipTitle.fontStyle = FontStyle.Bold;
            enemyTooltipTitle.color = new Color(0.96f, 0.78f, 0.42f);
            enemyTooltipIntent = MakeText("nextAction", panel, 14);
            SetRect(enemyTooltipIntent.rectTransform, 0f, 1f, 1f, 1f,
                new Vector2(12f, -70f), new Vector2(-12f, -36f));
            enemyTooltipIntent.alignment = TextAnchor.MiddleLeft;
            enemyTooltipIntent.fontStyle = FontStyle.Bold;
            enemyTooltipIntent.color = new Color(1f, 0.58f, 0.42f);
            enemyTooltipStats = MakeText("stats", panel, 12);
            SetRect(enemyTooltipStats.rectTransform, 0f, 0f, 1f, 1f,
                new Vector2(12f, 10f), new Vector2(-12f, -76f));
            enemyTooltipStats.alignment = TextAnchor.UpperLeft;
            enemyTooltipStats.verticalOverflow = VerticalWrapMode.Truncate;
            panel.gameObject.SetActive(false);
        }

        // ===== 主菜单 =====
        void BuildMenu()
        {
            menuScreen = NewOverlay("MenuScreen");
            AddTitle(menuScreen, "元素回廊", 190);
            AddSub(menuScreen, "回合制卡牌构筑 · 每回合抽牌 · 元素联动", 132);

            var actions = NewPanel("MenuActions", menuScreen.transform);
            SetRect(actions, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-160, -158), new Vector2(160, 62));
            actions.GetComponent<Image>().enabled = false;
            var layout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = Ui.Px(14);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            menuStartButton = MakeButton("开始游戏", actions);
            menuStartButton.name = "MenuStart";
            StyleOptionButton(menuStartButton, true);
            menuShopButton = MakeButton("商店", actions);
            menuShopButton.name = "MenuShop";
            StyleOptionButton(menuShopButton);
            menuSettingsButton = MakeButton("设置", actions);
            menuSettingsButton.name = "MenuSettings";
            StyleOptionButton(menuSettingsButton);
        }

        // ===== 选元素 =====
        void BuildPick()
        {
            pickScreen = NewOverlay("PickScreen");
            AddTitle(pickScreen, "选择起始元素", 180);
            var pc = NewPanel("PickChoices", pickScreen.transform);
            pickChoices = pc;
            SetRect(pc, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-260, -150), new Vector2(260, 90));
            pc.GetComponent<Image>().enabled = false;
            var gl = pc.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = Ui.V(160, 200);
            gl.spacing = Ui.V(14, 14);
            gl.childAlignment = TextAnchor.MiddleCenter;
        }

        // ===== 奖励 =====
        void BuildReward()
        {
            rewardScreen = NewOverlay("RewardScreen");
            rewardTitle = AddTitle(rewardScreen, "选择一张卡牌", 180);
            var rc = NewPanel("RewardChoices", rewardScreen.transform);
            rewardChoices = rc;
            SetRect(rc, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-360, -140), new Vector2(360, 80));
            rc.GetComponent<Image>().enabled = false;
            var hl = rc.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = Ui.Px(16f);
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
        }

        // ===== 商店 =====
        void BuildShop()
        {
            shopScreen = NewOverlay("ShopScreen");
            shopTitle = AddTitle(shopScreen, "商店", 200);
            var ash = MakeText("shopash", shopScreen.transform, 16);
            SetRect(ash.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-200, 130), new Vector2(200, 170));
            shopAsh = ash;

            var sc = NewPanel("ShopChoices", shopScreen.transform);
            shopChoices = sc;
            SetRect(sc, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-560, -284), new Vector2(560, 100));
            sc.GetComponent<Image>().enabled = false;
            var gl = sc.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = Ui.V(270, 120);
            gl.spacing = Ui.V(12, 12);
            gl.childAlignment = TextAnchor.UpperCenter;

            shopLeaveButton = MakeButton("离开", shopScreen.transform);
            SetRect(shopLeaveButton.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-100, -360), new Vector2(100, -310));
        }

        // ===== 结算 =====
        void BuildEnd()
        {
            endScreen = NewOverlay("EndScreen");
            endTitle = AddTitle(endScreen, "", 120);
            endSub = AddSub(endScreen, "", 70);
            var ec = NewPanel("EndChoices", endScreen.transform);
            endChoices = ec;
            SetRect(ec, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-260, -80), new Vector2(260, 20));
            ec.GetComponent<Image>().enabled = false;
            var hl = ec.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = Ui.Px(20f);
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var restart = MakeButton("重新开始", ec);
            restart.name = "EndRestart";
            endRestartButton = restart;
            var menu = MakeButton("返回主界面", ec);
            menu.name = "EndMenu";
            endMenuButton = menu;
        }

        // ===== 暂停 =====
        void BuildPause()
        {
            pauseScreen = NewOverlay("PauseScreen");
            AddTitle(pauseScreen, "菜单", 160);
            var pc = NewPanel("PauseChoices", pauseScreen.transform);
            SetRect(pc, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-160, -260), new Vector2(160, 160));
            pc.GetComponent<Image>().enabled = false;
            var vl = pc.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.spacing = Ui.Px(16f);
            vl.childControlWidth = false; vl.childControlHeight = false;
            vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            var cont = MakeButton("继续游戏", pc);
            cont.name = "PauseContinue";
            cont.GetComponent<RectTransform>().sizeDelta = Ui.V(220, 64);
            pauseContinueButton = cont;
            var rest = MakeButton("重新开始", pc);
            rest.name = "PauseRestart";
            rest.GetComponent<RectTransform>().sizeDelta = Ui.V(220, 64);
            pauseRestartButton = rest;
            var menu = MakeButton("返回主页面", pc);
            menu.name = "PauseMenu";
            menu.GetComponent<RectTransform>().sizeDelta = Ui.V(220, 64);
            pauseMenuButton = menu;
            var settings = MakeButton("设置", pc);
            settings.name = "PauseSettings";
            settings.GetComponent<RectTransform>().sizeDelta = Ui.V(220, 64);
            pauseSettingsButton = settings;
            var quit = MakeButton("退出游戏", pc);
            quit.name = "PauseQuit";
            quit.GetComponent<RectTransform>().sizeDelta = Ui.V(220, 64);
            pauseQuitButton = quit;
        }

        // ===== 设置 =====
        void BuildSettings()
        {
            settingsScreen = NewOverlay("SettingsScreen");
            // Fixed settings window; only its options scroll. Sizes follow Ui.S at every resolution.
            var window = NewPanel("SettingsWindow", settingsScreen.transform);
            SetRect(window, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-420, -310), new Vector2(420, 310));
            window.GetComponent<Image>().color = new Color(0.065f, 0.09f, 0.145f, 1f);
            AddTitle(settingsScreen, "设置", 260);
            AddSub(settingsScreen, "调整你的回廊体验 · 滚动查看全部选项", 218);

            var scrollRoot = NewPanel("SettingsScroll", window);
            SetRect(scrollRoot, 0, 0, 1, 1, new Vector2(12, 88), new Vector2(-12, -116));
            scrollRoot.GetComponent<Image>().color = new Color(0.065f, 0.09f, 0.145f, 1f);
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Ui.Px(36f);
            var viewport = NewPanel("Viewport", scrollRoot);
            Stretch(viewport, Vector2.zero, new Vector2(-24, 0));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().color = new Color(0.065f, 0.09f, 0.145f, 1f);
            var panel = NewPanel("SettingsPanel", viewport);
            panel.anchorMin = new Vector2(0, 1);
            panel.anchorMax = Vector2.one;
            panel.pivot = new Vector2(0.5f, 1);
            panel.sizeDelta = Ui.V(0, 680);
            panel.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.065f, 0.09f, 0.145f, 1f);
            scroll.viewport = viewport;
            scroll.content = panel;

            var track = NewPanel("SettingsScrollbar", scrollRoot);
            SetRect(track, 1, 0, 1, 1, new Vector2(-18, 0), Vector2.zero);
            track.GetComponent<Image>().color = new Color(0.035f, 0.05f, 0.08f, 1f);
            var slide = NewPanel("SlidingArea", track);
            Stretch(slide, new Vector2(2, 2), new Vector2(-2, -2));
            slide.GetComponent<Image>().enabled = false;
            var handle = NewPanel("Handle", slide);
            Stretch(handle);
            handle.GetComponent<Image>().color = new Color(0.63f, 0.72f, 0.84f, 1f);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            AddSettingsSection(panel, "显示", 198);
            var display = AddSettingsRow(panel, "显示模式", 150);
            settingsFullscreenButton = MakeButton("窗口", display);
            SetRect(settingsFullscreenButton.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-292, -20), new Vector2(-16, 20));
            StyleOptionButton(settingsFullscreenButton);
            settingsFullscreenLabel = settingsFullscreenButton.GetComponentInChildren<Text>();
            var resolutionRow = AddSettingsRow(panel, "窗口大小", 100);
            settingsResolutionDropdown = MakeResolutionDropdown(resolutionRow);

            AddSettingsSection(panel, "声音", 60);
            AddSettingRow(panel, 12, "主音量", out settingsVolumeText, out settingsVolumeMinus, out settingsVolumePlus);
            // 静音与音量共用一行，数值控件右侧留出独立操作区。
            SetRect(settingsVolumeMinus.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-414, -20), new Vector2(-374, 20));
            SetRect(settingsVolumeText.rectTransform, 1, 0.5f, 1, 0.5f,
                new Vector2(-368, -20), new Vector2(-262, 20));
            SetRect(settingsVolumePlus.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-256, -20), new Vector2(-216, 20));
            settingsMuteButton = MakeButton("静音", settingsVolumeText.transform.parent);
            SetRect(settingsMuteButton.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-202, -20), new Vector2(-16, 20));
            StyleOptionButton(settingsMuteButton);
            settingsMuteLabel = settingsMuteButton.GetComponentInChildren<Text>();

            AddSettingsSection(panel, "界面", -28);
            AddSettingRow(panel, -76, "字体大小", out settingsFontText, out settingsFontMinus, out settingsFontPlus);
            AddSettingRow(panel, -126, "敌人卡面", out settingsEnemyText, out settingsEnemyMinus, out settingsEnemyPlus);
            AddSettingRow(panel, -176, "玩家卡面", out settingsPlayerText, out settingsPlayerMinus, out settingsPlayerPlus);

            AddSettingsSection(panel, "界面UI设置", -226);
            var layoutRow = AddSettingsRow(panel, "布局方案", -270);
            settingsLayoutDropdown = MakeSimpleDropdown(layoutRow, "UILayoutDropdown", -310, -8);
            var nameRow = AddSettingsRow(panel, "方案名称", -320);
            settingsLayoutNameInput = MakeInputField(nameRow);
            settingsLayoutSaveButton = MakeButton("保存方案", nameRow);
            SetRect(settingsLayoutSaveButton.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-196, -20), new Vector2(-104, 20));
            StyleOptionButton(settingsLayoutSaveButton);
            settingsLayoutResetButton = MakeButton("恢复初始", nameRow);
            SetRect(settingsLayoutResetButton.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-96, -20), new Vector2(-8, 20));
            StyleOptionButton(settingsLayoutResetButton);
            var adjustRow = AddSettingsRow(panel, "位置微调", -370);
            settingsLayoutPlayerLeft = MakeButton("主角‹", adjustRow);
            settingsLayoutPlayerRight = MakeButton("主角›", adjustRow);
            settingsLayoutEnemyLeft = MakeButton("敌人‹", adjustRow);
            settingsLayoutEnemyRight = MakeButton("敌人›", adjustRow);
            settingsLayoutHandLeft = MakeButton("卡牌‹", adjustRow);
            settingsLayoutHandRight = MakeButton("卡牌›", adjustRow);
            var adjustButtons = new[] { settingsLayoutPlayerLeft, settingsLayoutPlayerRight, settingsLayoutEnemyLeft, settingsLayoutEnemyRight, settingsLayoutHandLeft, settingsLayoutHandRight };
            for (int i = 0; i < adjustButtons.Length; i++)
            {
                SetRect(adjustButtons[i].GetComponent<RectTransform>(), 0, 0.5f, 0, 0.5f,
                    new Vector2(180 + i * 66, -18), new Vector2(240 + i * 66, 18));
                StyleOptionButton(adjustButtons[i]);
            }
            settingsLayoutHint = MakeText("LayoutHint", panel, 12);
            SetRect(settingsLayoutHint.rectTransform, 0, 0.5f, 1, 0.5f,
                new Vector2(26, -426), new Vector2(-26, -398));
            settingsLayoutHint.alignment = TextAnchor.MiddleLeft;
            settingsLayoutHint.color = new Color(0.62f, 0.69f, 0.79f);

            // Existing option rows use centered design coordinates. Move them together into
            // the top-anchored content, preserving row spacing and keeping the final hint in bounds.
            foreach (Transform child in panel)
            {
                var rect = child as RectTransform;
                if (rect != null) rect.anchoredPosition += Ui.V(0, 120);
            }
            scroll.verticalNormalizedPosition = 1f;
            settingsBackButton = MakeButton("返回", window);
            SetRect(settingsBackButton.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f,
                new Vector2(-130, 20), new Vector2(130, 72));
            StyleOptionButton(settingsBackButton);
        }

        Dropdown MakeSimpleDropdown(RectTransform parent, string name, int left, int right)
        {
            var root = NewPanel(name, parent);
            SetRect(root, 1, 0.5f, 1, 0.5f, new Vector2(left, -20), new Vector2(right, 20));
            root.GetComponent<Image>().color = Color.white;
            var dropdown = root.gameObject.AddComponent<Dropdown>();
            dropdown.targetGraphic = root.GetComponent<Image>();
            var caption = MakeText("Label", root, 15);
            SetRect(caption.rectTransform, 0, 0, 1, 1, new Vector2(12, 0), new Vector2(-32, 0));
            caption.alignment = TextAnchor.MiddleLeft;
            caption.color = new Color(0.96f, 0.78f, 0.42f);
            dropdown.captionText = caption;
            var arrow = MakeText("Arrow", root, 13);
            SetRect(arrow.rectTransform, 1, 0, 1, 1, new Vector2(-28, 0), new Vector2(-8, 0));
            arrow.text = "▼";
            arrow.color = new Color(0.84f, 0.88f, 0.94f);
            var template = NewPanel("Template", root);
            template.gameObject.SetActive(false);
            template.anchorMin = new Vector2(0, 0); template.anchorMax = new Vector2(1, 0);
            template.pivot = new Vector2(0.5f, 1); template.anchoredPosition = new Vector2(0, -Ui.Px(4));
            template.sizeDelta = new Vector2(0, Ui.Px(180));
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = NewPanel("Viewport", template);
            Stretch(viewport, new Vector2(3, 3), new Vector2(-18, -3));
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = NewPanel("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1); content.sizeDelta = new Vector2(0, Ui.Px(36));
            var item = NewPanel("Item", content);
            item.anchorMin = new Vector2(0, 0.5f); item.anchorMax = new Vector2(1, 0.5f);
            item.sizeDelta = new Vector2(0, Ui.Px(36));
            var toggle = item.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = item.GetComponent<Image>();
            var label = MakeText("ItemLabel", item, 15);
            SetRect(label.rectTransform, 0, 0, 1, 1, new Vector2(10, 0), new Vector2(-8, 0));
            label.alignment = TextAnchor.MiddleLeft;
            toggle.isOn = false;
            scroll.viewport = viewport; scroll.content = content;
            dropdown.template = template; dropdown.itemText = label;
            dropdown.gameObject.AddComponent<UiInteractionFeedback>();
            return dropdown;
        }

        InputField MakeInputField(RectTransform parent)
        {
            var root = NewPanel("LayoutNameInput", parent);
            SetRect(root, 1, 0.5f, 1, 0.5f, new Vector2(-414, -20), new Vector2(-204, 20));
            root.GetComponent<Image>().color = new Color(0.12f, 0.17f, 0.25f);
            var text = MakeText("Text", root, 14);
            Stretch(text.rectTransform, new Vector2(8, 2), new Vector2(-8, -2));
            text.alignment = TextAnchor.MiddleLeft; text.color = Color.white;
            var placeholder = MakeText("Placeholder", root, 13);
            Stretch(placeholder.rectTransform, new Vector2(8, 2), new Vector2(-8, -2));
            placeholder.alignment = TextAnchor.MiddleLeft; placeholder.color = new Color(0.55f, 0.6f, 0.68f);
            placeholder.text = "输入方案名称";
            var input = root.gameObject.AddComponent<InputField>();
            input.textComponent = text; input.placeholder = placeholder; input.characterLimit = 16;
            return input;
        }

        Dropdown MakeResolutionDropdown(RectTransform parent)
        {
            var root = NewPanel("ResolutionDropdown", parent);
            SetRect(root, 1, 0.5f, 1, 0.5f, new Vector2(-292, -20), new Vector2(-16, 20));
            root.GetComponent<Image>().color = Color.white;
            var dropdown = root.gameObject.AddComponent<Dropdown>();
            dropdown.targetGraphic = root.GetComponent<Image>();
            var colors = dropdown.colors;
            colors.normalColor = new Color(0.16f, 0.22f, 0.32f);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = colors.normalColor;
            colors.disabledColor = new Color(0.1f, 0.13f, 0.18f, 0.7f);
            colors.fadeDuration = 0.1f;
            dropdown.colors = colors;

            var caption = MakeText("Label", root, 16);
            SetRect(caption.rectTransform, 0, 0, 1, 1, new Vector2(16, 0), new Vector2(-42, 0));
            caption.alignment = TextAnchor.MiddleLeft;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            caption.color = new Color(0.96f, 0.78f, 0.42f);
            dropdown.captionText = caption;
            var arrow = MakeText("Arrow", root, 14);
            SetRect(arrow.rectTransform, 1, 0, 1, 1, new Vector2(-36, 0), new Vector2(-10, 0));
            arrow.text = "▼";
            arrow.color = new Color(0.84f, 0.88f, 0.94f);

            var template = NewPanel("Template", root);
            // 先停用模板；Dropdown.Show 会克隆它，不将模板本身作为可见列表。
            template.gameObject.SetActive(false);
            template.anchorMin = new Vector2(0, 0);
            template.anchorMax = new Vector2(1, 0);
            template.pivot = new Vector2(0.5f, 1);
            template.anchoredPosition = new Vector2(0, -Ui.Px(4));
            // 控件在屏幕上半部；列表不超过屏幕高度的35%，UGUI仍会自动翻转防越界。
            float listHeight = Mathf.Min(Ui.Px(240), Screen.height * 0.35f);
            template.sizeDelta = new Vector2(0, listHeight);
            template.GetComponent<Image>().color = new Color(0.065f, 0.09f, 0.145f);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Ui.Px(32);
            scroll.inertia = false;

            var viewport = NewPanel("Viewport", template);
            SetRect(viewport, 0, 0, 1, 1, new Vector2(4, 4), new Vector2(-20, -4));
            viewport.GetComponent<Image>().color = new Color(0.09f, 0.125f, 0.19f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = NewPanel("Content", viewport);
            content.GetComponent<Image>().enabled = false;
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            // 40设计像素的行高可容16号字体×130%，最低缩放下也有20px。
            content.sizeDelta = new Vector2(0, Ui.Px(40));
            var item = NewPanel("Item", content);
            item.anchorMin = new Vector2(0, 0.5f);
            item.anchorMax = new Vector2(1, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            item.anchoredPosition = Vector2.zero;
            item.sizeDelta = new Vector2(0, Ui.Px(40));
            item.GetComponent<Image>().color = Color.white;
            var toggle = item.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = item.GetComponent<Image>();
            var itemColors = toggle.colors;
            itemColors.normalColor = new Color(0.12f, 0.17f, 0.25f);
            itemColors.highlightedColor = itemColors.selectedColor = itemColors.pressedColor = itemColors.normalColor;
            itemColors.disabledColor = new Color(0.1f, 0.13f, 0.18f, 0.6f);
            itemColors.fadeDuration = 0.1f;
            toggle.colors = itemColors;
            var checkmark = MakeText("Checkmark", item, 14);
            SetRect(checkmark.rectTransform, 0, 0, 0, 1, new Vector2(8, 0), new Vector2(32, 0));
            checkmark.text = "✓";
            checkmark.color = new Color(0.96f, 0.78f, 0.42f);
            toggle.graphic = checkmark;
            var itemLabel = MakeText("ItemLabel", item, 16);
            SetRect(itemLabel.rectTransform, 0, 0, 1, 1, new Vector2(40, 0), new Vector2(-12, 0));
            itemLabel.alignment = TextAnchor.MiddleLeft;
            itemLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            itemLabel.color = new Color(0.9f, 0.93f, 0.98f);
            toggle.isOn = false;
            toggle.gameObject.AddComponent<UiInteractionFeedback>();

            var scrollbarRoot = NewPanel("Scrollbar", template);
            SetRect(scrollbarRoot, 1, 0, 1, 1, new Vector2(-16, 4), new Vector2(-4, -4));
            scrollbarRoot.GetComponent<Image>().color = new Color(0.09f, 0.125f, 0.19f);
            var scrollbar = scrollbarRoot.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            var slidingArea = NewPanel("SlidingArea", scrollbarRoot);
            Stretch(slidingArea, new Vector2(2, 2), new Vector2(-2, -2));
            slidingArea.GetComponent<Image>().enabled = false;
            var handle = NewPanel("Handle", slidingArea);
            Stretch(handle);
            handle.GetComponent<Image>().color = new Color(0.3f, 0.38f, 0.49f);
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            var scrollbarColors = scrollbar.colors;
            scrollbarColors.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            scrollbarColors.selectedColor = scrollbarColors.normalColor;
            scrollbarColors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            scrollbar.colors = scrollbarColors;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            dropdown.template = template;
            dropdown.itemText = itemLabel;
            dropdown.gameObject.AddComponent<UiInteractionFeedback>();
            return dropdown;
        }

        void AddSettingRow(RectTransform parent, int y, string label,
                           out Text value, out Button minus, out Button plus)
        {
            var row = AddSettingsRow(parent, label, y);
            minus = MakeButton("−", row);
            SetRect(minus.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-292, -20), new Vector2(-252, 20));
            StyleOptionButton(minus);

            value = MakeText("row_value", row, 16);
            SetRect(value.rectTransform, 1, 0.5f, 1, 0.5f,
                new Vector2(-246, -20), new Vector2(-62, 20));
            value.color = new Color(0.96f, 0.78f, 0.42f);

            plus = MakeButton("+", row);
            SetRect(plus.GetComponent<RectTransform>(), 1, 0.5f, 1, 0.5f,
                new Vector2(-56, -20), new Vector2(-16, 20));
            StyleOptionButton(plus);
        }

        void AddSettingsSection(RectTransform parent, string title, int y)
        {
            var text = MakeText("Section_" + title, parent, 14);
            SetRect(text.rectTransform, 0, 0.5f, 1, 0.5f,
                new Vector2(24, y - 14), new Vector2(-24, y + 14));
            text.text = title;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color(0.96f, 0.78f, 0.42f);
        }

        RectTransform AddSettingsRow(RectTransform parent, string label, int y)
        {
            var row = NewPanel("Setting_" + label, parent);
            SetRect(row, 0, 0.5f, 1, 0.5f,
                new Vector2(20, y - 23), new Vector2(-20, y + 23));
            row.GetComponent<Image>().color = new Color(0.09f, 0.125f, 0.19f, 1f);
            var text = MakeText("row_label", row, 16);
            SetRect(text.rectTransform, 0, 0, 1, 1, new Vector2(16, 0), new Vector2(-430, 0));
            text.text = label;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color(0.84f, 0.88f, 0.94f);
            return row;
        }

        void StyleOptionButton(Button button, bool primary = false)
        {
            button.GetComponent<Image>().color = Color.white;
            var colors = button.colors;
            colors.normalColor = primary ? new Color(0.86f, 0.66f, 0.32f) : new Color(0.16f, 0.22f, 0.32f);
            // 悬停/按下由 UiInteractionFeedback 的暗色叠层统一处理。
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = colors.normalColor;
            colors.disabledColor = new Color(0.1f, 0.13f, 0.18f, 0.55f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            var text = button.GetComponentInChildren<Text>();
            Ui.TagFont(text, 16);
            text.color = primary ? new Color(0.08f, 0.1f, 0.15f) : new Color(0.9f, 0.93f, 0.98f);
        }

        public void RefreshSettingsControls()
        {
            var resolutions = SettingsManager.AvailableWindowResolutions;
            if (settingsResolutionDropdown.options.Count != resolutions.Count)
            {
                settingsResolutionDropdown.ClearOptions();
                var options = new System.Collections.Generic.List<string>();
                foreach (var resolution in resolutions)
                    options.Add(resolution.x + " × " + resolution.y);
                settingsResolutionDropdown.AddOptions(options);
            }
            settingsResolutionDropdown.SetValueWithoutNotify(SettingsManager.ResolutionIndex);
            settingsResolutionDropdown.RefreshShownValue();
            settingsResolutionDropdown.interactable = !SettingsManager.Fullscreen;
            settingsVolumeMinus.interactable = SettingsManager.Muted || SettingsManager.Volume > 0.001f;
            settingsVolumePlus.interactable = SettingsManager.Muted || SettingsManager.Volume < 0.999f;
            settingsFontMinus.interactable = SettingsManager.FontScale > 0.851f;
            settingsFontPlus.interactable = SettingsManager.FontScale < 1.299f;
            settingsEnemyMinus.interactable = SettingsManager.EnemyScale > 0.801f;
            settingsEnemyPlus.interactable = SettingsManager.EnemyScale < 1.149f;
            settingsPlayerMinus.interactable = SettingsManager.PlayerScale > 0.801f;
            settingsPlayerPlus.interactable = SettingsManager.PlayerScale < 1.199f;
            if (settingsLayoutDropdown != null)
            {
                var layouts = UILayoutSettings.Items;
                if (settingsLayoutDropdown.options.Count != layouts.Count)
                {
                    settingsLayoutDropdown.ClearOptions();
                    var names = new List<string>();
                    foreach (var item in layouts) names.Add(item.name);
                    settingsLayoutDropdown.AddOptions(names);
                }
                settingsLayoutDropdown.SetValueWithoutNotify(UILayoutSettings.ActiveIndex);
                settingsLayoutDropdown.RefreshShownValue();
                settingsLayoutNameInput.SetTextWithoutNotify(UILayoutSettings.Active.name);
                settingsLayoutHint.text = "方案会保存主角、敌人和卡牌码放位置；当前方案：" + UILayoutSettings.Active.name;
            }
        }

        // ===== 界面切换 =====
        public void ShowOnly(GameObject show)
        {
            foreach (var s in new[] { menuScreen, pickScreen, battleScreen, rewardScreen, shopScreen, endScreen, pauseScreen, settingsScreen })
            {
                if (s != null) s.SetActive(s == show);
            }
        }

        public void ShowOverlay(GameObject o) { o.SetActive(true); }
        public void HideOverlay(GameObject o) { o.SetActive(false); }

        // ===== 基础工具 =====
        RectTransform NewPanel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.09f, 0.11f, 0.17f, 1f);
            return (RectTransform)go.transform;
        }

        GameObject NewOverlay(string name)
        {
            var rt = NewPanel(name, shakeRoot);
            rt.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.92f);
            Stretch(rt);
            return rt.gameObject;
        }

        Text AddTitle(GameObject screen, string text, int y)
        {
            var t = MakeText("title", screen.transform, 34);
            SetRect(t.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-400, y - 40), new Vector2(400, y + 40));
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.96f, 0.78f, 0.42f);
            return t;
        }

        Text AddSub(GameObject screen, string text, int y)
        {
            var t = MakeText("sub", screen.transform, 16);
            SetRect(t.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(-400, y - 20), new Vector2(400, y + 20));
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.62f, 0.69f, 0.79f);
            return t;
        }

        Text MakeText(string name, Transform parent, int size)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Ui.TagFont(t, size);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(string label, Transform parent)
        {
            var go = new GameObject("btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.12f, 0.15f, 0.25f, 1f);
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = colors.normalColor;
            btn.colors = colors;
            go.AddComponent<UiInteractionFeedback>();

            var tgo = new GameObject("label", typeof(Text));
            tgo.transform.SetParent(go.transform, false);
            var t = tgo.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Ui.TagFont(t, 18);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = label;
            t.raycastTarget = false;
            Stretch(t.rectTransform);
            return btn;
        }

        static void Stretch(RectTransform rt, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Ui.V(offsetMin ?? Vector2.zero);
            rt.offsetMax = Ui.V(offsetMax ?? Vector2.zero);
        }

        static void SetRect(RectTransform rt, float ax, float ay, float bx, float by,
                            Vector2 min, Vector2 max)
        {
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(bx, by);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Ui.V(min);
            rt.offsetMax = Ui.V(max);
        }

        static void SetRectStretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                                   Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Ui.V(offsetMin);
            rt.offsetMax = Ui.V(offsetMax);
        }
    }
}
