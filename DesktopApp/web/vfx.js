// ============================================================
// vfx.js -- 60fps HTML5 Canvas Particle, Arc & Floating Text Engine
// Drives ambient corridor terrain particles, spell bursts,
// lightning conduction arcs, floating numbers & drift-free shake.
// ============================================================
(function (global) {
  const EL_COLOR = {
    Fire: '#ff6e42',
    Ice: '#58caff',
    Poison: '#7de85d',
    Thunder: '#c58cff',
    Wind: '#6cf0c2',
    Light: '#ffe48a',
    None: '#cbd5e1'
  };

  let canvas = null;
  let ctx = null;
  const particles = [];
  const floaters = [];
  const arcs = [];
  let zoneTerrains = ['Neutral', 'Neutral', 'Neutral'];
  let shakeMag = 0;
  let shakeDur = 0;
  let shakeTime = 0;
  let lastTs = 0;

  function init(canvasEl) {
    canvas = canvasEl;
    ctx = canvas.getContext('2d');
    resize();
    window.addEventListener('resize', resize);
    requestAnimationFrame(loop);
  }

  function resize() {
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    canvas.width = Math.max(1, Math.floor(rect.width * devicePixelRatio));
    canvas.height = Math.max(1, Math.floor(rect.height * devicePixelRatio));
    ctx.setTransform(devicePixelRatio, 0, 0, devicePixelRatio, 0, 0);
  }

  function setZoneTerrains(arr) {
    zoneTerrains = arr || ['Neutral', 'Neutral', 'Neutral'];
  }

  function burst(x, y, element, count = 18) {
    const col = EL_COLOR[element] || EL_COLOR.None;
    for (let i = 0; i < count; i++) {
      const a = Math.random() * Math.PI * 2;
      const sp = 55 + Math.random() * 190;
      particles.push({
        x, y,
        vx: Math.cos(a) * sp,
        vy: Math.sin(a) * sp - 25,
        r: 2.5 + Math.random() * 4.5,
        life: 0.45 + Math.random() * 0.35,
        maxLife: 0.8,
        color: col,
        gravity: 140
      });
    }
  }

  function bolt(x1, y1, x2, y2, element) {
    const col = EL_COLOR[element] || EL_COLOR.Light;
    arcs.push({ x1, y1, x2, y2, color: col, life: 0.28, maxLife: 0.28, jagged: element === 'Thunder' });
    burst(x2, y2, element, 16);
  }

  function floatText(x, y, text, color = '#fff', big = false) {
    floaters.push({
      x: x + (Math.random() - 0.5) * 28,
      y,
      text,
      color,
      big,
      life: big ? 1.15 : 0.88,
      maxLife: big ? 1.15 : 0.88
    });
  }

  function shake(mag, dur = 0.25) {
    shakeMag = Math.max(shakeMag, mag);
    shakeDur = Math.max(shakeDur, dur);
    shakeTime = 0;
  }

  function spawnAmbient(dt) {
    for (let z = 0; z < 3; z++) {
      const t = zoneTerrains[z];
      if (!t || t === 'Neutral' || Math.random() > dt * 9) continue;
      const el = document.getElementById('zone-' + z);
      if (!el || !canvas) continue;
      const zr = el.getBoundingClientRect();
      const cr = canvas.getBoundingClientRect();
      const x = zr.left - cr.left + 16 + Math.random() * (zr.width - 32);
      const y = zr.bottom - cr.top - 12 - Math.random() * 45;
      const map = { Scorched: 'Fire', Wet: 'Ice', Frost: 'Ice', Toxic: 'Poison', Charged: 'Thunder' };
      particles.push({
        x, y,
        vx: (Math.random() - 0.5) * 18,
        vy: t === 'Frost' ? 14 : -26 - Math.random() * 28,
        r: 2 + Math.random() * 2.5,
        life: 0.9 + Math.random() * 0.7,
        maxLife: 1.6,
        color: EL_COLOR[map[t] || 'None'],
        gravity: 0
      });
    }
  }

  function loop(ts) {
    const dt = Math.min(0.05, (ts - lastTs) / 1000 || 0.016);
    lastTs = ts;

    if (ctx && canvas) {
      const w = canvas.width / devicePixelRatio;
      const h = canvas.height / devicePixelRatio;
      ctx.clearRect(0, 0, w, h);

      // Drift-free screen shake applied to battle-stage
      const stage = document.getElementById('battle-stage');
      if (stage) {
        if (shakeDur > 0 && shakeTime < shakeDur) {
          shakeTime += dt;
          const k = 1 - shakeTime / shakeDur;
          const dx = Math.round((Math.random() * 2 - 1) * shakeMag * k);
          const dy = Math.round((Math.random() * 2 - 1) * shakeMag * k);
          stage.style.transform = `translate(${dx}px, ${dy}px)`;
        } else {
          shakeMag = 0; shakeDur = 0;
          if (stage.style.transform) stage.style.transform = '';
        }
      }

      spawnAmbient(dt);

      // Particles
      for (let i = particles.length - 1; i >= 0; i--) {
        const p = particles[i];
        p.life -= dt;
        if (p.life <= 0) { particles.splice(i, 1); continue; }
        p.vy += p.gravity * dt;
        p.x += p.vx * dt;
        p.y += p.vy * dt;
        const a = Math.max(0, p.life / p.maxLife);
        ctx.save();
        ctx.globalAlpha = a;
        ctx.fillStyle = p.color;
        ctx.shadowColor = p.color;
        ctx.shadowBlur = 10;
        ctx.beginPath();
        ctx.arc(p.x, p.y, p.r * a + 0.5, 0, Math.PI * 2);
        ctx.fill();
        ctx.restore();
      }

      // Spell bolts & lightning conduction arcs
      for (let i = arcs.length - 1; i >= 0; i--) {
        const arc = arcs[i];
        arc.life -= dt;
        if (arc.life <= 0) { arcs.splice(i, 1); continue; }
        const a = arc.life / arc.maxLife;
        ctx.save();
        ctx.globalAlpha = a;
        ctx.strokeStyle = arc.color;
        ctx.shadowColor = arc.color;
        ctx.shadowBlur = 16;
        ctx.lineWidth = arc.jagged ? 3.5 : 4.5;
        ctx.beginPath();
        ctx.moveTo(arc.x1, arc.y1);
        const segs = arc.jagged ? 7 : 3;
        for (let s = 1; s < segs; s++) {
          const t = s / segs;
          const jitter = arc.jagged ? (Math.random() - 0.5) * 32 : Math.sin(t * Math.PI) * -28;
          ctx.lineTo(arc.x1 + (arc.x2 - arc.x1) * t, arc.y1 + (arc.y2 - arc.y1) * t + jitter);
        }
        ctx.lineTo(arc.x2, arc.y2);
        ctx.stroke();
        ctx.restore();
      }

      // Floating numbers & callouts
      for (let i = floaters.length - 1; i >= 0; i--) {
        const f = floaters[i];
        f.life -= dt;
        if (f.life <= 0) { floaters.splice(i, 1); continue; }
        f.y -= (f.big ? 42 : 56) * dt;
        const t = 1 - f.life / f.maxLife;
        const scale = t < 0.16 ? 0.6 + (t / 0.16) * 0.65 : 1.15 - Math.min(0.15, (t - 0.16) * 0.3);
        const alpha = f.life < 0.32 ? f.life / 0.32 : 1;
        ctx.save();
        ctx.globalAlpha = alpha;
        ctx.translate(f.x, f.y);
        ctx.scale(scale, scale);
        ctx.font = (f.big ? '900 26px' : '900 20px') + ' "Microsoft YaHei UI", sans-serif';
        ctx.textAlign = 'center';
        ctx.lineWidth = 4;
        ctx.strokeStyle = 'rgba(0,0,0,0.88)';
        ctx.strokeText(f.text, 0, 0);
        ctx.fillStyle = f.color;
        ctx.fillText(f.text, 0, 0);
        ctx.restore();
      }
    }

    requestAnimationFrame(loop);
  }

  global.VFX = { init, resize, setZoneTerrains, burst, bolt, floatText, shake, EL_COLOR };
})(window);
