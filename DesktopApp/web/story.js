// ============================================================
// story.js -- Psychology-Driven Narrative Script & Memory Codex
// Uses Zeigarnik Effect, diegetic foreshadowing, Hades-style
// failure-as-revelation, and an earned two-ending climax!
// ============================================================
(function (global) {
  const PROLOGUE_CURTAIN = [
    {
      speaker: '旁白',
      text: '灰雾散开。你在一座悬浮于虚空的古石长廊入口醒来——脑海里空无一物，只剩一道灼热的执念。'
    },
    {
      speaker: '提灯残响 · 琳',
      text: '“你终于又醒了……别慌，听我说。你不是靠蛮力拼杀的法师——脚下这座回廊的每一块砖石，都听从你的号令。”'
    },
    {
      speaker: '提灯残响 · 琳',
      text: '“六位守廊领主已被元素侵蚀。来吧，我先唤醒你的肌肉记忆——用脚下的回廊，打赢眼前的第一仗。”'
    }
  ];

  const PROLOGUE_STEPS = [
    {
      step: 0,
      badge: '教学 1 / 3 · 位移破招（最大卖点）',
      speaker: '提灯残响 · 琳',
      text: '前排【熔岩守卫】正举锤蓄力重劈！别硬扛——点击或拖拽发光的【疾风推斥】把他踹进中廊，看他的重击当场破招降级！',
      highlightCardId: 'card_wind_push',
      highlightEnemyIdx: 0,
      enemyWhisper: '“……为什么……又是你……不要再往前了……”'
    },
    {
      step: 1,
      badge: '教学 2 / 3 · 冰火相冲染地',
      speaker: '提灯残响 · 琳',
      text: '漂亮！他的重劈被迫降成了轻推！现在中廊满是焦土与灼烧，对带灼烧的【焰苗小鬼】打出【冰火相冲】——冰火相撞会把石板化作导电的【水洼】！',
      highlightCardId: 'card_ice_clash',
      highlightEnemyIdx: 1,
      enemyWhisper: null
    },
    {
      step: 2,
      badge: '教学 3 / 3 · 水雷传导清场',
      speaker: '提灯残响 · 琳',
      text: '就是现在！中廊已被浸为水洼——把【落雷引弧】劈向中廊任意敌人，紫色闪电会顺着水面瞬间传导，贯穿整段回廊！',
      highlightCardId: 'card_thunder_arc',
      highlightEnemyIdx: 1,
      enemyWhisper: null
    },
    {
      step: 3,
      badge: '序章收尾 · 自由斩杀',
      speaker: '提灯残响 · 琳',
      text: '你全都想起来了！自由出牌解决残余敌人，或者按空格/右侧按钮结束回合，踏入真正的元素回廊吧。',
      highlightCardId: null,
      highlightEnemyIdx: -1,
      enemyWhisper: null
    }
  ];

  const BOSS_DIALOGUES = {
    boss_cinder_lord: {
      intro: {
        speaker: '焚誓者 · 炽焰领主',
        text: '“我曾发誓守住第一道火闸……哪怕被烈焰烧成黑曜石，也绝不能让你踏过这里！”'
      },
      phase2: {
        speaker: '焚誓者 · 炽焰领主',
        text: '“你连我们的誓言都忘了吗？！你脚下的焦土……本来是为了挡住【里面】的东西，不是为了伤你！”'
      }
    },
    boss_tide_sovereign: {
      intro: {
        speaker: '沉誓者 · 渊潮领主',
        text: '“潮汐记得每一次退去又回来的东西……包括你。百年前你亲手立下第二道誓：让深水替你守住秘密。”'
      },
      phase2: {
        speaker: '沉誓者 · 渊潮领主',
        text: '“浪头低下去的时候，连石头都会露出真面目——你溯流而上，究竟是想救她，还是想起自己就是那道封印？”'
      }
    },
    boss_thunder_warden: {
      intro: {
        speaker: '失律者 · 霆狱领主',
        text: '“你身旁那盏提灯……哼，她还在骗你吗？每次你倒下，都是她把你的记忆烧成‘余烬’，只留下向前厮杀的执念！”'
      },
      introReply: {
        speaker: '提灯残响 · 琳',
        text: '“……别分心，先活下去。等你走到长廊尽头，我会把一切都亲口告诉你。”'
      },
      phase2: {
        speaker: '失律者 · 霆狱领主',
        text: '“低头看看你的脚下！只有【回廊的织造者】才能改写地脉……你根本不是什么入侵者！”'
      }
    },
    boss_final_sovereign: {
      intro: {
        speaker: '守望者 · 终焉之主',
        text: '“好久不见，首席织廊者。百年前是你亲手立下铁律：‘若有一日我失忆回头救她，请六位挚友拼死拦住我。’”'
      },
      phase2: {
        speaker: '守望者 · 终焉之主',
        text: '“……连我也要守不住了。若你的心意历经百次余烬仍未熄灭——那就打倒我，去见门后的她吧！”'
      }
    },
    boss_sky_warden: {
      intro: {
        speaker: '逐风者 · 天穹领主',
        text: '“第四道风闸为你而开，也为困你而筑。我数过你每一次从这里坠落——风吹散了记忆，却吹不散你往回走的脚步。”'
      },
      phase2: {
        speaker: '逐风者 · 天穹领主',
        text: '“风向变了！你以为是你在追风？是风在把你一次次推回那扇门前——推回她身边。”'
      }
    },
    boss_terrain_lord: {
      intro: {
        speaker: '镇岳者 · 地脉领主',
        text: '“第五道门后埋着地脉的根，也是你当年亲手埋下的誓言。石头不会说话，可我替它记着：不许回头。”'
      },
      phase2: {
        speaker: '镇岳者 · 地脉领主',
        text: '“连山都要裂开了……你踏过的每一块砖都在替你作证。去吧，最后那扇门后，有人等了你一百年。”'
      }
    }
  };

  const VICTORY_REVELATION = {
    speaker: '提灯残响 · 琳',
    quote: '“六位守望者没有背叛你，我也没有恨过你。百年前你为了封住虚空裂隙，不得不把我留在终焉之门后作阵眼……我一次次把你从余烬里唤回，其实早已不想让你毁掉封印救我——只是这百年太冷、太静了。谢谢你，哪怕忘了我的名字，每一次醒来，还是会朝我走来。”',
    choices: [
      {
        key: 'seal',
        title: '重续封印 · 替她长眠',
        desc: '“换我来做这座回廊的阵眼吧。外面的晴空，该轮到你去看了。”',
        epilogue: '你接过冰冷的棱镜核心，把最后一缕温暖的余烬推向回廊出口。石门缓缓合拢前，你听见风里传来她带着哭腔却轻盈的脚步声——这一次，回廊终于不再寒冷。'
      },
      {
        key: 'together',
        title: '共赴余烬 · 并肩守望',
        desc: '“谁说阵眼只能留一个人？这座元素回廊既然是我织的，就织出两个人的位置。”',
        epilogue: '你挥动法杖，将崩塌的六元地脉重新编织成一座安静的星象长廊。六位领主的残光在廊柱间低首致意，提灯的幽蓝火光终于与你掌心的火种合二为一。'
      }
    ]
  };

  const DEFEAT_WHISPERS = [
    '琳轻声接住你散落的余烬：“别难过……哪怕只多记住一块砖的温度，下一次我们就能走得更远。”',
    '记忆碎片一闪而过：百年前的石廊尚未崩塌，三个高大的身影曾并肩站在你身前，与你一同举起法杖……',
    '“刚才那位领主喊出的名字，听起来莫名熟悉……我究竟在回廊入口醒来过多少次了？”',
    '琳的提灯火光暗了一瞬，又倔强地亮起：“再试一次吧。这一次，我会把地脉照得更亮。”'
  ];

  const MEMORY_CODEX = [
    {
      id: 'mem_awakening',
      title: '记忆碎片 I · 失落的织廊者',
      body: '醒来时你只记得如何拨动地脉，却不记得是谁教会你握紧法杖。提灯里的微光叫“琳”，她说只要走到回廊尽头，答案就在那里。'
    },
    {
      id: 'mem_first_ash',
      title: '记忆碎片 II · 余烬不熄',
      body: '普通人死在裂隙里会化作虚无，唯有你总会被一缕熟悉的蓝金微光拖回入口，重新凝结成形——像有人在长廊尽头固执地拉着一根线。'
    },
    {
      id: 'mem_cinder_oath',
      title: '记忆碎片 III · 火闸旧誓',
      body: '炽焰领主倒下前望向你的眼神里没有恨意，只有沉重的愧疚。石柱背面留着一行被焦炭半掩的刻字：“若吾失智归来，勿让吾近终焉之门。”'
    },
    {
      id: 'mem_thunder_truth',
      title: '记忆碎片 IV · 提灯的秘密',
      body: '霆狱领主撕开了真相的一角：原来你并非外界的闯入者，整座元素回廊本身就是你当年的造物，而六位领主曾是你并肩的挚友。'
    },
    {
      id: 'mem_sovereign_revelation',
      title: '记忆碎片 V · 百年守望',
      body: '终焉之主卸下重甲的那一刻，你终于记起全部往事——当年为了封死虚空，琳自愿留在门后作阵眼，而你立下铁律让挚友们阻拦自己。'
    },
    {
      id: 'mem_sky_veil',
      title: '记忆碎片 VI · 风闸回声',
      body: '天穹领主说过，你曾无数次从第四道风闸坠落。风带走了记忆的碎片，却始终吹不散你往回走的脚步——那脚步声，是琳在尽头一声声唤你的。'
    },
    {
      id: 'mem_terrain_root',
      title: '记忆碎片 VII · 地脉之根',
      body: '地脉领主裂开时，埋在第五道门下的誓言重见天日：石头不语，但它记得每一个字——"不许回头"。而如今你踏过的每一块砖，都在替你作证。'
    },
    {
      id: 'mem_ending_seal',
      title: '结局铭文 · 晴空归还',
      body: '你选择独自留守终焉之门，将离开回廊的最后一道余烬让给了琳。漫长百年之后，终于有一束真实的风吹进了旧日圣廊。'
    },
    {
      id: 'mem_ending_together',
      title: '结局铭文 · 双星长廊',
      body: '你改写了当年自己定下的铁律，以首席织廊者之名重塑地脉，在无尽虚空中为两人织出了永恒并肩的灯火。'
    }
  ];

  global.STORY = {
    PROLOGUE_CURTAIN,
    PROLOGUE_STEPS,
    BOSS_DIALOGUES,
    VICTORY_REVELATION,
    DEFEAT_WHISPERS,
    MEMORY_CODEX
  };
})(window);
