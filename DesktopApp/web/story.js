// ============================================================
// story.js -- v2.4 全元素魔法师 · 秘境寻宝叙事
// 主角是身经百战、精通多元素反应的魔法师；为寻找提升魔法感知的
// 神秘宝石进入元素回廊。灵是秘境守护者，在第六层终局首次现身。
// ============================================================
(function (global) {
  // 序章旁白三段共用 导入.m4a：0-20s / 20-40s / 40s-结尾（全长 61.6s）
  const PROLOGUE_CURTAIN = [
    {
      speaker: '旁白',
      text: '你不是初出茅庐的学徒。三十年来，你走遍大陆的火山、冰原与雷暴带，熟知每一种元素，也熟知它们彼此碰撞时会诞生什么。',
      voice: { file: '导入.m4a', start: 0, end: 20 }
    },
    {
      speaker: '旁白',
      text: '你听闻过一则传闻：某处秘境深处藏着一枚能提升魔法感知的宝石。有人把它称作「彩虹宝石」，也有人说，那只是守护者编织的诱饵。',
      voice: { file: '导入.m4a', start: 20, end: 40 }
    },
    {
      speaker: '旁白',
      text: '你循着六元素共鸣的痕迹一路追来，最终站在了这座悬浮于虚空的古石长廊前。脚下的石板正泛起微光——元素回廊，终于向你敞开了门。',
      voice: { file: '导入.m4a', start: 40 }
    }
  ];

  const PROLOGUE_STEPS = [
    {
      step: 0,
      badge: '教学 1 / 3 · 位移破招',
      speaker: '回廊残响',
      text: '前排【熔岩守卫】正举锤蓄力重劈。你太熟悉这种节奏了——用【疾风推斥】把他推入中廊，让他的重击当场破招降级。',
      highlightCardId: 'card_wind_push',
      highlightEnemyIdx: 0,
      enemyWhisper: '“……又一个自称精通元素的人……别小看这道火闸。”',
      voice: { file: '教学1.m4a' }
    },
    {
      step: 1,
      badge: '教学 2 / 3 · 冰火相冲染地',
      speaker: '回廊残响',
      text: '很好。中廊满是焦土与灼烧，对带灼烧的【焰苗小鬼】打出【冰火相冲】——冰火相撞会把石板化作导电的【水洼】。',
      highlightCardId: 'card_ice_clash',
      highlightEnemyIdx: 1,
      enemyWhisper: null,
      voice: { file: '教学2.m4a' }
    },
    {
      step: 2,
      badge: '教学 3 / 3 · 水雷传导清场',
      speaker: '回廊残响',
      text: '就是现在。中廊已被浸为水洼，把【落雷引弧】劈向任意敌人——闪电会顺着水面贯穿整段走廊。这正是你赖以成名的手段。',
      highlightCardId: 'card_thunder_arc',
      highlightEnemyIdx: 1,
      enemyWhisper: null,
      voice: { file: '教学3.m4a' }
    },
    {
      step: 3,
      badge: '序章收尾 · 正式寻宝',
      speaker: '回廊残响',
      text: '你的手法没有生疏。解决残余敌人，继续深入——六道元素回廊之后，那枚宝石应该正在等你。',
      highlightCardId: null,
      highlightEnemyIdx: -1,
      enemyWhisper: null,
      voice: { file: '序章收尾.m4a' }
    }
  ];

  // 仅「序章战斗打赢」时播报；玩家主动跳过教学不播
  const PROLOGUE_COMPLETE_VOICE = { file: '序章完成.m4a' };

  const BOSS_DIALOGUES = {
    boss_cinder_lord: {
      intro: {
        speaker: '焚誓者 · 炽焰领主',
        text: '“第一道火闸。多少人说着‘只差一步’，最后都成了焦土。你若是来取宝石的，就先证明你配得上火焰的认可。”'
      },
      phase2: {
        speaker: '焚誓者 · 炽焰领主',
        text: '“竟然用他自己的火反制他……很好。宝石不在我这里，但在我身后的路上。继续吧，全元素的魔法师。”'
      }
    },
    boss_tide_sovereign: {
      intro: {
        speaker: '沉誓者 · 渊潮领主',
        text: '“水会记住所有涉过它的人。你的倒影里有六种颜色——罕见。可越是罕见，越容易被秘境本身盯上。”'
      },
      phase2: {
        speaker: '沉誓者 · 渊潮领主',
        text: '“你把我的潮水变成了导电的水洼……我认输。第二道门开了，但记住：感知得越深，看见的真相越刺眼。”'
      }
    },
    boss_thunder_warden: {
      intro: {
        speaker: '失律者 · 霆狱领主',
        text: '“雷声里藏着无数谎言。有人说宝石能提升感知，也有人说它是封印的锁。你究竟想用那枚宝石看见什么？”'
      },
      introReply: {
        speaker: '回廊残响',
        text: '你没有回答。你的法杖已经给出了答案。'
      },
      phase2: {
        speaker: '失律者 · 霆狱领主',
        text: '“你把雷顺着水面导回来了！……那种反应，不该是‘人类’能随手使出的。去吧，第四道门后风更大。”'
      }
    },
    boss_sky_warden: {
      intro: {
        speaker: '逐风者 · 天穹领主',
        text: '“第四道风闸。风会吹散浮名，也会吹散犹豫。你追了这么久，真的只是为了‘感知’两个字吗？”'
      },
      phase2: {
        speaker: '逐风者 · 天穹领主',
        text: '“风向被你改写了……你不是在适应秘境，你在学着把它当成武器。第五道门，就在风停的地方。”'
      }
    },
    boss_terrain_lord: {
      intro: {
        speaker: '镇岳者 · 地脉领主',
        text: '“第五道门后埋着地脉的根。宝石就在更深处——但从来没有访客活着走到那里。石头不说话，我替它问一句：你准备好了吗？”'
      },
      phase2: {
        speaker: '镇岳者 · 地脉领主',
        text: '“连山体都在你的反应里震颤……去吧。第六道门后，秘境的主人会第一次睁开眼。”'
      }
    },
    boss_final_sovereign: {
      intro: {
        speaker: '守望者 · 终焉之主',
        text: '“最后一扇门。我是灵留下的最后一道考验，也是宝石的守门人。你已走过五道回廊，却还未见过我——现在，你终于站在我面前了。”'
      },
      phase2: {
        speaker: '守望者 · 终焉之主',
        text: '“六种元素在你手中像呼吸一样自然……难怪灵会说‘就是他’。门开了，去见她吧。她等这一刻，比宝石本身更久。”'
      }
    }
  };

  const VICTORY_REVELATION = {
    speaker: '秘境守护者 · 灵',
    quote: '“我第一次见到你，就是在这一刻。别意外——秘境里的我，只在终点现身。你带着六枚元素核心走到这里，它们认得你，你也认得它们。现在，把它们交给我。”（六枚核心在你掌心熔为一枚虹色宝石。灵轻轻一推，你将眼前的回廊与她一同留在身后。）',
    title: '带走彩虹宝石 · 继续旅途',
    epilogue: '你握着彩虹宝石走出秘境。山风穿过你的法袍，曾经模糊的元素脉络如今像掌纹一样清晰。你知道，这不是终点，只是下一段旅程的起点。'
  };

  const DEFEAT_WHISPERS = [
    '回廊深处传来一声极轻的叹息，像有人在门后摇头，却没有出声。',
    '你临倒下前看见六种元素同时从法杖中溢出，又依次熄灭——它们还没有选好主人。',
    '“感知宝石……”这个念头依然清晰。倒下不算什么，你比任何人都清楚，老练的魔法师最擅长的事就是再来一次。',
    '石廊把你的脚印收进尘埃。下一次踏入这里时，它会记得你走过更深的那一层。'
  ];

  const MEMORY_CODEX = [
    {
      id: 'mem_awakening',
      title: '记忆碎片 I · 六种颜色的来路',
      body: '你不是在回廊里醒来的失忆者。你是主动走进来的——从火山的灰、冰原的霜、雷暴的紫、风口的青、山根的褐到暗夜的黑，你一路收集着元素留下的线索。'
    },
    {
      id: 'mem_first_ash',
      title: '记忆碎片 II · 余烬是路标',
      body: '战败时化作的余烬并不抹去记忆。每一次重来，你都带着上一局的手感回到入口——这也是你能在三十年里活下来的原因。'
    },
    {
      id: 'mem_cinder_oath',
      title: '记忆碎片 III · 火闸的考验',
      body: '炽焰领主并非仇恨入侵者。他只是奉命确认：来者是否真能同时驾驭火与风，而不是只靠一种元素蛮干。'
    },
    {
      id: 'mem_thunder_truth',
      title: '记忆碎片 IV · 宝石的传闻',
      body: '关于彩虹宝石的记载散落在各国禁书里。有人说它能提升魔法感知，有人说它只是秘境为了挑选访客而设的诱饵。你决定亲自验证。'
    },
    {
      id: 'mem_sovereign_revelation',
      title: '记忆碎片 V · 灵的等待',
      body: '终焉之主提到，灵只在终点现身。你这才意识到，一路的「回廊残响」或许并非同一个声音——有人一直在门后看着你。'
    },
    {
      id: 'mem_sky_veil',
      title: '记忆碎片 VI · 风中的方向',
      body: '天穹领主的风没有吹散你的记忆，只吹散了犹豫。你忽然明白：寻找宝石这件事，真正被考验的不是魔力，而是判断力。'
    },
    {
      id: 'mem_terrain_root',
      title: '记忆碎片 VII · 地脉之根',
      body: '镇岳者说，地脉记得每一个走过的人。你想起自己曾无数次站在不同大陆的裂缝边，第一次意识到：所有道路其实都通向同一个地方。'
    },
    {
      id: 'mem_ending_seal',
      title: '结局铭文 · 掌纹般清晰',
      body: '你带着彩虹宝石离开秘境。六种元素的流向在感知里变得像掌纹一样清晰——从此，每一次施法都不再只是猜测。'
    }
  ];

  global.STORY = {
    PROLOGUE_CURTAIN,
    PROLOGUE_STEPS,
    PROLOGUE_COMPLETE_VOICE,
    BOSS_DIALOGUES,
    VICTORY_REVELATION,
    DEFEAT_WHISPERS,
    MEMORY_CODEX
  };
})(window);
