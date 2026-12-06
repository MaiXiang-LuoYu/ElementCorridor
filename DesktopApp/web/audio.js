// ============================================================
// audio.js -- Zero-Leak WebAudio Synthesizer + Combo Pitch Escalation + Ambient BGM
// ============================================================
(function (global) {
  let ctx = null;
  let sfxVol = 0.75;
  let bgmVol = 0.40;
  let muted = false;
  let comboStep = 0;
  let bgmTimer = null;

  function ensureCtx() {
    if (!ctx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (AC) ctx = new AC();
    }
    if (ctx && ctx.state === 'suspended') ctx.resume().catch(() => {});
    return ctx;
  }

  function tone(freq, dur, type = 'sine', gain = 0.18, slideTo = 0, delay = 0) {
    if (muted || sfxVol <= 0) return;
    const c = ensureCtx();
    if (!c) return;
    const now = c.currentTime + delay;
    const osc = c.createOscillator();
    const g = c.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, now);
    if (slideTo > 0) osc.frequency.exponentialRampToValueAtTime(Math.max(30, slideTo), now + dur);
    const peak = Math.max(0.001, gain * sfxVol);
    g.gain.setValueAtTime(0.0001, now);
    g.gain.linearRampToValueAtTime(peak, now + 0.008);
    g.gain.exponentialRampToValueAtTime(0.0001, now + dur);
    osc.connect(g);
    g.connect(c.destination);
    osc.start(now);
    osc.stop(now + dur + 0.02);
  }

  function noise(dur, gain = 0.14, delay = 0, hpFreq = 900) {
    if (muted || sfxVol <= 0) return;
    const c = ensureCtx();
    if (!c) return;
    const n = Math.max(1, Math.floor(c.sampleRate * dur));
    const buf = c.createBuffer(1, n, c.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < n; i++) data[i] = (Math.random() * 2 - 1) * (1 - i / n);
    const src = c.createBufferSource();
    src.buffer = buf;
    const filter = c.createBiquadFilter();
    filter.type = 'highpass';
    filter.frequency.value = hpFreq;
    const g = c.createGain();
    g.gain.value = gain * sfxVol;
    src.connect(filter);
    filter.connect(g);
    g.connect(c.destination);
    src.start(c.currentTime + delay);
  }

  function startBgm() {
    if (bgmTimer) return;
    const chord = [110, 130.81, 164.81, 196, 220, 261.63];
    let idx = 0;
    bgmTimer = setInterval(() => {
      if (muted || bgmVol <= 0 || !ctx || ctx.state !== 'running') return;
      const f = chord[idx % chord.length];
      idx++;
      const now = ctx.currentTime;
      const osc = ctx.createOscillator();
      const g = ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(f, now);
      const peak = 0.032 * bgmVol;
      g.gain.setValueAtTime(0.0001, now);
      g.gain.linearRampToValueAtTime(peak, now + 1.1);
      g.gain.exponentialRampToValueAtTime(0.0001, now + 3.4);
      osc.connect(g);
      g.connect(ctx.destination);
      osc.start(now);
      osc.stop(now + 3.5);
    }, 2800);
  }

  // ===== 预录语音（序章旁白 / 教学配音）=====
  // 先用 fetch 取回整段音频再转成 blob URL。本地服务器不支持 Range 请求，
  // blob 化之后 currentTime 跳转才可靠，也才能把同一个文件切成三段用。
  const VOICE_DIR = 'm4a/';
  const voiceUrls = {};
  const voiceEls = {};
  let voiceActive = null;
  let voiceSeq = 0;
  let voiceCutter = null;
  let voicePending = null;

  async function loadVoiceUrl(file) {
    if (voiceUrls[file]) return voiceUrls[file];
    const res = await fetch(VOICE_DIR + encodeURIComponent(file));
    if (!res.ok) throw new Error('voice ' + res.status + ' ' + file);
    voiceUrls[file] = URL.createObjectURL(await res.blob());
    return voiceUrls[file];
  }

  function voiceVolume() {
    if (muted) return 0;
    return Math.max(0, Math.min(1, sfxVol));
  }

  const Voice = {
    /**
     * cue: 文件名，或 { file, start, end } 指定片段；end 省略表示播到结尾。
     * 同一时刻只允许一条语音，新的会切断旧的。
     */
    async play(cue) {
      Voice.stop();
      if (!cue) return;
      const file = typeof cue === 'string' ? cue : cue.file;
      if (!file) return;
      const start = (typeof cue === 'object' && cue.start) || 0;
      const end = (typeof cue === 'object' && cue.end) || 0;
      if (muted || sfxVol <= 0) return;

      const seq = ++voiceSeq;
      let el = voiceEls[file];
      if (!el) {
        try {
          el = new Audio(await loadVoiceUrl(file));
          voiceEls[file] = el;
        } catch (e) {
          console.warn('[voice] 加载失败：' + file, e);
          return;
        }
        if (seq !== voiceSeq) return;
      }

      // 片段起点要在元数据就绪之后再跳，否则 currentTime 会被忽略
      if (start > 0 && el.readyState < 1) {
        await new Promise(function (resolve) {
          const done = function () { el.removeEventListener('loadedmetadata', done); resolve(); };
          el.addEventListener('loadedmetadata', done);
          setTimeout(done, 1500);
        });
        if (seq !== voiceSeq) return;
      }

      el.volume = voiceVolume();
      try { el.currentTime = start; } catch (e) { /* 极端情况下退回从头播 */ }
      voiceActive = el;

      try {
        await el.play();
      } catch (e) {
        voicePending = cue; // 多半是自动播放被拦，等下一次点击补播
        return;
      }
      if (seq !== voiceSeq) return;

      if (end > 0) {
        // 片段终点由定时器盯着：<audio> 的 timeupdate 只有 4Hz，切得太粗会吃掉半句话
        const cutter = setInterval(function () {
          if (voiceActive !== el) { clearInterval(cutter); return; }
          if (el.currentTime >= end - 0.05 || el.ended) {
            clearInterval(cutter);
            Voice.stop();
          }
        }, 40);
        voiceCutter = cutter;
      }
    },

    stop() {
      voiceSeq++;
      voicePending = null;
      if (voiceCutter) { clearInterval(voiceCutter); voiceCutter = null; }
      if (voiceActive) { try { voiceActive.pause(); } catch (e) { } }
      voiceActive = null;
    },

    // 自动播放被浏览器拦下时，由下一次用户交互补上
    retryPending() {
      if (!voicePending) return;
      const cue = voicePending;
      voicePending = null;
      Voice.play(cue);
    }
  };

  const Sound = {
    unlock() { ensureCtx(); startBgm(); Voice.retryPending(); },
    setSfxVol(v) { sfxVol = v; },
    setBgmVol(v) { bgmVol = v; },
    setMuted(m) { muted = m; if (m) Voice.stop(); },
    isMuted() { return muted; },
    resetCombo() { comboStep = 0; },

    click() { tone(520, 0.045, 'sine', 0.09, 340); },
    hover() { tone(680, 0.025, 'sine', 0.035, 760); },
    draw() { noise(0.06, 0.08, 0, 2200); tone(380, 0.05, 'triangle', 0.05, 520); },
    playCard(el) {
      const pitch = Math.pow(1.06, Math.min(comboStep, 6));
      comboStep++;
      const base = { Fire: 260, Ice: 620, Poison: 210, Thunder: 480, Wind: 420, Light: 580 }[el] || 340;
      tone(base * pitch, 0.14, el === 'Thunder' ? 'sawtooth' : 'triangle', 0.16, base * pitch * 1.45);
      if (el === 'Fire' || el === 'Wind') noise(0.12, 0.12, 0, 1100);
    },
    hit() { tone(190, 0.09, 'square', 0.16, 75); noise(0.07, 0.14, 0, 700); },
    playerHit() { tone(135, 0.18, 'sawtooth', 0.22, 65); noise(0.14, 0.18, 0, 400); },
    ward() { tone(540, 0.15, 'triangle', 0.14, 720); tone(810, 0.18, 'sine', 0.1, 960, 0.04); },
    heal() { tone(523, 0.16, 'sine', 0.14, 659); tone(784, 0.22, 'sine', 0.12, 1046, 0.08); },
    chemistry() {
      const p = Math.pow(1.07, Math.min(comboStep, 8));
      comboStep++;
      tone(220 * p, 0.28, 'sawtooth', 0.2, 85);
      tone(440 * p, 0.26, 'triangle', 0.16, 660 * p, 0.04);
      noise(0.24, 0.2, 0, 900);
    },
    echo() {
      tone(523, 0.15, 'sine', 0.15);
      tone(659, 0.16, 'sine', 0.15, 0, 0.07);
      tone(784, 0.22, 'triangle', 0.17, 1046, 0.14);
    },
    burnCard() { noise(0.32, 0.18, 0, 600); tone(180, 0.3, 'sawtooth', 0.14, 60); },
    /* 铁砧锻造：非谐波金属泛音（2.41/3.86 倍频故意不成整数比）+ 短促敲击气声 */
    anvil() {
      const f = 622.25; // D#5，落在 echo 的和声里不打架
      tone(f, 0.42, 'sine', 0.13, f * 0.985);
      tone(f * 2.41, 0.30, 'sine', 0.085, f * 2.41 * 0.98);
      tone(f * 3.86, 0.20, 'sine', 0.050, f * 3.86 * 0.98);
      tone(f * 0.50, 0.50, 'triangle', 0.07, f * 0.50 * 0.99);
      noise(0.05, 0.22, 0, 2600);      // 锤头落下的瞬间
      noise(0.14, 0.05, 0.012, 3400);  // 金属碎响余韵
    },
    /* 场景切换：气声 + 上滑正弦，配合"擦除"横扫 */
    wipe() { noise(0.35, 0.11, 0, 1200); tone(150, 0.42, 'sine', 0.07, 460, 0.04); },
    buy() { tone(660, 0.08, 'sine', 0.14); tone(880, 0.12, 'sine', 0.14, 0, 0.07); },
    win() { [523, 659, 784, 1046].forEach((n, i) => tone(n, 0.32, 'triangle', 0.16, 0, i * 0.11)); },
    lose() { [392, 349, 311, 233].forEach((n, i) => tone(n, 0.35, 'sawtooth', 0.14, 0, i * 0.14)); }
  };

  global.Sound = Sound;
  global.Voice = Voice;
})(window);
