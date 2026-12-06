// ============================================================
// app.js -- ElementCorridor V2.1 Silky 60fps Interactive Client
// Fixes ALL V2.0 feel bugs:
//  - ZERO DOM rebuild on hover preview (in-place overlay updates!)
//  - Painted 4:3 dark-fantasy card art (ZERO emojis on cards!)
//  - 3-Step Interactive Prologue Story Tutorial on first boot!
//  - Boss intro & phase-2 story revelations + single ending climax!
//  - Native WebView2 F11 fullscreen + zero-click-loss targeting!
// ============================================================
(function () {
  const EL_META = {
    Fire: { name: '火', color: '#ff7043', art: 'assets/card_fire.jpg' },
    Ice: { name: '冰', color: '#58caff', art: 'assets/card_ice.jpg' },
    Poison: { name: '毒', color: '#7ae65c', art: 'assets/card_poison.jpg' },
    Thunder: { name: '雷', color: '#c58cff', art: 'assets/card_thunder.jpg' },
    Wind: { name: '风', color: '#6cf0c2', art: 'assets/card_wind.jpg' },
    Light: { name: '光', color: '#ffe48a', art: 'assets/card_light.jpg' },
    None: { name: '无', color: '#8a95aa', art: 'assets/corridor_bg.jpg' }
  };

  const TERRAIN_META = {
    Neutral: { name: '静谧', desc: '古廊石砖，可被火/冰/毒/雷地脉浸染。', color: '#94a3b8' },
    Scorched: { name: '焦土', desc: '站立敌人回合末受 4 灼烧伤；火牌 +20%；遇冰相冲变「水洼」。', color: '#ff7043' },
    Wet: { name: '水洼', desc: '导电介质！雷系命中本段任意敌人，闪电自动传导至本段与相邻导电廊段全部敌人！', color: '#58caff' },
    Frost: { name: '霜径', desc: '站立敌人攻击 -20%，被击退/牵引额外多滑 1 格；遇火融化为「水洼」。', color: '#a6ebff' },
    Toxic: { name: '毒沼', desc: '敌人踏入或回合末自动 +1 层蚀毒；遇火引燃「瘴爆」重创全段！', color: '#7ae65c' },
    Charged: { name: '雷域', desc: '敌人行动前受 3 电击；化学联动伤害 +25%；可与水洼连锁传导！', color: '#c58cff' }
  };

  const MARK_META = {
    Burn: { name: '灼烧', color: '#ff8257', desc: '回合末扣 层数×3 并衰减 1 层；可被雷/风引爆，或遇冰触发「骤雾」变水洼。' },
    Chill: { name: '寒意', color: '#6cd0ff', desc: '小怪 1 层冻结；精英/Boss 2 层冻结并获 2 回合抗寒（期间再挂转为 10 脆冰直伤+破甲）。' },
    Poison: { name: '蚀毒', color: '#8ef06e', desc: '回合末扣 层数×4 穿甲伤（不衰减）；雷引爆高伤，风引爆扩散相邻廊段。' },
    Shock: { name: '感电', color: '#cfa0ff', desc: '下次元素或化学联动伤害 +25%。' },
    OffBalance: { name: '失衡', color: '#78f5cc', desc: '攻击 -15%；位移撞墙/撞人额外受 6 点碰撞伤。' },
    Sanctify: { name: '圣痕', color: '#ffe694', desc: '玩家卡牌命中时回复 3 生命（满血转为 +4 护盾）。' }
  };

  const PASSIVE_META = {
    Ember: { name: '余烬', desc: '每次行动后攻击力永久提升（上限基础+10）。' },
    Tide: { name: '潮汐', desc: '行动后生命低于 60% 时自动回复。' },
    Static: { name: '电场', desc: '被卡牌直接命中且存活时反弹伤害。' },
    Gale: { name: '疾风', desc: '有概率完全闪避直接命中。' },
    Bulwark: { name: '壁垒', desc: '每次行动后叠加护甲。' },
    Dread: { name: '恐惧', desc: '玩家生命低于 50% 时伤害 +25%。' }
  };

  const ACT_NAMES = [
    '第 1 幕 · 火之回廊', '第 2 幕 · 水之回廊', '第 3 幕 · 雷之回廊',
    '第 4 幕 · 风之回廊', '第 5 幕 · 岩之回廊', '第 6 幕 · 暗之回廊'
  ];
  const CORRIDOR_NAMES = ['火之回廊', '水之回廊', '雷之回廊', '风之回廊', '岩之回廊', '暗之回廊'];

  let state = null;
  let selectedStaffId = 'staff_cinder_scepter';
  let speedMult = 1.5;
  let busy = false;
  let devMode = localStorage.getItem('ec_devmode') === '1';

  // Targeting & zero-rebuild preview state
  let activeCard = null;
  let hoveredEnemyId = -1;
  let hoveredZoneIdx = -1;
  let lastPreviewKey = '';
  let currentPreview = null;
  let prevEnemyZones = {}; // track zone changes for smooth slide animation!
  let shownBossIntros = {};
  let pendingDialogue = null;
  let battleLog = [];
  let modalStack = [];
  let curtainIdx = 0;
  let sceneBusy = false; // 场景过渡进行中：期间屏蔽连点与 Esc
  let rewardPick = -1;   // 战利品选牌：本地暂存的选择下标，-1 = 尚未选择（点「继续前进」时才落库）
  let confirmResolve = null; // 二次确认弹窗的 Promise 出口；非空表示正有一个确认框挂着

  async function api(path, payload) {
    const res = await fetch(path, {
      method: payload !== undefined ? 'POST' : 'GET',
      headers: { 'Content-Type': 'application/json' },
      body: payload !== undefined ? JSON.stringify(payload) : undefined
    });
    return await res.json();
  }

  function showToast(msg) {
    if (!msg) return;
    const el = document.getElementById('toast');
    el.textContent = msg;
    el.classList.remove('hidden');
    clearTimeout(el._t);
    el._t = setTimeout(() => el.classList.add('hidden'), 2400);
  }

  function showTooltip(title, body, x, y) {
    const tt = document.getElementById('tooltip');
    tt.innerHTML = `<b>${title}</b>${body}`;
    tt.classList.remove('hidden');
    const pad = 14;
    let left = x + pad, top = y + pad;
    const r = tt.getBoundingClientRect();
    if (left + r.width > window.innerWidth - 10) left = x - r.width - pad;
    if (top + r.height > window.innerHeight - 10) top = y - r.height - pad;
    tt.style.left = Math.max(8, left) + 'px';
    tt.style.top = Math.max(8, top) + 'px';
  }
  function hideTooltip() { document.getElementById('tooltip').classList.add('hidden'); }
  function bindTooltip(el, title, body) {
    el.addEventListener('mouseenter', e => showTooltip(title, body, e.clientX, e.clientY));
    el.addEventListener('mousemove', e => showTooltip(title, body, e.clientX, e.clientY));
    el.addEventListener('mouseleave', hideTooltip);
  }

  function openModal(id) {
    const el = document.getElementById(id);
    if (!el) return;
    el.classList.remove('hidden');
    modalStack = modalStack.filter(m => m !== id);
    modalStack.push(id);
  }
  function closeModal(id) {
    modalStack = modalStack.filter(m => m !== id);
    const el = document.getElementById(id);
    if (el) el.classList.add('hidden');
    // 确认框被任何方式关掉（Esc / 取消 / 确认）都当作一次结算，别让 await 永远挂着
    if (id === 'modal-confirm') settleConfirm(false);
  }
  function closeTopModal() {
    if (modalStack.length === 0) return false;
    closeModal(modalStack[modalStack.length - 1]);
    return true;
  }

  function settleConfirm(value) {
    if (!confirmResolve) return;
    const resolve = confirmResolve;
    confirmResolve = null;
    resolve(value);
  }

  /**
   * 通用二次确认：await askConfirm({...}) 拿到 true/false。
   * 用 Esc 关掉、点「取消」、点遮罩外都算 false。
   */
  function askConfirm(opts) {
    const o = opts || {};
    settleConfirm(false); // 手滑连点两张牌时，先把上一个确认框按取消收掉
    document.getElementById('modal-confirm-title').textContent = o.title || '确认';
    document.getElementById('modal-confirm-body').innerHTML = o.body || '';
    document.getElementById('modal-confirm-ok').textContent = o.okText || '确认';
    document.getElementById('modal-confirm-cancel').textContent = o.cancelText || '取消';
    openModal('modal-confirm');
    return new Promise(resolve => { confirmResolve = resolve; });
  }

  function showDialogue(speaker, text, badge, showSkipPrologue, nextDialogue) {
    pendingDialogue = nextDialogue || null;
    const b = document.getElementById('dialogue-banner');
    document.getElementById('dlg-speaker').textContent = speaker;
    document.getElementById('dlg-text').textContent = text;
    const bd = document.getElementById('dlg-badge');
    if (badge) { bd.textContent = badge; bd.classList.remove('hidden'); }
    else bd.classList.add('hidden');
    document.getElementById('btn-skip-prologue').classList.toggle('hidden', !showSkipPrologue);
    const closeBtn = document.getElementById('btn-close-dlg');
    closeBtn.classList.toggle('hidden', !!showSkipPrologue);
    closeBtn.textContent = pendingDialogue ? '继续 ›' : '✕';
    b.classList.remove('hidden');
  }

  function hideDialogue() {
    pendingDialogue = null;
    document.getElementById('dialogue-banner').classList.add('hidden');
    Voice.stop();
  }

  // ===== 序章语音状态 =====
  // 旁白/教学只在「换到新的一段」时播放，不在每次 render 重播。
  let lastPrologueStep = -1;
  let wasPrologueState = false;
  let prologueSkipRequested = false;

  function syncPrologueVoice() {
    const now = !!(state.run && state.run.isPrologue);
    // 新一局序章开始，清掉上一轮的跳过标记，否则重打序章时「完成」会被误吞
    if (now && !wasPrologueState) prologueSkipRequested = false;
    if (wasPrologueState && !now) {
      lastPrologueStep = -1;
      // 只有「打赢序章战斗」才播报完成；玩家主动跳过教学不算
      if (!prologueSkipRequested && state.run.screen === 'MainMenu') {
        Voice.play(STORY.PROLOGUE_COMPLETE_VOICE);
      }
      prologueSkipRequested = false;
    }
    if (!now) lastPrologueStep = -1;
    wasPrologueState = now;
  }

  // ===== PROLOGUE STORY CURTAIN =====
  function startPrologueCurtain() {
    curtainIdx = 0;
    document.getElementById('story-curtain').classList.remove('hidden');
    renderCurtainBeat();
  }

  function renderCurtainBeat() {
    const beat = STORY.PROLOGUE_CURTAIN[curtainIdx];
    document.getElementById('curtain-speaker').textContent = beat.speaker;
    document.getElementById('curtain-text').textContent = beat.text;
    document.getElementById('btn-curtain-next').textContent =
      curtainIdx >= STORY.PROLOGUE_CURTAIN.length - 1 ? '进入序章实战教学' : '继续';
    // 三段旁白来自同一个 导入.m4a，按 0-20 / 20-40 / 40-结尾 切开
    Voice.play(beat.voice);
  }

  // ===== SCENE TRANSITION: WIPE + FADE (PPT 式「擦除 + 淡入淡出」) =====
  // 时长需与 styles.css 中 .wipe-band / .scene-leaving / .scene-entering 保持一致
  const TRANS_SWEEP_MS = 350;   // 单道色带横扫时长
  const TRANS_STAGGER_MS = 70;  // 道间错位，三道错开即为「擦除」的层叠感
  const TRANS_BAND_COUNT = 3;   // 与 index.html 中 .wipe-band 的数量一致
  const TRANS_HOLD_MS = 1000;   // 盖满全屏后的停顿，用来亮出提示文案（留足阅读时间）
  const TRANS_SPAN_MS = TRANS_SWEEP_MS + TRANS_STAGGER_MS * (TRANS_BAND_COUNT - 1);
  const REDUCED_MOTION = !!(window.matchMedia &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches);

  function wait(ms) { return new Promise(resolve => setTimeout(resolve, ms)); }

  function setWipeLabel(tag, label) {
    tag.textContent = (typeof label === 'function' ? label() : label) || '';
  }

  // 主体向右扫出：上→中→下逐道离场，露出新画面
  async function openWipeBands(root, bands) {
    bands.forEach((el, i) => {
      el.style.transitionDelay = ((bands.length - 1 - i) * TRANS_STAGGER_MS) + 'ms';
    });
    root.classList.add('passing');
    root.classList.remove('covered');
    await wait(TRANS_SPAN_MS);
  }

  function finishSceneTransition(root, bands, tag) {
    // 先 display:none 再清状态，色带复位回屏外时就不会被看见
    root.classList.add('hidden');
    root.classList.remove('busy', 'covered', 'passing');
    tag.classList.remove('on');
    bands.forEach(el => { el.style.transitionDelay = ''; });
  }

  /**
   * 场景过渡：三层色带自左向右错位扫入盖满全屏，换屏后再继续向右扫出，
   * 同时旧画面淡出、新画面淡入。
   * @param {() => Promise<boolean>} task 在全屏被遮挡时执行；返回 false 视为失败，遮罩原路回卷、界面不变。
   * @param {string|(() => string)} label 盖满时居中的提示文案；传函数则在换屏之后求值。
   * @returns {Promise<boolean>} 是否成功完成切换
   */
  async function playSceneTransition(task, label) {
    const root = document.getElementById('scene-transition');
    const tag = document.getElementById('wipe-label');
    // 没有过渡层或系统要求减少动效时，直接切换
    if (!root || !tag || REDUCED_MOTION) return await task();
    if (sceneBusy) return false;

    sceneBusy = true;
    const bands = Array.from(root.querySelectorAll('.wipe-band'));
    const leaving = document.querySelector('.screen:not(.hidden)');
    let entering = null;

    try {
      tag.textContent = '';
      tag.classList.remove('on');
      root.classList.remove('hidden', 'covered', 'passing');
      void root.offsetHeight; // 强制重排：确保色带从屏外起步，而不是从上次的残位弹出
      root.classList.add('busy');

      if (leaving) leaving.classList.add('scene-leaving');
      Sound.wipe();

      // ① 擦除：上→中→下错位扫入，把旧画面整个盖住
      bands.forEach((el, i) => { el.style.transitionDelay = (i * TRANS_STAGGER_MS) + 'ms'; });
      root.classList.add('covered');
      await wait(TRANS_SPAN_MS);

      // ② 遮罩之下换屏，玩家看到的是「擦过去就已经是新场景」
      let ok = false;
      try { ok = await task(); }
      catch (err) { console.error('[scene-transition]', err); ok = false; }
      // 换完屏立刻摘掉淡出类：.scene-leaving 是 animation forwards，
      // 留在元素上会让它永远 opacity:0，下次回到该页面就是一片黑。
      if (leaving) leaving.classList.remove('scene-leaving');

      if (!ok) {
        await openWipeBands(root, bands); // 失败：原屏原样露回来
        return false;
      }

      // ③ 亮出提示 → 停顿 → 色带继续向右扫出，新画面同步淡入
      setWipeLabel(tag, label);
      tag.classList.add('on');
      await wait(TRANS_HOLD_MS);

      const next = document.querySelector('.screen:not(.hidden)');
      if (next && next !== leaving) {
        entering = next;
        entering.classList.add('scene-entering');
      }

      tag.classList.remove('on');
      await openWipeBands(root, bands);
      return true;
    } finally {
      // 收尾只在这里做一处：摘动画类、撤遮罩、放开点击。
      // 无论成功、失败还是中途抛错，都不会把某个页面留在不可见状态。
      if (leaving) leaving.classList.remove('scene-leaving');
      if (entering) entering.classList.remove('scene-entering');
      finishSceneTransition(root, bands, tag);
      sceneBusy = false;
    }
  }

  // 落点提示：告诉玩家擦过去之后会站在哪一层
  function runDestinationLabel() {
    const r = state && state.run;
    if (!r) return '继续旅程';
    if (r.screen === 'Battle') return '重返战场';
    return `第 ${r.layer || 1} 层 · ${CORRIDOR_NAMES[r.actIndex] || '回廊'}`;
  }

  function getEnemySprite(defId, archetype) {
    // 六面世界守关领主立绘
    if (defId === 'boss_cinder_lord') return 'assets/boss_cinder.png';
    if (defId === 'boss_tide_sovereign') return 'assets/boss_tide.png';
    if (defId === 'boss_thunder_warden') return 'assets/boss_thunder.png';
    if (defId === 'boss_sky_warden') return 'assets/boss_sky.png';
    if (defId === 'boss_terrain_lord') return 'assets/boss_terrain.png';
    if (defId === 'boss_final_sovereign') return 'assets/boss_void.png';
    if (archetype === 'MeleeBruiser') return 'assets/enemy_bruiser.png';
    if (archetype === 'RangedCaster') return 'assets/enemy_caster.png';
    return 'assets/enemy_skirmisher.png';
  }

  // ===== RENDER PIPELINE =====
  function render() {
    if (!state) return;
    syncPrologueVoice();
    const scr = state.run.screen;
    if (scr !== 'Reward') rewardPick = -1; // 离开结算页即丢弃未确认的选择
    const showTop = scr !== 'MainMenu';
    document.getElementById('topbar').classList.toggle('hidden', !showTop);

    const map = {
      MainMenu: 'screen-menu', CorridorMap: 'screen-map', Battle: 'screen-battle',
      Reward: 'screen-reward', Shop: 'screen-shop', Campfire: 'screen-campfire',
      Event: 'screen-event', RunEnd: 'screen-end', LayerTransition: 'screen-layer'
    };
    Object.values(map).forEach(id => document.getElementById(id).classList.add('hidden'));
    document.getElementById(map[scr] || 'screen-menu').classList.remove('hidden');

    if (showTop) renderTopbar();
    if (scr === 'MainMenu') renderMenu();
    else if (scr === 'CorridorMap') renderMap();
    else if (scr === 'Battle') renderBattle();
    else if (scr === 'Reward') renderReward();
    else if (scr === 'Shop') renderShop();
    else if (scr === 'Campfire') renderCampfire();
    else if (scr === 'Event') renderEvent();
    else if (scr === 'LayerTransition') renderLayerTransition();
    else if (scr === 'RunEnd') renderEnd();
    renderCoreDecision();
    renderAchievementToast();
  }

  function renderCoreDecision() {
    const box = document.getElementById('modal-core-decision');
    const decision = state.run.pendingCoreDecision;
    box.classList.toggle('hidden', !decision);
    if (!decision) return;

    const offeredId = decision.OfferedCoreId || decision.offeredCoreId;
    const offered = state.catalog.cores[offeredId] || { name: offeredId || '未知核心', desc: '暂无效果说明' };
    const decisionBonus = decision.ReactionBonusPerAction || decision.reactionBonusPerAction || 10;
    document.getElementById('core-decision-offer').innerHTML =
      `<div class="core-offer-card"><b>新核心 · ${offered.name}</b><p>${offered.desc}</p></div>` +
      `<div class="core-bonus-note">当前反应伤害加成：+${state.run.reactionBonusPct || 0}%</div>`;

    const list = document.getElementById('core-decision-list');
    list.innerHTML = '';
    (state.run.cores || []).forEach((cid, idx) => {
      const def = state.catalog.cores[cid] || { name: cid, desc: '' };
      const btn = document.createElement('button');
      btn.className = 'core-replace-btn';
      btn.innerHTML = `<b>${def.name}</b><small>${def.desc}</small><span>替换此核心</span>`;
      btn.onclick = async () => {
        Sound.echo();
        state = await api('/api/core/decide', { replaceIndex: idx, melt: false });
        showToast(`已替换核心，元素反应伤害 +${decisionBonus}%`);
        render();
      };
      list.appendChild(btn);
    });

    document.getElementById('btn-core-melt').onclick = async () => {
      Sound.burnCard();
      state = await api('/api/core/decide', { replaceIndex: -1, melt: true });
      showToast(`核心已熔炼，元素反应伤害 +${decisionBonus}%`);
      render();
    };
  }

  function renderTopbar() {
    const r = state.run;
    const hp = r.screen === 'Battle' && state.battle ? state.battle.player.hp : r.hp;
    const maxHp = r.screen === 'Battle' && state.battle ? state.battle.player.maxHp : r.maxHp;
    document.getElementById('tb-act').textContent = r.isPrologue
      ? '序章 · 元素试炼'
      : `第 ${r.layer || 1} 层 · 第 ${(r.actIndex || 0) + 1} 幕 · ${CORRIDOR_NAMES[r.actIndex] || ''}`;
    document.getElementById('tb-hp').textContent = `生命 ${hp}/${maxHp}`;
    document.getElementById('tb-coins').textContent = `晶币 ${r.coins}`;
    document.getElementById('tb-ash').textContent = `余烬 ${state.meta.Ash}`;
    document.getElementById('tb-deck-count').textContent = r.deck.length;

    const coresEl = document.getElementById('tb-cores');
    coresEl.innerHTML = '';
    (r.cores || []).forEach(cid => {
      const cd = state.catalog.cores[cid];
      if (!cd) return;
      const sp = document.createElement('span');
      sp.className = 'core-pill';
      sp.textContent = '◆ ' + cd.name;
      bindTooltip(sp, '回廊核心 · ' + cd.name, cd.desc);
      coresEl.appendChild(sp);
    });
  }

  function renderMenu() {
    const m = state.meta;
    document.getElementById('menu-ash').textContent = m.Ash;
    document.getElementById('menu-wins').textContent = m.TotalWins;
    document.getElementById('menu-runs').textContent = m.TotalRunsPlayed;
    document.getElementById('menu-best-layer').textContent = m.BestLayerReached || 0;
    document.getElementById('menu-core-chip').style.display = (m.RainbowGemObtained || m.CorridorCoreObtained) ? '' : 'none';
    document.getElementById('btn-continue-run').classList.toggle('hidden', !state.hasSaved);
    document.getElementById('menu-mem-count').textContent = (m.UnlockedMemories || []).length;

    const grid = document.getElementById('staff-grid');
    grid.innerHTML = '';
    state.catalog.staffs.forEach(s => {
      const card = document.createElement('div');
      card.className = 'staff-card' + (s.id === selectedStaffId ? ' selected' : '') + (!s.unlocked ? ' locked' : '');
      card.innerHTML = `
        <div class="staff-name">${s.name}</div>
        <div class="staff-sub">${s.subtitle}</div>
        <div class="staff-passive">${s.passive}</div>
        <div class="staff-foot">
          <span>生命 ${s.maxHp} · 10 初始牌</span>
          ${s.unlocked ? '<span style="color:#6cf0c2;font-weight:800">已解锁</span>' :
            `<button class="btn-sm btn-unlock" ${m.Ash < s.ashCost ? 'disabled' : ''}>余烬 ${s.ashCost} 解锁</button>`}
        </div>
      `;
      card.addEventListener('click', async e => {
        Sound.unlock();
        if (e.target.classList.contains('btn-unlock')) {
          e.stopPropagation();
          const r = await api('/api/staff/unlock', { staffId: s.id });
          if (r.ok) { Sound.buy(); selectedStaffId = s.id; }
          showToast(r.message);
          state = r; render(); return;
        }
        if (!s.unlocked) { showToast(`需要 ${s.ashCost} 余烬解锁「${s.name}」`); return; }
        Sound.click(); selectedStaffId = s.id; renderMenu();
      });
      grid.appendChild(card);
    });
  }

  function renderMap() {
    const r = state.run;
    document.getElementById('map-title').textContent =
      r.stepIndex >= 4 ? '守关领主之门已开启' : `${ACT_NAMES[r.actIndex]} · 选择下一扇廊门`;
    document.getElementById('map-notice').textContent = r.notice || '留意起手前廊地脉，挑选最契合你流派的廊门';

    const prog = document.getElementById('map-progress');
    prog.innerHTML = '';
    ['1 · 廊口战', '2 · 岔路', '3 · 精英/奇遇', '4 · 休整/驿站', '5 · 守关领主'].forEach((lb, idx) => {
      const dot = document.createElement('div');
      dot.className = 'step-dot' + (idx < r.stepIndex ? ' done' : idx === r.stepIndex ? ' current' : '');
      dot.textContent = lb;
      prog.appendChild(dot);
    });

    const sigils = { Battle: '战', Elite: '英', Shop: '驿', Campfire: '炉', Event: '奇', Boss: '王' };
    const kindNames = { Battle: '常规战', Elite: '精英战', Shop: '回廊驿站', Campfire: '熔炉营地', Event: '地脉奇遇', Boss: '守关领主' };
    const grid = document.getElementById('doors-grid');
    grid.innerHTML = '';
    (r.doors || []).forEach(d => {
      const tm = TERRAIN_META[d.previewTerrain] || TERRAIN_META.Neutral;
      const el = document.createElement('div');
      el.className = 'door-card';
      el.innerHTML = `
        <div class="door-sigil">${sigils[d.kind] || '门'}</div>
        <div class="door-kind">${kindNames[d.kind] || d.kind}</div>
        <div class="door-title">${d.title}</div>
        <div class="door-sub">${d.subtitle}</div>
        ${d.kind === 'Battle' || d.kind === 'Elite' || d.kind === 'Boss'
          ? `<div class="door-terrain" style="color:${tm.color};border-color:${tm.color}66">起手前廊：${tm.name}</div>` : ''}
      `;
      el.onclick = async () => {
        if (sceneBusy) return;
        Sound.unlock(); Sound.click();
        battleLog = []; prevEnemyZones = {}; shownBossIntros = {}; hideDialogue();

        const enterDoor = async () => {
          const res = await api('/api/run/door', { doorIndex: d.doorIndex });
          if (!res || !res.ok) {
            showToast((res && (res.message || res.error)) || '这扇廊门打不开');
            return false;
          }
          state = res;
          if (state.run.screen === 'Battle') Sound.draw();
          render();
          return true;
        };

        // 只有战斗类廊门铺过场：驿站/营地/奇遇是同层内的功能面板，
        // 玩家点完就想立刻看到内容，多铺 2 秒只是拖节奏。
        const isCombat = d.kind === 'Battle' || d.kind === 'Elite' || d.kind === 'Boss';
        if (isCombat) await playSceneTransition(enterDoor, d.title);
        else await enterDoor();
      };
      grid.appendChild(el);
    });
  }

  // ===== BATTLE ARENA (ONLY CALLED ON STATE MUTATION, NEVER ON HOVER!) =====
  function renderBattle() {
    const b = state.battle;
    if (!b) return;
    VFX.resize();
    VFX.setZoneTerrains(b.zones.map(z => z.terrain));

    // Hero HUD
    const p = b.player;
    document.getElementById('hero-hp-fill').style.width = Math.max(0, Math.min(100, (p.hp / Math.max(1, p.maxHp)) * 100)) + '%';
    document.getElementById('hero-hp-text').textContent = `${p.hp} / ${p.maxHp}`;
    document.getElementById('hero-ap-text').textContent = `${p.ap}/${p.maxAp}`;

    const wardBadge = document.getElementById('hero-ward-badge');
    const wardAura = document.getElementById('hero-ward-aura');
    if (p.ward > 0) {
      const em = EL_META[p.wardElement] || EL_META.Light;
      wardBadge.classList.remove('hidden');
      wardBadge.textContent = `${em.name}护盾 ${p.ward}`;
      wardBadge.style.borderColor = em.color;
      wardBadge.style.color = em.color;
      wardAura.classList.remove('hidden');
      wardAura.style.borderColor = em.color;
      wardAura.style.boxShadow = `inset 0 0 24px ${em.color}44, 0 0 24px ${em.color}66`;
    } else {
      wardBadge.classList.add('hidden');
      wardAura.classList.add('hidden');
    }

    // Prologue guided story step OR Boss narrative intro!
    let spotlightCardId = null;
    let spotlightEnemyId = -1;
    let whisperText = null;
    if (state.run.isPrologue) {
      const stepIdx = Math.min(state.run.prologueStep, STORY.PROLOGUE_STEPS.length - 1);
      const ps = STORY.PROLOGUE_STEPS[stepIdx];
      showDialogue(ps.speaker, ps.text, ps.badge, true);
      // 教学配音只在跨步时播放，避免每次状态刷新都把同一句重念一遍
      if (stepIdx !== lastPrologueStep) {
        lastPrologueStep = stepIdx;
        Voice.play(ps.voice);
      }
      spotlightCardId = ps.highlightCardId;
      if (ps.highlightEnemyIdx >= 0 && b.enemies[ps.highlightEnemyIdx] && b.enemies[ps.highlightEnemyIdx].alive) {
        spotlightEnemyId = b.enemies[ps.highlightEnemyIdx].runtimeId;
      }
      whisperText = ps.enemyWhisper;
    } else {
      const boss = b.enemies.find(e => e.alive && e.role === 'Boss');
      if (boss && STORY.BOSS_DIALOGUES[boss.defId] && !shownBossIntros[boss.defId]) {
        shownBossIntros[boss.defId] = true;
        const entry = STORY.BOSS_DIALOGUES[boss.defId];
        const nextBeat = entry.introReply
          ? { speaker: entry.introReply.speaker, text: entry.introReply.text, badge: '提灯回响' }
          : null;
        showDialogue(entry.intro.speaker, entry.intro.text, '领主低语', false, nextBeat);
      }
    }

    // 3 Corridor Floor Slabs + Enemies (pre-creating in-place preview overlay nodes!)
    for (let z = 0; z < 3; z++) {
      const zoneInfo = b.zones[z];
      const slab = document.getElementById('zone-' + z);
      slab.dataset.terrain = zoneInfo.terrain;
      const tm = TERRAIN_META[zoneInfo.terrain] || TERRAIN_META.Neutral;
      const tag = document.getElementById('zone-tag-' + z);
      tag.textContent = zoneInfo.terrain === 'Neutral' ? '静谧' : `${tm.name} · ${zoneInfo.turns}回合`;
      tag.style.color = tm.color;
      tag.onmouseenter = e => showTooltip(`回廊地脉 · ${tm.name}`, tm.desc, e.clientX, e.clientY);
      tag.onmousemove = e => showTooltip(`回廊地脉 · ${tm.name}`, tm.desc, e.clientX, e.clientY);
      tag.onmouseleave = hideTooltip;

      const container = document.getElementById('zone-enemies-' + z);
      container.innerHTML = '';

      b.enemies.filter(en => en.alive && en.zone === z).forEach(en => {
        const unit = document.createElement('div');
        const oldZ = prevEnemyZones[en.runtimeId];
        let slideCls = '';
        if (oldZ !== undefined && oldZ !== en.zone) {
          slideCls = en.zone > oldZ ? ' slide-push' : ' slide-pull';
        }
        prevEnemyZones[en.runtimeId] = en.zone;

        unit.className = 'enemy-unit'
          + (en.role === 'Boss' ? ' boss-unit' : '')
          + (en.stunned > 0 ? ' frozen' : '')
          + (en.runtimeId === spotlightEnemyId ? ' tutorial-spotlight' : '')
          + slideCls;
        unit.dataset.enemyId = en.runtimeId;
        unit.dataset.baseIntent = en.intent ? en.intent.label : '';
        unit.dataset.hp = en.hp;
        unit.dataset.maxHp = en.maxHp;
        unit.id = 'enemy-unit-' + en.runtimeId;

        const hpRatio = (en.hp / Math.max(1, en.maxHp)) * 100;
        let marksHtml = '';
        Object.keys(en.marks || {}).forEach(mk => {
          const val = en.marks[mk];
          if (val <= 0 || !MARK_META[mk]) return;
          const mm = MARK_META[mk];
          marksHtml += `<span class="mark-pill" data-mark="${mk}" style="color:${mm.color};border-color:${mm.color}66">${mm.name}${val}</span>`;
        });
        if (en.vulnerable > 0) marksHtml += `<span class="mark-pill" style="color:#ff8d8d;border-color:#ff8d8d66">破绽${en.vulnerable}</span>`;
        if (en.accuracyDown > 0) marksHtml += `<span class="mark-pill" style="color:#8cd8ff;border-color:#8cd8ff66">失准${en.accuracyDown}</span>`;
        if (en.freezeImmune > 0) marksHtml += `<span class="mark-pill" style="color:#c2e9ff;border-color:#c2e9ff66">抗寒${en.freezeImmune}</span>`;
        if (en.passive && en.passive !== 'None' && PASSIVE_META[en.passive]) {
          marksHtml += `<span class="mark-pill" data-passive="${en.passive}" style="color:#ffd466;border-color:#ffd46666">${PASSIVE_META[en.passive].name}</span>`;
        }

        unit.innerHTML = `
          ${whisperText && en.runtimeId === spotlightEnemyId ? `<div class="enemy-whisper">${whisperText}</div>` : ''}
          <div class="lethal-skull hidden">必杀</div>
          <div class="preview-chip hidden"></div>
          <div class="enemy-intent ${en.stunned > 0 ? 'intent-frozen' : ''}">${en.intent ? en.intent.label : ''}</div>
          <div class="enemy-sprite-box">
            <img class="actor-img" src="${getEnemySprite(en.defId, en.archetype)}" alt="${en.name}" />
          </div>
          <div class="enemy-name-row">
            <span>${en.name}${en.phase2 ? ' · 狂怒' : ''}</span>
            ${en.armor > 0 ? `<span class="armor-badge">甲 ${en.armor}</span>` : ''}
          </div>
          <div class="hp-bar-wrap enemy-hp-wrap">
            <div class="hp-bar-fill enemy-hp-fill" style="width:${hpRatio}%"></div>
            <div class="hp-preview-loss hidden"></div>
            <span class="hp-bar-text">${en.hp}/${en.maxHp}</span>
          </div>
          <div class="marks-row">${marksHtml}</div>
        `;

        unit.querySelectorAll('[data-mark]').forEach(mp => {
          const mm = MARK_META[mp.dataset.mark];
          if (mm) bindTooltip(mp, `印记 · ${mm.name}`, mm.desc);
        });
        unit.querySelectorAll('[data-passive]').forEach(pp => {
          const pm = PASSIVE_META[pp.dataset.passive];
          if (pm) bindTooltip(pp, `敌人被动 · ${pm.name}`, pm.desc);
        });

        unit.addEventListener('click', e => {
          e.stopPropagation();
          if (activeCard && activeCard.def.targetRule === 'SingleEnemy') {
            playActiveCard(en.runtimeId, en.zone);
          }
        });
        unit.addEventListener('mouseenter', () => {
          if (activeCard && activeCard.def.targetRule === 'SingleEnemy') {
            hoveredEnemyId = en.runtimeId;
            hoveredZoneIdx = en.zone;
            updateTargetingHighlights();
            requestPreview(activeCard.instanceId, en.runtimeId, en.zone);
          }
        });
        unit.addEventListener('mouseleave', () => {
          if (hoveredEnemyId === en.runtimeId) {
            hoveredEnemyId = -1;
            updateTargetingHighlights();
            clearPreviewOverlays();
          }
        });

        container.appendChild(unit);
      });
    }

    document.getElementById('draw-count').textContent = b.deckCounts.draw;
    document.getElementById('discard-count').textContent = b.deckCounts.discard;
    document.getElementById('exhaust-count').textContent = b.deckCounts.exhaust;
    document.getElementById('turn-label').textContent = `回合 ${b.turn}`;
    document.getElementById('btn-undo').classList.toggle('hidden', !b.canUndo);
    document.getElementById('btn-dev-skip').classList.toggle('hidden', !devMode);
    document.getElementById('btn-dev-skip-layer').classList.toggle('hidden', !devMode);

    renderHandFan(b, spotlightCardId);
    renderBattleLog();
    updateTargetingHighlights();
  }

  function renderHandFan(b, spotlightCardId) {
    const fan = document.getElementById('hand-fan');
    fan.innerHTML = '';
    const count = b.hand.length;
    const mid = (count - 1) / 2;
    const stepX = Math.min(136, Math.max(86, 780 / Math.max(1, count)));

    b.hand.forEach((ci, idx) => {
      const def = state.catalog.cards[ci.cardId];
      if (!def) return;
      const canPlay = !busy && !def.unplayable && b.player.ap >= ci.effectiveCost;
      const isSelected = activeCard && activeCard.instanceId === ci.instanceId;

      const cardEl = buildCardElement(def, ci.upgraded, ci.effectiveCost, null);
      cardEl.dataset.instanceId = ci.instanceId;
      cardEl.classList.add(canPlay ? 'playable' : 'unplayable');
      if (canPlay && spotlightCardId && ci.cardId === spotlightCardId) cardEl.classList.add('tutorial-spotlight');
      if (isSelected) cardEl.classList.add('selected');

      const offset = idx - mid;
      const tx = Math.round(offset * stepX);
      const ty = Math.round(Math.abs(offset) * Math.abs(offset) * 3.6);
      const rot = (offset * 3.2).toFixed(1);
      cardEl.style.setProperty('--tx', `${tx}px`);
      cardEl.style.transform = `translate(${tx}px, ${ty}px) rotate(${rot}deg)`;
      cardEl.style.zIndex = 10 + idx;

      cardEl.addEventListener('mouseenter', () => {
        if (canPlay) Sound.hover();
        if (!activeCard && canPlay && (def.targetRule === 'SelfOrNone' || def.targetRule === 'AllEnemies')) {
          requestPreview(ci.instanceId, -1, 0);
        }
      });
      cardEl.addEventListener('mouseleave', () => {
        if (!activeCard) clearPreviewOverlays();
      });

      cardEl.addEventListener('mousedown', e => {
        if (e.button !== 0 || !canPlay) return;
        Sound.unlock();
        e.stopPropagation();
        if (activeCard && activeCard.instanceId === ci.instanceId) { cancelTargeting(); return; }

        const rect = cardEl.getBoundingClientRect();
        const startX = rect.left + rect.width / 2;
        const startY = rect.top + 16;
        Sound.click();
        clearPreviewOverlays();
        activeCard = { instanceId: ci.instanceId, def, cardEl, startX, startY, downX: e.clientX, downY: e.clientY, isDragging: true, moved: false };
        if (def.targetRule === 'SingleEnemy' || def.targetRule === 'CorridorZone') {
          drawBezierArrow(startX, startY, e.clientX, e.clientY, '#6cf0c2');
        }
        updateTargetingHighlights();
        renderHandSelectionClasses();
      });

      fan.appendChild(cardEl);
    });
  }

  function renderHandSelectionClasses() {
    document.querySelectorAll('#hand-fan .card-view').forEach(el => {
      el.classList.toggle('selected', !!(activeCard && Number(el.dataset.instanceId) === activeCard.instanceId));
    });
  }

  function buildCardElement(def, upgraded, costOverride, priceTag) {
    const em = EL_META[def.element] || EL_META.None;
    const catNames = { Attack: '攻击', Skill: '技能', Corridor: '地脉', Power: '能力', Curse: '诅咒' };
    const cost = costOverride !== null && costOverride !== undefined ? costOverride : (upgraded ? def.upgradedApCost : def.apCost);
    const desc = upgraded ? def.upgradedDesc : def.desc;

    const card = document.createElement('div');
    card.className = 'card-view';
    card.innerHTML = `
      <div class="card-cost-gem">${def.unplayable ? '×' : cost}</div>
      <div class="card-head">
        <span class="card-title ${upgraded ? 'upgraded' : ''}">${def.name}${upgraded ? '+' : ''}</span>
        <span class="card-el-dot" style="background:${em.color}">${em.name}</span>
      </div>
      <div class="card-art-frame" style="border-color:${em.color}77">
        <img class="card-art-img" src="${em.art}" alt="${def.name}" />
        <div class="card-art-vignette"></div>
        <span class="card-cat-tag">${catNames[def.category] || ''}</span>
      </div>
      <div class="card-desc">${desc}</div>
      ${priceTag ? `<div class="card-price-tag">${priceTag}</div>` : ''}
    `;
    return card;
  }

  // ===== ZERO-REBUILD IN-PLACE PREVIEW OVERLAYS (60FPS SILKY!) =====
  async function requestPreview(cardInstanceId, targetEnemyId, targetZoneIndex) {
    const key = `${cardInstanceId}:${targetEnemyId}:${targetZoneIndex}`;
    if (key === lastPreviewKey) return;
    lastPreviewKey = key;

    const res = await api('/api/battle/preview', { cardInstanceId, targetEnemyId, targetZoneIndex });
    if (key !== lastPreviewKey) return;
    if (!res.ok || !res.preview || !res.preview.IsValid) {
      clearPreviewOverlays();
      return;
    }
    currentPreview = res.preview;
    applyPreviewOverlays(currentPreview);
  }

  function applyPreviewOverlays(preview) {
    clearPreviewDomOnly();
    const banner = document.getElementById('preview-banner');
    const tags = [];
    (preview.TriggeredReactions || []).forEach(r => tags.push('触发：' + r));
    (preview.EnemyDeltas || []).forEach(d => {
      const unit = document.getElementById('enemy-unit-' + d.EnemyId);
      if (!unit) return;
      const hp = Number(unit.dataset.hp);
      const maxHp = Math.max(1, Number(unit.dataset.maxHp));
      const hpRatio = (hp / maxHp) * 100;

      if (d.HpLoss > 0) {
        const lossEl = unit.querySelector('.hp-preview-loss');
        const remainPct = Math.max(0, ((hp - d.HpLoss) / maxHp) * 100);
        lossEl.style.left = remainPct + '%';
        lossEl.style.width = (hpRatio - remainPct) + '%';
        lossEl.classList.remove('hidden');
        unit.querySelector('.hp-bar-text').textContent = `${hp}/${maxHp} (-${d.HpLoss})`;
      }
      if (d.IsLethal) {
        unit.querySelector('.lethal-skull').classList.remove('hidden');
        tags.push('必杀');
      }
      if (d.WillDisruptIntent) {
        const intentEl = unit.querySelector('.enemy-intent');
        intentEl.textContent = '破招 → ' + d.NewIntentLabel;
        intentEl.classList.add('intent-disrupted');
        tags.push('位移破招');
      }
      if (d.FromZone !== d.ToZone) {
        const chip = unit.querySelector('.preview-chip');
        chip.textContent = (d.ToZone > d.FromZone ? '击退 →' : '← 牵引') + (d.WillDisruptIntent ? ' 破招!' : '');
        chip.classList.remove('hidden');
      }
    });

    if (tags.length > 0) {
      banner.textContent = Array.from(new Set(tags)).join(' · ');
      banner.classList.remove('hidden');
    } else {
      banner.classList.add('hidden');
    }
  }

  function clearPreviewDomOnly() {
    document.getElementById('preview-banner').classList.add('hidden');
    document.querySelectorAll('.enemy-unit').forEach(unit => {
      const lossEl = unit.querySelector('.hp-preview-loss');
      if (lossEl) lossEl.classList.add('hidden');
      const skull = unit.querySelector('.lethal-skull');
      if (skull) skull.classList.add('hidden');
      const chip = unit.querySelector('.preview-chip');
      if (chip) chip.classList.add('hidden');
      const intentEl = unit.querySelector('.enemy-intent');
      if (intentEl) {
        intentEl.textContent = unit.dataset.baseIntent || '';
        intentEl.classList.remove('intent-disrupted');
      }
      const hpTxt = unit.querySelector('.hp-bar-text');
      if (hpTxt) hpTxt.textContent = `${unit.dataset.hp}/${unit.dataset.maxHp}`;
    });
  }

  function clearPreviewOverlays() {
    lastPreviewKey = '';
    currentPreview = null;
    clearPreviewDomOnly();
  }

  function updateTargetingHighlights() {
    document.querySelectorAll('.zone-slab').forEach(slab => {
      const z = Number(slab.dataset.zone);
      const valid = !!(activeCard && activeCard.def.targetRule === 'CorridorZone');
      slab.classList.toggle('zone-targetable', valid);
      slab.classList.toggle('zone-hovered', valid && hoveredZoneIdx === z);
    });
    document.querySelectorAll('.enemy-unit').forEach(u => {
      const eid = Number(u.dataset.enemyId);
      const valid = !!(activeCard && activeCard.def.targetRule === 'SingleEnemy');
      u.classList.toggle('target-valid', valid);
      u.classList.toggle('target-hover', valid && hoveredEnemyId === eid);
    });
  }

  function drawBezierArrow(x1, y1, x2, y2, color) {
    const svg = document.getElementById('targeting-svg');
    const path = document.getElementById('targeting-path');
    const head = document.getElementById('targeting-head');
    svg.classList.remove('hidden');
    const mx = (x1 + x2) / 2;
    const my = Math.min(y1, y2) - Math.max(55, Math.abs(x2 - x1) * 0.22);
    path.setAttribute('d', `M ${x1} ${y1} Q ${mx} ${my} ${x2} ${y2}`);
    path.setAttribute('stroke', color);
    const ang = Math.atan2(y2 - my, x2 - mx) * (180 / Math.PI);
    head.setAttribute('transform', `translate(${x2},${y2}) rotate(${ang})`);
    head.setAttribute('fill', color);
  }
  function hideBezierArrow() { document.getElementById('targeting-svg').classList.add('hidden'); }

  function cancelTargeting() {
    activeCard = null;
    hoveredEnemyId = -1;
    hoveredZoneIdx = -1;
    hideBezierArrow();
    clearPreviewOverlays();
    renderHandSelectionClasses();
    updateTargetingHighlights();
  }

  async function playActiveCard(targetEnemyId, targetZoneIndex) {
    if (!activeCard || busy) return;
    const card = activeCard;
    if (card.cardEl) card.cardEl.classList.add('casting-fly');
    const heroWrap = document.getElementById('hero-sprite-wrap');
    heroWrap.classList.add('cast-lunge');
    setTimeout(() => heroWrap.classList.remove('cast-lunge'), 210);

    cancelTargeting();
    busy = true;

    const heroRect = heroWrap.getBoundingClientRect();
    const stageRect = document.getElementById('battle-stage').getBoundingClientRect();
    const hx = heroRect.left - stageRect.left + heroRect.width * 0.72;
    const hy = heroRect.top - stageRect.top + heroRect.height * 0.45;

    Sound.playCard(card.def.element);
    const res = await api('/api/battle/play', {
      cardInstanceId: card.instanceId,
      targetEnemyId,
      targetZoneIndex
    });

    if (!res.ok) {
      busy = false;
      showToast(res.message || res.error);
      renderBattle();
      return;
    }

    await playBattleEventsVfx(res.events || [], hx, hy, stageRect);
    const wasPrologue = state.run.isPrologue;
    state = res;
    busy = false;
    if (wasPrologue && !state.run.isPrologue && state.run.screen === 'MainMenu') {
      showToast('序章完成！获得 +15 局外余烬，现可自由选择法杖踏入回廊！');
    }
    render();
  }

  async function playBattleEventsVfx(events, hx, hy, stageRect) {
    for (const ev of events) {
      const t = ev.type;
      const d = ev.data || {};
      if (t === 'DamageDealtEvent') {
        const pt = getEnemyCenter(d.TargetEnemyId, stageRect) || { x: stageRect.width * 0.65, y: stageRect.height * 0.45 };
        if (d.Evaded) {
          VFX.floatText(pt.x, pt.y - 20, '闪避!', '#6cf0c2');
          battleLog.unshift('敌人闪避了攻击！');
        } else {
          Sound.hit();
          VFX.bolt(hx, hy, pt.x, pt.y, d.Element);
          VFX.floatText(pt.x, pt.y - 25, `-${d.FinalHpDamage}`, VFX.EL_COLOR[d.Element] || '#fff', d.FinalHpDamage >= 14);
          const uEl = document.getElementById('enemy-unit-' + d.TargetEnemyId);
          if (uEl) { uEl.classList.remove('hit-flash'); void uEl.offsetWidth; uEl.classList.add('hit-flash'); }
          battleLog.unshift(`造成 ${d.FinalHpDamage} 伤害${d.Fatal ? '（击杀）' : ''}`);
        }
      } else if (t === 'ChemistryTriggeredEvent') {
        Sound.chemistry(); VFX.shake(10, 0.28);
        const pt = getEnemyCenter(d.PrimaryEnemyId, stageRect) || { x: stageRect.width * 0.6, y: stageRect.height * 0.4 };
        VFX.burst(pt.x, pt.y, d.TriggerElement, 28);
        VFX.floatText(pt.x, pt.y - 54, `${d.ReactionKey}!`, '#ffd466', true);
        battleLog.unshift(`触发化学联动【${d.ReactionKey}】，累计伤害 ${d.TotalDamage}`);
      } else if (t === 'ClashEvent') {
        Sound.chemistry(); VFX.shake(9, 0.24);
        const pt = getZoneCenter(d.ZoneIndex, stageRect);
        VFX.burst(pt.x, pt.y, 'Ice', 26);
        VFX.floatText(pt.x, pt.y - 46, `相冲 · ${d.ClashKey}!`, '#7ef7ca', true);
        battleLog.unshift(`廊段 ${d.ZoneIndex + 1} 触发相冲【${d.ClashKey}】`);
      } else if (t === 'ConductionEvent') {
        Sound.chemistry(); VFX.shake(9, 0.24);
        const p1 = getZoneCenter(d.SourceZoneIndex, stageRect);
        const p2 = getZoneCenter(d.TargetZoneIndex, stageRect);
        VFX.bolt(p1.x, p1.y, p2.x, p2.y, d.Element);
        VFX.floatText((p1.x + p2.x) / 2, p1.y - 42, '地脉传导!', '#d6b0ff', true);
        battleLog.unshift(`地脉传导波及 ${d.AffectedEnemyIds.length} 名敌人`);
      } else if (t === 'ActorMovedEvent') {
        const pt = getZoneCenter(d.ToZone, stageRect);
        if (d.IntentDisrupted) {
          Sound.echo();
          VFX.floatText(pt.x, pt.y - 40, '位移破招!', '#6cf0c2', true);
        }
        if (d.CollisionDamage > 0) VFX.floatText(pt.x, pt.y, `碰撞 -${d.CollisionDamage}`, '#ff9b5e');
      } else if (t === 'WardGainedEvent') {
        Sound.ward(); VFX.floatText(hx, hy - 30, `+${d.Amount} 护盾`, VFX.EL_COLOR[d.Element] || '#ffe48a');
      } else if (t === 'PlayerHealedEvent' && d.ActualHealed > 0) {
        Sound.heal(); VFX.floatText(hx, hy - 50, `+${d.ActualHealed} 生命`, '#7ae65c');
      } else if (t === 'PlayerHitEvent') {
        Sound.playerHit(); VFX.shake(d.Heavy ? 14 : 7, 0.26); VFX.burst(hx, hy, 'Fire', 14);
        VFX.floatText(hx, hy - 20, d.HpLost > 0 ? `-${d.HpLost}` : `护盾抵挡 ${d.WardAbsorbed}`, d.HpLost > 0 ? '#ff5c5c' : '#8ec5ff', d.Heavy);
        battleLog.unshift(`玩家受击 ${d.RawDamage}（抵挡 ${d.WardAbsorbed}，扣血 ${d.HpLost}）`);
      } else if (t === 'BossPhaseChangedEvent') {
        Sound.chemistry(); VFX.shake(16, 0.42);
        VFX.floatText(stageRect.width * 0.62, 175, '领主二阶段!', '#ff6ec7', true);
        const boss = state.battle && state.battle.enemies.find(e => e.runtimeId === d.EnemyId);
        if (boss && STORY.BOSS_DIALOGUES[boss.defId] && STORY.BOSS_DIALOGUES[boss.defId].phase2) {
          const p2 = STORY.BOSS_DIALOGUES[boss.defId].phase2;
          showDialogue(p2.speaker, p2.text, '真相低语', false);
        }
      } else if (t === 'BattleEndedEvent') {
        if (d.Victory) Sound.win(); else Sound.lose();
      }
    }
    if (battleLog.length > 50) battleLog.length = 50;
    await sleep(Math.round(145 / speedMult));
  }

  function getEnemyCenter(enemyId, stageRect) {
    const el = document.getElementById('enemy-unit-' + enemyId);
    if (!el) return null;
    const r = el.getBoundingClientRect();
    return { x: r.left - stageRect.left + r.width / 2, y: r.top - stageRect.top + r.height * 0.45 };
  }
  function getZoneCenter(zoneIdx, stageRect) {
    const el = document.getElementById('zone-' + zoneIdx);
    if (!el) return { x: stageRect.width * 0.6, y: stageRect.height * 0.5 };
    const r = el.getBoundingClientRect();
    return { x: r.left - stageRect.left + r.width / 2, y: r.top - stageRect.top + r.height * 0.55 };
  }
  function renderBattleLog() {
    document.getElementById('battle-log-list').innerHTML = battleLog.map(l => `<div class="log-entry">${l}</div>`).join('');
  }
  function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }

  // ===== REWARD / SHOP / CAMPFIRE / EVENT / END / MEMORIES =====
  function renderReward() {
    const rw = state.run.reward;
    if (!rw) return;
    const lootRow = document.getElementById('reward-loot-row');
    lootRow.innerHTML = '';
    const coinChip = document.createElement('span');
    coinChip.className = 'loot-chip';
    coinChip.textContent = `自动入账 · ${rw.CoinsGained} 晶币`;
    lootRow.appendChild(coinChip);
    if (rw.CoreRewardId) {
      const cd = state.catalog.cores[rw.CoreRewardId];
      const coreChip = document.createElement('span');
      coreChip.className = 'loot-chip pill-gold';
      coreChip.textContent = `已自动装配 · ${cd.name}`;
      bindTooltip(coreChip, '回廊核心 · ' + cd.name, cd.desc);
      lootRow.appendChild(coreChip);
    }

    const row = document.getElementById('reward-cards');
    row.innerHTML = '';
    const locked = !!rw.CardChosen;
    if (locked) rewardPick = -1;
    (rw.CardChoices || []).forEach((cid, idx) => {
      const def = state.catalog.cards[cid];
      const el = buildCardElement(def, false, null, locked ? '已处理' : '点击加入牌组');
      if (locked) {
        el.classList.add('unplayable');
      } else {
        el.classList.add('playable');
        el.onclick = () => {
          if (rewardPick === idx) { applyRewardPick(-1); return; } // 再点一次取消选择
          Sound.hover();
          applyRewardPick(idx);
        };
      }
      row.appendChild(el);
    });
    if (locked) {
      document.getElementById('btn-reward-leave').textContent = '继续前进';
      document.getElementById('btn-reward-skip').disabled = true;
    } else {
      applyRewardPick(rewardPick); // 重渲染后复原高亮，选择不会丢
    }
  }

  // 只切换样式、不重渲染整页：选中的牌立即高亮抬起，其余立即变暗，点变暗的牌即可改选。
  // idx = -1 表示当前没有选中任何牌。
  function applyRewardPick(idx) {
    rewardPick = idx;
    const row = document.getElementById('reward-cards');
    Array.prototype.forEach.call(row.children, (el, i) => {
      const picked = i === idx;
      el.classList.toggle('picked', picked);
      el.classList.toggle('dimmed', idx >= 0 && !picked);
      const tag = el.querySelector('.card-price-tag');
      if (tag) tag.textContent = idx < 0 ? '点击加入牌组' : (picked ? '已选择' : '点击更换');
    });
    document.getElementById('btn-reward-leave').textContent = idx >= 0 ? '确认所选卡牌 · 继续前进' : '继续前进';
    // 已经选了一张牌，「跳过选牌」就自相矛盾了，先取消选择再跳过。
    document.getElementById('btn-reward-skip').disabled = idx >= 0;
  }

  function renderShop() {
    const sh = state.run.shop;
    if (!sh) return;
    document.getElementById('shop-burn-price').textContent = sh.RemoveCardPrice;
    document.getElementById('shop-refresh-price').textContent = sh.RefreshPrice;
    document.getElementById('btn-shop-burn').disabled = sh.RemovedCardHere || state.run.coins < sh.RemoveCardPrice || state.run.deck.length <= 5;
    document.getElementById('btn-shop-refresh').disabled = sh.RefreshedHere || state.run.coins < sh.RefreshPrice;

    const cardsRow = document.getElementById('shop-cards');
    cardsRow.innerHTML = '';
    (sh.Cards || []).forEach(o => {
      const def = state.catalog.cards[o.CardId];
      const canBuy = !o.Sold && state.run.coins >= o.Price;
      const el = buildCardElement(def, o.Upgraded, null, o.Sold ? '已售罄' : `晶币 ${o.Price}`);
      el.classList.add(canBuy ? 'playable' : 'unplayable');
      if (canBuy) {
        el.onclick = async () => {
          const res = await api('/api/shop/buy_card', { offerIndex: o.OfferIndex });
          if (res.ok) Sound.buy();
          showToast(res.message); state = res; render();
        };
      }
      cardsRow.appendChild(el);
    });

    const coresRow = document.getElementById('shop-cores');
    coresRow.innerHTML = '';
    (sh.Cores || []).forEach(o => {
      const cd = state.catalog.cores[o.CoreId];
      const canBuy = !o.Sold && state.run.coins >= o.Price;
      const el = document.createElement('div');
      el.className = 'core-offer-card' + (o.Sold ? ' sold' : '');
      el.innerHTML = `
        <div style="display:flex;justify-content:space-between;font-weight:800;color:var(--gold-bright)">
          <span>◆ ${cd.name}</span><span>${o.Sold ? '已售罄' : `晶币 ${o.Price}`}</span>
        </div>
        <div style="font-size:13px;color:#cdd9ee;line-height:1.45">${cd.desc}</div>
      `;
      if (canBuy) {
        el.onclick = async () => {
          const res = await api('/api/shop/buy_core', { offerIndex: o.OfferIndex });
          if (res.ok) Sound.echo();
          showToast(res.message); state = res; render();
        };
      }
      coresRow.appendChild(el);
    });
  }

  function renderCampfire() {
    const used = state.run.campfireUsed;
    const isLayerRest = !!state.run.isLayerRest;
    document.getElementById('campfire-title').textContent = isLayerRest ? '层间熔炉休整' : '熔炉营地';
    document.getElementById('campfire-msg').textContent = isLayerRest
      ? '选择一项休整，然后返回层间结算继续深入下一层'
      : '在迎战领主前选择一项休整方式';
    document.getElementById('btn-campfire-leave').textContent = isLayerRest
      ? '返回层间结算 · 进入下一层'
      : '启程前往领主之门';

    const grid = document.getElementById('campfire-options');
    grid.innerHTML = '';
    const options = [
      {
        sigil: '息', kind: '调息', title: '熔炉回血',
        sub: `回复 ${(state.run.talents || []).includes('talent_mending') ? '52.5%' : '35%'} 最大生命`,
        onClick: async () => { const res = await api('/api/campfire/rest', {}); if (res.ok) Sound.heal(); document.getElementById('campfire-msg').textContent = res.message; state = res; render(); }
      },
      {
        sigil: '锻', kind: '锻造', title: '升级卡牌 (+)',
        sub: '选择牌组中 1 张未升级卡牌进行强化锻造',
        onClick: () => openDeckModal('upgrade', '选择要锻造升级的卡牌', state.run.deck)
      }
    ];
    if (isLayerRest) {
      options.push({
        sigil: '熔', kind: '熔毁', title: '丢弃卡牌（熔毁）',
        sub: '选择牌组中 1 张卡牌永久移除（至少保留 5 张）',
        onClick: () => openDeckModal('burn', '选择要熔毁的卡牌', state.run.deck)
      });
    } else {
      options.push({
        sigil: '雷', kind: '拓印', title: '拓印雷域地脉',
        sub: '下场战斗前廊起手自动成为「雷域」',
        onClick: async () => { const res = await api('/api/campfire/infuse', { terrain: 5 }); if (res.ok) Sound.echo(); document.getElementById('campfire-msg').textContent = res.message; state = res; render(); }
      });
    }
    options.forEach(o => {
      const card = document.createElement('div');
      card.className = 'door-card';
      card.style.opacity = used ? '0.45' : '1';
      card.innerHTML = `<div class="door-sigil">${o.sigil}</div><div class="door-kind">${o.kind}</div><div class="door-title">${o.title}</div><div class="door-sub">${o.sub}</div>`;
      if (!used) card.onclick = o.onClick;
      grid.appendChild(card);
    });
  }

  function renderEvent() {
    const ev = state.run.event;
    if (!ev) return;
    document.getElementById('event-title').textContent = ev.Title;
    document.getElementById('event-body').textContent = ev.Body;
    const ch = document.getElementById('event-choices');
    const out = document.getElementById('event-outcome');
    const leaveBtn = document.getElementById('btn-event-leave');
    ch.innerHTML = '';
    if (!ev.Resolved) {
      out.classList.add('hidden'); leaveBtn.classList.add('hidden');
      (ev.Choices || []).forEach(c => {
        const b = document.createElement('button');
        b.className = 'event-choice-btn'; b.disabled = !c.Enabled;
        b.innerHTML = `<span>${c.Label}</span><small>${c.Hint}</small>`;
        b.onclick = async () => { Sound.click(); state = await api('/api/event/choose', { choiceIndex: c.Index }); render(); };
        ch.appendChild(b);
      });
    } else {
      out.textContent = ev.OutcomeText; out.classList.remove('hidden'); leaveBtn.classList.remove('hidden');
    }
  }

  function renderLayerTransition() {
    const r = state.run;
    const layer = r.layer || 1;
    const pending = r.pendingTalents || [];
    document.getElementById('layer-title').textContent = `第 ${layer} 层回廊已贯通`;
    document.getElementById('layer-sub').textContent = pending.length
      ? '选择一项天赋，它将保留至所有后续层（牌组与道具同步继承）'
      : '可回营地升级 / 熔毁卡牌 / 回血，或直接深入下一层';

    const talentDefs = {};
    (state.catalog.talents || []).forEach(t => { talentDefs[t.Id] = t; });
    const grid = document.getElementById('layer-talents');
    grid.innerHTML = '';
    if (pending.length === 0) {
      const done = document.createElement('div');
      done.className = 'talent-done';
      done.textContent = '已选择天赋 · 可继续深入或休整';
      grid.appendChild(done);
    } else {
      pending.forEach((id, idx) => {
        const def = talentDefs[id] || { Name: id, Desc: '' };
        const card = document.createElement('div');
        card.className = 'talent-card';
        card.innerHTML = `<div class="talent-name">${def.Name}</div><div class="talent-desc">${def.Desc}</div><div class="talent-pick">选择此天赋</div>`;
        card.onclick = async () => {
          if (busy) return;
          Sound.echo();
          const res = await api('/api/layer/talent', { choiceIndex: idx });
          if (!res.ok) { showToast(res.message || res.error); return; }
          state = res; render();
        };
        grid.appendChild(card);
      });
    }

    const actions = document.getElementById('layer-actions');
    actions.classList.toggle('hidden', pending.length > 0);
    const restBtn = document.getElementById('btn-layer-rest');
    restBtn.disabled = !!r.layerRestUsed;
    restBtn.textContent = r.layerRestUsed ? '本层休整已用完' : '回营地休整（每层一次）';
    document.getElementById('btn-layer-next').textContent = `深入第 ${layer + 1} 层回廊`;
  }

  function renderEnd() {
    const r = state.run;
    document.getElementById('end-title').textContent = r.victory ? '终焉之门开启' : '余烬重燃';
    document.getElementById('end-sub').textContent = `第 ${r.layer || 1}/6 层 · 种子 ${r.seed} · 获得局外余烬 +${r.ashEarned}（总计 ${state.meta.Ash}）`;
    document.getElementById('end-core').classList.toggle('hidden', !(r.victory && (state.meta.RainbowGemObtained || state.meta.CorridorCoreObtained)));
    const defeatHint = document.getElementById('end-defeat-hint');
    defeatHint.classList.toggle('hidden', !!r.victory);
    if (!r.victory) {
      defeatHint.innerHTML = `⚔ 本局在第 ${r.layer || 1} 层第 ${r.actIndex + 1} 幕战败 · <b>未通过关底领主</b><br/>` +
        `<small>只有击败第 6 幕的守关领主（终焉之主）才会触发天赋选择与下一层入口；战败则本局结束，回到主菜单。</small>`;
    }

    const storyBox = document.getElementById('end-story-box');

    if (r.victory) {
      // 通关后直接播放唯一终章，不再让玩家做多余抉择。
      const ending = STORY.VICTORY_REVELATION;
      storyBox.innerHTML =
        `<b>${ending.speaker}</b>${ending.quote}` +
        `<br/><br/><b>终章 · ${ending.title}</b>${ending.epilogue}`;
    } else {
      const whisper = STORY.DEFEAT_WHISPERS[(state.meta.TotalRunsPlayed || 0) % STORY.DEFEAT_WHISPERS.length];
      storyBox.innerHTML = `<b>余烬回响（新记忆碎片已收录至主菜单「回廊记忆册」）</b>${whisper}`;
    }

    document.getElementById('end-stats').innerHTML = `
      <div class="end-stat"><b>${r.layer || 1}/6</b><span>抵达层数</span></div>
      <div class="end-stat"><b>${r.victory ? '6/6' : `${r.actIndex + 1}/6`}</b><span>推进幕数</span></div>
      <div class="end-stat"><b>${r.totalTurns}</b><span>累计回合</span></div>
      <div class="end-stat"><b>${r.chemistryTriggers}</b><span>地脉化学次数</span></div>
      <div class="end-stat"><b>${r.enemiesDefeated}</b><span>净化守卫</span></div>
    `;
  }

  function openMemoriesModal() {
    const unlocked = state.meta.UnlockedMemories || [];
    const list = document.getElementById('memories-list');
    list.innerHTML = '';
    STORY.MEMORY_CODEX.forEach(m => {
      const has = unlocked.includes(m.id);
      const item = document.createElement('div');
      item.className = 'memory-item' + (has ? '' : ' locked');
      item.innerHTML = `<h4>${has ? m.title : '未解锁的记忆碎片'}</h4><p>${has ? m.body : '继续深入元素回廊，拼凑百年前的真相……'}</p>`;
      list.appendChild(item);
    });
    openModal('modal-memories');
  }

  function openAchievementsModal() {
    const list = document.getElementById('achievements-list');
    list.innerHTML = '';
    const unlocked = state.meta.AchievementIds || [];
    (state.catalog.achievements || []).forEach(a => {
      const has = unlocked.includes(a.Id);
      const item = document.createElement('div');
      item.className = 'memory-item' + (has ? '' : ' locked');
      item.innerHTML = `<h4>${has ? '◆ ' + a.Name : '未解锁的印记'}</h4><p>${has ? a.Desc : '继续前进，让旅途替你写下名字。'}</p>`;
      list.appendChild(item);
    });
    openModal('modal-achievements');
  }

  let achievementToastShown = null;
  function renderAchievementToast() {
    const id = state.meta.PendingAchievementId;
    if (!id || achievementToastShown === id) return;
    const def = (state.catalog.achievements || []).find(a => a.Id === id);
    if (!def) return;
    achievementToastShown = id;
    showToast(`成就解锁 · ${def.Name}`);
    api('/api/achievement/ack', {}).then(res => { if (res && res.ok) state = res; });
  }

  function openDeckModal(mode, title, cardsList) {
    document.getElementById('modal-deck-title').textContent = title;
    document.getElementById('modal-deck-sub').textContent =
      mode === 'burn' ? '点击任意一张牌将其投入烬炉永久焚毁' :
      mode === 'upgrade' ? '点击任意一张未升级的牌锻造强化 (+)' : `共 ${cardsList.length} 张卡牌`;

    const grid = document.getElementById('modal-deck-grid');
    grid.innerHTML = '';
    cardsList.forEach(ci => {
      const def = state.catalog.cards[ci.CardId || ci.cardId];
      if (!def) return;
      const upg = !!(ci.Upgraded || ci.upgraded);
      const iid = ci.InstanceId || ci.instanceId;
      const el = buildCardElement(def, upg, null, mode === 'burn' ? '点击焚毁' : mode === 'upgrade' ? (upg ? '已升级' : '点击锻造') : null);
      if (mode === 'burn') {
        el.classList.add('playable');
        el.onclick = async () => {
          const isCampfire = state.run.screen === 'Campfire';
          const price = state.run.shop ? state.run.shop.RemoveCardPrice : 0;
          const ok = await askConfirm({
            title: '熔毁卡牌',
            body: `将「<b>${def.name}${upg ? '+' : ''}</b>」投入烬炉永久焚毁？` +
                  `<span class="confirm-note">` +
                  (isCampfire ? '本次营地休整只能熔毁一张牌，' : `需要支付 <b>${price}</b> 晶币，`) +
                  `焚毁后无法恢复，牌组至少保留 5 张。</span>`,
            okText: '确认焚毁'
          });
          if (!ok) return;
          const burnApi = isCampfire ? '/api/campfire/burn_card' : '/api/shop/burn_card';
          const res = await api(burnApi, { cardInstanceId: iid });
          if (res.ok) Sound.burnCard();
          showToast(res.message); state = res; closeTopModal(); render();
        };
      } else if (mode === 'upgrade') {
        if (!upg && def.category !== 'Curse') {
          el.classList.add('playable');
          el.onclick = async () => {
            // 锻造是不可撤销的一步，选中卡牌后先确认，确认了才真正调接口
            const descBefore = def.desc || '';
            const descAfter = def.upgradedDesc || descBefore;
            const costChanged = def.apCost !== def.upgradedApCost;
            const ok = await askConfirm({
              title: '锻造强化',
              body: `将「<b>${def.name}</b>」锻造为「<b>${def.name}+</b>」？` +
                    `<div class="confirm-compare">` +
                      `<div class="cc-row"><span class="cc-tag">现在</span><span class="cc-text">${descBefore}</span></div>` +
                      `<div class="cc-row cc-after"><span class="cc-tag">锻造后</span><span class="cc-text">${descAfter}` +
                        (costChanged ? `<span class="cc-cost">费用 ${def.apCost} → ${def.upgradedApCost}</span>` : '') +
                      `</span></div>` +
                    `</div>` +
                    `<span class="confirm-note">本次营地休整只能锻造一张牌，确认后无法更改。</span>`,
              okText: '确认锻造'
            });
            if (!ok) return;
            const res = await api('/api/campfire/upgrade', { cardInstanceId: iid });
            if (res.ok) Sound.anvil();
            document.getElementById('campfire-msg').textContent = res.message;
            state = res; closeTopModal(); render();
          };
        } else el.classList.add('unplayable');
      }
      grid.appendChild(el);
    });
    openModal('modal-deck');
  }

  // ===== GLOBAL MOUSE & KEYBOARD =====
  window.addEventListener('mousemove', e => {
    if (!activeCard) return;
    if (Math.hypot(e.clientX - activeCard.downX, e.clientY - activeCard.downY) > 10) activeCard.moved = true;
    const tr = activeCard.def.targetRule;

    if (tr === 'SingleEnemy') {
      let tx = e.clientX, ty = e.clientY;
      let col = '#6cf0c2';
      if (hoveredEnemyId >= 0) {
        const uEl = document.getElementById('enemy-unit-' + hoveredEnemyId);
        if (uEl) {
          const r = uEl.getBoundingClientRect();
          tx = r.left + r.width / 2; ty = r.top + r.height * 0.45;
          const isCombo = currentPreview && ((currentPreview.TriggeredReactions && currentPreview.TriggeredReactions.length > 0) ||
            (currentPreview.EnemyDeltas || []).some(d => d.WillDisruptIntent || d.IsLethal));
          col = isCombo ? '#ffe48a' : '#6cf0c2';
        }
      }
      drawBezierArrow(activeCard.startX, activeCard.startY, tx, ty, col);
    } else if (tr === 'CorridorZone') {
      drawBezierArrow(activeCard.startX, activeCard.startY, e.clientX, e.clientY, hoveredZoneIdx >= 0 ? '#ffe48a' : '#6cf0c2');
    } else if (e.clientY < window.innerHeight - 235) {
      drawBezierArrow(activeCard.startX, activeCard.startY, e.clientX, e.clientY, '#ffe48a');
    } else {
      hideBezierArrow();
    }
  });

  window.addEventListener('mouseup', e => {
    if (!activeCard || e.button !== 0) return;
    const tr = activeCard.def.targetRule;
    if (tr === 'SelfOrNone' || tr === 'AllEnemies') {
      if (!activeCard.moved || e.clientY < window.innerHeight - 230) playActiveCard(-1, 0);
      else cancelTargeting();
      return;
    }
    if (tr === 'SingleEnemy' && hoveredEnemyId >= 0) { playActiveCard(hoveredEnemyId, hoveredZoneIdx); return; }
    if (tr === 'CorridorZone' && hoveredZoneIdx >= 0) { playActiveCard(-1, hoveredZoneIdx); return; }
    if (!activeCard.isDragging || (activeCard.moved && e.clientY < window.innerHeight - 220)) cancelTargeting();
    else activeCard.isDragging = false;
  });

  window.addEventListener('contextmenu', e => {
    e.preventDefault();
    if (activeCard) cancelTargeting();
  });

  window.addEventListener('keydown', e => {
    if (e.key === 'Escape') {
      if (sceneBusy) return; // 过渡期间不弹设置面板
      if (activeCard) { cancelTargeting(); return; }
      if (closeTopModal()) return;
      openModal('modal-settings');
      return;
    }
    if (e.key === 'F11') { e.preventDefault(); api('/api/app/fullscreen', {}); return; }
    if (!state || state.run.screen !== 'Battle' || modalStack.length > 0 || busy) return;

    if (e.key === 'e' || e.key === 'E' || e.key === ' ') { e.preventDefault(); document.getElementById('btn-end-turn').click(); }
    else if (e.key === 'z' || e.key === 'Z') document.getElementById('btn-undo').click();
    else if (e.key === 'd' || e.key === 'D') document.getElementById('btn-draw-pile').click();
    else if (e.key === 'a' || e.key === 'A') document.getElementById('btn-discard-pile').click();
    else if (e.key >= '1' && e.key <= '9') {
      const cards = document.querySelectorAll('#hand-fan .card-view');
      const idx = Number(e.key) - 1;
      if (cards[idx]) cards[idx].dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true }));
    }
  });

  function bindStaticEvents() {
    for (let z = 0; z < 3; z++) {
      const slab = document.getElementById('zone-' + z);
      slab.addEventListener('mouseenter', () => {
        if (activeCard && activeCard.def.targetRule === 'CorridorZone') {
          hoveredZoneIdx = z; updateTargetingHighlights();
          requestPreview(activeCard.instanceId, -1, z);
        }
      });
      slab.addEventListener('mouseleave', () => {
        if (hoveredZoneIdx === z && hoveredEnemyId < 0) {
          hoveredZoneIdx = -1; updateTargetingHighlights(); clearPreviewOverlays();
        }
      });
      slab.addEventListener('click', () => {
        if (activeCard && activeCard.def.targetRule === 'CorridorZone') playActiveCard(-1, z);
      });
    }

    document.getElementById('btn-curtain-next').onclick = async () => {
      Sound.unlock(); Sound.click();
      if (curtainIdx < STORY.PROLOGUE_CURTAIN.length - 1) {
        curtainIdx++; renderCurtainBeat();
      } else {
        document.getElementById('story-curtain').classList.add('hidden');
        prevEnemyZones = {};
        state = await api('/api/prologue/start', {});
        Sound.draw();
        render();
      }
    };
    document.getElementById('btn-curtain-skip').onclick = async () => {
      Sound.unlock(); Sound.click();
      Voice.stop();
      prologueSkipRequested = true; // 跳过不等于打完，别播「序章完成」
      document.getElementById('story-curtain').classList.add('hidden');
      state = await api('/api/prologue/skip', {});
      render();
    };
    document.getElementById('btn-skip-prologue').onclick = async () => {
      Sound.click();
      Voice.stop();
      prologueSkipRequested = true;
      hideDialogue();
      state = await api('/api/prologue/skip', {});
      render();
    };
    document.getElementById('btn-close-dlg').onclick = () => {
      Sound.click();
      if (pendingDialogue) {
        const nxt = pendingDialogue;
        showDialogue(nxt.speaker, nxt.text, nxt.badge, false, null);
      } else {
        hideDialogue();
      }
    };

    document.getElementById('btn-replay-prologue').onclick = () => { Sound.unlock(); Sound.click(); startPrologueCurtain(); };
    document.getElementById('btn-open-memories').onclick = () => { Sound.unlock(); Sound.click(); openMemoriesModal(); };
    document.getElementById('btn-close-memories').onclick = () => { Sound.click(); closeTopModal(); };
    document.getElementById('btn-open-achievements').onclick = () => { Sound.unlock(); Sound.click(); openAchievementsModal(); };
    document.getElementById('btn-close-achievements').onclick = () => { Sound.click(); closeTopModal(); };

    document.getElementById('btn-continue-run').onclick = async () => {
      if (sceneBusy) return;
      Sound.unlock();
      await playSceneTransition(async () => {
        const res = await api('/api/run/continue', {});
        if (!res || !res.ok) {
          showToast((res && (res.message || res.error)) || '没有可以继续的旅程');
          return false;
        }
        state = res;
        Sound.echo();
        render();
        return true;
      }, runDestinationLabel);
    };
    document.getElementById('btn-start-run').onclick = async () => {
      if (sceneBusy) return;
      Sound.unlock();
      const seedStr = document.getElementById('seed-input').value.trim();
      const seed = seedStr ? (parseInt(seedStr, 10) || 0) : 0;
      await playSceneTransition(async () => {
        const res = await api('/api/run/start', { staffId: selectedStaffId, seed });
        if (!res || !res.ok) {
          showToast((res && (res.message || res.error)) || '无法开始新的旅程');
          return false;
        }
        state = res;
        Sound.echo();
        render();
        return true;
      }, runDestinationLabel);
    };

    document.getElementById('btn-layer-rest').onclick = async () => {
      if (busy) return;
      Sound.click();
      const res = await api('/api/layer/rest', {});
      if (!res.ok) { showToast(res.message || res.error); return; }
      state = res; render();
    };
    document.getElementById('btn-layer-next').onclick = async () => {
      if (busy || sceneBusy) return;
      Sound.unlock();
      await playSceneTransition(async () => {
        const res = await api('/api/layer/next', {});
        if (!res || !res.ok) {
          showToast((res && (res.message || res.error)) || '无法进入下一层');
          return false;
        }
        state = res;
        Sound.echo();
        render();
        return true;
      }, runDestinationLabel);
    };

    document.getElementById('btn-end-turn').onclick = async () => {
      if (busy) return;
      Sound.unlock(); Sound.click(); Sound.resetCombo(); cancelTargeting(); busy = true;
      const stageRect = document.getElementById('battle-stage').getBoundingClientRect();
      const heroRect = document.getElementById('hero-sprite-wrap').getBoundingClientRect();
      const res = await api('/api/battle/end_turn', {});
      await playBattleEventsVfx(res.events || [], heroRect.left - stageRect.left + heroRect.width * 0.5, heroRect.top - stageRect.top + heroRect.height * 0.5, stageRect);
      state = res; busy = false; render();
    };

    document.getElementById('btn-undo').onclick = async () => {
      if (busy) return;
      Sound.click(); cancelTargeting();
      const res = await api('/api/battle/undo', {});
      showToast(res.message); state = res; render();
    };

    document.getElementById('btn-dev-skip').onclick = async () => {
      if (busy) return;
      if (!confirm('开发者模式：确定跳过当前关卡？\n（不计战斗奖励，Boss 关会直接进入下一幕）')) return;
      Sound.click(); cancelTargeting(); busy = true;
      const res = await api('/api/dev/skip_battle', {});
      showToast(res.message || (res.ok ? '已跳过当前关卡' : '跳过失败'));
      state = res; busy = false; render();
    };

    document.getElementById('btn-dev-skip-layer').onclick = async () => {
      if (busy) return;
      if (!confirm('开发者模式：确定跳过该层？\n（直接进入下一层，不发本层天赋与奖励）')) return;
      Sound.click(); cancelTargeting(); busy = true;
      const res = await api('/api/dev/skip_layer', {});
      showToast(res.message || (res.ok ? '已进入下一层' : '跳层失败'));
      state = res; busy = false; render();
    };

    document.getElementById('btn-deck-view').onclick = () => { Sound.click(); openDeckModal('view', '完整牌组', state.run.deck); };
    document.getElementById('btn-draw-pile').onclick = () => { Sound.click(); openDeckModal('view', '抽牌堆（乱序）', state.battle.drawPile); };
    document.getElementById('btn-discard-pile').onclick = () => { Sound.click(); openDeckModal('view', '弃牌堆', state.battle.discardPile); };
    document.getElementById('btn-exhaust-pile').onclick = () => { Sound.click(); openDeckModal('view', '消耗堆', state.battle.exhaustPile); };
    document.getElementById('btn-close-deck').onclick = () => { Sound.click(); closeTopModal(); };
    document.getElementById('modal-confirm-ok').onclick = () => { Sound.click(); settleConfirm(true); closeModal('modal-confirm'); };
    document.getElementById('modal-confirm-cancel').onclick = () => { Sound.click(); settleConfirm(false); closeModal('modal-confirm'); };

    document.getElementById('btn-battle-log').onclick = () => { Sound.click(); document.getElementById('battle-log-drawer').classList.toggle('hidden'); };
    document.getElementById('btn-close-log').onclick = () => { Sound.click(); document.getElementById('battle-log-drawer').classList.add('hidden'); };

    document.getElementById('btn-reward-skip').onclick = async () => { Sound.buy(); rewardPick = -1; state = await api('/api/reward/skip', {}); render(); };
    document.getElementById('btn-reward-leave').onclick = async () => {
      if (sceneBusy) return;
      Sound.unlock();
      Sound.click();
      const rw = state.run.reward;
      // 选择是本地暂存的：过场遮罩盖满时再真正入组 + 离开，玩家看不到中间的跳变。
      const pickIdx = (rw && !rw.CardChosen && rewardPick >= 0) ? rewardPick : -1;
      const pickedCard = pickIdx >= 0 ? state.catalog.cards[rw.CardChoices[pickIdx]] : null;
      // 文案延迟到遮罩盖满后才求值：这时 state 已更新，能给出正确的落点。
      const label = () => (pickedCard && pickedCard.name ? '已加入牌组 · ' + pickedCard.name : runDestinationLabel());
      await playSceneTransition(async () => {
        if (pickIdx >= 0) {
          const picked = await api('/api/reward/pick', { choiceIndex: pickIdx });
          if (picked && picked.ok === false) {
            // 入组失败就别把玩家送走：遮罩退回去，选择的牌还亮着，可以重新点。
            showToast(picked.message || '选牌失败，请再试一次');
            return false;
          }
          if (picked && picked.run) state = picked;
        }
        const res = await api('/api/reward/leave', {});
        if (!res || !res.ok) {
          showToast((res && res.message) || '无法离开结算页');
          render(); // 入组可能已经成功，先把界面拉回和后端一致的状态
          return false;
        }
        state = res;
        Sound.echo();
        render();
        return true;
      }, label);
    };
    document.getElementById('btn-shop-burn').onclick = () => { Sound.click(); openDeckModal('burn', '烬炉删牌', state.run.deck); };
    document.getElementById('btn-shop-refresh').onclick = async () => { const res = await api('/api/shop/refresh', {}); if (res.ok) Sound.draw(); showToast(res.message); state = res; render(); };
    document.getElementById('btn-shop-leave').onclick = async () => { Sound.click(); state = await api('/api/shop/leave', {}); render(); };
    document.getElementById('btn-campfire-leave').onclick = async () => { Sound.click(); state = await api('/api/campfire/leave', {}); render(); };
    document.getElementById('btn-event-leave').onclick = async () => { Sound.click(); state = await api('/api/event/leave', {}); render(); };
    document.getElementById('btn-end-menu').onclick = async () => {
      if (sceneBusy) return;
      Sound.unlock();
      const victory = !!(state && state.run && state.run.victory);
      await playSceneTransition(async () => {
        const res = await api('/api/run/menu', {});
        if (!res || !res.ok) { showToast('返回主菜单失败'); return false; }
        state = res;
        Sound.click();
        render();
        return true;
      }, victory ? '旅途终结 · 彩虹宝石已在手' : '旅途终结 · 记忆已收录');
    };

    document.getElementById('btn-speed').onclick = () => {
      speedMult = speedMult === 1 ? 1.5 : speedMult === 1.5 ? 2 : 1;
      document.getElementById('btn-speed').textContent = speedMult + 'x';
      document.querySelectorAll('.spd-opt').forEach(b => b.classList.toggle('active', Number(b.dataset.spd) === speedMult));
      Sound.click();
    };
    document.querySelectorAll('.spd-opt').forEach(b => {
      b.onclick = () => {
        speedMult = Number(b.dataset.spd);
        document.getElementById('btn-speed').textContent = speedMult + 'x';
        document.querySelectorAll('.spd-opt').forEach(x => x.classList.toggle('active', x === b));
        Sound.click();
      };
    });
    document.getElementById('btn-settings').onclick = () => { Sound.click(); openModal('modal-settings'); };
    document.getElementById('btn-menu-settings').onclick = () => { Sound.unlock(); Sound.click(); openModal('modal-settings'); };
    document.getElementById('btn-close-settings').onclick = () => { Sound.click(); closeTopModal(); };
    document.getElementById('set-sfx-vol').oninput = e => { Sound.setSfxVol(e.target.value / 100); document.getElementById('set-sfx-label').textContent = e.target.value + '%'; };
    document.getElementById('set-bgm-vol').oninput = e => { Sound.setBgmVol(e.target.value / 100); document.getElementById('set-bgm-label').textContent = e.target.value + '%'; };
    document.getElementById('btn-mute').onclick = e => {
      const m = !Sound.isMuted(); Sound.setMuted(m);
      e.target.textContent = m ? '已静音（点击恢复）' : '开启声音';
    };
    document.getElementById('btn-fullscreen').onclick = () => api('/api/app/fullscreen', {});
    document.getElementById('btn-dev-mode').textContent = devMode ? '已开启' : '关闭';
    document.getElementById('btn-dev-mode').onclick = () => {
      Sound.click();
      devMode = !devMode;
      localStorage.setItem('ec_devmode', devMode ? '1' : '0');
      document.getElementById('btn-dev-mode').textContent = devMode ? '已开启' : '关闭';
      showToast(devMode ? '开发者模式已开启 · 战斗中可跳过关卡与该层' : '开发者模式已关闭');
      render();
    };
    document.getElementById('btn-return-menu').onclick = async () => {
      if (sceneBusy) return;
      Sound.click();
      closeTopModal();
      hideDialogue();

      const backToMenu = async () => {
        const res = await api('/api/run/menu', {});
        if (!res || !res.ok) { showToast('返回主菜单失败'); return false; }
        state = res;
        render();
        return true;
      };

      // 本来就在主菜单（从菜单里开设置再返回）时不必铺 2 秒过场
      if (state && state.run && state.run.screen === 'MainMenu') { await backToMenu(); return; }
      await playSceneTransition(backToMenu, '离开回廊 · 行程已存档');
    };
    document.getElementById('btn-quit-app').onclick = () => api('/api/app/quit', {});
  }

  async function boot() {
    VFX.init(document.getElementById('vfx-canvas'));
    bindStaticEvents();
    state = await api('/api/state');
    render();
    // Auto-open atmospheric Prologue Story & Guided Tutorial on first-ever launch!
    if (state && state.meta && !state.meta.PrologueCompleted) {
      startPrologueCurtain();
    }
  }

  boot();
})();
