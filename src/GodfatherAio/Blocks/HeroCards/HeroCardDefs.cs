using System;

namespace GodfatherAio.Blocks.HeroCards
{
    /// <summary>Who a hero card effect applies to. Targeting is automatic
    /// (same approach as Equipment DerivedCards) because the official
    /// card-target selection pipeline for mod cards is unconfirmed.</summary>
    internal enum HeroCardTarget
    {
        LowestHpEnemy,
        HighestAttackEnemy,
        AllEnemies,
        LowestHpAlly,
        AllAllies,
        Self,
    }

    /// <summary>One hero skill card as data. Numbers are designed
    /// defaults for Li to veto/tune (original mechanics undocumented in
    /// permitted clean-room sources); wording is original, ZH first.</summary>
    internal sealed class HeroCardDef
    {
        public string HeroSlug;
        public string Slot;          // Q / W / E / R
        public string NameZh;
        public string NameEn;
        public string DescZh;
        public string DescEn;
        public int Cost;
        public int Copies;           // spawn-in-start copies (tuple A)
        public int HeroLevel;        // 0 = spawn in start; >0 = added to
                                     // hand when hero reaches this level
        public HeroCardTarget Target;
        public float PhysicalBase;   // + PhysicalRatio * Attack
        public float PhysicalRatio;
        public float MagicalBase;    // + MagicalRatio * Attack
        public float MagicalRatio;
        public float HealBase;       // + HealRatio * Attack
        public float HealRatio;
        public float ShieldBase;     // + ShieldRatio * Attack
        public float ShieldRatio;
        public int SlowLayers;
        public int VulnerabilityLayers;
        public int SpeedLayers;      // move-speed charge (Equipment status;
                                     // no-ops if Equipment block is off)
        public bool MoveForward;
        public int DrawCards;
        public float ExecuteFraction; // kill target at/below this HP frac

        public string Key
        {
            get
            {
                return "CARD_AIO_HERO_" + HeroSlug.ToUpperInvariant() +
                       "_" + Slot;
            }
        }

        public string CoverSlug { get { return "hero_" + HeroSlug + "_" + Slot.ToLowerInvariant(); } }
    }

    /// <summary>One mastery branch item as data (M3/M5/M7, two branches
    /// per tier). Exactly one reward kind is used per item.</summary>
    internal sealed class HeroMasteryDef
    {
        public string HeroSlug;
        public int Level;            // 3, 5 or 7
        public string Branch;        // A or B
        public string NameZh;
        public string NameEn;
        public string DescZh;
        public string DescEn;
        public string CardAdjustSlot; // +1 starting copy of this card slot
        public float AttackFlat;
        public float HpFlat;
        public float ArmorFlat;
        public float AttackPerLevel;  // statGainLevelValueTable
        public float HpPerLevel;

        public string Key
        {
            get
            {
                return "AIO_MASTERY_" + HeroSlug.ToUpperInvariant() +
                       "_M" + Level + Branch;
            }
        }
    }

    internal static class HeroCardDefs
    {
        public static readonly string[] HeroSlugs =
            { "janna", "ahri", "pyke", "kindred", "jhin",
              "camille", "kayn", "thresh", "zed", "evelynn", "anivia",
              "qiyana", "viego", "kaisa", "aphelios", "yone",
              "shuangjin", "essa" };

        // GUID block a10a0004-... reserved for HeroCards (5D+6B+6C).
        // Cards: 0001-0072, tuples: 0101-0136, mastery items:
        // 0201-0299 then overflow block 0401-0409 (items 100-108;
        // the 02xx suffix is two digits, so 02100 would not parse),
        // mastery trees: 0301-0318. Index = position in the arrays
        // below; do not reorder shipped entries.
        public static Guid CardId(int index)
        {
            return Guid.Parse("a10a0004-7c3d-4e21-9b5a-0000000000" +
                              (index + 1).ToString("00"));
        }

        public static Guid TupleId(int heroIndex, int variant)
        {
            return Guid.Parse("a10a0004-7c3d-4e21-9b5a-0000000001" +
                              (heroIndex * 2 + variant + 1).ToString("00"));
        }

        public static Guid MasteryItemId(int index)
        {
            // Items 1-99 keep their shipped 0201-0299 ids; 100+ move
            // to the 04xx overflow block (see GUID comment above).
            if (index < 99)
                return Guid.Parse("a10a0004-7c3d-4e21-9b5a-0000000002" +
                                  (index + 1).ToString("00"));
            return Guid.Parse("a10a0004-7c3d-4e21-9b5a-0000000004" +
                              (index - 98).ToString("00"));
        }

        public static Guid MasteryTreeId(int heroIndex)
        {
            return Guid.Parse("a10a0004-7c3d-4e21-9b5a-0000000003" +
                              (heroIndex + 1).ToString("00"));
        }

        public static string TupleKey(string slug, int variant)
        {
            return "AIO_TUPLE_" + slug.ToUpperInvariant() +
                   (variant == 0 ? "_A" : "_B");
        }

        public static string MasteryTreeKey(string slug)
        {
            return "AIO_MASTERY_TREE_" + slug.ToUpperInvariant();
        }

        private static HeroCardDef C(
            string hero, string slot, string zh, string en,
            string descZh, string descEn, int cost, int copies, int level,
            HeroCardTarget target)
        {
            return new HeroCardDef
            {
                HeroSlug = hero, Slot = slot, NameZh = zh, NameEn = en,
                DescZh = descZh, DescEn = descEn, Cost = cost,
                Copies = copies, HeroLevel = level, Target = target,
            };
        }

