using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Phase 4C embedded content expansion: original (clean-room) bilingual
    /// lines authored for Godfather AIO, Chinese first with English paired
    /// per record. MergeInto adds danmaku categories, headlines and mood
    /// reactions to a ContentBank; Personas/Dialogue feed the post-match
    /// director. All ids are unique and prefixed aio.live.x. (templates)
    /// or aio.live.d. (dialogue). Placeholders stay within the allowed set
    /// {name} {hero} {team} {count} {share} {kills} for templates, plus
    /// {winner} {loser} {score} {kda} {kp} for dialogue records.
    /// </summary>
    public static class LiveContentExpansion
    {
        /// <summary>Total embedded content records (templates + dialogue;
        /// personas are not counted as records).</summary>
        public const int EmbeddedRecordCount = 493;

        /// <summary>Adds all expansion templates to <paramref name="bank"/>.
        /// Null-safe; existing entries are kept, new ones appended.</summary>
        public static void MergeInto(ContentBank bank)
        {
            if (bank == null) return;
            C(bank, "ambient", "aio.live.x.cat.ambient.01", "x.cat.ambient.01", "双方还在互相试探，{team}的视野先一步铺开了。", "Both sides are still probing, and {team} got vision down first.");
            C(bank, "ambient", "aio.live.x.cat.ambient.02", "x.cat.ambient.02", "兵线慢慢往中间靠，谁都不想先交关键技能。", "The waves drift toward mid; nobody wants to spend a key spell first.");
            C(bank, "ambient", "aio.live.x.cat.ambient.03", "x.cat.ambient.03", "{name}在河道边晃了一下，又退回了安全位置。", "{name} showed near the river, then stepped back to safety.");
            C(bank, "ambient", "aio.live.x.cat.ambient.04", "x.cat.ambient.04", "这波对线打得很克制，补刀数咬得死死的。", "A very measured laning phase; the farm counts are neck and neck.");
            C(bank, "first", "aio.live.x.cat.first.01", "x.cat.first.01", "一血！{name}的{hero}抢下了全场第一个人头。", "First blood! {name} on {hero} claims the opening kill.");
            C(bank, "first", "aio.live.x.cat.first.02", "x.cat.first.02", "开局就见血，{team}先声夺人。", "Blood right at the start; {team} strikes first.");
            C(bank, "first", "aio.live.x.cat.first.03", "x.cat.first.03", "{name}这波先手太果断，一血到手。", "Decisive engage from {name}; first blood secured.");
            C(bank, "first", "aio.live.x.cat.first.04", "x.cat.first.04", "第一个倒下的是对面，{team}士气一下起来了。", "The first fall is on the other side, and {team} lifts instantly.");
            C(bank, "kill", "aio.live.x.cat.kill.01", "x.cat.kill.01", "{name}收下这个人头，{hero}的节奏起来了。", "{name} takes the kill; {hero} is finding a rhythm.");
            C(bank, "kill", "aio.live.x.cat.kill.02", "x.cat.kill.02", "漂亮的击杀，{team}顺势把兵线推了过去。", "Clean kill, and {team} shoves the wave in behind it.");
            C(bank, "kill", "aio.live.x.cat.kill.03", "x.cat.kill.03", "{name}没有给对面交闪的机会，直接带走。", "{name} gave no window to flash away and finished it.");
            C(bank, "kill", "aio.live.x.cat.kill.04", "x.cat.kill.04", "又一个人头进账，{team}的雪球开始滚了。", "Another kill banked; the {team} snowball is rolling.");
            C(bank, "hot", "aio.live.x.cat.hot.01", "x.cat.hot.01", "{name}已经连杀{count}个了，手感烫得吓人。", "{name} is on a {count}-kill streak and scorching hot.");
            C(bank, "hot", "aio.live.x.cat.hot.02", "x.cat.hot.02", "谁来管管这个{hero}？{name}根本停不下来。", "Someone stop this {hero}; {name} simply will not slow down.");
            C(bank, "hot", "aio.live.x.cat.hot.03", "x.cat.hot.03", "连杀{count}，{team}全队都围着{name}打了。", "{count} straight kills, and {team} now plays entirely around {name}.");
            C(bank, "hot", "aio.live.x.cat.hot.04", "x.cat.hot.04", "{name}的状态热到发烫，对面见了就得绕道。", "{name} is red-hot; the other side has to route around them.");
            C(bank, "carry", "aio.live.x.cat.carry.01", "x.cat.carry.01", "这局就看{name}了，{team}把宝全压在他身上。", "This game rides on {name}; {team} has bet everything on them.");
            C(bank, "carry", "aio.live.x.cat.carry.02", "x.cat.carry.02", "{name}一个人扛着{team}往前走，输出拉满。", "{name} is dragging {team} forward with maxed-out damage.");
            C(bank, "carry", "aio.live.x.cat.carry.03", "x.cat.carry.03", "大腿本腿，{hero}在{name}手里完全是另一个英雄。", "The true carry: {hero} looks like a different champion in {name}'s hands.");
            C(bank, "carry", "aio.live.x.cat.carry.04", "x.cat.carry.04", "{team}的胜负手就是{name}，他倒了全队都难。", "{name} is the win condition for {team}; if they fall, everyone struggles.");
            C(bank, "legendary", "aio.live.x.cat.legendary.01", "x.cat.legendary.01", "超神了！{name}的{hero}已经无人能挡。", "Legendary! {name} on {hero} is completely unstoppable.");
            C(bank, "legendary", "aio.live.x.cat.legendary.02", "x.cat.legendary.02", "{count}连杀超神，对面五个人一起上都未必管用。", "A {count}-kill legendary streak; even five together may not stop it.");
            C(bank, "legendary", "aio.live.x.cat.legendary.03", "x.cat.legendary.03", "这已经不是比赛了，是{name}一个人的表演。", "This is no longer a match; it is the {name} show.");
            C(bank, "legendary", "aio.live.x.cat.legendary.04", "x.cat.legendary.04", "超神播报响起，{team}的粉丝全站起来了。", "The legendary call rings out and every {team} fan is on their feet.");
            C(bank, "multi", "aio.live.x.cat.multi.01", "x.cat.multi.01", "{name}一波拿下{count}杀，团战直接被他打穿。", "{name} takes {count} kills in one fight and tears it wide open.");
            C(bank, "multi", "aio.live.x.cat.multi.02", "x.cat.multi.02", "多杀到手！{hero}在人群里杀了个七进七出。", "Multi-kill secured! {hero} carved through the whole crowd.");
            C(bank, "multi", "aio.live.x.cat.multi.03", "x.cat.multi.03", "{count}个人头一波收完，{team}这波赚麻了。", "{count} kills cleaned up in one go; {team} profits hugely.");
            C(bank, "multi", "aio.live.x.cat.multi.04", "x.cat.multi.04", "看{name}这波操作，残局收割行云流水。", "Watch {name} clean up the tail of that fight, smooth as water.");
            C(bank, "damage30", "aio.live.x.cat.damage30.01", "x.cat.damage30.01", "{name}打出了全队{share}的伤害，这输出占比有点夸张。", "{name} dealt {share} of the team damage; that share is absurd.");
            C(bank, "damage30", "aio.live.x.cat.damage30.02", "x.cat.damage30.02", "三分之一的伤害都是{hero}打的，对面得先处理{name}。", "A third of all damage came from {hero}; {name} must be dealt with first.");
            C(bank, "damage30", "aio.live.x.cat.damage30.03", "x.cat.damage30.03", "{share}的输出占比，{name}这局是真没闲着。", "A {share} damage share; {name} never stopped working this game.");
            C(bank, "damage30", "aio.live.x.cat.damage30.04", "x.cat.damage30.04", "伤害表拉开一看，{name}一骑绝尘。", "Open the damage chart and {name} is miles ahead.");
            C(bank, "damage40", "aio.live.x.cat.damage40.01", "x.cat.damage40.01", "{share}！{name}一个人打了快一半的伤害。", "{share}! {name} alone dealt nearly half the damage.");
            C(bank, "damage40", "aio.live.x.cat.damage40.02", "x.cat.damage40.02", "这输出占比太离谱了，{hero}简直是移动炮台。", "That damage share is ridiculous; {hero} is a walking turret.");
            C(bank, "damage40", "aio.live.x.cat.damage40.03", "x.cat.damage40.03", "{team}的伤害几乎全靠{name}，{share}说明一切。", "Nearly all of {team}'s damage runs through {name}; {share} says it all.");
            C(bank, "damage40", "aio.live.x.cat.damage40.04", "x.cat.damage40.04", "对面团战第一件事，就是想办法按住{name}。", "The first job in every fight now: somehow pin down {name}.");
            C(bank, "damage50", "aio.live.x.cat.damage50.01", "x.cat.damage50.01", "过半伤害！{name}的{share}占比堪称一打五。", "Over half the damage! A {share} share from {name} is a one-versus-five.");
            C(bank, "damage50", "aio.live.x.cat.damage50.02", "x.cat.damage50.02", "{team}其他四个人加起来，还没{name}一个人打得多。", "The other four on {team} combined dealt less than {name} alone.");
            C(bank, "damage50", "aio.live.x.cat.damage50.03", "x.cat.damage50.03", "{share}的伤害占比，这已经是载入史册的表演。", "A {share} damage share; this performance goes in the history books.");
            C(bank, "damage50", "aio.live.x.cat.damage50.04", "x.cat.damage50.04", "对面输得不冤，{hero}的炮火从头轰到尾。", "No shame in losing to that; {hero} shelled them from start to finish.");
            C(bank, "tower", "aio.live.x.cat.tower.01", "x.cat.tower.01", "一座防御塔倒下，{team}的推进节奏打开了。", "A tower falls and {team}'s push tempo opens up.");
            C(bank, "tower", "aio.live.x.cat.tower.02", "x.cat.tower.02", "{name}点塔的速度太快，对面根本来不及回防。", "{name} melts towers too fast for any rotation to answer.");
            C(bank, "tower", "aio.live.x.cat.tower.03", "x.cat.tower.03", "塔没了，{team}顺手把野区视野也抢了过来。", "Tower gone, and {team} takes the jungle vision with it.");
            C(bank, "tower", "aio.live.x.cat.tower.04", "x.cat.tower.04", "稳扎稳打拆塔，{team}一点机会都不给。", "Methodical tower-taking; {team} offers no openings.");
            C(bank, "firsttower", "aio.live.x.cat.firsttower.01", "x.cat.firsttower.01", "一血塔拿下，{team}的经济一下拉开了。", "First tower secured, and {team}'s gold lead jumps.");
            C(bank, "firsttower", "aio.live.x.cat.firsttower.02", "x.cat.firsttower.02", "{name}带队抢下一塔，这波转线太聪明了。", "{name} leads the take on first tower; brilliant rotation.");
            C(bank, "firsttower", "aio.live.x.cat.firsttower.03", "x.cat.firsttower.03", "一塔告破，地图的口子被{team}撕开了。", "First tower down; {team} has torn the map open.");
            C(bank, "firsttower", "aio.live.x.cat.firsttower.04", "x.cat.firsttower.04", "抢一塔成功，对面的防线开始被迫收缩。", "First tower claimed; the defense is forced to contract.");
            C(bank, "outertower", "aio.live.x.cat.outertower.01", "x.cat.outertower.01", "外塔全掉，对面只能龟缩在高地附近。", "All outer towers gone; the defense is penned near its base.");
            C(bank, "outertower", "aio.live.x.cat.outertower.02", "x.cat.outertower.02", "{team}把外塔一座座拔掉，活动空间越压越小。", "{team} plucks outer towers one by one, shrinking the map.");
            C(bank, "outertower", "aio.live.x.cat.outertower.03", "x.cat.outertower.03", "外塔失守，野区彻底成了{team}的后花园。", "Outer towers lost; the jungle is now {team}'s backyard.");
            C(bank, "outertower", "aio.live.x.cat.outertower.04", "x.cat.outertower.04", "最后一座外塔倒下，进攻方可以安心控资源了。", "The last outer tower falls; the attackers control every resource now.");
            C(bank, "innertower", "aio.live.x.cat.innertower.01", "x.cat.innertower.01", "内塔也守不住了，{team}已经压到高地门口。", "The inner tower cannot hold; {team} is at the base gates.");
            C(bank, "innertower", "aio.live.x.cat.innertower.02", "x.cat.innertower.02", "{name}顶着伤害硬拆内塔，胆子太大了。", "{name} tanks the shots and forces the inner tower down; fearless.");
            C(bank, "innertower", "aio.live.x.cat.innertower.03", "x.cat.innertower.03", "内塔告破，高地随时可能被一波冲开。", "Inner tower broken; the base could crack at any moment.");
            C(bank, "innertower", "aio.live.x.cat.innertower.04", "x.cat.innertower.04", "拆掉内塔之后，{team}的视野直接插进对面野区。", "With the inner tower gone, {team} wards deep in enemy jungle.");
            C(bank, "dragon", "aio.live.x.cat.dragon.01", "x.cat.dragon.01", "小龙被{team}稳稳收下，属性加成到手。", "{team} secures the dragon and banks the bonus.");
            C(bank, "dragon", "aio.live.x.cat.dragon.02", "x.cat.dragon.02", "{name}的惩戒稳如泰山，这条龙没给对面机会。", "{name}'s smite is rock steady; no steal chance given.");
            C(bank, "dragon", "aio.live.x.cat.dragon.03", "x.cat.dragon.03", "拿龙加推线，{team}这波运营满分。", "Dragon plus wave push; flawless macro from {team}.");
            C(bank, "dragon", "aio.live.x.cat.dragon.04", "x.cat.dragon.04", "龙魂的进度又进了一步，对面开始着急了。", "One step closer to the dragon soul; the other side is getting anxious.");
            C(bank, "dragon_stack", "aio.live.x.cat.dragon_stack.01", "x.cat.dragon_stack.01", "已经{count}条龙了，{team}离龙魂只差临门一脚。", "That is {count} dragons; {team} is one step from soul point.");
            C(bank, "dragon_stack", "aio.live.x.cat.dragon_stack.02", "x.cat.dragon_stack.02", "龙层数叠到{count}，后期的天平明显倾斜。", "Dragon stacks at {count}; the late-game scales tilt hard.");
            C(bank, "dragon_stack", "aio.live.x.cat.dragon_stack.03", "x.cat.dragon_stack.03", "{team}控龙控得滴水不漏，{count}条一条没漏。", "Perfect dragon control from {team}: {count} taken, none missed.");
            C(bank, "dragon_stack", "aio.live.x.cat.dragon_stack.04", "x.cat.dragon_stack.04", "再让一条就龙魂了，对面下一波必须接团。", "One more means soul; the next dragon fight is forced.");
            C(bank, "pioneer", "aio.live.x.cat.pioneer.01", "x.cat.pioneer.01", "先锋被{team}拿下，撞塔的节奏要来了。", "{team} takes the pioneer; the tower crash is coming.");
            C(bank, "pioneer", "aio.live.x.cat.pioneer.02", "x.cat.pioneer.02", "{name}把先锋之眼捡走，接下来就看放哪路了。", "{name} picks up the pioneer eye; now choose the lane.");
            C(bank, "pioneer", "aio.live.x.cat.pioneer.03", "x.cat.pioneer.03", "先锋到手，{team}至少能换一座塔。", "Pioneer secured; {team} trades it for a tower at minimum.");
            C(bank, "pioneer", "aio.live.x.cat.pioneer.04", "x.cat.pioneer.04", "这条先锋拿得很赚，对面连交换的资源都没有。", "A very profitable pioneer; the other side gets nothing in trade.");
            C(bank, "pioneer_stack", "aio.live.x.cat.pioneer_stack.01", "x.cat.pioneer_stack.01", "先锋已经拿了{count}条，{team}的塔拆得飞快。", "{count} pioneers taken; {team} demolishes towers at speed.");
            C(bank, "pioneer_stack", "aio.live.x.cat.pioneer_stack.02", "x.cat.pioneer_stack.02", "第二条先锋也归{team}，边线压力拉满。", "The second pioneer also goes to {team}; side-lane pressure maxed.");
            C(bank, "pioneer_stack", "aio.live.x.cat.pioneer_stack.03", "x.cat.pioneer_stack.03", "{count}条先锋全控，对面的外塔一座都保不住。", "All {count} pioneers controlled; no outer tower is safe.");
            C(bank, "pioneer_stack", "aio.live.x.cat.pioneer_stack.04", "x.cat.pioneer_stack.04", "先锋连拿，{team}的推进像推土机一样。", "Pioneer after pioneer; {team} pushes like a bulldozer.");
            C(bank, "colossus", "aio.live.x.cat.colossus.01", "x.cat.colossus.01", "巨像被{team}击杀，强化回城和护盾都到手了。", "{team} slays the colossus for the empowered recall and shield.");
            C(bank, "colossus", "aio.live.x.cat.colossus.02", "x.cat.colossus.02", "{name}带队rush巨像，对面赶到时已经晚了。", "{name} leads the colossus rush; the defense arrives too late.");
            C(bank, "colossus", "aio.live.x.cat.colossus.03", "x.cat.colossus.03", "巨像buff在手，{team}下一波团战底气十足。", "Colossus buff in hand; {team} fights the next clash with confidence.");
            C(bank, "colossus", "aio.live.x.cat.colossus.04", "x.cat.colossus.04", "拿下巨像，边线单带的人更难处理了。", "Colossus taken; the split-pusher just got much harder to answer.");
            C(bank, "colossus_stack", "aio.live.x.cat.colossus_stack.01", "x.cat.colossus_stack.01", "巨像已经{count}条了，{team}的单带点无解。", "{count} colossi down; {team}'s split-pusher is unsolvable.");
            C(bank, "colossus_stack", "aio.live.x.cat.colossus_stack.02", "x.cat.colossus_stack.02", "连控{count}条巨像，对面边线彻底崩了。", "{count} straight colossi; the side lanes have completely collapsed.");
            C(bank, "colossus_stack", "aio.live.x.cat.colossus_stack.03", "x.cat.colossus_stack.03", "{team}把巨像当提款机，{count}条一条不落。", "{team} treats the colossus like an ATM: {count} taken, none missed.");
            C(bank, "colossus_stack", "aio.live.x.cat.colossus_stack.04", "x.cat.colossus_stack.04", "巨像层数叠满，{name}一个人就能牵制两个。", "Full colossus stacks; {name} alone pins down two defenders.");
            C(bank, "dragon_soon", "aio.live.x.cat.dragon_soon.01", "x.cat.dragon_soon.01", "小龙快刷新了，双方都在往下河道靠。", "Dragon respawns soon; both sides drift toward the lower river.");
            C(bank, "dragon_soon", "aio.live.x.cat.dragon_soon.02", "x.cat.dragon_soon.02", "下一条龙决定龙魂，这波团战避无可避。", "The next dragon decides the soul; this fight cannot be avoided.");
            C(bank, "dragon_soon", "aio.live.x.cat.dragon_soon.03", "x.cat.dragon_soon.03", "{team}提前落位龙坑，视野已经先占好了。", "{team} sets up at the pit early and owns the vision.");
            C(bank, "dragon_soon", "aio.live.x.cat.dragon_soon.04", "x.cat.dragon_soon.04", "龙还有半分钟，{name}把兵线先处理好了。", "Thirty seconds to dragon; {name} has already fixed the wave.");
            C(bank, "pioneer_soon", "aio.live.x.cat.pioneer_soon.01", "x.cat.pioneer_soon.01", "先锋即将刷新，上半区要热闹起来了。", "The pioneer is about to spawn; the top side is about to get busy.");
            C(bank, "pioneer_soon", "aio.live.x.cat.pioneer_soon.02", "x.cat.pioneer_soon.02", "双方都在往先锋坑靠，这波先手很关键。", "Both teams converge on the pioneer pit; first engage matters.");
            C(bank, "pioneer_soon", "aio.live.x.cat.pioneer_soon.03", "x.cat.pioneer_soon.03", "{team}提前把上路线推进去，为先锋做准备。", "{team} shoves top in advance to prepare for the pioneer.");
            C(bank, "pioneer_soon", "aio.live.x.cat.pioneer_soon.04", "x.cat.pioneer_soon.04", "先锋刷新倒计时，{name}的传送还捏在手里。", "Pioneer countdown running; {name} still holds teleport.");
            C(bank, "colossus_soon", "aio.live.x.cat.colossus_soon.01", "x.cat.colossus_soon.01", "巨像快刷新了，边线的人开始往中路靠。", "The colossus spawns soon; side laners rotate toward mid.");
            C(bank, "colossus_soon", "aio.live.x.cat.colossus_soon.02", "x.cat.colossus_soon.02", "这条巨像谁拿谁主动，双方都不想放。", "Whoever takes this colossus seizes the initiative; neither side yields.");
            C(bank, "colossus_soon", "aio.live.x.cat.colossus_soon.03", "x.cat.colossus_soon.03", "{team}已经在巨像坑周围布好了眼。", "{team} has warded all around the colossus pit.");
            C(bank, "colossus_soon", "aio.live.x.cat.colossus_soon.04", "x.cat.colossus_soon.04", "巨像刷新在即，{name}把状态补满赶了过来。", "Colossus imminent; {name} recalls, refills, and heads over.");
            C(bank, "ace", "aio.live.x.cat.ace.01", "x.cat.ace.01", "团灭！{team}一波把对面五个人全送回了泉水。", "Ace! {team} sends all five opponents back to the fountain.");
            C(bank, "ace", "aio.live.x.cat.ace.02", "x.cat.ace.02", "五个人一个没跑掉，{name}的收割太干净了。", "Not one escaped; {name}'s cleanup was surgical.");
            C(bank, "ace", "aio.live.x.cat.ace.03", "x.cat.ace.03", "团灭之后就是一波推进，对面只能眼睁睁看着。", "After the ace comes the push; the defense can only watch.");
            C(bank, "ace", "aio.live.x.cat.ace.04", "x.cat.ace.04", "这波团战打得教科书级别，{team}零换五。", "A textbook teamfight: {team} trades zero for five.");
            C(bank, "shutdown", "aio.live.x.cat.shutdown.01", "x.cat.shutdown.01", "终结！{name}的连杀被对面终结，赏金被拿走了。", "Shutdown! {name}'s streak ends and the bounty is collected.");
            C(bank, "shutdown", "aio.live.x.cat.shutdown.02", "x.cat.shutdown.02", "大人头被收下，{team}这波损失有点大。", "The big bounty is claimed; a costly loss for {team}.");
            C(bank, "shutdown", "aio.live.x.cat.shutdown.03", "x.cat.shutdown.03", "{hero}终于倒下了，对面长舒一口气。", "{hero} finally falls; the other side breathes again.");
            C(bank, "shutdown", "aio.live.x.cat.shutdown.04", "x.cat.shutdown.04", "终结播报响起，局势好像又有了悬念。", "The shutdown call sounds, and suddenly the game has suspense again.");
            H(bank, "first", "aio.live.x.head.first.01", "x.head.first.01", "一血诞生", "FIRST BLOOD");
            H(bank, "first", "aio.live.x.head.first.02", "x.head.first.02", "开局见血", "OPENING BLOOD");
            H(bank, "multi", "aio.live.x.head.multi.01", "x.head.multi.01", "多杀秀场", "MULTI-KILL SHOW");
            H(bank, "multi", "aio.live.x.head.multi.02", "x.head.multi.02", "一波收割", "CLEANUP TIME");
            H(bank, "legendary", "aio.live.x.head.legendary.01", "x.head.legendary.01", "超神降临", "LEGENDARY");
            H(bank, "legendary", "aio.live.x.head.legendary.02", "x.head.legendary.02", "无人能挡", "UNSTOPPABLE");
            H(bank, "firsttower", "aio.live.x.head.firsttower.01", "x.head.firsttower.01", "一塔告破", "FIRST TOWER DOWN");
            H(bank, "firsttower", "aio.live.x.head.firsttower.02", "x.head.firsttower.02", "抢塔成功", "TOWER CLAIMED");
            H(bank, "dragon", "aio.live.x.head.dragon.01", "x.head.dragon.01", "小龙易主", "DRAGON TAKEN");
            H(bank, "dragon", "aio.live.x.head.dragon.02", "x.head.dragon.02", "龙魂在望", "SOUL IN SIGHT");
            H(bank, "pioneer", "aio.live.x.head.pioneer.01", "x.head.pioneer.01", "先锋到手", "PIONEER SECURED");
            H(bank, "pioneer", "aio.live.x.head.pioneer.02", "x.head.pioneer.02", "撞塔预警", "CRASH INCOMING");
            H(bank, "colossus", "aio.live.x.head.colossus.01", "x.head.colossus.01", "巨像陨落", "COLOSSUS SLAIN");
            H(bank, "colossus", "aio.live.x.head.colossus.02", "x.head.colossus.02", "巨像加持", "COLOSSUS BUFF");
            H(bank, "ace", "aio.live.x.head.ace.01", "x.head.ace.01", "团灭时刻", "ACE");
            H(bank, "ace", "aio.live.x.head.ace.02", "x.head.ace.02", "五人全灭", "FULL WIPE");
            H(bank, "shutdown", "aio.live.x.head.shutdown.01", "x.head.shutdown.01", "终结大人头", "SHUTDOWN");
            H(bank, "shutdown", "aio.live.x.head.shutdown.02", "x.head.shutdown.02", "连杀终结", "STREAK ENDED");
            H(bank, "our_shutdown", "aio.live.x.head.our_shutdown.01", "x.head.our_shutdown.01", "我方大人头被终结", "OUR BOUNTY LOST");
            H(bank, "our_shutdown", "aio.live.x.head.our_shutdown.02", "x.head.our_shutdown.02", "核心倒下", "CARRY DOWN");
            H(bank, "comeback", "aio.live.x.head.comeback.01", "x.head.comeback.01", "绝地翻盘", "THE COMEBACK");
            H(bank, "comeback", "aio.live.x.head.comeback.02", "x.head.comeback.02", "逆风翻盘", "AGAINST ALL ODDS");
            H(bank, "collapse", "aio.live.x.head.collapse.01", "x.head.collapse.01", "防线崩溃", "DEFENSE COLLAPSES");
            H(bank, "collapse", "aio.live.x.head.collapse.02", "x.head.collapse.02", "一溃千里", "TOTAL COLLAPSE");
            H(bank, "finish", "aio.live.x.head.finish.01", "x.head.finish.01", "比赛结束", "GAME OVER");
            H(bank, "finish", "aio.live.x.head.finish.02", "x.head.finish.02", "终局已定", "IT IS DECIDED");
            R(bank, "idle", "base", "aio.live.x.react.idle.base.01", "x.react.idle.base.01", "先看看双方怎么开局，不急。", "Let us see how both sides open; no rush.");
            R(bank, "idle", "chant", "aio.live.x.react.idle.chant.01", "x.react.idle.chant.01", "开打开打，瓜子已经备好了。", "Game on; snacks are ready.");
            R(bank, "idle", "reply", "aio.live.x.react.idle.reply.01", "x.react.idle.reply.01", "你也来看这场啊，坐我旁边。", "You are watching too? Sit next to me.");
            R(bank, "tension", "base", "aio.live.x.react.tension.base.01", "x.react.tension.base.01", "这波团战谁先手谁占便宜，屏住呼吸。", "First engage wins this fight; hold your breath.");
            R(bank, "tension", "chant", "aio.live.x.react.tension.chant.01", "x.react.tension.chant.01", "别眨眼，别眨眼，要打起来了。", "Do not blink, do not blink, it is about to pop.");
            R(bank, "tension", "reply", "aio.live.x.react.tension.reply.01", "x.react.tension.reply.01", "我手心都出汗了，你呢？", "My palms are sweating; yours too?");
            R(bank, "cheer", "base", "aio.live.x.react.cheer.base.01", "x.react.cheer.base.01", "打得好！这波配合我给满分。", "Beautifully played; full marks for that coordination.");
            R(bank, "cheer", "chant", "aio.live.x.react.cheer.chant.01", "x.react.cheer.chant.01", "好样的，继续压着打！", "That is it, keep the pressure on!");
            R(bank, "cheer", "reply", "aio.live.x.react.cheer.reply.01", "x.react.cheer.reply.01", "对对对，就是这个节奏。", "Yes, exactly this tempo.");
            R(bank, "hype", "base", "aio.live.x.react.hype.base.01", "x.react.hype.base.01", "这操作我能吹一年，太秀了。", "I will brag about that play for a year; pure skill.");
            R(bank, "hype", "chant", "aio.live.x.react.hype.chant.01", "x.react.hype.chant.01", "燃起来了燃起来了，冲冲冲！", "It is heating up, go go go!");
            R(bank, "hype", "reply", "aio.live.x.react.hype.reply.01", "x.react.hype.reply.01", "刚才那波你录屏了吗？必须保存。", "Did you clip that? It must be saved.");
            R(bank, "shock", "base", "aio.live.x.react.shock.base.01", "x.react.shock.base.01", "啊？这都能打赢，我完全没想到。", "What? They won that? I never saw it coming.");
            R(bank, "shock", "chant", "aio.live.x.react.shock.chant.01", "x.react.shock.chant.01", "我的天，这是什么神仙操作。", "Oh my, what kind of godlike play was that.");
            R(bank, "shock", "reply", "aio.live.x.react.shock.reply.01", "x.react.shock.reply.01", "你看到了吗？我以为必输的。", "Did you see that? I thought it was lost.");
            R(bank, "godlike", "base", "aio.live.x.react.godlike.base.01", "x.react.godlike.base.01", "这已经不是人类能打出的操作了。", "That is beyond what a human should be able to do.");
            R(bank, "godlike", "chant", "aio.live.x.react.godlike.chant.01", "x.react.godlike.chant.01", "封神了封神了，今晚的神就是他。", "Crowned a god; tonight belongs to him.");
            R(bank, "godlike", "reply", "aio.live.x.react.godlike.reply.01", "x.react.godlike.reply.01", "我跪着看完的这波，真的。", "I watched that on my knees, honestly.");
            R(bank, "output", "base", "aio.live.x.react.output.base.01", "x.react.output.base.01", "这伤害数字跳得我眼花，输出拉满。", "Damage numbers flying everywhere; output maxed.");
            R(bank, "output", "chant", "aio.live.x.react.output.chant.01", "x.react.output.chant.01", "打打打，火力全开别停！", "Hit hit hit, full firepower, do not stop!");
            R(bank, "output", "reply", "aio.live.x.react.output.reply.01", "x.react.output.reply.01", "对面血条跟纸糊的一样，笑死。", "Their health bars are made of paper, hilarious.");
            R(bank, "push", "base", "aio.live.x.react.push.base.01", "x.react.push.base.01", "兵线进塔了，这波至少拆一座。", "Wave crashes into tower; at least one tower falls here.");
            R(bank, "push", "chant", "aio.live.x.react.push.chant.01", "x.react.push.chant.01", "推推推，别给对面喘气的机会！", "Push push push, give them no room to breathe!");
            R(bank, "push", "reply", "aio.live.x.react.push.reply.01", "x.react.push.reply.01", "对，就这么压，高地也不远了。", "Yes, keep squeezing; the base is not far.");
            R(bank, "dragon", "base", "aio.live.x.react.dragon.base.01", "x.react.dragon.base.01", "这条龙拿下，龙魂就稳了。", "Take this dragon and the soul is locked.");
            R(bank, "dragon", "chant", "aio.live.x.react.dragon.chant.01", "x.react.dragon.chant.01", "控龙控龙，一条都不能让！", "Control the dragons; give up none of them!");
            R(bank, "dragon", "reply", "aio.live.x.react.dragon.reply.01", "x.react.dragon.reply.01", "惩戒一定要稳啊，拜托了。", "Smite has to be steady, please.");
            R(bank, "ace", "base", "aio.live.x.react.ace.base.01", "x.react.ace.base.01", "团灭了团灭了，这波直接结束比赛！", "Ace, ace; this fight ends the game!");
            R(bank, "ace", "chant", "aio.live.x.react.ace.chant.01", "x.react.ace.chant.01", "一波一波，直接一波了！", "End it, end it, straight to the base!");
            R(bank, "ace", "reply", "aio.live.x.react.ace.reply.01", "x.react.ace.reply.01", "五个人全没了，我嗓子都喊哑了。", "All five gone; I shouted myself hoarse.");
            R(bank, "despair", "base", "aio.live.x.react.despair.base.01", "x.react.despair.base.01", "这局好像没什么希望了，唉。", "This game looks hopeless now, sigh.");
            R(bank, "despair", "chant", "aio.live.x.react.despair.chant.01", "x.react.despair.chant.01", "别放弃啊，守住高地还有机会。", "Do not give up; hold the base and there is a chance.");
            R(bank, "despair", "reply", "aio.live.x.react.despair.reply.01", "x.react.despair.reply.01", "我都不敢看了，你帮我盯着。", "I cannot watch; you keep an eye on it for me.");
            R(bank, "comeback", "base", "aio.live.x.react.comeback.base.01", "x.react.comeback.base.01", "翻了翻了，真的要翻盘了！", "It is turning, the comeback is real!");
            R(bank, "comeback", "chant", "aio.live.x.react.comeback.chant.01", "x.react.comeback.chant.01", "逆风翻盘，这才是我们想看的比赛！", "A comeback from behind; this is the game we wanted!");
            R(bank, "comeback", "reply", "aio.live.x.react.comeback.reply.01", "x.react.comeback.reply.01", "刚才谁说没希望的，站出来。", "Who said it was hopeless? Step forward.");
            R(bank, "final_ahead", "base", "aio.live.x.react.final_ahead.base.01", "x.react.final_ahead.base.01", "领先这么多，稳住就能拿下。", "With this lead, steady play closes it out.");
            R(bank, "final_ahead", "chant", "aio.live.x.react.final_ahead.chant.01", "x.react.final_ahead.chant.01", "别浪别浪，稳稳推完最后一波。", "No throwing; push the last wave calmly.");
            R(bank, "final_ahead", "reply", "aio.live.x.react.final_ahead.reply.01", "x.react.final_ahead.reply.01", "冠军奖杯已经在招手了。", "The trophy is already waving at us.");
            R(bank, "final_behind", "base", "aio.live.x.react.final_behind.base.01", "x.react.final_behind.base.01", "落后有点多，但还没到放弃的时候。", "Behind by a lot, but not time to surrender yet.");
            R(bank, "final_behind", "chant", "aio.live.x.react.final_behind.chant.01", "x.react.final_behind.chant.01", "守住守住，拖到后期还有得打。", "Hold on, hold on; late game is still winnable.");
            R(bank, "final_behind", "reply", "aio.live.x.react.final_behind.reply.01", "x.react.final_behind.reply.01", "对面只要失误一次，我们就有机会。", "One mistake from them and we have our opening.");
            R(bank, "final_even", "base", "aio.live.x.react.final_even.base.01", "x.react.final_even.base.01", "最后一波团战定胜负，谁赢谁拿下。", "One final fight decides everything; winner takes it.");
            R(bank, "final_even", "chant", "aio.live.x.react.final_even.chant.01", "x.react.final_even.chant.01", "决胜团来了，心脏都要跳出来了。", "The deciding fight is here; my heart is pounding.");
            R(bank, "final_even", "reply", "aio.live.x.react.final_even.reply.01", "x.react.final_even.reply.01", "你猜谁能赢？我押我们这边。", "Who wins? I am betting on our side.");
            R(bank, "pioneer", "base", "aio.live.x.react.pioneer.base.01", "x.react.pioneer.base.01", "先锋拿下，接下来撞哪路塔？", "Pioneer taken; which lane gets the crash?");
            R(bank, "pioneer", "base", "aio.live.x.react.pioneer.base.02", "x.react.pioneer.base.02", "这条先锋放中路收益最大。", "Dropping this pioneer mid gives the most value.");
            R(bank, "pioneer", "chant", "aio.live.x.react.pioneer.chant.01", "x.react.pioneer.chant.01", "撞塔撞塔，一头撞穿它！", "Crash the tower, smash right through it!");
            R(bank, "pioneer", "chant", "aio.live.x.react.pioneer.chant.02", "x.react.pioneer.chant.02", "先锋冲锋，谁都拦不住！", "Pioneer charging; nobody can stop it!");
            R(bank, "pioneer", "reply", "aio.live.x.react.pioneer.reply.01", "x.react.pioneer.reply.01", "对，放中路，一塔二塔一起威胁。", "Yes, mid lane threatens two towers at once.");
            R(bank, "pioneer", "reply", "aio.live.x.react.pioneer.reply.02", "x.react.pioneer.reply.02", "你说得对，这先锋用得太值了。", "You are right; that pioneer was worth every bit.");
            R(bank, "colossus", "base", "aio.live.x.react.colossus.base.01", "x.react.colossus.base.01", "巨像buff到手，单带无敌了。", "Colossus buff secured; the split-push is unstoppable.");
            R(bank, "colossus", "base", "aio.live.x.react.colossus.base.02", "x.react.colossus.base.02", "有巨像护盾，边线谁都打不过他。", "With the colossus shield, nobody beats him in side lane.");
            R(bank, "colossus", "chant", "aio.live.x.react.colossus.chant.01", "x.react.colossus.chant.01", "巨像之力，冲鸭！", "Power of the colossus, charge!");
            R(bank, "colossus", "chant", "aio.live.x.react.colossus.chant.02", "x.react.colossus.chant.02", "带线带线，把对面牵制到死！", "Split-push, split-push; pin them down forever!");
            R(bank, "colossus", "reply", "aio.live.x.react.colossus.reply.01", "x.react.colossus.reply.01", "没错，对面至少要来两个人守。", "Exactly; they need at least two to answer.");
            R(bank, "colossus", "reply", "aio.live.x.react.colossus.reply.02", "x.react.colossus.reply.02", "这巨像拿得太关键了。", "That colossus take was absolutely crucial.");
            R(bank, "shutdown", "base", "aio.live.x.react.shutdown.base.01", "x.react.shutdown.base.01", "大人头被终结，赏金给对面了。", "The big bounty is shut down; gold to the other side.");
            R(bank, "shutdown", "base", "aio.live.x.react.shutdown.base.02", "x.react.shutdown.base.02", "连杀断了，不过局势还在我们手里。", "The streak ends, but the game is still ours to control.");
            R(bank, "shutdown", "chant", "aio.live.x.react.shutdown.chant.01", "x.react.shutdown.chant.01", "没事没事，重新杀回来！", "No worries; kill your way back!");
            R(bank, "shutdown", "chant", "aio.live.x.react.shutdown.chant.02", "x.react.shutdown.chant.02", "稳住稳住，别上头！", "Stay calm, do not tilt!");
            R(bank, "shutdown", "reply", "aio.live.x.react.shutdown.reply.01", "x.react.shutdown.reply.01", "对，一波终结说明不了什么。", "Right; one shutdown changes nothing by itself.");
            R(bank, "shutdown", "reply", "aio.live.x.react.shutdown.reply.02", "x.react.shutdown.reply.02", "赏金给了就给了，团战赢回来。", "Bounty is gone; win it back in the next fight.");
            R(bank, "panic", "base", "aio.live.x.react.panic.base.01", "x.react.panic.base.01", "完了完了，这波要出事，快撤！", "Oh no, this is going wrong; retreat, retreat!");
            R(bank, "panic", "base", "aio.live.x.react.panic.base.02", "x.react.panic.base.02", "别打了别打了，状态太差了。", "Stop fighting; our health is way too low.");
            R(bank, "panic", "chant", "aio.live.x.react.panic.chant.01", "x.react.panic.chant.01", "快跑快跑，保命要紧！", "Run, run; staying alive matters most!");
            R(bank, "panic", "chant", "aio.live.x.react.panic.chant.02", "x.react.panic.chant.02", "救命啊，这波团接不了！", "Help; we cannot take this fight!");
            R(bank, "panic", "reply", "aio.live.x.react.panic.reply.01", "x.react.panic.reply.01", "我也慌了，手都在抖。", "I am panicking too; my hands are shaking.");
            R(bank, "panic", "reply", "aio.live.x.react.panic.reply.02", "x.react.panic.reply.02", "先撤先撤，活着才有输出。", "Fall back first; alive means damage later.");
            R(bank, "relief", "base", "aio.live.x.react.relief.base.01", "x.react.relief.base.01", "好险好险，差点就被一波了。", "So close; we nearly got ended there.");
            R(bank, "relief", "base", "aio.live.x.react.relief.base.02", "x.react.relief.base.02", "守住了守住了，长舒一口气。", "We held, we held; deep breath out.");
            R(bank, "relief", "chant", "aio.live.x.react.relief.chant.01", "x.react.relief.chant.01", "守下来了，我们还没输！", "We defended it; we are not beaten yet!");
            R(bank, "relief", "chant", "aio.live.x.react.relief.chant.02", "x.react.relief.chant.02", "活下来了，接下来轮到我们了！", "We survived; now it is our turn!");
            R(bank, "relief", "reply", "aio.live.x.react.relief.reply.01", "x.react.relief.reply.01", "是啊，我刚才都不敢呼吸。", "Right? I was holding my breath just now.");
            R(bank, "relief", "reply", "aio.live.x.react.relief.reply.02", "x.react.relief.reply.02", "这波防守太关键了，命续上了。", "That defense was vital; the game lives on.");
            R(bank, "laugh", "base", "aio.live.x.react.laugh.base.01", "x.react.laugh.base.01", "哈哈哈，对面这走位我笑出声了。", "Haha, that enemy movement made me laugh out loud.");
            R(bank, "laugh", "base", "aio.live.x.react.laugh.base.02", "x.react.laugh.base.02", "这波操作太下饭了，我能看十遍。", "That play was so funny I could watch it ten times.");
            R(bank, "laugh", "chant", "aio.live.x.react.laugh.chant.01", "x.react.laugh.chant.01", "笑死我了，继续继续！", "I am dying laughing; more, more!");
            R(bank, "laugh", "chant", "aio.live.x.react.laugh.chant.02", "x.react.laugh.chant.02", "节目效果拉满，哈哈哈！", "Peak entertainment value, hahaha!");
            R(bank, "laugh", "reply", "aio.live.x.react.laugh.reply.01", "x.react.laugh.reply.01", "你也笑了对吧，根本忍不住。", "You laughed too, right? Impossible not to.");
            R(bank, "laugh", "reply", "aio.live.x.react.laugh.reply.02", "x.react.laugh.reply.02", "这段必须做成表情包。", "This moment must become a meme.");
            R(bank, "cheeky", "base", "aio.live.x.react.cheeky.base.01", "x.react.cheeky.base.01", "就这？对面好像还没睡醒。", "That is it? The other side seems half asleep.");
            R(bank, "cheeky", "base", "aio.live.x.react.cheeky.base.02", "x.react.cheeky.base.02", "我们还没发力呢，对面已经倒下了。", "We have not even tried yet and they are already down.");
            R(bank, "cheeky", "chant", "aio.live.x.react.cheeky.chant.01", "x.react.cheeky.chant.01", "轻松拿捏，毫无压力！", "Easy control, zero pressure!");
            R(bank, "cheeky", "chant", "aio.live.x.react.cheeky.chant.02", "x.react.cheeky.chant.02", "再来再来，还没打够呢！", "More, more; we are not done yet!");
            R(bank, "cheeky", "reply", "aio.live.x.react.cheeky.reply.01", "x.react.cheeky.reply.01", "低调低调，还没赢呢，哈哈。", "Stay humble, we have not won yet, haha.");
            R(bank, "cheeky", "reply", "aio.live.x.react.cheeky.reply.02", "x.react.cheeky.reply.02", "你这话说的，我喜欢。", "I like the way you put that.");
        }

        /// <summary>The ten original commentator personas (p01..p10).</summary>
        public static List<LivePersona> Personas()
        {
            return new List<LivePersona>
            {
                new LivePersona { Id = "p01", NameZh = "老陈", NameEn = "Old Chen", StyleZh = "沉稳老练，爱讲运营和兵线。", StyleEn = "Steady veteran who talks macro and waves." },
                new LivePersona { Id = "p02", NameZh = "小鹿", NameEn = "Fawn", StyleZh = "语速快，情绪饱满，爱喊好球。", StyleEn = "Fast-talking and full of energy; loves a big call." },
                new LivePersona { Id = "p03", NameZh = "阿哲", NameEn = "Azhe", StyleZh = "数据派，张口就是占比和曲线。", StyleEn = "The stats mind; shares and curves in every sentence." },
                new LivePersona { Id = "p04", NameZh = "南风", NameEn = "Southwind", StyleZh = "温和细腻，关注选手状态。", StyleEn = "Gentle and observant; watches player form closely." },
                new LivePersona { Id = "p05", NameZh = "铁柱", NameEn = "Ironpost", StyleZh = "直来直去，团战解说像打仗。", StyleEn = "Blunt and loud; calls teamfights like battles." },
                new LivePersona { Id = "p06", NameZh = "可乐", NameEn = "Cola", StyleZh = "幽默担当，梗多但不抢戏。", StyleEn = "The comic relief; jokes without stealing the show." },
                new LivePersona { Id = "p07", NameZh = "青山", NameEn = "Greenhill", StyleZh = "冷静分析，擅长复盘决策。", StyleEn = "Calm analyst who dissects every decision." },
                new LivePersona { Id = "p08", NameZh = "小满", NameEn = "Xiaoman", StyleZh = "新人视角，问题多，好奇心强。", StyleEn = "The newcomer voice; curious and full of questions." },
                new LivePersona { Id = "p09", NameZh = "夜航", NameEn = "Nightferry", StyleZh = "夜猫子，爱讲后期和翻盘。", StyleEn = "Night owl who loves late game and comebacks." },
                new LivePersona { Id = "p10", NameZh = "白鹭", NameEn = "Egret", StyleZh = "优雅克制，一句话点中要害。", StyleEn = "Elegant and restrained; one line to the point." },
            };
        }

        /// <summary>All embedded dialogue records: commentary, MVP lines,
        /// interview Q/A pairs, four-message threads and post-match reactions.</summary>
        public static List<DialogueRecord> Dialogue()
        {
            var list = new List<DialogueRecord>(280);
            list.Add(D("aio.live.d.commentary.01", "commentary", "p01", "win", LiveSide.Player, "{winner}拿下这局，赢得并不轻松，但每一步都走对了。", "{winner} takes the game; not easy, but every step was right."));
            list.Add(D("aio.live.d.commentary.02", "commentary", "p02", "win", LiveSide.Player, "恭喜{winner}，{score}的比分背后是整场的纪律性。", "Congratulations to {winner}; behind the {score} scoreline is full-game discipline."));
            list.Add(D("aio.live.d.commentary.03", "commentary", "p03", "lose", LiveSide.Enemy, "{loser}这局输在中期那波决策上，后面就再没缓过来。", "{loser} lost this in one mid-game call and never recovered."));
            list.Add(D("aio.live.d.commentary.04", "commentary", "p04", "lose", LiveSide.Enemy, "很遗憾，{loser}前期其实打得不错，可惜没撑住。", "A pity; {loser} started well but could not hold on."));
            list.Add(D("aio.live.d.commentary.05", "commentary", "p05", "close", LiveSide.Neutral, "这局打到最后一波才分胜负，{score}，心脏受不了。", "Decided in the very last fight at {score}; my heart cannot take it."));
            list.Add(D("aio.live.d.commentary.06", "commentary", "p06", "close", LiveSide.Neutral, "双方经济咬了一整场，{winner}赢在最后一口气。", "Gold stayed level all game; {winner} won on the final breath."));
            list.Add(D("aio.live.d.commentary.07", "commentary", "p07", "stomp", LiveSide.Neutral, "这是一场碾压局，{winner}从对线期就没给过机会。", "A stomp from start to finish; {winner} gave nothing away in lane."));
            list.Add(D("aio.live.d.commentary.08", "commentary", "p08", "stomp", LiveSide.Neutral, "{score}的比分说明一切，{loser}全场被压着打。", "The {score} scoreline says it all; {loser} was pinned down throughout."));
            list.Add(D("aio.live.d.commentary.09", "commentary", "p09", "damage30", LiveSide.Neutral, "{name}打出了{share}的伤害占比，这是核心该有的样子。", "{name} posted a {share} damage share; exactly what a carry should do."));
            list.Add(D("aio.live.d.commentary.10", "commentary", "p10", "damage40", LiveSide.Neutral, "{share}的输出占比，{name}这局就是全队的发动机。", "A {share} damage share; {name} was the engine of the whole team."));
            list.Add(D("aio.live.d.commentary.11", "commentary", "p01", "deathless", LiveSide.Neutral, "{name}全场零死亡，{kda}的数据干净得像教科书。", "{name} finished deathless with a {kda} line clean as a textbook."));
            list.Add(D("aio.live.d.commentary.12", "commentary", "p02", "support", LiveSide.Neutral, "别只看人头，{name}的参团率{kp}，辅助的功劳最大。", "Look past kills: {name} had {kp} kill participation; the support carried quietly."));
            list.Add(D("aio.live.d.commentary.13", "commentary", "p03", "bloody", LiveSide.Neutral, "这局从头打到尾，{score}，观众看得过瘾。", "Fighting from first minute to last at {score}; a feast for viewers."));
            list.Add(D("aio.live.d.commentary.14", "commentary", "p04", "quiet", LiveSide.Neutral, "这局节奏很慢，双方都在等对方先犯错。", "A slow, patient game; both sides waited for the first mistake."));
            list.Add(D("aio.live.d.commentary.15", "commentary", "p05", "bounty", LiveSide.Neutral, "赏金成了这局的胜负手，终结那一波改变了一切。", "The bounty decided this game; one shutdown changed everything."));
            list.Add(D("aio.live.d.commentary.16", "commentary", "p06", "mvp_carry", LiveSide.Neutral, "MVP实至名归，{name}的{kda}和{share}输出无可挑剔。", "MVP beyond doubt: {name}'s {kda} and {share} damage share were flawless."));
            list.Add(D("aio.live.d.commentary.17", "commentary", "p07", "mvp_deathless", LiveSide.Neutral, "零死亡拿MVP，{name}这局一次都没给对面机会。", "A deathless MVP; {name} never gave the other side a single opening."));
            list.Add(D("aio.live.d.commentary.18", "commentary", "p08", "mvp_playmaker", LiveSide.Neutral, "{name}的开团时机太完美了，MVP给节奏发动机。", "{name}'s engage timing was perfect; MVP to the playmaker."));
            list.Add(D("aio.live.d.commentary.19", "commentary", "p09", "any", LiveSide.Neutral, "这局比赛的含金量很高，双方都打出了自己的东西。", "A high-quality game; both sides showed their identity."));
            list.Add(D("aio.live.d.commentary.20", "commentary", "p10", "any", LiveSide.Neutral, "复盘这局会发现，胜负其实藏在几个小细节里。", "Review this game and the result hides in a few small details."));
            list.Add(D("aio.live.d.commentary.21", "commentary", "p01", "win", LiveSide.Player, "{winner}的运营越来越成熟了，赢得像一支强队。", "{winner}'s macro keeps maturing; they won like a top team."));
            list.Add(D("aio.live.d.commentary.22", "commentary", "p02", "win", LiveSide.Player, "最后一波团战，{winner}的站位挑不出任何毛病。", "In the final fight, {winner}'s positioning was beyond criticism."));
            list.Add(D("aio.live.d.commentary.23", "commentary", "p03", "lose", LiveSide.Enemy, "{loser}需要好好复盘视野问题，几波团都是被先手。", "{loser} must review their vision; they got engaged on again and again."));
            list.Add(D("aio.live.d.commentary.24", "commentary", "p04", "lose", LiveSide.Enemy, "输不可怕，可怕的是{loser}中期明显乱了阵脚。", "Losing is fine; the worry is how {loser} lost composure mid-game."));
            list.Add(D("aio.live.d.commentary.25", "commentary", "p05", "close", LiveSide.Neutral, "这种势均力敌的局，输的一方也不丢人。", "In a game this even, the losing side has nothing to be ashamed of."));
            list.Add(D("aio.live.d.commentary.26", "commentary", "p06", "close", LiveSide.Neutral, "{winner}赢得惊险，{loser}只差一个技能的距离。", "{winner} escaped narrowly; {loser} was one spell away."));
            list.Add(D("aio.live.d.commentary.27", "commentary", "p07", "stomp", LiveSide.Neutral, "差距有点大，{loser}得回去好好调整状态。", "The gap was large; {loser} needs to reset and regroup."));
            list.Add(D("aio.live.d.commentary.28", "commentary", "p08", "stomp", LiveSide.Neutral, "{winner}这状态，下一场的对手要头疼了。", "In this form, {winner}'s next opponent should worry."));
            list.Add(D("aio.live.d.commentary.29", "commentary", "p09", "damage30", LiveSide.Neutral, "输出占比{share}，{name}对线期就把优势打出来了。", "A {share} damage share; {name} built the lead right in lane."));
            list.Add(D("aio.live.d.commentary.30", "commentary", "p10", "damage40", LiveSide.Neutral, "一个人打{share}的伤害，对面团战根本处理不了{name}。", "One player dealing {share}; the defense simply could not handle {name}."));
            list.Add(D("aio.live.d.commentary.31", "commentary", "p01", "deathless", LiveSide.Neutral, "不死不代表怂，{name}该上的时候一次没退过。", "Deathless does not mean scared; {name} never backed down when it mattered."));
            list.Add(D("aio.live.d.commentary.32", "commentary", "p02", "support", LiveSide.Neutral, "{name}的保护太到位了，核心能安心输出全靠他。", "{name}'s peel was superb; the carry could fire freely because of it."));
            list.Add(D("aio.live.d.commentary.33", "commentary", "p03", "bloody", LiveSide.Neutral, "人头数这么高，这局的团战密度拉满了。", "With kills this high, the fight density was maxed out."));
            list.Add(D("aio.live.d.commentary.34", "commentary", "p04", "quiet", LiveSide.Neutral, "运营局也有运营局的魅力，兵线拉扯全是学问。", "Macro games have their own charm; wave play is a science."));
            list.Add(D("aio.live.d.commentary.35", "commentary", "p05", "bounty", LiveSide.Neutral, "大人头被终结的那一刻，局势的天平就倾斜了。", "The moment the big bounty fell, the scales of the game tipped."));
            list.Add(D("aio.live.d.commentary.36", "commentary", "p06", "mvp_carry", LiveSide.Neutral, "把MVP给{name}没有任何争议，他扛着队伍走完了全程。", "No debate on MVP: {name} carried the team the whole way."));
            list.Add(D("aio.live.d.commentary.37", "commentary", "p07", "mvp_deathless", LiveSide.Neutral, "{kda}的数据加上零死亡，这MVP拿得干干净净。", "A {kda} line with zero deaths; a spotless MVP performance."));
            list.Add(D("aio.live.d.commentary.38", "commentary", "p08", "mvp_playmaker", LiveSide.Neutral, "参团率{kp}，{name}走到哪，节奏就跟到哪。", "With {kp} participation, wherever {name} went, the tempo followed."));
            list.Add(D("aio.live.d.commentary.39", "commentary", "p09", "any", LiveSide.Neutral, "两支队伍的风格碰撞，是这局最好看的地方。", "The clash of styles was the best part of this game."));
            list.Add(D("aio.live.d.commentary.40", "commentary", "p10", "any", LiveSide.Neutral, "不管结果如何，这局都值得回看一遍。", "Whatever the result, this game deserves a rewatch."));
            list.Add(D("aio.live.d.commentary.41", "commentary", "p01", "win", LiveSide.Player, "{winner}把优势转化成了胜势，处理得非常老练。", "{winner} converted the lead into a win with veteran poise."));
            list.Add(D("aio.live.d.commentary.42", "commentary", "p02", "lose", LiveSide.Enemy, "{loser}的阵容后期不差，可惜没拖到那个时间点。", "{loser}'s comp scaled fine; they just never reached that point."));
            list.Add(D("aio.live.d.commentary.43", "commentary", "p03", "close", LiveSide.Neutral, "最后一波谁先手谁赢，{winner}赌对了。", "Last fight, first engage wins; {winner} bet correctly."));
            list.Add(D("aio.live.d.commentary.44", "commentary", "p04", "stomp", LiveSide.Neutral, "从一血开始，{winner}就没有停下过脚步。", "From first blood onward, {winner} never stopped moving."));
            list.Add(D("aio.live.d.commentary.45", "commentary", "p05", "damage30", LiveSide.Neutral, "{name}的{hero}打出了{share}占比，选角完全成功。", "{name}'s {hero} dealt a {share} share; the pick worked perfectly."));
            list.Add(D("aio.live.d.commentary.46", "commentary", "p06", "deathless", LiveSide.Neutral, "零死亡还打满输出，{name}的站位值得所有人学。", "Deathless with full damage; everyone should study {name}'s positioning."));
            list.Add(D("aio.live.d.commentary.47", "commentary", "p07", "support", LiveSide.Neutral, "辅助的视野分全场最高，{name}默默做了所有脏活。", "Highest vision score in the game; {name} quietly did all the dirty work."));
            list.Add(D("aio.live.d.commentary.48", "commentary", "p08", "bloody", LiveSide.Neutral, "见面就打，这局的火药味从开局就拉满了。", "Fighting on sight; the gunpowder smell was there from minute one."));
            list.Add(D("aio.live.d.commentary.49", "commentary", "p09", "quiet", LiveSide.Neutral, "双方都很谨慎，第一个大失误就决定了走向。", "Both sides played carefully; the first big mistake set the course."));
            list.Add(D("aio.live.d.commentary.50", "commentary", "p10", "bounty", LiveSide.Neutral, "赏金机制让这局一直有悬念，这正是它的魅力。", "The bounty system kept suspense alive; that is its charm."));
            list.Add(D("aio.live.d.commentary.51", "commentary", "p01", "any", LiveSide.Neutral, "教练的BP和选手的执行，这局都在线。", "Draft and execution were both on point this game."));
            list.Add(D("aio.live.d.commentary.52", "commentary", "p02", "win", LiveSide.Player, "{winner}赢下关键局，士气这一块已经拉满了。", "{winner} wins the key game; morale is at its peak."));
            list.Add(D("aio.live.d.commentary.53", "commentary", "p03", "lose", LiveSide.Enemy, "{loser}虽败犹荣，几波防守打得很有韧性。", "{loser} falls with honor; several defenses showed real grit."));
            list.Add(D("aio.live.d.commentary.54", "commentary", "p04", "close", LiveSide.Neutral, "{score}打满全场，这种局输赢都在一线之间。", "A full-length {score} game; win and loss separated by a thread."));
            list.Add(D("aio.live.d.commentary.55", "commentary", "p05", "damage40", LiveSide.Neutral, "{share}的伤害占比出现时，对面基本无解。", "When a {share} damage share appears, there is basically no answer."));
            list.Add(D("aio.live.d.commentary.56", "commentary", "p06", "mvp_carry", LiveSide.Neutral, "{name}这局的表现，值得一个单独的集锦。", "{name}'s performance deserves its own highlight reel."));
            list.Add(D("aio.live.d.commentary.57", "commentary", "p07", "support", LiveSide.Neutral, "别忘了给辅助点掌声，{name}的{kp}参团率说明一切。", "Applaud the support too; {name}'s {kp} participation says it all."));
            list.Add(D("aio.live.d.commentary.58", "commentary", "p08", "any", LiveSide.Neutral, "这局的转折点，我认为是中期的那波资源团。", "The turning point, for me, was the mid-game resource fight."));
            list.Add(D("aio.live.d.commentary.59", "commentary", "p09", "win", LiveSide.Player, "拿下这局之后，{winner}的出线形势一片大好。", "After this win, {winner}'s path forward looks bright."));
            list.Add(D("aio.live.d.commentary.60", "commentary", "p10", "lose", LiveSide.Enemy, "{loser}需要忘掉这局，下一场重新开始。", "{loser} must forget this one and start fresh next game."));
            list.Add(D("aio.live.d.mvp.01", "mvp", null, "mvp", LiveSide.Player, "本场MVP：{name}，{kda}的数据当之无愧。", "Match MVP: {name}, with a {kda} line that earns it."));
            list.Add(D("aio.live.d.mvp.02", "mvp", null, "mvp", LiveSide.Player, "MVP给到{name}，全场最稳定的那个人。", "MVP goes to {name}, the steadiest player all game."));
            list.Add(D("aio.live.d.mvp.03", "mvp", null, "mvp_carry", LiveSide.Player, "{name}以{share}的伤害占比拿下MVP，核心本核。", "{name} takes MVP with a {share} damage share; the true carry."));
            list.Add(D("aio.live.d.mvp.04", "mvp", null, "mvp_carry", LiveSide.Player, "扛着全队输出的{name}，MVP没有任何悬念。", "{name} shouldered all the damage; MVP was never in doubt."));
            list.Add(D("aio.live.d.mvp.05", "mvp", null, "mvp_deathless", LiveSide.Player, "零死亡MVP，{name}的{kda}干净利落。", "Deathless MVP; {name}'s {kda} is clean and sharp."));
            list.Add(D("aio.live.d.mvp.06", "mvp", null, "mvp_deathless", LiveSide.Player, "一次没死还拿MVP，{name}这局是完美发挥。", "Never died and still MVP; a perfect game from {name}."));
            list.Add(D("aio.live.d.mvp.07", "mvp", null, "mvp_playmaker", LiveSide.Player, "参团率{kp}的{name}拿下MVP，节奏全靠他带。", "{name} wins MVP at {kp} participation; the tempo was all theirs."));
            list.Add(D("aio.live.d.mvp.08", "mvp", null, "mvp_playmaker", LiveSide.Player, "开团、游走、指挥，{name}的MVP实至名归。", "Engages, roams, calls: {name}'s MVP is fully earned."));
            list.Add(D("aio.live.d.mvp.09", "mvp", null, "any", LiveSide.Player, "MVP的评选看的是影响力，{name}当之无愧。", "MVP is about impact, and {name} deserves it."));
            list.Add(D("aio.live.d.mvp.10", "mvp", null, "mvp", LiveSide.Player, "恭喜{name}获得本场MVP，掌声送给他。", "Congratulations to {name}, our match MVP; applause, please."));
            list.Add(D("aio.live.d.mvp.11", "mvp", null, "mvp_carry", LiveSide.Player, "{hero}在{name}手里打出了{share}占比，MVP锁定。", "{hero} in {name}'s hands dealt a {share} share; MVP locked."));
            list.Add(D("aio.live.d.mvp.12", "mvp", null, "mvp_deathless", LiveSide.Player, "{name}全场零阵亡，MVP奖杯稳稳拿下。", "Zero deaths all game; {name} lifts the MVP trophy."));
            list.Add(D("aio.live.d.mvp.13", "mvp", null, "mvp_playmaker", LiveSide.Player, "每波关键团都有{name}的身影，MVP没跑了。", "Every key fight featured {name}; MVP was inevitable."));
            list.Add(D("aio.live.d.mvp.14", "mvp", null, "any", LiveSide.Player, "数据和表现都在线，{name}的MVP挑不出毛病。", "Stats and eye test agree; {name}'s MVP is beyond dispute."));
            list.Add(D("aio.live.d.mvp.15", "mvp", null, "mvp", LiveSide.Player, "{name}用{kda}证明了自己为什么是MVP。", "{name} proved with a {kda} line why they are MVP."));
            list.Add(D("aio.live.d.mvp.16", "mvp", null, "mvp_carry", LiveSide.Player, "输出、生存、收割，{name}的MVP是全方位的。", "Damage, survival, cleanup: {name}'s MVP covers everything."));
            list.Add(D("aio.live.d.mvp.17", "mvp", null, "mvp_deathless", LiveSide.Player, "不死金身加MVP，{name}今晚封神。", "An immortal game plus MVP; {name} ascends tonight."));
            list.Add(D("aio.live.d.mvp.18", "mvp", null, "mvp_playmaker", LiveSide.Player, "{kp}的参团率，{name}就是全队的节拍器。", "At {kp} participation, {name} was the team's metronome."));
            list.Add(D("aio.live.d.mvp.19", "mvp", null, "mvp", LiveSide.Player, "MVP：{name}。简单，直接，没有争议。", "MVP: {name}. Simple, direct, undisputed."));
            list.Add(D("aio.live.d.mvp.20", "mvp", null, "any", LiveSide.Player, "把MVP给影响比赛最深的人，这次是{name}。", "MVP to whoever shaped the game most; this time, {name}."));
            list.Add(D("aio.live.d.mvp.21", "mvp", null, "mvp_carry", LiveSide.Player, "{share}伤害占比的MVP，含金量十足。", "An MVP with a {share} damage share is pure gold."));
            list.Add(D("aio.live.d.mvp.22", "mvp", null, "mvp_deathless", LiveSide.Player, "零死亡拿MVP的难度，懂的都懂，{name}做到了。", "A deathless MVP is harder than it looks; {name} did it."));
            list.Add(D("aio.live.d.mvp.23", "mvp", null, "mvp_playmaker", LiveSide.Player, "{name}的每一次先手都改变了团战，MVP给他。", "Every {name} engage changed a fight; MVP to them."));
            list.Add(D("aio.live.d.mvp.24", "mvp", null, "mvp", LiveSide.Player, "恭喜{name}，本场最佳，实至名归。", "Congratulations {name}; best in the game, fully deserved."));
            list.Add(D("aio.live.d.mvp.25", "mvp", null, "any", LiveSide.Player, "{name}的MVP，是对整场稳定发挥的最好奖励。", "{name}'s MVP rewards a whole game of steady excellence."));
            list.Add(D("aio.live.d.mvp.26", "mvp", null, "mvp_carry", LiveSide.Player, "当队伍需要有人站出来时，{name}站了出来，MVP。", "When the team needed someone, {name} stepped up. MVP."));
            list.Add(D("aio.live.d.mvp.27", "mvp", null, "mvp_deathless", LiveSide.Player, "{kda}加零死亡，这MVP数据我能看一天。", "A {kda} line with zero deaths; I could stare at it all day."));
            list.Add(D("aio.live.d.mvp.28", "mvp", null, "mvp_playmaker", LiveSide.Player, "游走支援无处不在，{name}的MVP靠的是脑子。", "Roaming everywhere; {name}'s MVP was won with brains."));
            list.Add(D("aio.live.d.mvp.29", "mvp", null, "mvp", LiveSide.Player, "本场MVP揭晓：{name}，让我们恭喜他。", "Match MVP revealed: {name}. Let us congratulate them."));
            list.Add(D("aio.live.d.mvp.30", "mvp", null, "any", LiveSide.Player, "MVP不只看数据，{name}的关键时刻表现更出色。", "MVP is not only stats; {name} shone brightest when it mattered."));
            list.Add(D("aio.live.d.mvp.31", "mvp", null, "mvp_carry", LiveSide.Player, "{name}一个人打了{share}，这MVP谁都抢不走。", "{name} dealt {share} alone; nobody takes this MVP away."));
            list.Add(D("aio.live.d.mvp.32", "mvp", null, "mvp_deathless", LiveSide.Player, "全场一次没倒，{name}的MVP拿得优雅。", "Never fell once; {name} takes MVP with elegance."));
            list.Add(D("aio.live.d.mvp.33", "mvp", null, "mvp_playmaker", LiveSide.Player, "参团{kp}还指挥全场，{name}是真核。", "{kp} participation while shot-calling; {name} is the real core."));
            list.Add(D("aio.live.d.mvp.34", "mvp", null, "mvp", LiveSide.Player, "MVP给{name}，这是全场观众共同的选择。", "MVP to {name}; the whole arena agrees."));
            list.Add(D("aio.live.d.mvp.35", "mvp", null, "any", LiveSide.Player, "{name}配得上MVP，也配得上今晚的掌声。", "{name} deserves the MVP and tonight's applause."));
            list.Add(D("aio.live.d.mvp.36", "mvp", null, "mvp_carry", LiveSide.Player, "核心的担当，{name}用{share}输出写下了答案。", "A carry's burden answered by {name} with a {share} share."));
            list.Add(D("aio.live.d.interview.q01", "interview_q", null, "win", LiveSide.Neutral, "拿下这局，你现在最想说什么？", "You won the game; what do you want to say first?"));
            list.Add(D("aio.live.d.interview.a01", "interview_a", null, "win", LiveSide.Neutral, "先感谢队友，这局是五个人一起赢下来的。", "Thanks to my teammates first; five of us won this together."));
            list.Add(D("aio.live.d.interview.q02", "interview_q", null, "win", LiveSide.Neutral, "最后一波团战，你当时在想什么？", "In the final fight, what was going through your mind?"));
            list.Add(D("aio.live.d.interview.a02", "interview_a", null, "win", LiveSide.Neutral, "什么都没想，就是按平时训练的打。", "Nothing at all; just played like we practice."));
            list.Add(D("aio.live.d.interview.q03", "interview_q", null, "lose", LiveSide.Neutral, "这局输了，你觉得问题出在哪？", "You lost this one; where did it go wrong?"));
            list.Add(D("aio.live.d.interview.a03", "interview_a", null, "lose", LiveSide.Neutral, "中期几波决策太急了，回去我们会好好复盘。", "A few mid-game calls were rushed; we will review them properly."));
            list.Add(D("aio.live.d.interview.q04", "interview_q", null, "lose", LiveSide.Neutral, "接下来怎么调整心态？", "How do you reset mentally after this?"));
            list.Add(D("aio.live.d.interview.a04", "interview_a", null, "lose", LiveSide.Neutral, "忘掉这局，下一场从零开始。", "Forget this game and start from zero next match."));
            list.Add(D("aio.live.d.interview.q05", "interview_q", null, "close", LiveSide.Neutral, "打到最后一波才赢，心脏还好吗？", "Winning only in the last fight; how is your heart?"));
            list.Add(D("aio.live.d.interview.a05", "interview_a", null, "close", LiveSide.Neutral, "说实话，手现在还在抖。", "Honestly, my hands are still shaking."));
            list.Add(D("aio.live.d.interview.q06", "interview_q", null, "stomp", LiveSide.Neutral, "赢得这么轻松，是不是有点意外？", "Such an easy win; was that a surprise?"));
            list.Add(D("aio.live.d.interview.a06", "interview_a", null, "stomp", LiveSide.Neutral, "我们准备得很充分，打出来就不意外了。", "We prepared thoroughly, so executing it was no surprise."));
            list.Add(D("aio.live.d.interview.q07", "interview_q", null, "damage40", LiveSide.Neutral, "你打出了全队近一半的伤害，怎么做到的？", "You dealt nearly half the team damage; how?"));
            list.Add(D("aio.live.d.interview.a07", "interview_a", null, "damage40", LiveSide.Neutral, "队友把资源都让给我了，我不能辜负他们。", "My teammates gave me the resources; I could not let them down."));
            list.Add(D("aio.live.d.interview.q08", "interview_q", null, "deathless", LiveSide.Neutral, "全场零死亡，你是怎么做到的？", "Zero deaths all game; how did you manage that?"));
            list.Add(D("aio.live.d.interview.a08", "interview_a", null, "deathless", LiveSide.Neutral, "站位小心一点，队友保护得也好。", "Careful positioning, and great peel from my team."));
            list.Add(D("aio.live.d.interview.q09", "interview_q", null, "support", LiveSide.Neutral, "辅助这局功劳很大，你想对观众说什么？", "The support role shone today; anything for the fans?"));
            list.Add(D("aio.live.d.interview.a09", "interview_a", null, "support", LiveSide.Neutral, "希望大家多看看辅助的视野和保护，不只是人头。", "I hope people notice vision and peel, not only kills."));
            list.Add(D("aio.live.d.interview.q10", "interview_q", null, "mvp", LiveSide.Neutral, "拿到MVP是什么感觉？", "How does winning MVP feel?"));
            list.Add(D("aio.live.d.interview.a10", "interview_a", null, "mvp", LiveSide.Neutral, "开心，但更开心的是队伍赢了。", "Happy, but happier that the team won."));
            list.Add(D("aio.live.d.interview.q11", "interview_q", null, "mvp_carry", LiveSide.Neutral, "大家都说你一个人扛起了队伍，你怎么看？", "People say you carried alone; your response?"));
            list.Add(D("aio.live.d.interview.a11", "interview_a", null, "mvp_carry", LiveSide.Neutral, "没有队友创造空间，我什么都打不出来。", "Without my team creating space, I deal no damage at all."));
            list.Add(D("aio.live.d.interview.q12", "interview_q", null, "mvp_deathless", LiveSide.Neutral, "零死亡拿MVP，秘诀是什么？", "A deathless MVP; what is the secret?"));
            list.Add(D("aio.live.d.interview.a12", "interview_a", null, "mvp_deathless", LiveSide.Neutral, "不贪，该撤的时候一定要撤。", "Do not get greedy; retreat when you must."));
            list.Add(D("aio.live.d.interview.q13", "interview_q", null, "mvp_playmaker", LiveSide.Neutral, "你的开团时机总是恰到好处，怎么判断的？", "Your engages are always perfectly timed; how do you judge?"));
            list.Add(D("aio.live.d.interview.a13", "interview_a", null, "mvp_playmaker", LiveSide.Neutral, "看对面关键技能交没交，交了就是机会。", "Watch their key spells; once spent, that is the window."));
            list.Add(D("aio.live.d.interview.q14", "interview_q", null, "bloody", LiveSide.Neutral, "这局从头打到尾，你累不累？", "Fighting all game long; are you exhausted?"));
            list.Add(D("aio.live.d.interview.a14", "interview_a", null, "bloody", LiveSide.Neutral, "累，但打得过瘾，这种局最有意思。", "Tired, but it was thrilling; these games are the best."));
            list.Add(D("aio.live.d.interview.q15", "interview_q", null, "quiet", LiveSide.Neutral, "运营局打得很耐心，你们赛前有布置吗？", "Such patient macro; was that the pre-game plan?"));
            list.Add(D("aio.live.d.interview.a15", "interview_a", null, "quiet", LiveSide.Neutral, "教练说了，这局拼耐心，我们执行得不错。", "Coach said this game was about patience; we executed well."));
            list.Add(D("aio.live.d.interview.q16", "interview_q", null, "bounty", LiveSide.Neutral, "终结大人头那一波，你是怎么想的？", "On the big shutdown play, what was your thinking?"));
            list.Add(D("aio.live.d.interview.a16", "interview_a", null, "bounty", LiveSide.Neutral, "看到他站位靠前，我就知道机会来了。", "I saw him step too far forward and knew the chance was there."));
            list.Add(D("aio.live.d.interview.q17", "interview_q", null, "any", LiveSide.Neutral, "给支持你们的粉丝说句话吧。", "A word for the fans who support you?"));
            list.Add(D("aio.live.d.interview.a17", "interview_a", null, "any", LiveSide.Neutral, "谢谢你们一直都在，我们会继续努力。", "Thank you for always being here; we will keep working."));
            list.Add(D("aio.live.d.interview.q18", "interview_q", null, "any", LiveSide.Neutral, "下一场比赛，你最想改进什么？", "Next match, what do you most want to improve?"));
            list.Add(D("aio.live.d.interview.a18", "interview_a", null, "any", LiveSide.Neutral, "前期节奏还要再快一点。", "Our early tempo needs to be faster."));
            list.Add(D("aio.live.d.interview.q19", "interview_q", null, "win", LiveSide.Neutral, "赢下关键局，出线形势明朗了，有压力吗？", "A key win brightens your path; feeling pressure?"));
            list.Add(D("aio.live.d.interview.a19", "interview_a", null, "win", LiveSide.Neutral, "压力一直有，但我们更想赢。", "Pressure is always there, but we want to win more."));
            list.Add(D("aio.live.d.interview.q20", "interview_q", null, "close", LiveSide.Neutral, "差一点就输了，当时慌不慌？", "You nearly lost; were you panicking?"));
            list.Add(D("aio.live.d.interview.a20", "interview_a", null, "close", LiveSide.Neutral, "慌是慌的，但队长一直在指挥，我们稳住了。", "Nervous, yes, but our captain kept calling and we steadied."));
            list.Add(D("aio.live.d.interview.q21", "interview_q", null, "damage30", LiveSide.Neutral, "输出占比这么高，对手下次肯定针对你，怕吗？", "With damage this high, opponents will target you; worried?"));
            list.Add(D("aio.live.d.interview.a21", "interview_a", null, "damage30", LiveSide.Neutral, "针对我，队友就有空间了，我不怕。", "If they focus me, my teammates get space; I am fine with that."));
            list.Add(D("aio.live.d.interview.q22", "interview_q", null, "support", LiveSide.Neutral, "你和核心的配合越来越默契了，秘诀是？", "Your synergy with the carry keeps growing; the secret?"));
            list.Add(D("aio.live.d.interview.a22", "interview_a", null, "support", LiveSide.Neutral, "多打多练，一个眼神就知道对方想干什么。", "Practice together until one glance says everything."));
            list.Add(D("aio.live.d.interview.q23", "interview_q", null, "mvp", LiveSide.Neutral, "MVP奖杯想放在哪里？", "Where will you put the MVP trophy?"));
            list.Add(D("aio.live.d.interview.a23", "interview_a", null, "mvp", LiveSide.Neutral, "放在训练室，让大家都看看，激励一下。", "In the practice room, where it can motivate everyone."));
            list.Add(D("aio.live.d.interview.q24", "interview_q", null, "any", LiveSide.Neutral, "最后，有什么想对对手说的吗？", "Finally, anything to say to your opponents?"));
            list.Add(D("aio.live.d.interview.a24", "interview_a", null, "any", LiveSide.Neutral, "打得很好，下一场我们再较量。", "Well played; let us meet again next match."));
            list.Add(Th("aio.live.d.thread.win.a.0", "win", "aio.live.d.thread.win.a", 0, "win", LiveSide.Player, "赢了赢了，这局看得我热血沸腾！", "We won, we won; that game got my blood pumping!"));
            list.Add(Th("aio.live.d.thread.win.a.1", "win", "aio.live.d.thread.win.a", 1, "win", LiveSide.Enemy, "最后一波团战处理得太冷静了。", "The final fight was handled so calmly."));
            list.Add(Th("aio.live.d.thread.win.a.2", "win", "aio.live.d.thread.win.a", 2, "win", LiveSide.Player, "这状态保持下去，后面谁都不怕。", "Keep this form and fear nobody going forward."));
            list.Add(Th("aio.live.d.thread.win.a.3", "win", "aio.live.d.thread.win.a", 3, "win", LiveSide.Enemy, "今晚加餐庆祝，兄弟们！", "Extra food tonight to celebrate, everyone!"));
            list.Add(Th("aio.live.d.thread.win.b.0", "win", "aio.live.d.thread.win.b", 0, "win", LiveSide.Enemy, "拿下关键局，出线稳了。", "Key game secured; our path is safe now."));
            list.Add(Th("aio.live.d.thread.win.b.1", "win", "aio.live.d.thread.win.b", 1, "win", LiveSide.Player, "运营越来越像强队了，欣慰。", "The macro looks more like a top team every week."));
            list.Add(Th("aio.live.d.thread.win.b.2", "win", "aio.live.d.thread.win.b", 2, "win", LiveSide.Enemy, "别骄傲，下一场继续这么打。", "No complacency; play the same way next match."));
            list.Add(Th("aio.live.d.thread.win.b.3", "win", "aio.live.d.thread.win.b", 3, "win", LiveSide.Player, "说得对，赢一场不算什么，赢到最后才算。", "Right; one win is nothing, winning it all is everything."));
            list.Add(Th("aio.live.d.thread.lose.a.0", "lose", "aio.live.d.thread.lose.a", 0, "lose", LiveSide.Player, "唉，这局输得有点可惜。", "Sigh, that loss stings a bit."));
            list.Add(Th("aio.live.d.thread.lose.a.1", "lose", "aio.live.d.thread.lose.a", 1, "lose", LiveSide.Enemy, "中期那波决策确实太急了。", "That mid-game call really was too rushed."));
            list.Add(Th("aio.live.d.thread.lose.a.2", "lose", "aio.live.d.thread.lose.a", 2, "lose", LiveSide.Player, "复盘吧，问题找到了就能改。", "Review it; find the problem and fix it."));
            list.Add(Th("aio.live.d.thread.lose.a.3", "lose", "aio.live.d.thread.lose.a", 3, "lose", LiveSide.Enemy, "下一场赢回来，我们陪你们。", "Win the next one; we are with you."));
            list.Add(Th("aio.live.d.thread.lose.b.0", "lose", "aio.live.d.thread.lose.b", 0, "lose", LiveSide.Enemy, "输了难受，但别骂选手了。", "Losing hurts, but stop blaming the players."));
            list.Add(Th("aio.live.d.thread.lose.b.1", "lose", "aio.live.d.thread.lose.b", 1, "lose", LiveSide.Player, "他们比我们更想赢，真的。", "They wanted the win more than we did, truly."));
            list.Add(Th("aio.live.d.thread.lose.b.2", "lose", "aio.live.d.thread.lose.b", 2, "lose", LiveSide.Enemy, "状态调整好，下一场重新开始。", "Reset the form and start fresh next match."));
            list.Add(Th("aio.live.d.thread.lose.b.3", "lose", "aio.live.d.thread.lose.b", 3, "lose", LiveSide.Player, "对，粉丝就是输的时候更要站出来。", "Exactly; fans matter most when the team loses."));
            list.Add(Th("aio.live.d.thread.mvp.a.0", "mvp", "aio.live.d.thread.mvp.a", 0, "mvp", LiveSide.Player, "MVP给{name}，毫无争议。", "MVP to {name}; no argument at all."));
            list.Add(Th("aio.live.d.thread.mvp.a.1", "mvp", "aio.live.d.thread.mvp.a", 1, "mvp", LiveSide.Enemy, "那数据摆在那里，谁都抢不走。", "The stats are right there; nobody takes it away."));
            list.Add(Th("aio.live.d.thread.mvp.a.2", "mvp", "aio.live.d.thread.mvp.a", 2, "mvp", LiveSide.Player, "关键时刻站出来的人，就是MVP。", "Whoever steps up when it matters is the MVP."));
            list.Add(Th("aio.live.d.thread.mvp.a.3", "mvp", "aio.live.d.thread.mvp.a", 3, "mvp", LiveSide.Enemy, "掌声送给{name}，今晚属于他。", "Applause for {name}; tonight is theirs."));
            list.Add(Th("aio.live.d.thread.mvp.b.0", "mvp", "aio.live.d.thread.mvp.b", 0, "mvp", LiveSide.Enemy, "我觉得MVP也可以给辅助，你们觉得呢？", "I think MVP could go to the support; thoughts?"));
            list.Add(Th("aio.live.d.thread.mvp.b.1", "mvp", "aio.live.d.thread.mvp.b", 1, "mvp", LiveSide.Player, "参团率那么高，确实有资格。", "With participation that high, they qualify."));
            list.Add(Th("aio.live.d.thread.mvp.b.2", "mvp", "aio.live.d.thread.mvp.b", 2, "mvp", LiveSide.Enemy, "但核心的输出占比也太夸张了。", "But the carry damage share was absurd too."));
            list.Add(Th("aio.live.d.thread.mvp.b.3", "mvp", "aio.live.d.thread.mvp.b", 3, "mvp", LiveSide.Player, "两个都配得上，这就是强队。", "Both deserve it; that is what a strong team looks like."));
            list.Add(Th("aio.live.d.thread.damage.a.0", "damage", "aio.live.d.thread.damage.a", 0, "damage30", LiveSide.Player, "{name}这输出占比，我直接看傻了。", "{name}'s damage share left me stunned."));
            list.Add(Th("aio.live.d.thread.damage.a.1", "damage", "aio.live.d.thread.damage.a", 1, "damage30", LiveSide.Enemy, "一个人打了全队一大半，离谱。", "One player dealing most of the team damage is wild."));
            list.Add(Th("aio.live.d.thread.damage.a.2", "damage", "aio.live.d.thread.damage.a", 2, "damage30", LiveSide.Player, "对面团战根本处理不了他。", "The other side simply could not handle them in fights."));
            list.Add(Th("aio.live.d.thread.damage.a.3", "damage", "aio.live.d.thread.damage.a", 3, "damage30", LiveSide.Enemy, "这就是核心的差距，学不来。", "That is the carry gap; you cannot teach it."));
            list.Add(Th("aio.live.d.thread.damage.b.0", "damage", "aio.live.d.thread.damage.b", 0, "damage30", LiveSide.Enemy, "伤害表拉开，第一名断层领先。", "Open the damage chart; first place is in another tier."));
            list.Add(Th("aio.live.d.thread.damage.b.1", "damage", "aio.live.d.thread.damage.b", 1, "damage30", LiveSide.Player, "第二名连他一半都不到。", "Second place is not even half of theirs."));
            list.Add(Th("aio.live.d.thread.damage.b.2", "damage", "aio.live.d.thread.damage.b", 2, "damage30", LiveSide.Enemy, "资源全给他，回报也全回来了。", "All resources to them, and all of it paid back."));
            list.Add(Th("aio.live.d.thread.damage.b.3", "damage", "aio.live.d.thread.damage.b", 3, "damage30", LiveSide.Player, "教练的布置完全打出来了。", "The coach's plan was executed perfectly."));
            list.Add(Th("aio.live.d.thread.close.a.0", "close", "aio.live.d.thread.close.a", 0, "close", LiveSide.Player, "这局看得我心脏都快停了。", "That game nearly stopped my heart."));
            list.Add(Th("aio.live.d.thread.close.a.1", "close", "aio.live.d.thread.close.a", 1, "close", LiveSide.Enemy, "最后一波谁赢谁拿下，太刺激。", "Last fight winner takes all; so intense."));
            list.Add(Th("aio.live.d.thread.close.a.2", "close", "aio.live.d.thread.close.a", 2, "close", LiveSide.Player, "输的一方也不丢人，打得真好。", "The losing side played great too; no shame."));
            list.Add(Th("aio.live.d.thread.close.a.3", "close", "aio.live.d.thread.close.a", 3, "close", LiveSide.Enemy, "这种局多来点，观众爱看。", "More games like this, please; fans love them."));
            list.Add(Th("aio.live.d.thread.close.b.0", "close", "aio.live.d.thread.close.b", 0, "close", LiveSide.Enemy, "经济咬了一整场，太焦灼了。", "Gold stayed level all game; so tense."));
            list.Add(Th("aio.live.d.thread.close.b.1", "close", "aio.live.d.thread.close.b", 1, "close", LiveSide.Player, "一个技能的距离，胜负就分了。", "One spell of distance decided everything."));
            list.Add(Th("aio.live.d.thread.close.b.2", "close", "aio.live.d.thread.close.b", 2, "close", LiveSide.Enemy, "这就是电子竞技的魅力啊。", "This is the charm of esports."));
            list.Add(Th("aio.live.d.thread.close.b.3", "close", "aio.live.d.thread.close.b", 3, "close", LiveSide.Player, "回放我至少要看三遍。", "I will watch the replay at least three times."));
            list.Add(Th("aio.live.d.thread.stomp.a.0", "stomp", "aio.live.d.thread.stomp.a", 0, "stomp", LiveSide.Player, "这局完全是碾压，没悬念。", "A complete stomp; no suspense at all."));
            list.Add(Th("aio.live.d.thread.stomp.a.1", "stomp", "aio.live.d.thread.stomp.a", 1, "stomp", LiveSide.Enemy, "从对线期开始就一边倒了。", "One-sided from the laning phase onward."));
            list.Add(Th("aio.live.d.thread.stomp.a.2", "stomp", "aio.live.d.thread.stomp.a", 2, "stomp", LiveSide.Player, "差距有点大，对面得好好调整。", "The gap is large; the other side must adjust."));
            list.Add(Th("aio.live.d.thread.stomp.a.3", "stomp", "aio.live.d.thread.stomp.a", 3, "stomp", LiveSide.Enemy, "赢得轻松，也别掉以轻心。", "An easy win, but stay sharp."));
            list.Add(Th("aio.live.d.thread.stomp.b.0", "stomp", "aio.live.d.thread.stomp.b", 0, "stomp", LiveSide.Enemy, "{score}的比分，太夸张了。", "A {score} scoreline is just absurd."));
            list.Add(Th("aio.live.d.thread.stomp.b.1", "stomp", "aio.live.d.thread.stomp.b", 1, "stomp", LiveSide.Player, "对面全场没拿到几个头。", "The other side barely got any kills."));
            list.Add(Th("aio.live.d.thread.stomp.b.2", "stomp", "aio.live.d.thread.stomp.b", 2, "stomp", LiveSide.Enemy, "这状态，下一场对手要头疼。", "In this form, the next opponent should worry."));
            list.Add(Th("aio.live.d.thread.stomp.b.3", "stomp", "aio.live.d.thread.stomp.b", 3, "stomp", LiveSide.Player, "保持住，冠军在招手。", "Keep it up; the trophy is waving."));
            list.Add(Th("aio.live.d.thread.deathless.a.0", "deathless", "aio.live.d.thread.deathless.a", 0, "deathless", LiveSide.Player, "{name}全场零死亡，这走位绝了。", "{name} deathless all game; that movement is unreal."));
            list.Add(Th("aio.live.d.thread.deathless.a.1", "deathless", "aio.live.d.thread.deathless.a", 1, "deathless", LiveSide.Enemy, "该上的时候也一次没退过。", "And never backed down when it mattered."));
            list.Add(Th("aio.live.d.thread.deathless.a.2", "deathless", "aio.live.d.thread.deathless.a", 2, "deathless", LiveSide.Player, "站位教科书，建议所有人学。", "Textbook positioning; everyone should study it."));
            list.Add(Th("aio.live.d.thread.deathless.a.3", "deathless", "aio.live.d.thread.deathless.a", 3, "deathless", LiveSide.Enemy, "不死金身，今晚封神。", "Immortal game; ascension tonight."));
            list.Add(Th("aio.live.d.thread.deathless.b.0", "deathless", "aio.live.d.thread.deathless.b", 0, "deathless", LiveSide.Enemy, "零死亡还打满输出，怎么做到的？", "Deathless with full damage; how is that possible?"));
            list.Add(Th("aio.live.d.thread.deathless.b.1", "deathless", "aio.live.d.thread.deathless.b", 1, "deathless", LiveSide.Player, "队友保护得好，他自己也谨慎。", "Great peel from the team, and careful play too."));
            list.Add(Th("aio.live.d.thread.deathless.b.2", "deathless", "aio.live.d.thread.deathless.b", 2, "deathless", LiveSide.Enemy, "这种稳定性才是强队的核心。", "That stability is the core of a strong team."));
            list.Add(Th("aio.live.d.thread.deathless.b.3", "deathless", "aio.live.d.thread.deathless.b", 3, "deathless", LiveSide.Player, "数据干净得像P过的一样。", "Stats so clean they look edited."));
            list.Add(Th("aio.live.d.thread.support.a.0", "support", "aio.live.d.thread.support.a", 0, "support", LiveSide.Player, "别只看人头，辅助这局功劳最大。", "Look past kills; the support did the most today."));
            list.Add(Th("aio.live.d.thread.support.a.1", "support", "aio.live.d.thread.support.a", 1, "support", LiveSide.Enemy, "视野分全场最高，默默做脏活。", "Highest vision score; quietly doing dirty work."));
            list.Add(Th("aio.live.d.thread.support.a.2", "support", "aio.live.d.thread.support.a", 2, "support", LiveSide.Player, "参团率{kp}，走到哪节奏到哪。", "{kp} participation; tempo follows wherever they go."));
            list.Add(Th("aio.live.d.thread.support.a.3", "support", "aio.live.d.thread.support.a", 3, "support", LiveSide.Enemy, "给辅助点掌声，值得的。", "Applaud the support; they earned it."));
            list.Add(Th("aio.live.d.thread.support.b.0", "support", "aio.live.d.thread.support.b", 0, "support", LiveSide.Enemy, "{name}的保护太到位了。", "{name}'s peel was absolutely on point."));
            list.Add(Th("aio.live.d.thread.support.b.1", "support", "aio.live.d.thread.support.b", 1, "support", LiveSide.Player, "核心能安心输出，全靠他。", "The carry fired freely because of them."));
            list.Add(Th("aio.live.d.thread.support.b.2", "support", "aio.live.d.thread.support.b", 2, "support", LiveSide.Enemy, "辅助玩得好，队伍上限就高。", "A great support raises the whole team's ceiling."));
            list.Add(Th("aio.live.d.thread.support.b.3", "support", "aio.live.d.thread.support.b", 3, "support", LiveSide.Player, "这局的隐藏MVP就是他。", "The hidden MVP of this game, right there."));
            list.Add(Th("aio.live.d.thread.draft.a.0", "draft", "aio.live.d.thread.draft.a", 0, "any", LiveSide.Player, "这局BP我觉得我们赢了一半。", "I think we won half this game in the draft."));
            list.Add(Th("aio.live.d.thread.draft.a.1", "draft", "aio.live.d.thread.draft.a", 1, "any", LiveSide.Enemy, "选角完全针对了对面的核心。", "The picks targeted their carry perfectly."));
            list.Add(Th("aio.live.d.thread.draft.a.2", "draft", "aio.live.d.thread.draft.a", 2, "any", LiveSide.Player, "教练的准备太充分了。", "The coach prepared so thoroughly."));
            list.Add(Th("aio.live.d.thread.draft.a.3", "draft", "aio.live.d.thread.draft.a", 3, "any", LiveSide.Enemy, "执行也跟上了，这才是最难的。", "And execution followed; that is the hard part."));
            list.Add(Th("aio.live.d.thread.draft.b.0", "draft", "aio.live.d.thread.draft.b", 0, "any", LiveSide.Enemy, "对面的阵容后期很强，可惜没拖住。", "Their comp scaled hard; shame they could not stall."));
            list.Add(Th("aio.live.d.thread.draft.b.1", "draft", "aio.live.d.thread.draft.b", 1, "any", LiveSide.Player, "我们前期节奏太快了。", "Our early tempo was simply too fast."));
            list.Add(Th("aio.live.d.thread.draft.b.2", "draft", "aio.live.d.thread.draft.b", 2, "any", LiveSide.Enemy, "BP的博弈，这局我们占上风。", "In the draft chess match, we came out ahead."));
            list.Add(Th("aio.live.d.thread.draft.b.3", "draft", "aio.live.d.thread.draft.b", 3, "any", LiveSide.Player, "下一场对面肯定要调整选角。", "They will surely adjust their picks next game."));
            list.Add(Th("aio.live.d.thread.next.a.0", "next", "aio.live.d.thread.next.a", 0, "any", LiveSide.Player, "下一场打谁？已经开始期待了。", "Who is next? I am already looking forward to it."));
            list.Add(Th("aio.live.d.thread.next.a.1", "next", "aio.live.d.thread.next.a", 1, "any", LiveSide.Enemy, "保持这个状态，谁来都不怕。", "Keep this form and fear nobody."));
            list.Add(Th("aio.live.d.thread.next.a.2", "next", "aio.live.d.thread.next.a", 2, "any", LiveSide.Player, "先好好休息，别把状态打没了。", "Rest well first; do not burn out the form."));
            list.Add(Th("aio.live.d.thread.next.a.3", "next", "aio.live.d.thread.next.a", 3, "any", LiveSide.Enemy, "粉丝们下一场继续集合！", "Fans, same place next match!"));
            list.Add(Th("aio.live.d.thread.next.b.0", "next", "aio.live.d.thread.next.b", 0, "any", LiveSide.Enemy, "下一场的对手不好打，要小心。", "The next opponent is tough; be careful."));
            list.Add(Th("aio.live.d.thread.next.b.1", "next", "aio.live.d.thread.next.b", 1, "any", LiveSide.Player, "他们的核心状态正热。", "Their carry is in red-hot form."));
            list.Add(Th("aio.live.d.thread.next.b.2", "next", "aio.live.d.thread.next.b", 2, "any", LiveSide.Enemy, "我们也不差，正面碰一碰。", "We are not bad either; let us clash head-on."));
            list.Add(Th("aio.live.d.thread.next.b.3", "next", "aio.live.d.thread.next.b", 3, "any", LiveSide.Player, "强强对话，这才好看。", "A clash of strong teams; that is the good stuff."));
            list.Add(Th("aio.live.d.thread.bloody.a.0", "bloody", "aio.live.d.thread.bloody.a", 0, "bloody", LiveSide.Player, "这局从头打到尾，太过瘾了。", "Fighting from start to finish; so satisfying."));
            list.Add(Th("aio.live.d.thread.bloody.a.1", "bloody", "aio.live.d.thread.bloody.a", 1, "bloody", LiveSide.Enemy, "人头数高得离谱，团战没停过。", "Kill count absurdly high; fights never stopped."));
            list.Add(Th("aio.live.d.thread.bloody.a.2", "bloody", "aio.live.d.thread.bloody.a", 2, "bloody", LiveSide.Player, "见面就打，火药味拉满。", "Fighting on sight; gunpowder everywhere."));
            list.Add(Th("aio.live.d.thread.bloody.a.3", "bloody", "aio.live.d.thread.bloody.a", 3, "bloody", LiveSide.Enemy, "这种局的回放值得收藏。", "This replay is worth keeping forever."));
            list.Add(Th("aio.live.d.thread.bloody.b.0", "bloody", "aio.live.d.thread.bloody.b", 0, "bloody", LiveSide.Enemy, "{score}的比分，观众看爽了。", "A {score} scoreline; the crowd got their money's worth."));
            list.Add(Th("aio.live.d.thread.bloody.b.1", "bloody", "aio.live.d.thread.bloody.b", 1, "bloody", LiveSide.Player, "双方都打得很主动，不怂。", "Both sides played proactive and fearless."));
            list.Add(Th("aio.live.d.thread.bloody.b.2", "bloody", "aio.live.d.thread.bloody.b", 2, "bloody", LiveSide.Enemy, "这才是我们想看的比赛。", "This is the match we wanted to see."));
            list.Add(Th("aio.live.d.thread.bloody.b.3", "bloody", "aio.live.d.thread.bloody.b", 3, "bloody", LiveSide.Player, "下一场继续这么打，别运营了。", "Play like this next game too; skip the macro."));
            list.Add(Th("aio.live.d.thread.quiet.a.0", "quiet", "aio.live.d.thread.quiet.a", 0, "quiet", LiveSide.Player, "这局节奏好慢，我都困了。", "Such a slow game; I nearly fell asleep."));
            list.Add(Th("aio.live.d.thread.quiet.a.1", "quiet", "aio.live.d.thread.quiet.a", 1, "quiet", LiveSide.Enemy, "运营局拼的是耐心，懂的都懂。", "Macro games test patience; those who know, know."));
            list.Add(Th("aio.live.d.thread.quiet.a.2", "quiet", "aio.live.d.thread.quiet.a", 2, "quiet", LiveSide.Player, "兵线拉扯全是学问，细看很有意思。", "Wave play is a science; watch closely and it fascinates."));
            list.Add(Th("aio.live.d.thread.quiet.a.3", "quiet", "aio.live.d.thread.quiet.a", 3, "quiet", LiveSide.Enemy, "第一个大失误就决定了走向。", "The first big mistake decided the direction."));
            list.Add(Th("aio.live.d.thread.quiet.b.0", "quiet", "aio.live.d.thread.quiet.b", 0, "quiet", LiveSide.Enemy, "双方都太谨慎了，不敢先手。", "Both sides too careful to engage first."));
            list.Add(Th("aio.live.d.thread.quiet.b.1", "quiet", "aio.live.d.thread.quiet.b", 1, "quiet", LiveSide.Player, "资源团之前全是试探。", "All probing before the resource fights."));
            list.Add(Th("aio.live.d.thread.quiet.b.2", "quiet", "aio.live.d.thread.quiet.b", 2, "quiet", LiveSide.Enemy, "这种局教练最喜欢，选手最累。", "Coaches love these games; players suffer."));
            list.Add(Th("aio.live.d.thread.quiet.b.3", "quiet", "aio.live.d.thread.quiet.b", 3, "quiet", LiveSide.Player, "赢下来靠的就是纪律性。", "Discipline is what won it in the end."));
            list.Add(D("aio.live.d.reaction.01", "reaction", null, "win", LiveSide.Player, "赢了！今晚睡个好觉。", "We won! Sleeping well tonight."));
            list.Add(D("aio.live.d.reaction.02", "reaction", null, "win", LiveSide.Player, "这局赢得漂亮，值得庆祝。", "A beautiful win; worth celebrating."));
            list.Add(D("aio.live.d.reaction.03", "reaction", null, "win", LiveSide.Player, "保持状态，下一场继续。", "Keep the form; same again next match."));
            list.Add(D("aio.live.d.reaction.04", "reaction", null, "win", LiveSide.Player, "粉丝们，今晚我们是冠军的心情。", "Fans, tonight we feel like champions."));
            list.Add(D("aio.live.d.reaction.05", "reaction", null, "lose", LiveSide.Enemy, "输了难受，但还是支持你们。", "Losing hurts, but I still support you."));
            list.Add(D("aio.live.d.reaction.06", "reaction", null, "lose", LiveSide.Enemy, "复盘调整，下一场赢回来。", "Review, adjust, and win the next one."));
            list.Add(D("aio.live.d.reaction.07", "reaction", null, "lose", LiveSide.Enemy, "别灰心，赛季还长。", "Do not lose heart; the season is long."));
            list.Add(D("aio.live.d.reaction.08", "reaction", null, "lose", LiveSide.Enemy, "输一场不算什么，站起来。", "One loss is nothing; stand back up."));
            list.Add(D("aio.live.d.reaction.09", "reaction", null, "close", LiveSide.Neutral, "这局太刺激了，心脏受不了。", "That game was too intense for my heart."));
            list.Add(D("aio.live.d.reaction.10", "reaction", null, "close", LiveSide.Neutral, "最后一波分胜负，太经典了。", "Decided in the last fight; an instant classic."));
            list.Add(D("aio.live.d.reaction.11", "reaction", null, "close", LiveSide.Neutral, "势均力敌，这才是好比赛。", "Evenly matched; that is a great game."));
            list.Add(D("aio.live.d.reaction.12", "reaction", null, "stomp", LiveSide.Neutral, "碾压局，看得真爽。", "A stomp; so satisfying to watch."));
            list.Add(D("aio.live.d.reaction.13", "reaction", null, "stomp", LiveSide.Neutral, "差距明显，赢得毫无悬念。", "Clear gap; the win was never in doubt."));
            list.Add(D("aio.live.d.reaction.14", "reaction", null, "stomp", LiveSide.Neutral, "这状态谁都挡不住。", "Nobody can stop this form."));
            list.Add(D("aio.live.d.reaction.15", "reaction", null, "damage30", LiveSide.Neutral, "{name}的输出占比太夸张了。", "{name}'s damage share was absurd."));
            list.Add(D("aio.live.d.reaction.16", "reaction", null, "damage30", LiveSide.Neutral, "核心站出来了，这局稳了。", "The carry stepped up; the game was safe."));
            list.Add(D("aio.live.d.reaction.17", "reaction", null, "damage40", LiveSide.Neutral, "一个人打近一半伤害，离谱。", "Nearly half the damage from one player; unreal."));
            list.Add(D("aio.live.d.reaction.18", "reaction", null, "damage40", LiveSide.Neutral, "对面根本处理不了{name}。", "They simply could not handle {name}."));
            list.Add(D("aio.live.d.reaction.19", "reaction", null, "deathless", LiveSide.Neutral, "零死亡，这走位我学不来。", "Deathless; I could never move like that."));
            list.Add(D("aio.live.d.reaction.20", "reaction", null, "deathless", LiveSide.Neutral, "不死金身，太稳了。", "Immortal and rock steady."));
            list.Add(D("aio.live.d.reaction.21", "reaction", null, "support", LiveSide.Neutral, "辅助这局是隐藏MVP。", "The support was the hidden MVP."));
            list.Add(D("aio.live.d.reaction.22", "reaction", null, "support", LiveSide.Neutral, "给辅助点掌声，值得的。", "Applause for the support; well earned."));
            list.Add(D("aio.live.d.reaction.23", "reaction", null, "bloody", LiveSide.Neutral, "从头打到尾，过瘾！", "Fighting all game; thrilling!"));
            list.Add(D("aio.live.d.reaction.24", "reaction", null, "bloody", LiveSide.Neutral, "人头大战，观众看爽了。", "A kill fest; the crowd loved it."));
            list.Add(D("aio.live.d.reaction.25", "reaction", null, "quiet", LiveSide.Neutral, "运营局，拼耐心拼赢了。", "A macro game won on patience."));
            list.Add(D("aio.live.d.reaction.26", "reaction", null, "quiet", LiveSide.Neutral, "节奏慢，但每一步都关键。", "Slow tempo, but every step mattered."));
            list.Add(D("aio.live.d.reaction.27", "reaction", null, "bounty", LiveSide.Neutral, "赏金那一波改变了一切。", "That bounty play changed everything."));
            list.Add(D("aio.live.d.reaction.28", "reaction", null, "bounty", LiveSide.Neutral, "终结大人头，局势就翻了。", "The big shutdown flipped the game."));
            list.Add(D("aio.live.d.reaction.29", "reaction", null, "mvp_carry", LiveSide.Neutral, "MVP实至名归，核心本核。", "MVP fully deserved; the true carry."));
            list.Add(D("aio.live.d.reaction.30", "reaction", null, "mvp_deathless", LiveSide.Neutral, "零死亡MVP，完美发挥。", "Deathless MVP; a perfect performance."));
            list.Add(D("aio.live.d.reaction.31", "reaction", null, "mvp_playmaker", LiveSide.Neutral, "节奏发动机，MVP给他没毛病。", "The tempo engine; MVP to them, no doubt."));
            list.Add(D("aio.live.d.reaction.32", "reaction", null, "any", LiveSide.Neutral, "好比赛，双方都打得不错。", "Great game; both sides played well."));
            list.Add(D("aio.live.d.reaction.33", "reaction", null, "any", LiveSide.Neutral, "这局值得回看一遍。", "This game deserves a rewatch."));
            list.Add(D("aio.live.d.reaction.34", "reaction", null, "any", LiveSide.Neutral, "电子竞技的魅力就在这里。", "This is the charm of esports."));
            list.Add(D("aio.live.d.reaction.35", "reaction", null, "any", LiveSide.Neutral, "不管输赢，打出风采就好。", "Win or lose, playing with style matters."));
            list.Add(D("aio.live.d.reaction.36", "reaction", null, "win", LiveSide.Player, "拿下关键局，出线稳了。", "Key game taken; our path is safe."));
            list.Add(D("aio.live.d.reaction.37", "reaction", null, "lose", LiveSide.Enemy, "虽败犹荣，下一场见。", "Falling with honor; see you next match."));
            list.Add(D("aio.live.d.reaction.38", "reaction", null, "close", LiveSide.Neutral, "差一点就翻了，太可惜。", "So close to the comeback; such a pity."));
            list.Add(D("aio.live.d.reaction.39", "reaction", null, "any", LiveSide.Neutral, "教练和选手都辛苦了。", "Thanks to coach and players for the hard work."));
            list.Add(D("aio.live.d.reaction.40", "reaction", null, "any", LiveSide.Neutral, "下一场继续集合，粉丝们！", "Same place next match, fans!"));
            return list;
        }

        // ---- compact construction helpers ----

        private static LineTemplate T(string id, string family, string zh, string en)
        {
            return new LineTemplate { Id = id, Family = family, Zh = zh, En = en };
        }

        private static void C(ContentBank bank, string key, string id, string family, string zh, string en)
        {
            List<LineTemplate> list;
            if (!bank.Categories.TryGetValue(key, out list))
                bank.Categories[key] = list = new List<LineTemplate>();
            list.Add(T(id, family, zh, en));
        }

        private static void H(ContentBank bank, string key, string id, string family, string zh, string en)
        {
            List<LineTemplate> list;
            if (!bank.Headlines.TryGetValue(key, out list))
                bank.Headlines[key] = list = new List<LineTemplate>();
            list.Add(T(id, family, zh, en));
        }

        private static void R(ContentBank bank, string mood, string pool, string id, string family, string zh, string en)
        {
            Dictionary<string, List<LineTemplate>> byPool;
            if (!bank.Reactions.TryGetValue(mood, out byPool))
                bank.Reactions[mood] = byPool = new Dictionary<string, List<LineTemplate>>();
            List<LineTemplate> list;
            if (!byPool.TryGetValue(pool, out list))
                byPool[pool] = list = new List<LineTemplate>();
            list.Add(T(id, family, zh, en));
        }

        private static DialogueRecord D(string id, string kind, string personaId,
            string condition, LiveSide side, string zh, string en)
        {
            return new DialogueRecord
            {
                Id = id, Kind = kind, PersonaId = personaId,
                Condition = condition, Side = side, Zh = zh, En = en,
            };
        }

        private static DialogueRecord Th(string id, string topic, string threadId,
            int slot, string condition, LiveSide side, string zh, string en)
        {
            return new DialogueRecord
            {
                Id = id, Kind = "thread", Topic = topic, ThreadId = threadId,
                Slot = slot, Condition = condition, Side = side, Zh = zh, En = en,
            };
        }
    }
}
