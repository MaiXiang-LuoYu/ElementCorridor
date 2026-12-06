// ============================================================
// Program.cs -- ElementCorridor V2.1 Native Windows WebView2 Host
// Embeds Microsoft Edge WebView2 directly inside a native WinForms
// game window: ZERO Microsoft Account Login popup, ZERO Edge browser
// chrome, native F11 borderless fullscreen, clean shutdown!
// ============================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using ElementCorridor.Domain;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ElementCorridor.DesktopHost
{
    public sealed class GameWindow : Form
    {
        private readonly string _url;
        private readonly string _userDataDir;
        private WebView2 _webView;
        private bool _isFullscreen;
        private FormWindowState _prevState;
        private FormBorderStyle _prevBorder;
        private Rectangle _prevBounds;

        public GameWindow(string url, string userDataDir)
        {
            _url = url;
            _userDataDir = userDataDir;

            Text = "元素回廊";
            Icon = LoadAppIcon();
            BackColor = Color.FromArgb(7, 10, 18);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1440, 860);
            MinimumSize = new Size(1120, 680);
            KeyPreview = true;

            _webView = new WebView2();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = Color.FromArgb(7, 10, 18);
            Controls.Add(_webView);

            Load += OnFormLoad;
            KeyDown += OnFormKeyDown;
            FormClosing += OnFormClosing;
        }

        /// <summary>
        /// 取程序图标：优先读编译期嵌进来的 app.ico（多尺寸，标题栏/任务栏/Alt-Tab 都清晰），
        /// 取不到再退回 exe 里的 Win32 图标资源。
        /// </summary>
        private static Icon LoadAppIcon()
        {
            try
            {
                Stream stream = typeof(GameWindow).Assembly.GetManifestResourceStream("app.ico");
                // 故意不 Dispose：Icon 内部可能仍持有该流
                if (stream != null) return new System.Drawing.Icon(stream);
            }
            catch { /* 落到下面的兜底 */ }
            try { return System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }

        public void ToggleFullscreen()
        {
            if (InvokeRequired) { BeginInvoke(new Action(ToggleFullscreen)); return; }
            if (!_isFullscreen)
            {
                _prevState = WindowState;
                _prevBorder = FormBorderStyle;
                _prevBounds = Bounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
                _isFullscreen = true;
            }
            else
            {
                FormBorderStyle = _prevBorder;
                Bounds = _prevBounds;
                WindowState = _prevState;
                _isFullscreen = false;
            }
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
            }
        }

        private async void OnFormLoad(object sender, EventArgs e)
        {
            try
            {
                // 序章旁白是开屏自动播放的，不需要用户先点一下才允许出声
                var envOptions = new CoreWebView2EnvironmentOptions(
                    "--autoplay-policy=no-user-gesture-required");
                var env = await CoreWebView2Environment.CreateAsync(null, _userDataDir, envOptions);
                await _webView.EnsureCoreWebView2Async(env);

                // Pure native game feel: disable browser chrome, context menu, zoom, status bar, autofill
                CoreWebView2Settings s = _webView.CoreWebView2.Settings;
                s.AreDefaultContextMenusEnabled = false;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
                s.AreBrowserAcceleratorKeysEnabled = false;
                s.IsBuiltInErrorPageEnabled = false;

                _webView.CoreWebView2.Navigate(_url);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "启动内置画面组件（WebView2）失败：\n" + ex.Message + "\n\n请确认系统已安装 Microsoft Edge WebView2 Runtime。",
                    "元素回廊", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            try { Program.SaveActiveRunIfNeeded(); } catch { }
        }
    }

    public static class Program
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
        private static readonly object SyncLock = new object();
        private static RunSession _session;
        private static string _webRoot;
        private static string _saveDir;
        private static volatile bool _running = true;
        private static GameWindow _window;
        private static volatile bool _skipAutoSaveOnce = false;

        [STAThread]
        public static int Main(string[] args)
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            _webRoot = Path.Combine(exeDir, "web");
            if (!Directory.Exists(_webRoot))
            {
                string devWeb = Path.GetFullPath(Path.Combine(exeDir, @"..\DesktopApp\web"));
                if (Directory.Exists(devWeb)) _webRoot = devWeb;
            }

            bool headlessMode = false;
            int requestedPort = 0;
            string customSaveDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--headless") headlessMode = true;
                else if (args[i].StartsWith("--port="))
                {
                    int.TryParse(args[i].Substring("--port=".Length), out requestedPort);
                }
                else if (args[i].StartsWith("--savedir="))
                {
                    customSaveDir = args[i].Substring("--savedir=".Length);
                }
            }

            _saveDir = !string.IsNullOrEmpty(customSaveDir)
                ? customSaveDir
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ElementCorridorV2");
            try
            {
                if (!Directory.Exists(_saveDir)) Directory.CreateDirectory(_saveDir);
            }
            catch
            {
                _saveDir = Path.Combine(exeDir, "saves");
                if (!Directory.Exists(_saveDir)) Directory.CreateDirectory(_saveDir);
            }

            RunMetaState meta = LoadMeta();
            _session = new RunSession(new MvpCatalog(), meta);

            int port = requestedPort > 0 ? requestedPort : PickFreePort();
            string prefix = "http://127.0.0.1:" + port + "/";

            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();

            if (headlessMode)
            {
                Console.WriteLine("LISTENING " + prefix);
                Console.Out.Flush();
            }

            var serverThread = new Thread(delegate() { ServeLoop(listener); });
            serverThread.IsBackground = true;
            serverThread.Start();

            if (!headlessMode)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string wvData = Path.Combine(_saveDir, "WebView2Cache");
                _window = new GameWindow(prefix, wvData);
                Application.Run(_window);
                _running = false;
            }
            else
            {
                while (_running) Thread.Sleep(150);
            }

            SaveMeta(_session.Meta);
            try { listener.Stop(); } catch { }
            return 0;
        }

        private static int PickFreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        private static void ServeLoop(TcpListener listener)
        {
            while (_running)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch { break; }

                ThreadPool.QueueUserWorkItem(delegate(object stateObj)
                {
                    HandleClient((TcpClient)stateObj);
                }, client);
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 5000;
                    client.SendTimeout = 5000;
                    NetworkStream stream = client.GetStream();

                    byte[] headerBuf = new byte[16384];
                    int totalRead = 0;
                    int headerEnd = -1;
                    while (totalRead < headerBuf.Length)
                    {
                        int n = stream.Read(headerBuf, totalRead, headerBuf.Length - totalRead);
                        if (n <= 0) break;
                        totalRead += n;
                        headerEnd = FindHeaderEnd(headerBuf, totalRead);
                        if (headerEnd >= 0) break;
                    }
                    if (headerEnd < 0) return;

                    string headerText = Encoding.ASCII.GetString(headerBuf, 0, headerEnd);
                    string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                    if (lines.Length == 0) return;
                    string[] reqParts = lines[0].Split(' ');
                    if (reqParts.Length < 2) return;
                    string rawUrl = reqParts[1];
                    int qIdx = rawUrl.IndexOf('?');
                    string path = qIdx >= 0 ? rawUrl.Substring(0, qIdx) : rawUrl;
                    // 浏览器会把中文文件名百分号编码（m4a/导入.m4a → m4a/%E5%AF%BC...），先还原
                    try { path = Uri.UnescapeDataString(path); } catch { }

                    int contentLength = 0;
                    for (int i = 1; i < lines.Length; i++)
                    {
                        if (lines[i].StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                            int.TryParse(lines[i].Substring("Content-Length:".Length).Trim(), out contentLength);
                    }

                    int bodyStart = headerEnd + 4;
                    int alreadyInBuf = totalRead - bodyStart;
                    string bodyText = "";
                    if (contentLength > 0)
                    {
                        byte[] bodyBytes = new byte[contentLength];
                        int copied = Math.Min(alreadyInBuf, contentLength);
                        if (copied > 0) Buffer.BlockCopy(headerBuf, bodyStart, bodyBytes, 0, copied);
                        int rem = contentLength - copied;
                        int offset = copied;
                        while (rem > 0)
                        {
                            int n = stream.Read(bodyBytes, offset, rem);
                            if (n <= 0) break;
                            offset += n;
                            rem -= n;
                        }
                        bodyText = Encoding.UTF8.GetString(bodyBytes, 0, offset);
                    }

                    if (path.StartsWith("/api/")) HandleApi(stream, path, bodyText);
                    else ServeStatic(stream, path);
                }
                catch { }
            }
        }

        private static int FindHeaderEnd(byte[] buf, int len)
        {
            for (int i = 0; i <= len - 4; i++)
                if (buf[i] == 13 && buf[i + 1] == 10 && buf[i + 2] == 13 && buf[i + 3] == 10) return i;
            return -1;
        }

        private static void HandleApi(NetworkStream stream, string path, string bodyText)
        {
            var body = string.IsNullOrEmpty(bodyText)
                ? new Dictionary<string, object>()
                : (Json.Deserialize<Dictionary<string, object>>(bodyText) ?? new Dictionary<string, object>());

            lock (SyncLock)
            {
                if (path == "/api/app/ping")
                {
                    WriteJson(stream, 200, new Dictionary<string, object> { { "ok", true } });
                    return;
                }
                if (path == "/api/app/fullscreen")
                {
                    if (_window != null) _window.ToggleFullscreen();
                    WriteJson(stream, 200, new Dictionary<string, object> { { "ok", true } });
                    return;
                }
                if (path == "/api/app/quit")
                {
                    SaveActiveRunIfNeeded();
                    SaveMeta(_session.Meta);
                    WriteJson(stream, 200, new Dictionary<string, object> { { "ok", true } });
                    _running = false;
                    if (_window != null && !_window.IsDisposed)
                    {
                        try { _window.BeginInvoke(new Action(delegate() { _window.Close(); })); } catch { }
                    }
                    return;
                }
                if (path == "/api/state")
                {
                    WriteJson(stream, 200, BuildFullSnapshot(null));
                    return;
                }
                if (path == "/api/prologue/start")
                {
                    _session.StartPrologueBattle();
                    WriteJson(stream, 200, BuildActionResponse(true, "序章开始", null));
                    return;
                }
                if (path == "/api/prologue/skip")
                {
                    _session.CompletePrologue(true);
                    SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(true, "已跳过序章", null));
                    return;
                }
                if (path == "/api/staff/unlock")
                {
                    string msg;
                    bool ok = _session.UnlockStaff(GetStr(body, "staffId"), out msg);
                    if (ok) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(ok, msg, null));
                    return;
                }
                if (path == "/api/run/has_saved")
                {
                    WriteJson(stream, 200, new Dictionary<string, object> { { "ok", true }, { "hasSaved", HasActiveRunFile() } });
                    return;
                }
                if (path == "/api/run/continue")
                {
                    RunSnapshot snapshot = LoadActiveRunFile();
                    bool ok = snapshot != null && _session.RestoreSnapshot(snapshot);
                    WriteJson(stream, 200, BuildActionResponse(ok, ok ? "已回到上一段旅程" : "没有可继续的存档", null));
                    return;
                }
                if (path == "/api/run/clear_saved")
                {
                    ClearActiveRunFile();
                    _skipAutoSaveOnce = true;
                    WriteJson(stream, 200, BuildActionResponse(true, "", null));
                    return;
                }
                if (path == "/api/run/start")
                {
                    string err;
                    bool ok = _session.StartNewRun(GetStr(body, "staffId"), (uint)GetInt(body, "seed", 0), out err);
                    if (ok) ClearActiveRunFile();
                    WriteJson(stream, 200, BuildActionResponse(ok, err, null));
                    return;
                }
                if (path == "/api/run/door")
                {
                    string err;
                    bool ok = _session.EnterDoor(GetInt(body, "doorIndex", 0), out err);
                    WriteJson(stream, 200, BuildActionResponse(ok, err, null));
                    return;
                }
                if (path == "/api/battle/preview")
                {
                    var cmd = new PlayCardCommand(
                        GetInt(body, "cardInstanceId", -1),
                        GetInt(body, "targetEnemyId", -1),
                        GetInt(body, "targetZoneIndex", -1));
                    PlayPreview p = _session.Preview.SimulatePlay(_session.Battle.State, cmd);
                    WriteJson(stream, 200, new Dictionary<string, object> { { "ok", true }, { "preview", p } });
                    return;
                }
                if (path == "/api/battle/play")
                {
                    var cmd = new PlayCardCommand(
                        GetInt(body, "cardInstanceId", -1),
                        GetInt(body, "targetEnemyId", -1),
                        GetInt(body, "targetZoneIndex", -1));
                    CommandResult res = _session.ExecuteBattleCommand(cmd);
                    if (_session.Run.Screen == RunScreen.RunEnd || _session.Meta.PrologueCompleted) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(res.Success, res.FailureReason, res.Events));
                    return;
                }
                if (path == "/api/battle/end_turn")
                {
                    CommandResult res = _session.ExecuteBattleCommand(new EndTurnCommand());
                    if (_session.Run.Screen == RunScreen.RunEnd) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(res.Success, res.FailureReason, res.Events));
                    return;
                }
                if (path == "/api/battle/undo")
                {
                    bool ok = _session.UndoBattleStep();
                    WriteJson(stream, 200, BuildActionResponse(ok, ok ? "已撤回上一步" : "当前不可撤回（已抽牌或无上一步）", null));
                    return;
                }
                if (path == "/api/dev/skip_battle")
                {
                    string err;
                    bool ok = _session.DevSkipBattle(out err);
                    if (_session.Run.Screen == RunScreen.RunEnd) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(ok, ok ? "已跳过当前关卡" : err, null));
                    return;
                }
                if (path == "/api/dev/skip_layer")
                {
                    string err;
                    bool ok = _session.DevSkipLayer(out err);
                    if (_session.Run.Screen == RunScreen.RunEnd) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(ok, ok ? "已直接进入下一层" : err, null));
                    return;
                }
                if (path == "/api/reward/coins") { WriteJson(stream, 200, BuildActionResponse(_session.ClaimRewardCoins(), "", null)); return; }
                if (path == "/api/reward/core") { WriteJson(stream, 200, BuildActionResponse(_session.ClaimRewardCore(), "", null)); return; }
                if (path == "/api/reward/pick") { WriteJson(stream, 200, BuildActionResponse(_session.PickRewardCard(GetInt(body, "choiceIndex", 0)), "", null)); return; }
                if (path == "/api/reward/skip") { WriteJson(stream, 200, BuildActionResponse(_session.SkipRewardCard(), "跳过选牌，获得晶币奖励", null)); return; }
                if (path == "/api/reward/leave") { WriteJson(stream, 200, BuildActionResponse(_session.LeaveReward(), "", null)); return; }
                if (path == "/api/core/decide") { WriteJson(stream, 200, BuildActionResponse(_session.DecidePendingCore(GetInt(body, "replaceIndex", -1), GetBool(body, "melt", false)), "", null)); return; }
                if (path == "/api/achievement/ack") { bool ok = _session.AcknowledgeAchievement(); SaveMeta(_session.Meta); WriteJson(stream, 200, BuildActionResponse(ok, "", null)); return; }
                if (path == "/api/shop/buy_card") { string msg; bool ok = _session.BuyShopCard(GetInt(body, "offerIndex", 0), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/shop/buy_core") { string msg; bool ok = _session.BuyShopCore(GetInt(body, "offerIndex", 0), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/shop/burn_card") { string msg; bool ok = _session.BurnDeckCardInShop(GetInt(body, "cardInstanceId", -1), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/shop/refresh") { string msg; bool ok = _session.RefreshShop(out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/shop/leave") { WriteJson(stream, 200, BuildActionResponse(_session.LeaveShop(), "", null)); return; }
                if (path == "/api/campfire/rest") { string msg; bool ok = _session.UseCampfireRest(out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/campfire/upgrade") { string msg; bool ok = _session.UseCampfireUpgrade(GetInt(body, "cardInstanceId", -1), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/campfire/burn_card") { string msg; bool ok = _session.UseCampfireBurn(GetInt(body, "cardInstanceId", -1), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/campfire/infuse") { string msg; bool ok = _session.UseCampfireInfuse((ZoneTerrain)GetInt(body, "terrain", 1), out msg); WriteJson(stream, 200, BuildActionResponse(ok, msg, null)); return; }
                if (path == "/api/campfire/leave") { WriteJson(stream, 200, BuildActionResponse(_session.LeaveCampfire(), "", null)); return; }
                if (path == "/api/layer/talent")
                {
                    string err;
                    bool ok = _session.PickLayerTalent(GetInt(body, "choiceIndex", 0), out err);
                    WriteJson(stream, 200, BuildActionResponse(ok, err, null)); return;
                }
                if (path == "/api/layer/rest")
                {
                    string err;
                    bool ok = _session.BeginLayerRest(out err);
                    WriteJson(stream, 200, BuildActionResponse(ok, err, null)); return;
                }
                if (path == "/api/layer/next")
                {
                    string err;
                    bool ok = _session.EnterNextLayer(out err);
                    if (ok) SaveMeta(_session.Meta);
                    WriteJson(stream, 200, BuildActionResponse(ok, err, null)); return;
                }
                if (path == "/api/event/choose") { WriteJson(stream, 200, BuildActionResponse(_session.ResolveEventChoice(GetInt(body, "choiceIndex", 0)), "", null)); return; }
                if (path == "/api/event/leave") { WriteJson(stream, 200, BuildActionResponse(_session.LeaveEvent(), "", null)); return; }
                if (path == "/api/run/menu") { SaveActiveRunIfNeeded(); SaveMeta(_session.Meta); _session.ReturnToMenu(); WriteJson(stream, 200, BuildActionResponse(true, "", null)); return; }

                WriteJson(stream, 404, new Dictionary<string, object> { { "ok", false }, { "error", "Unknown endpoint: " + path } });
            }
        }

        private static Dictionary<string, object> BuildActionResponse(bool ok, string message, List<IBattleEvent> events)
        {
            // 每次有效操作后即时落盘，避免异常退出或关闭事件未触发导致进度丢失。
            if (_skipAutoSaveOnce) _skipAutoSaveOnce = false;
            else SaveActiveRunIfNeeded();
            if (_session.Meta != null && !string.IsNullOrEmpty(_session.Meta.PendingAchievementId)) SaveMeta(_session.Meta);
            var resp = BuildFullSnapshot(events);
            resp["ok"] = ok;
            resp["message"] = message ?? "";
            return resp;
        }

        private static Dictionary<string, object> BuildFullSnapshot(List<IBattleEvent> events)
        {
            var cat = _session.Catalog;
            var cardsDict = new Dictionary<string, object>();
            var allCards = cat.GetAllCards();
            for (int i = 0; i < allCards.Count; i++)
            {
                CardDefinition c = allCards[i];
                cardsDict[c.Id] = new Dictionary<string, object>
                {
                    { "id", c.Id },
                    { "name", c.DisplayName },
                    { "element", c.Element.ToString() },
                    { "category", c.Category.ToString() },
                    { "targetRule", c.TargetRule.ToString() },
                    { "apCost", c.ApCost },
                    { "upgradedApCost", c.GetCost(true) },
                    { "exhaust", c.Exhaust },
                    { "upgradedExhaust", c.GetExhaust(true) },
                    { "unplayable", c.Unplayable },
                    { "desc", c.Description },
                    { "upgradedDesc", string.IsNullOrEmpty(c.UpgradedDescription) ? c.Description : c.UpgradedDescription }
                };
            }

            var coresDict = new Dictionary<string, object>();
            var allCores = cat.GetAllCores();
            for (int i = 0; i < allCores.Count; i++)
            {
                CorridorCoreDefinition cd = allCores[i];
                if (cd != null)
                {
                    coresDict[cd.Id] = new Dictionary<string, object>
                    {
                        { "id", cd.Id }, { "name", cd.DisplayName }, { "desc", cd.Description }, { "price", cd.CoinPrice }
                    };
                }
            }

            var staffsList = new List<object>();
            var allStaffs = cat.GetAllStaffs();
            for (int i = 0; i < allStaffs.Count; i++)
            {
                StaffDefinition s = allStaffs[i];
                staffsList.Add(new Dictionary<string, object>
                {
                    { "id", s.Id }, { "name", s.DisplayName }, { "subtitle", s.Subtitle },
                    { "passive", s.PassiveDescription }, { "ashCost", s.AshUnlockCost },
                    { "unlocked", _session.Meta.UnlockedStaffIds.Contains(s.Id) },
                    { "maxHp", s.StartingMaxHp }, { "starterDeck", s.StarterDeckCardIds }
                });
            }

            object battlePayload = null;
            if (_session.Run.Screen == RunScreen.Battle && _session.Battle.State != null)
            {
                BattleState bs = _session.Battle.State;
                var handList = new List<object>();
                for (int i = 0; i < bs.Deck.Hand.Count; i++)
                {
                    CardInstance ci = bs.Deck.Hand[i];
                    handList.Add(new Dictionary<string, object>
                    {
                        { "instanceId", ci.InstanceId }, { "cardId", ci.CardId },
                        { "upgraded", ci.Upgraded }, { "retained", ci.RetainedThisTurn },
                        { "effectiveCost", _session.Battle.GetEffectiveCardCost(ci) }
                    });
                }

                var enemiesList = new List<object>();
                for (int i = 0; i < bs.Enemies.Count; i++)
                {
                    EnemyInstance e = bs.Enemies[i];
                    var marksObj = new Dictionary<string, int>();
                    foreach (var kv in e.Marks) marksObj[kv.Key.ToString()] = kv.Value;
                    enemiesList.Add(new Dictionary<string, object>
                    {
                        { "runtimeId", e.RuntimeId }, { "defId", e.DefinitionId }, { "name", e.DisplayName },
                        { "role", e.Role.ToString() }, { "archetype", e.Archetype.ToString() }, { "zone", e.ZoneIndex },
                        { "hp", e.Hp }, { "maxHp", e.MaxHp }, { "alive", e.IsAlive }, { "armor", e.Armor },
                        { "attack", e.Attack }, { "passive", e.Passive.ToString() }, { "passiveValue", e.PassiveValue },
                        { "phase2", e.Phase2Triggered }, { "stunned", e.StunnedTurns }, { "freezeImmune", e.FreezeImmuneTurns },
                        { "vulnerable", e.VulnerableTurns }, { "accuracyDown", e.AccuracyDownTurns }, { "marks", marksObj },
                        { "intent", e.CurrentIntent != null ? new Dictionary<string, object>
                            {
                                { "kind", e.CurrentIntent.Kind.ToString() }, { "damage", e.CurrentIntent.Damage },
                                { "hits", e.CurrentIntent.Hits }, { "secondary", e.CurrentIntent.SecondaryValue },
                                { "label", e.CurrentIntent.Label }
                            } : null
                        }
                    });
                }

                var zonesList = new List<object>();
                for (int z = 0; z < 3; z++)
                {
                    zonesList.Add(new Dictionary<string, object>
                    {
                        { "index", z }, { "terrain", bs.Zones[z].Terrain.ToString() }, { "turns", bs.Zones[z].RemainingTurns }
                    });
                }

                var echoSlots = new List<string>();
                for (int i = 0; i < bs.Echo.Slots.Count; i++) echoSlots.Add(bs.Echo.Slots[i].ToString());

                battlePayload = new Dictionary<string, object>
                {
                    { "phase", bs.Phase.ToString() }, { "turn", bs.Turn }, { "canUndo", _session.Battle.CanUndo },
                    { "player", new Dictionary<string, object>
                        {
                            { "hp", bs.Player.Hp }, { "maxHp", bs.Player.MaxHp }, { "ap", bs.Player.Ap },
                            { "maxAp", bs.Player.MaxAp }, { "ward", bs.Player.WardAmount },
                            { "wardElement", bs.Player.WardElement.ToString() }, { "staffId", bs.Player.StaffId }
                        }
                    },
                    { "deckCounts", new Dictionary<string, int>
                        {
                            { "draw", bs.Deck.DrawPile.Count }, { "discard", bs.Deck.DiscardPile.Count }, { "exhaust", bs.Deck.ExhaustPile.Count }
                        }
                    },
                    { "drawPile", bs.Deck.DrawPile }, { "discardPile", bs.Deck.DiscardPile }, { "exhaustPile", bs.Deck.ExhaustPile },
                    { "hand", handList }, { "zones", zonesList }, { "enemies", enemiesList },
                    { "echo", new Dictionary<string, object>
                        {
                            { "slots", echoSlots }, { "pureElement", bs.Echo.PureOverdriveElement.ToString() }, { "pureBonusPct", bs.Echo.PureOverdriveBonusPct }
                        }
                    }
                };
            }

            var serializedEvents = new List<object>();
            if (events != null)
            {
                for (int i = 0; i < events.Count; i++)
                    serializedEvents.Add(new Dictionary<string, object> { { "type", events[i].GetType().Name }, { "data", events[i] } });
            }

            return new Dictionary<string, object>
            {
                { "ok", true }, { "hasSaved", HasActiveRunFile() }, { "meta", _session.Meta },
                { "catalog", new Dictionary<string, object> { { "cards", cardsDict }, { "cores", coresDict }, { "staffs", staffsList }, { "talents", TalentCatalog.GetAll() }, { "achievements", AchievementCatalog.GetAll() } } },
                { "run", new Dictionary<string, object>
                    {
                        { "screen", _session.Run.Screen.ToString() }, { "isPrologue", _session.Run.IsPrologue },
                        { "prologueStep", _session.Run.PrologueStep }, { "endingChosen", _session.Run.EndingChosen },
                        { "staffId", _session.Run.StaffId }, { "seed", _session.Run.Seed },
                        { "layer", _session.Run.LayerIndex }, { "actIndex", _session.Run.ActIndex },
                        { "stepIndex", _session.Run.StepIndex }, { "coins", _session.Run.Coins },
                        { "hp", _session.Run.PlayerHp }, { "maxHp", _session.Run.PlayerMaxHp },
                        { "totalTurns", _session.Run.TotalTurns }, { "enemiesDefeated", _session.Run.EnemiesDefeated },
                        { "chemistryTriggers", _session.Run.ChemistryTriggers }, { "echoTriggers", _session.Run.EchoTriggers },
                        { "nextTerrain", _session.Run.NextBattlePresetTerrain.ToString() }, { "victory", _session.Run.Victory },
                        { "ashEarned", _session.Run.AshEarnedThisRun }, { "deck", _session.Run.MasterDeck },
                        { "cores", _session.Run.OwnedCoreIds }, { "pendingCoreDecision", _session.Run.PendingCoreDecision },
                        { "reactionBonusPct", _session.Run.ReactionBonusPct }, { "talents", _session.Run.TalentIds },
                        { "pendingTalents", _session.Run.PendingTalents }, { "layerRestUsed", _session.Run.LayerRestUsed },
                        { "isLayerRest", _session.Run.IsLayerRest }, { "doors", SerializeDoors(_session.Run.CurrentDoors) },
                        { "reward", _session.Run.PendingReward }, { "shop", _session.Run.CurrentShop },
                        { "event", _session.Run.CurrentEvent }, { "campfireUsed", _session.Run.CampfireUsed },
                        { "notice", _session.Run.LastNotice }
                    }
                },
                { "battle", battlePayload }, { "events", serializedEvents }
            };
        }

        private static List<object> SerializeDoors(List<CorridorDoorOption> doors)
        {
            var list = new List<object>();
            if (doors == null) return list;
            for (int i = 0; i < doors.Count; i++)
            {
                CorridorDoorOption d = doors[i];
                list.Add(new Dictionary<string, object>
                {
                    { "doorIndex", d.DoorIndex }, { "kind", d.Kind.ToString() }, { "title", d.Title },
                    { "subtitle", d.Subtitle }, { "previewTerrain", d.PreviewTerrain.ToString() }, { "encounterId", d.EncounterId }
                });
            }
            return list;
        }

        private static void ServeStatic(NetworkStream stream, string path)
        {
            if (string.IsNullOrEmpty(path) || path == "/") path = "/index.html";
            string rel = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            string full = Path.GetFullPath(Path.Combine(_webRoot, rel));
            string rootFull = Path.GetFullPath(_webRoot);
            if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            {
                WriteBytes(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"));
                return;
            }
            WriteBytes(stream, 200, GetMime(Path.GetExtension(full)), File.ReadAllBytes(full));
        }

        private static void WriteJson(NetworkStream stream, int status, object obj)
        {
            WriteBytes(stream, status, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Json.Serialize(obj)));
        }

        private static void WriteBytes(NetworkStream stream, int status, string contentType, byte[] body)
        {
            string statusText = status == 200 ? "OK" : status == 404 ? "Not Found" : "Error";
            string header = string.Format(
                "HTTP/1.1 {0} {1}\r\nContent-Type: {2}\r\nContent-Length: {3}\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n",
                status, statusText, contentType, body.Length);
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (body.Length > 0) stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string GetMime(string ext)
        {
            string e = (ext ?? "").ToLowerInvariant();
            if (e == ".html") return "text/html; charset=utf-8";
            if (e == ".css") return "text/css; charset=utf-8";
            if (e == ".js") return "application/javascript; charset=utf-8";
            if (e == ".png") return "image/png";
            if (e == ".jpg" || e == ".jpeg") return "image/jpeg";
            if (e == ".svg") return "image/svg+xml";
            if (e == ".json") return "application/json; charset=utf-8";
            if (e == ".m4a" || e == ".mp4") return "audio/mp4";
            if (e == ".mp3") return "audio/mpeg";
            if (e == ".ogg") return "audio/ogg";
            if (e == ".wav") return "audio/wav";
            return "application/octet-stream";
        }

        private static string GetStr(Dictionary<string, object> d, string key)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) && v != null ? v.ToString() : "";
        }

        private static int GetInt(Dictionary<string, object> d, string key, int defVal)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null)
            {
                int parsed;
                if (int.TryParse(v.ToString(), out parsed)) return parsed;
            }
            return defVal;
        }

        private static bool GetBool(Dictionary<string, object> d, string key, bool defVal)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null)
            {
                bool parsed;
                if (bool.TryParse(v.ToString(), out parsed)) return parsed;
            }
            return defVal;
        }

        private static RunMetaState LoadMeta()
        {
            string p = Path.Combine(_saveDir, "meta_save.json");
            RunMetaState loaded = TryLoadMetaFile(p) ?? TryLoadMetaFile(p + ".bak");
            if (loaded == null) loaded = new RunMetaState();
            if (loaded.UnlockedStaffIds == null) loaded.UnlockedStaffIds = new List<string>();
            if (!loaded.UnlockedStaffIds.Contains("staff_cinder_scepter")) loaded.UnlockedStaffIds.Add("staff_cinder_scepter");
            if (!loaded.UnlockedStaffIds.Contains("staff_frost_prism")) loaded.UnlockedStaffIds.Add("staff_frost_prism");
            if (loaded.UnlockedMemories == null) loaded.UnlockedMemories = new List<string>();
            if (loaded.AchievementIds == null) loaded.AchievementIds = new List<string>();
            if (loaded.CorridorCoreObtained && !loaded.RainbowGemObtained) loaded.RainbowGemObtained = true;
            return loaded;
        }

        private static RunMetaState TryLoadMetaFile(string p)
        {
            try { return File.Exists(p) ? Json.Deserialize<RunMetaState>(File.ReadAllText(p, Encoding.UTF8)) : null; }
            catch { return null; }
        }

        private static void SaveMeta(RunMetaState meta)
        {
            try
            {
                string p = Path.Combine(_saveDir, "meta_save.json");
                string tmp = p + ".tmp";
                string bak = p + ".bak";
                File.WriteAllText(tmp, Json.Serialize(meta), Encoding.UTF8);
                if (File.Exists(p)) { File.Copy(p, bak, true); File.Delete(p); }
                File.Move(tmp, p);
            }
            catch { }
        }

        private static string ActiveRunPath { get { return Path.Combine(_saveDir, "active_run.json"); } }

        private static bool HasActiveRunFile()
        {
            try { return File.Exists(ActiveRunPath); }
            catch { return false; }
        }

        internal static void SaveActiveRunIfNeeded()
        {
            if (_session == null) return;
            if (!_session.HasResumableRun)
            {
                // 回主菜单仍保留已保存的旅程；只有本局真正结束才清理存档。
                if (_session.Run != null && _session.Run.Screen == RunScreen.RunEnd) ClearActiveRunFile();
                return;
            }
            RunSnapshot snapshot = _session.CaptureSnapshot();
            if (snapshot == null) return;
            WriteAtomicJson(ActiveRunPath, Json.Serialize(snapshot));
        }

        private static RunSnapshot LoadActiveRunFile()
        {
            try
            {
                string p = ActiveRunPath;
                if (!File.Exists(p)) p += ".bak";
                if (!File.Exists(p)) return null;
                RunSnapshot snapshot = Json.Deserialize<RunSnapshot>(File.ReadAllText(p, Encoding.UTF8));
                if (snapshot != null && snapshot.Run != null && snapshot.Run.Rng == null)
                    snapshot.Run.Rng = new SeededRng(snapshot.RunRngState);
                return snapshot;
            }
            catch { return null; }
        }

        private static void ClearActiveRunFile()
        {
            TryDeleteFile(ActiveRunPath);
            TryDeleteFile(ActiveRunPath + ".bak");
            TryDeleteFile(ActiveRunPath + ".tmp");
        }

        private static void TryDeleteFile(string p)
        {
            try { if (File.Exists(p)) File.Delete(p); }
            catch { }
        }

        private static void WriteAtomicJson(string p, string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = p + ".tmp";
                string bak = p + ".bak";
                File.WriteAllText(tmp, content, Encoding.UTF8);
                if (File.Exists(p)) { File.Copy(p, bak, true); File.Delete(p); }
                File.Move(tmp, p);
            }
            catch { }
        }
    }
}