        public static readonly HeroCardDef[] Cards =
        {
            // ---- Janna （迦娜） support ----
            With(C("janna", "Q", "顺风护佑", "Tailwind Ward",
                "为生命比例最低的友方英雄提供160+40%攻击力的护盾，并使其获得5层移速充能。",
                "Shield the lowest-HP ally hero for 160 + 40% Attack and grant them 5 move-speed charge.",
                1, 2, 0, HeroCardTarget.LowestHpAlly),
                shieldBase: 160f, shieldRatio: 0.40f, speed: 5),
            With(C("janna", "W", "呼啸飓风", "Howling Gale",
                "对所有敌方英雄造成70+30%攻击力的魔法伤害并减速，持续2回合。",
                "Deal 70 + 30% Attack magic damage to all enemy heroes and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.AllEnemies),
                magicalBase: 70f, magicalRatio: 0.30f, slow: 1),
            With(C("janna", "E", "风暴之眼", "Eye of the Storm",
                "为所有友方英雄提供180+35%攻击力的护盾。",
                "Shield all ally heroes for 180 + 35% Attack.",
                2, 0, 3, HeroCardTarget.AllAllies),
                shieldBase: 180f, shieldRatio: 0.35f),
            With(C("janna", "R", "复苏季风", "Monsoon",
                "为所有友方英雄回复260+50%攻击力的生命，并减速所有敌方英雄，持续2回合。",
                "Heal all ally heroes for 260 + 50% Attack and slow all enemy heroes for 2 rounds.",
                3, 0, 6, HeroCardTarget.AllAllies),
                healBase: 260f, healRatio: 0.50f, slow: 1),

            // ---- Ahri （阿狸） mid ----
            With(C("ahri", "Q", "欺诈宝珠", "Orb of Deception",
                "对生命比例最低的敌方英雄造成120+60%攻击力的魔法伤害。",
                "Deal 120 + 60% Attack magic damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                magicalBase: 120f, magicalRatio: 0.60f),
            With(C("ahri", "W", "魅惑", "Charm",
                "对攻击力最高的敌方英雄造成80+40%攻击力的魔法伤害，并使其易伤（+5%承伤/层，2层）。",
                "Deal 80 + 40% Attack magic damage to the highest-Attack enemy hero and make them vulnerable (+5% damage taken per stack, 2 stacks).",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 80f, magicalRatio: 0.40f, vuln: 2),
            With(C("ahri", "E", "妖异狐火", "Fox-Fire",
                "对所有敌方英雄造成90+45%攻击力的魔法伤害。",
                "Deal 90 + 45% Attack magic damage to all enemy heroes.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                magicalBase: 90f, magicalRatio: 0.45f),
            With(C("ahri", "R", "灵魄突袭", "Spirit Rush",
                "向前移动1格，对生命比例最低的敌方英雄造成160+70%攻击力的魔法伤害，并抽1张牌。",
                "Move forward 1 cell, deal 160 + 70% Attack magic damage to the lowest-HP enemy hero, and draw 1 card.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                magicalBase: 160f, magicalRatio: 0.70f, move: true, draw: 1),

            // ---- Pyke （派克） support assassin ----
            With(C("pyke", "Q", "透骨尖钉", "Bone Skewer",
                "对攻击力最高的敌方英雄造成110+55%攻击力的物理伤害并减速，持续2回合。",
                "Deal 110 + 55% Attack physical damage to the highest-Attack enemy hero and slow them for 2 rounds.",
                1, 2, 0, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 110f, physicalRatio: 0.55f, slow: 1),
            With(C("pyke", "W", "幽潭潜行", "Ghostwater Dive",
                "向前移动1格，获得140+30%攻击力的护盾与10层移速充能。",
                "Move forward 1 cell, gain a shield of 140 + 30% Attack and 10 move-speed charge.",
                1, 1, 0, HeroCardTarget.Self),
                shieldBase: 140f, shieldRatio: 0.30f, speed: 10, move: true),
            With(C("pyke", "E", "魅影浪洄", "Phantom Undertow",
                "对所有敌方英雄造成90+45%攻击力的物理伤害并减速，持续2回合。",
                "Deal 90 + 45% Attack physical damage to all enemy heroes and slow them for 2 rounds.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                physicalBase: 90f, physicalRatio: 0.45f, slow: 1),
            With(C("pyke", "R", "涌泉之恨", "Death from Below",
                "对生命比例最低的敌方英雄造成180+80%攻击力的物理伤害；若其生命不高于20%，直接斩杀。",
                "Deal 180 + 80% Attack physical damage to the lowest-HP enemy hero; execute them if they are at or below 20% HP.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 180f, physicalRatio: 0.80f, execute: 0.20f),

            // ---- Kindred （千珏） jungle ----
            With(C("kindred", "Q", "乱箭之舞", "Dance of Arrows",
                "向前移动1格，对生命比例最低的敌方英雄造成100+50%攻击力的物理伤害。",
                "Move forward 1 cell and deal 100 + 50% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 100f, physicalRatio: 0.50f, move: true),
            With(C("kindred", "W", "狼灵狂热", "Wolf's Frenzy",
                "对所有敌方英雄造成80+40%攻击力的物理伤害。",
                "Deal 80 + 40% Attack physical damage to all enemy heroes.",
                1, 1, 0, HeroCardTarget.AllEnemies),
                physicalBase: 80f, physicalRatio: 0.40f),
            With(C("kindred", "E", "横生惧意", "Mounting Dread",
                "对攻击力最高的敌方英雄造成110+50%攻击力的物理伤害，减速并使其易伤（2层）。",
                "Deal 110 + 50% Attack physical damage to the highest-Attack enemy hero, slow them and make them vulnerable (2 stacks).",
                2, 0, 3, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 110f, physicalRatio: 0.50f, slow: 1, vuln: 2),
            With(C("kindred", "R", "羊灵生息", "Lamb's Respite",
                "为所有友方英雄回复200+40%攻击力的生命并提供200+40%攻击力的护盾。",
                "Heal all ally heroes for 200 + 40% Attack and shield them for 200 + 40% Attack.",
                3, 0, 6, HeroCardTarget.AllAllies),
                healBase: 200f, healRatio: 0.40f,
                shieldBase: 200f, shieldRatio: 0.40f),

            // ---- Jhin （烬） ADC ----
            With(C("jhin", "Q", "曼舞手雷", "Dancing Grenade",
                "对所有敌方英雄造成85+45%攻击力的物理伤害。",
                "Deal 85 + 45% Attack physical damage to all enemy heroes.",
                1, 2, 0, HeroCardTarget.AllEnemies),
                physicalBase: 85f, physicalRatio: 0.45f),
            With(C("jhin", "W", "致命华彩", "Deadly Flourish",
                "对攻击力最高的敌方英雄造成120+60%攻击力的物理伤害并减速，持续2回合。",
                "Deal 120 + 60% Attack physical damage to the highest-Attack enemy hero and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 120f, physicalRatio: 0.60f, slow: 1),
            With(C("jhin", "E", "万众倾倒", "Captive Audience",
                "对所有敌方英雄造成80+40%攻击力的魔法伤害并减速，持续2回合。",
                "Deal 80 + 40% Attack magic damage to all enemy heroes and slow them for 2 rounds.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                magicalBase: 80f, magicalRatio: 0.40f, slow: 1),
            With(C("jhin", "R", "完美谢幕", "Curtain Call",
                "对生命比例最低的敌方英雄造成220+100%攻击力的物理伤害；若其生命不高于15%，直接斩杀。",
                "Deal 220 + 100% Attack physical damage to the lowest-HP enemy hero; execute them if they are at or below 15% HP.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 220f, physicalRatio: 1.00f, execute: 0.15f),
            // ---- Camille （卡蜜尔） top bruiser (Phase 6B) ----
            With(C("camille", "Q", "精准礼仪", "Precision Protocol",
                "对生命比例最低的敌方英雄造成120+60%攻击力的物理伤害。",
                "Deal 120 + 60% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 120f, physicalRatio: 0.60f),
            With(C("camille", "W", "战术横扫", "Tactical Sweep",
                "对所有敌方英雄造成80+40%攻击力的物理伤害并减速，持续2回合。",
                "Deal 80 + 40% Attack physical damage to all enemy heroes and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.AllEnemies),
                physicalBase: 80f, physicalRatio: 0.40f, slow: 1),
            With(C("camille", "E", "钩索", "Hookshot",
                "向前移动1格，对攻击力最高的敌方英雄造成110+55%攻击力的物理伤害，并使其易伤（2层）。",
                "Move forward 1 cell, deal 110 + 55% Attack physical damage to the highest-Attack enemy hero and make them vulnerable (2 stacks).",
                2, 0, 3, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 110f, physicalRatio: 0.55f, vuln: 2, move: true),
            With(C("camille", "R", "海克斯最后通牒", "Hextech Ultimatum",
                "对攻击力最高的敌方英雄造成180+80%攻击力的物理伤害，减速并使其易伤（2层）。",
                "Deal 180 + 80% Attack physical damage to the highest-Attack enemy hero, slow them and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 180f, physicalRatio: 0.80f, slow: 1, vuln: 2),

            // ---- Kayn （凯隐） jungle assassin (Phase 6B) ----
            With(C("kayn", "Q", "巨镰横扫", "Reaping Slash",
                "对所有敌方英雄造成90+45%攻击力的物理伤害。",
                "Deal 90 + 45% Attack physical damage to all enemy heroes.",
                1, 2, 0, HeroCardTarget.AllEnemies),
                physicalBase: 90f, physicalRatio: 0.45f),
            With(C("kayn", "W", "利刃纵贯", "Blade's Reach",
                "对攻击力最高的敌方英雄造成110+55%攻击力的物理伤害并减速，持续2回合。",
                "Deal 110 + 55% Attack physical damage to the highest-Attack enemy hero and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 110f, physicalRatio: 0.55f, slow: 1),
            With(C("kayn", "E", "掠影步", "Shadow Step",
                "向前移动1格，获得140+30%攻击力的护盾与10层移速充能。",
                "Move forward 1 cell, gain a shield of 140 + 30% Attack and 10 move-speed charge.",
                2, 0, 3, HeroCardTarget.Self),
                shieldBase: 140f, shieldRatio: 0.30f, speed: 10, move: true),
            With(C("kayn", "R", "裂舍影", "Umbral Trespass",
                "对生命比例最低的敌方英雄造成190+85%攻击力的物理伤害；若其生命不高于15%，直接斩杀。",
                "Deal 190 + 85% Attack physical damage to the lowest-HP enemy hero; execute them if they are at or below 15% HP.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 190f, physicalRatio: 0.85f, execute: 0.15f),

            // ---- Thresh （锤石） support (Phase 6B) ----
            With(C("thresh", "Q", "死亡判决", "Death Sentence",
                "对攻击力最高的敌方英雄造成90+45%攻击力的魔法伤害，减速并使其易伤（2层）。",
                "Deal 90 + 45% Attack magic damage to the highest-Attack enemy hero, slow them and make them vulnerable (2 stacks).",
                1, 2, 0, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 90f, magicalRatio: 0.45f, slow: 1, vuln: 2),
            With(C("thresh", "W", "魂引之灯", "Dark Passage",
                "为生命比例最低的友方英雄提供180+40%攻击力的护盾，并使其获得5层移速充能。",
                "Shield the lowest-HP ally hero for 180 + 40% Attack and grant them 5 move-speed charge.",
                1, 1, 0, HeroCardTarget.LowestHpAlly),
                shieldBase: 180f, shieldRatio: 0.40f, speed: 5),
            With(C("thresh", "E", "厄运钟摆", "Flay",
                "对所有敌方英雄造成70+35%攻击力的魔法伤害并减速，持续2回合。",
                "Deal 70 + 35% Attack magic damage to all enemy heroes and slow them for 2 rounds.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                magicalBase: 70f, magicalRatio: 0.35f, slow: 1),
            With(C("thresh", "R", "幽冥监牢", "The Box",
                "对所有敌方英雄造成140+60%攻击力的魔法伤害，减速并使其易伤（2层）。",
                "Deal 140 + 60% Attack magic damage to all enemy heroes, slow them and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.AllEnemies),
                magicalBase: 140f, magicalRatio: 0.60f, slow: 1, vuln: 2),

            // ---- Zed （劫） mid assassin (Phase 6B) ----
            With(C("zed", "Q", "影奥义·诸刃", "Razor Shuriken",
                "对生命比例最低的敌方英雄造成120+60%攻击力的物理伤害。",
                "Deal 120 + 60% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 120f, physicalRatio: 0.60f),
            With(C("zed", "W", "影奥义·分身", "Living Shadow",
                "向前移动1格，获得10层移速充能，并抽1张牌。",
                "Move forward 1 cell, gain 10 move-speed charge, and draw 1 card.",
                1, 1, 0, HeroCardTarget.Self),
                speed: 10, move: true, draw: 1),
            With(C("zed", "E", "影奥义·鬼斩", "Shadow Slash",
                "对所有敌方英雄造成90+45%攻击力的物理伤害并减速，持续2回合。",
                "Deal 90 + 45% Attack physical damage to all enemy heroes and slow them for 2 rounds.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                physicalBase: 90f, physicalRatio: 0.45f, slow: 1),
            With(C("zed", "R", "禁奥义·瞬狱影杀阵", "Death Mark",
                "对攻击力最高的敌方英雄造成200+90%攻击力的物理伤害，并使其易伤（2层）。",
                "Deal 200 + 90% Attack physical damage to the highest-Attack enemy hero and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 200f, physicalRatio: 0.90f, vuln: 2),

            // ---- Evelynn （伊芙琳） jungle assassin (Phase 6B) ----
            With(C("evelynn", "Q", "憎恨之刺", "Hate Spike",
                "对生命比例最低的敌方英雄造成110+55%攻击力的魔法伤害。",
                "Deal 110 + 55% Attack magic damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                magicalBase: 110f, magicalRatio: 0.55f),
            With(C("evelynn", "W", "引诱", "Allure",
                "对攻击力最高的敌方英雄造成80+40%攻击力的魔法伤害，减速并使其易伤（2层）。",
                "Deal 80 + 40% Attack magic damage to the highest-Attack enemy hero, slow them and make them vulnerable (2 stacks).",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 80f, magicalRatio: 0.40f, slow: 1, vuln: 2),
            With(C("evelynn", "E", "鞭笞", "Whiplash",
                "向前移动1格，对生命比例最低的敌方英雄造成120+60%攻击力的魔法伤害。",
                "Move forward 1 cell and deal 120 + 60% Attack magic damage to the lowest-HP enemy hero.",
                2, 0, 3, HeroCardTarget.LowestHpEnemy),
                magicalBase: 120f, magicalRatio: 0.60f, move: true),
            With(C("evelynn", "R", "最终抚慰", "Last Caress",
                "对所有敌方英雄造成150+65%攻击力的魔法伤害；生命不高于20%的敌方英雄将被斩杀。",
                "Deal 150 + 65% Attack magic damage to all enemy heroes; execute enemy heroes at or below 20% HP.",
                3, 0, 6, HeroCardTarget.AllEnemies),
                magicalBase: 150f, magicalRatio: 0.65f, execute: 0.20f),

            // ---- Anivia （艾尼维亚） mid mage (Phase 6B) ----
            With(C("anivia", "Q", "寒冰闪耀", "Flash Frost",
                "对所有敌方英雄造成80+40%攻击力的魔法伤害并减速，持续2回合。",
                "Deal 80 + 40% Attack magic damage to all enemy heroes and slow them for 2 rounds.",
                1, 2, 0, HeroCardTarget.AllEnemies),
                magicalBase: 80f, magicalRatio: 0.40f, slow: 1),
            With(C("anivia", "W", "冰墙", "Crystallize",
                "为所有友方英雄提供140+30%攻击力的护盾。",
                "Shield all ally heroes for 140 + 30% Attack.",
                1, 1, 0, HeroCardTarget.AllAllies),
                shieldBase: 140f, shieldRatio: 0.30f),
            With(C("anivia", "E", "霜寒刺骨", "Frostbite",
                "对生命比例最低的敌方英雄造成140+70%攻击力的魔法伤害。",
                "Deal 140 + 70% Attack magic damage to the lowest-HP enemy hero.",
                2, 0, 3, HeroCardTarget.LowestHpEnemy),
                magicalBase: 140f, magicalRatio: 0.70f),
            With(C("anivia", "R", "冰川风暴", "Glacial Storm",
                "对所有敌方英雄造成130+55%攻击力的魔法伤害，减速并使其易伤（2层）。",
                "Deal 130 + 55% Attack magic damage to all enemy heroes, slow them and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.AllEnemies),
                magicalBase: 130f, magicalRatio: 0.55f, slow: 1, vuln: 2),

            // ---- Qiyana （奇亚娜） mid assassin (Phase 6B) ----
            With(C("qiyana", "Q", "元素之怒", "Edge of Ixtal",
                "对生命比例最低的敌方英雄造成120+60%攻击力的物理伤害。",
                "Deal 120 + 60% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 120f, physicalRatio: 0.60f),
            With(C("qiyana", "W", "方圆塑令", "Terrashape",
                "向前移动1格，获得10层移速充能，并抽1张牌。",
                "Move forward 1 cell, gain 10 move-speed charge, and draw 1 card.",
                1, 1, 0, HeroCardTarget.Self),
                speed: 10, move: true, draw: 1),
            With(C("qiyana", "E", "天纵之勇", "Audacity",
                "向前移动1格，对攻击力最高的敌方英雄造成110+55%攻击力的物理伤害。",
                "Move forward 1 cell and deal 110 + 55% Attack physical damage to the highest-Attack enemy hero.",
                2, 0, 3, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 110f, physicalRatio: 0.55f, move: true),
            With(C("qiyana", "R", "惊才绝景", "Supreme Display of Talent",
                "对所有敌方英雄造成150+65%攻击力的物理伤害，减速并使其易伤（2层）。",
                "Deal 150 + 65% Attack physical damage to all enemy heroes, slow them and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.AllEnemies),
                physicalBase: 150f, physicalRatio: 0.65f, slow: 1, vuln: 2),

            // ---- Viego （佛耶戈） jungle bruiser (Phase 6B) ----
            With(C("viego", "Q", "破败王剑", "Blade of the Ruined King",
                "对生命比例最低的敌方英雄造成115+55%攻击力的物理伤害。",
                "Deal 115 + 55% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 115f, physicalRatio: 0.55f),
            With(C("viego", "W", "千载幽咽", "Spectral Maw",
                "对攻击力最高的敌方英雄造成100+50%攻击力的魔法伤害并减速，持续2回合。",
                "Deal 100 + 50% Attack magic damage to the highest-Attack enemy hero and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 100f, magicalRatio: 0.50f, slow: 1),
            With(C("viego", "E", "茫茫焦土", "Harrowed Path",
                "向前移动1格，获得120+30%攻击力的护盾与10层移速充能。",
                "Move forward 1 cell, gain a shield of 120 + 30% Attack and 10 move-speed charge.",
                2, 0, 3, HeroCardTarget.Self),
                shieldBase: 120f, shieldRatio: 0.30f, speed: 10, move: true),
            With(C("viego", "R", "痛贯天灵", "Heartbreaker",
                "对生命比例最低的敌方英雄造成190+85%攻击力的物理伤害；若其生命不高于15%，直接斩杀。",
                "Deal 190 + 85% Attack physical damage to the lowest-HP enemy hero; execute them if they are at or below 15% HP.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 190f, physicalRatio: 0.85f, execute: 0.15f),

            // ---- Kaisa （卡莎） ADC (Phase 6B) ----
            With(C("kaisa", "Q", "艾卡西亚暴雨", "Icathian Rain",
                "对所有敌方英雄造成85+45%攻击力的物理伤害。",
                "Deal 85 + 45% Attack physical damage to all enemy heroes.",
                1, 2, 0, HeroCardTarget.AllEnemies),
                physicalBase: 85f, physicalRatio: 0.45f),
            With(C("kaisa", "W", "虚空索敌", "Void Seeker",
                "对攻击力最高的敌方英雄造成120+60%攻击力的魔法伤害，并使其易伤（2层）。",
                "Deal 120 + 60% Attack magic damage to the highest-Attack enemy hero and make them vulnerable (2 stacks).",
                1, 1, 0, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 120f, magicalRatio: 0.60f, vuln: 2),
            With(C("kaisa", "E", "极限超载", "Supercharge",
                "向前移动1格，获得130+30%攻击力的护盾与10层移速充能。",
                "Move forward 1 cell, gain a shield of 130 + 30% Attack and 10 move-speed charge.",
                2, 0, 3, HeroCardTarget.Self),
                shieldBase: 130f, shieldRatio: 0.30f, speed: 10, move: true),
            With(C("kaisa", "R", "猎手本能", "Killer Instinct",
                "向前移动1格，对生命比例最低的敌方英雄造成170+75%攻击力的物理伤害，并抽1张牌。",
                "Move forward 1 cell, deal 170 + 75% Attack physical damage to the lowest-HP enemy hero, and draw 1 card.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 170f, physicalRatio: 0.75f, move: true, draw: 1),

            // ---- Aphelios （厄斐琉斯） ADC (Phase 6B) ----
            With(C("aphelios", "Q", "武器轮转", "Weapon Rotation",
                "对生命比例最低的敌方英雄造成110+55%攻击力的物理伤害，并抽1张牌。",
                "Deal 110 + 55% Attack physical damage to the lowest-HP enemy hero and draw 1 card.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 110f, physicalRatio: 0.55f, draw: 1),
            With(C("aphelios", "W", "武器切换", "Weapon Swap",
                "获得100+25%攻击力的护盾与5层移速充能，并抽1张牌。",
                "Gain a shield of 100 + 25% Attack and 5 move-speed charge, and draw 1 card.",
                1, 1, 0, HeroCardTarget.Self),
                shieldBase: 100f, shieldRatio: 0.25f, speed: 5, draw: 1),
            With(C("aphelios", "E", "武器精通", "Weapon Mastery",
                "对所有敌方英雄造成90+45%攻击力的物理伤害。",
                "Deal 90 + 45% Attack physical damage to all enemy heroes.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                physicalBase: 90f, physicalRatio: 0.45f),
            With(C("aphelios", "R", "清辉夜凝", "Moonlight Vigil",
                "对所有敌方英雄造成150+65%攻击力的物理伤害，并使其易伤（2层）。",
                "Deal 150 + 65% Attack physical damage to all enemy heroes and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.AllEnemies),
                physicalBase: 150f, physicalRatio: 0.65f, vuln: 2),

            // ---- Yone （永恩） mid duelist (Phase 6B) ----
            With(C("yone", "Q", "错玉切", "Mortal Steel",
                "对生命比例最低的敌方英雄造成120+60%攻击力的物理伤害。",
                "Deal 120 + 60% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 120f, physicalRatio: 0.60f),
            With(C("yone", "W", "凛神斩", "Spirit Cleave",
                "对所有敌方英雄造成85+40%攻击力的物理伤害并减速，持续2回合。",
                "Deal 85 + 40% Attack physical damage to all enemy heroes and slow them for 2 rounds.",
                1, 1, 0, HeroCardTarget.AllEnemies),
                physicalBase: 85f, physicalRatio: 0.40f, slow: 1),
            With(C("yone", "E", "破障之锋", "Soul Unbound",
                "向前移动1格，对攻击力最高的敌方英雄造成110+55%攻击力的魔法伤害。",
                "Move forward 1 cell and deal 110 + 55% Attack magic damage to the highest-Attack enemy hero.",
                2, 0, 3, HeroCardTarget.HighestAttackEnemy),
                magicalBase: 110f, magicalRatio: 0.55f, move: true),
            With(C("yone", "R", "封尘绝念", "Fate Sealed",
                "对所有敌方英雄造成160+70%攻击力的物理伤害，减速并使其易伤（2层）。",
                "Deal 160 + 70% Attack physical damage to all enemy heroes, slow them and make them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.AllEnemies),
                physicalBase: 160f, physicalRatio: 0.70f, slow: 1, vuln: 2),

            // ---- Shuangjin （霜烬） top/jungle warrior, original hero
            // (Phase 6C; kit designed in Phase 6A, numbers designed) ----
            With(C("shuangjin", "Q", "霜刃斩", "Frostedge Slash",
                "对生命比例最低的敌方英雄造成115+55%攻击力的物理伤害并减速，持续2回合。",
                "Deal 115 + 55% Attack physical damage to the lowest-HP enemy hero and slow them for 2 rounds.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 115f, physicalRatio: 0.55f, slow: 1),
            With(C("shuangjin", "W", "守烬之盾", "Emberguard Aegis",
                "为生命比例最低的友方英雄提供170+40%攻击力的护盾，并使其获得5层移速充能。",
                "Shield the lowest-HP ally hero for 170 + 40% Attack and grant them 5 move-speed charge.",
                1, 1, 0, HeroCardTarget.LowestHpAlly),
                shieldBase: 170f, shieldRatio: 0.40f, speed: 5),
            With(C("shuangjin", "E", "烬火横扫", "Ember Sweep",
                "对所有敌方英雄造成55+25%攻击力的物理伤害与35+20%攻击力的魔法伤害。",
                "Deal 55 + 25% Attack physical damage and 35 + 20% Attack magic damage to all enemy heroes.",
                2, 0, 3, HeroCardTarget.AllEnemies),
                physicalBase: 55f, physicalRatio: 0.25f,
                magicalBase: 35f, magicalRatio: 0.20f),
            With(C("shuangjin", "R", "霜烬变身", "Frost-Ember Transformation",
                "化身烬形态，对攻击力最高的敌方英雄造成120+50%攻击力的物理伤害与70+35%攻击力的魔法伤害，并使其易伤（2层）。",
                "Take ember form and deal 120 + 50% Attack physical damage and 70 + 35% Attack magic damage to the highest-Attack enemy hero, making them vulnerable (2 stacks).",
                3, 0, 6, HeroCardTarget.HighestAttackEnemy),
                physicalBase: 120f, physicalRatio: 0.50f,
                magicalBase: 70f, magicalRatio: 0.35f, vuln: 2),

            // ---- Essa （厄萨） top/mid light warrior, original hero
            // (Phase 6C; kit designed in Phase 6A, numbers designed) ----
            With(C("essa", "Q", "罪业之锋", "Blade of Sin",
                "对生命比例最低的敌方英雄造成120+60%攻击力的物理伤害。",
                "Deal 120 + 60% Attack physical damage to the lowest-HP enemy hero.",
                1, 2, 0, HeroCardTarget.LowestHpEnemy),
                physicalBase: 120f, physicalRatio: 0.60f),
            With(C("essa", "W", "厄刃连斩", "Calamity Flurry",
                "对所有敌方英雄造成85+40%攻击力的物理伤害。",
                "Deal 85 + 40% Attack physical damage to all enemy heroes.",
                1, 1, 0, HeroCardTarget.AllEnemies),
                physicalBase: 85f, physicalRatio: 0.40f),
            With(C("essa", "E", "罪业汲取", "Sin Siphon",
                "回复150+40%攻击力的生命，并获得5层移速充能。",
                "Heal for 150 + 40% Attack and gain 5 move-speed charge.",
                2, 0, 3, HeroCardTarget.Self),
                healBase: 150f, healRatio: 0.40f, speed: 5),
            With(C("essa", "R", "大赦", "Absolution",
                "对生命比例最低的敌方英雄造成195+85%攻击力的物理伤害；若其生命不高于15%，直接斩杀。",
                "Deal 195 + 85% Attack physical damage to the lowest-HP enemy hero; execute them if they are at or below 15% HP.",
                3, 0, 6, HeroCardTarget.LowestHpEnemy),
                physicalBase: 195f, physicalRatio: 0.85f, execute: 0.15f),
        };

        private static HeroCardDef With(
            HeroCardDef def,
            float physicalBase = 0f, float physicalRatio = 0f,
            float magicalBase = 0f, float magicalRatio = 0f,
            float healBase = 0f, float healRatio = 0f,
            float shieldBase = 0f, float shieldRatio = 0f,
            int slow = 0, int vuln = 0, int speed = 0,
            bool move = false, int draw = 0, float execute = 0f)
        {
            def.PhysicalBase = physicalBase;
            def.PhysicalRatio = physicalRatio;
            def.MagicalBase = magicalBase;
            def.MagicalRatio = magicalRatio;
            def.HealBase = healBase;
            def.HealRatio = healRatio;
            def.ShieldBase = shieldBase;
            def.ShieldRatio = shieldRatio;
            def.SlowLayers = slow;
            def.VulnerabilityLayers = vuln;
            def.SpeedLayers = speed;
            def.MoveForward = move;
            def.DrawCards = draw;
            def.ExecuteFraction = execute;
            return def;
        }

        private static HeroMasteryDef M(
            string hero, int level, string branch, string zh, string en,
            string descZh, string descEn)
        {
            return new HeroMasteryDef
            {
                HeroSlug = hero, Level = level, Branch = branch,
                NameZh = zh, NameEn = en, DescZh = descZh, DescEn = descEn,
            };
        }

        private static HeroMasteryDef[] MasteryFor(
            string hero, string m3aZh, string m3aEn, string m3bZh, string m3bEn,
            string m5aZh, string m5aEn, string m5bZh, string m5bEn,
            string m7aZh, string m7aEn, string m7bZh, string m7bEn)
        {
            return new[]
            {
                CardAdjust(M(hero, 3, "A", m3aZh, m3aEn,
                    "开局额外获得1张该英雄的Q技能牌。",
                    "Start each battle with 1 extra copy of this hero's Q card."), "Q"),
                Flat(M(hero, 3, "B", m3bZh, m3bEn,
                    "攻击力+8。", "+8 Attack."), attack: 8f),
                CardAdjust(M(hero, 5, "A", m5aZh, m5aEn,
                    "开局额外获得1张该英雄的W技能牌。",
                    "Start each battle with 1 extra copy of this hero's W card."), "W"),
                Flat(M(hero, 5, "B", m5bZh, m5bEn,
                    "最大生命+150，护甲+5。", "+150 max HP, +5 Armor."),
                    hp: 150f, armor: 5f),
                CardAdjust(M(hero, 7, "A", m7aZh, m7aEn,
                    "开局额外获得1张该英雄的R技能牌（无需等待6级）。",
                    "Start each battle with 1 extra copy of this hero's R card (no need to wait for level 6)."), "R"),
                PerLevel(M(hero, 7, "B", m7bZh, m7bEn,
                    "每英雄等级攻击力+2、最大生命+15。",
                    "+2 Attack and +15 max HP per hero level."),
                    attack: 2f, hp: 15f),
            };
        }

        private static HeroMasteryDef CardAdjust(HeroMasteryDef def, string slot)
        {
            def.CardAdjustSlot = slot;
            return def;
        }

        private static HeroMasteryDef Flat(
            HeroMasteryDef def, float attack = 0f, float hp = 0f, float armor = 0f)
        {
            def.AttackFlat = attack;
            def.HpFlat = hp;
            def.ArmorFlat = armor;
            return def;
        }

        private static HeroMasteryDef PerLevel(
            HeroMasteryDef def, float attack, float hp)
        {
            def.AttackPerLevel = attack;
            def.HpPerLevel = hp;
            return def;
        }

        public static readonly HeroMasteryDef[] Mastery = BuildMastery();

        private static HeroMasteryDef[] BuildMastery()
        {
            var all = new System.Collections.Generic.List<HeroMasteryDef>();
            all.AddRange(MasteryFor("janna",
                "顺风常驻", "Everwind", "风语者", "Wind Speaker",
                "飓风预备", "Gale Prepared", "云端体魄", "Cloudborne",
                "季风之心", "Heart of the Monsoon", "风之化身", "Avatar of Wind"));
            all.AddRange(MasteryFor("ahri",
                "宝珠双生", "Twin Orbs", "灵魄锐利", "Keen Spirit",
                "魅惑先手", "Opening Charm", "九尾体魄", "Nine-Tailed Vigor",
                "突袭本能", "Rush Instinct", "灵狐成长", "Fox Spirit Growth"));
            all.AddRange(MasteryFor("pyke",
                "尖钉连发", "Skewer Chain", "血港利刃", "Bloodharbor Blade",
                "潜行先手", "Opening Dive", "深海体魄", "Deepwater Vigor",
                "斩杀名单", "The List", "溺亡者成长", "Drowned Growth"));
            all.AddRange(MasteryFor("kindred",
                "箭舞连绵", "Arrow Dance", "猎手本能", "Hunter's Instinct",
                "狼灵先行", "Wolf First", "双生体魄", "Twin Vigor",
                "生息常驻", "Respite Kept", "印记成长", "Mark Growth"));
            all.AddRange(MasteryFor("jhin",
                "手雷双生", "Twin Grenades", "艺术家", "The Artist",
                "华彩先手", "Opening Flourish", "舞台体魄", "Stage Vigor",
                "谢幕提前", "Early Curtain", "完美成长", "Perfection Growth"));
            all.AddRange(MasteryFor("camille",
                "礼仪连段", "Protocol Chain",
                "海克斯强化", "Hextech Augment",
                "横扫先手", "Opening Sweep",
                "钢影体魄", "Steelshadow Vigor",
                "通牒提前", "Early Ultimatum",
                "完美猎手", "Perfect Hunter"));
            all.AddRange(MasteryFor("kayn",
                "巨镰连舞", "Reaping Dance",
                "暗裔利刃", "Darkin Edge",
                "纵贯先手", "Opening Reach",
                "双魂体魄", "Twin-Soul Vigor",
                "裂舍先行", "Trespass First",
                "形态成长", "Form Growth"));
            all.AddRange(MasteryFor("thresh",
                "判决连锁", "Sentence Chain",
                "灵魂锐利", "Soul Keen",
                "魂灯先行", "Lantern First",
                "典狱体魄", "Warden Vigor",
                "监牢提前", "Early Box",
                "灵魂收藏", "Soul Collector"));
            all.AddRange(MasteryFor("zed",
                "诸刃连发", "Shuriken Chain",
                "影流利刃", "Shadow Blade",
                "分身先手", "Opening Shadow",
                "影流体魄", "Shadow Vigor",
                "杀阵提前", "Early Death Mark",
                "禁奥义成长", "Forbidden Growth"));
            all.AddRange(MasteryFor("evelynn",
                "尖刺连发", "Spike Chain",
                "恶魔锐利", "Demon Keen",
                "引诱先手", "Opening Allure",
                "魅魔体魄", "Demon Vigor",
                "抚慰提前", "Early Caress",
                "痛苦成长", "Agony Growth"));
            all.AddRange(MasteryFor("anivia",
                "闪耀连发", "Frost Chain",
                "寒冰锐利", "Frost Keen",
                "冰墙先行", "Wall First",
                "凤凰体魄", "Phoenix Vigor",
                "风暴提前", "Early Storm",
                "涅槃成长", "Rebirth Growth"));
            all.AddRange(MasteryFor("qiyana",
                "元素连怒", "Elemental Chain",
                "以绪塔尔利刃", "Ixtal Blade",
                "塑令先手", "Opening Terrashape",
                "女皇体魄", "Empress Vigor",
                "绝景提前", "Early Spectacle",
                "元素成长", "Elemental Growth"));
            all.AddRange(MasteryFor("viego",
                "王剑连斩", "Blade Chain",
                "破败锐利", "Ruined Keen",
                "幽咽先手", "Opening Maw",
                "亡君体魄", "Ruined King Vigor",
                "痛贯提前", "Early Heartbreaker",
                "夺魂成长", "Soul Growth"));
            all.AddRange(MasteryFor("kaisa",
                "暴雨连发", "Rain Chain",
                "虚空锐利", "Void Keen",
                "索敌先手", "Opening Seeker",
                "猎手体魄", "Hunter Vigor",
                "本能提前", "Early Instinct",
                "进化成长", "Evolution Growth"));
            all.AddRange(MasteryFor("aphelios",
                "轮转连发", "Rotation Chain",
                "月光锐利", "Moonlight Keen",
                "切换先手", "Opening Swap",
                "皎月体魄", "Lunar Vigor",
                "夜凝提前", "Early Vigil",
                "武器成长", "Weapon Growth"));
            all.AddRange(MasteryFor("yone",
                "错玉连切", "Steel Chain",
                "双剑锐利", "Twin-Blade Keen",
                "凛神先手", "Opening Cleave",
                "浪人体魄", "Ronin Vigor",
                "绝念提前", "Early Fate",
                "灵体成长", "Spirit Growth"));
            all.AddRange(MasteryFor("shuangjin",
                "霜刃连斩", "Frostedge Chain",
                "烬火利刃", "Ember Edge",
                "守盾先行", "Aegis First",
                "霜甲体魄", "Frostplate Vigor",
                "变身提前", "Early Transformation",
                "霜烬成长", "Frost-Ember Growth"));
            all.AddRange(MasteryFor("essa",
                "罪锋连斩", "Sinblade Chain",
                "厄刃锐利", "Calamity Edge",
                "连斩先手", "Opening Flurry",
                "罪业体魄", "Sin Vigor",
                "大赦提前", "Early Absolution",
                "罪业成长", "Sin Growth"));
            return all.ToArray();
        }

        public static HeroCardDef FindCard(string heroSlug, string slot)
        {
            foreach (HeroCardDef def in Cards)
                if (def.HeroSlug == heroSlug && def.Slot == slot) return def;
            return null;
        }

        public static int CardIndex(HeroCardDef def)
        {
            for (int i = 0; i < Cards.Length; i++)
                if (Cards[i] == def) return i;
            return -1;
        }
    }
}
