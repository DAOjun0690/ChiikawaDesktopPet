// src/ChiikawaDesktopPet.Wpf/App.xaml.cs
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using ChiikawaDesktopPet.Wpf.Stats;
using Application = System.Windows.Application;
using MenuItem = System.Windows.Forms.ToolStripMenuItem;

namespace ChiikawaDesktopPet.Wpf;

public partial class App : Application
{
    private static readonly FrozenDictionary<string, string> AnimationDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["walkleft"] = "向左走",
        ["walkright"] = "向右走",
        ["jumpleft"] = "向左跳",
        ["jumpright"] = "向右跳",
        ["bounce"] = "原地彈跳",
        ["dance"] = "狂歡跳舞",
        ["eat"] = "吃拉麵",
        ["cheer"] = "拍手歡呼",
        ["drama"] = "崩潰搥地",
        ["sleep"] = "躺平睡覺",
        ["appeal"] = "展現魅力",
        ["stomp"] = "跺腳生氣",
        ["tapdance"] = "踢踏舞",
        ["danceswirl"] = "旋轉舞",
        ["mock"] = "嘲諷搖擺",
        ["bushi"] = "不是不是喔",
        ["heart"] = "發送愛心",
        ["kiss"] = "飛吻放閃",
        ["run"] = "快步狂奔",
        ["cry"] = "痛哭流涕",
        ["party"] = "派對狂歡",
        ["chainsaw"] = "鏈鋸狂飆",
        ["spin"] = "旋轉狂舞",
        ["bark"] = "汪汪叫",
        ["roar"] = "張大嘴怒吼",
        ["thunder"] = "小雞觸電",
        ["squeeze"] = "胖到溢出來",
        ["worship"] = "膜拜香蕉",
        ["keyboard"] = "狂敲鍵盤",
        ["chair"] = "辦公椅狂飆",
        ["smash"] = "鐵鎚砸手機",
        ["error"] = "筆電報錯",
        ["toilet"] = "馬桶滑手機",
        ["swing"] = "藤蔓擺盪",
        ["flat"] = "趴平融化",
        ["scream"] = "驚嚇尖叫",
        ["fine"] = "火海喝茶",
        ["melt"] = "融化成史萊姆",
        ["rich"] = "撒錢暴富",
        ["muscle"] = "秀二頭肌",
        ["laugh"] = "仰天狂笑",
        ["pompom"] = "彩球應援",
        ["sparkle"] = "水汪汪大眼",
        ["yay"] = "好耶舉手",
        ["wave"] = "揮手掰掰",
        ["hug"] = "雙貓互蹭",
        ["sit"] = "乖乖坐好",
        ["dash"] = "急速橫移",
        ["dashleft"] = "向左滑行",
        ["butt"] = "開心扭屁股",
        ["isolated"] = "角落畫圈自閉",
        ["shy"] = "害羞雙手摀臉",
        ["hulahoop"] = "瘋狂搖呼拉圈",
        ["towel"] = "雙手搓毛巾",
        ["legcircle"] = "躺平雙腿畫圈",
        ["sillydance"] = "魔性魔幻舞步",
        ["lookup"] = "抬頭看上面",
        ["music"] = "戴耳機聽音樂",
        ["iine"] = "雙手比讚",
        ["kusao"] = "魔性大笑(草)",
        ["bro"] = "BRO兄弟深情",
        ["smoke"] = "抽菸一服中",
        ["explosion"] = "身後大爆炸",
        ["money"] = "咬鈔票搖擺",
        ["beer"] = "來喝一杯",
        ["night"] = "晚安星空",
        ["saikou"] = "太棒了最高",
        ["shirankedo"] = "雖然我也不清楚啦",
        ["study"] = "認真讀書考照",
        ["ramen"] = "郎拉麵打工",
        ["drink"] = "乾杯暢飲",
        ["stamp"] = "朕已閱(玉璽)",
        ["angry"] = "龍顏大怒",
        ["panic"] = "來人護駕",
        ["dismiss"] = "眾卿退朝",
        ["lazy"] = "朕乏了",
        ["suspicious"] = "總有小人害朕",
        ["reward"] = "這個賞你",
        ["read"] = "批閱奏摺",
        ["inspect"] = "驚喜烤地瓜",
        ["fly"] = "超人飛撲(我來啦)",
        ["watermelon"] = "大口吃西瓜",
        ["chicken"] = "大口啃雞腿",
        ["tease"] = "做鬼臉吐舌(略略略)",
        ["snort"] = "傲嬌轉身(哼)",
        ["drool"] = "雙眼放光流口水",
        ["liondance"] = "新春舞獅(恭喜發財)",
        ["salute"] = "拱手拜年(笑口常開)",
        ["pet"] = "摸摸小恐龍",
        ["bye"] = "轉身掰掰(BYE BYE)",
        ["nod"] = "歪頭認可(嗯)",
        ["bag"] = "福袋探頭祈福",
        ["cny"] = "大花棉襖眨眼",
        ["hop"] = "單腳跳躍(步步高昇)",
        ["gasp"] = "摀嘴偷笑",
        ["hi"] = "招手打招呼(HI)",
        ["swat"] = "報紙打狗勾",
        ["beat_combo"] = "打狗連環大戲",
        ["tantrum"] = "暴躁踢腿抗議",
        ["fume"] = "頭頂冒煙生悶氣",
        ["skid"] = "急煞剎車",
        ["resist"] = "全身抗拒拔河",
        ["knife"] = "叼菜刀去去就回",
        ["praise"] = "快點誇獎我",
        ["galaxy"] = "宇宙思考放空",
        ["work"] = "瘋狂敲鍵盤",
        ["peek"] = "桌邊探頭",
        ["roll"] = "瘋狂打滾",
        ["beg"] = "我要摸摸"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, FrozenDictionary<string, string>> CharacterSpecificAnimationDisplayNames =
        new Dictionary<string, FrozenDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["chesthair_dog"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["swat"] = "報紙打狗勾 (啪啪啪)",
                ["beat_combo"] = "打狗連環大戲 (挨打➔暴怒➔冒煙➔哭哭)",
                ["tantrum"] = "暴躁踢腿抗議 (啊！啊！)",
                ["fume"] = "頭頂冒煙 (生悶氣)",
                ["cry"] = "委屈掉眼淚 (哭哭發抖)",
                ["skid"] = "急煞剎車 (地面噴煙)",
                ["resist"] = "全身抗拒 (拉牽繩拔河)",
                ["knife"] = "叼菜刀 (我去去就回)",
                ["praise"] = "快點誇獎我 (金星閃爍)",
                ["galaxy"] = "宇宙思考 (眼神放空)",
                ["work"] = "瘋狂敲鍵盤 (加班打字)",
                ["melt"] = "營業疲勞 (融化趴平)",
                ["sleep"] = "安穩蓋被被 (呼呼大睡)",
                ["peek"] = "桌邊探頭 (暗中盯著你)",
                ["fly"] = "披風超狗 (凌空滑翔)",
                ["eat"] = "趴在碗前 (大吃特吃)",
                ["roll"] = "瘋狂打滾 (Zoomies)",
                ["beg"] = "我要摸摸 (揮手撒嬌)",
                ["bounce"] = "開心彈跳 (原地雀躍)",
                ["walkleft"] = "向左走",
                ["walkright"] = "向右走"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["ditto"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["pikachu"] = "變身皮卡丘 (真假對望)",
                ["pokeball"] = "伸手抓精靈球 (飛撲捕捉)",
                ["heart"] = "抱著大愛心 (心動撒嬌)",
                ["melt"] = "融化成史萊姆 (攤成一灘)",
                ["sleep"] = "抱枕頭安穩睡覺 (呼呼大睡)",
                ["cry"] = "瀑布大噴淚 (哇哇大哭)",
                ["shiver"] = "瑟瑟發抖 (果凍冷顫)",
                ["stretch"] = "萬歲大伸展 (手臂伸高高)",
                ["sparkle"] = "崇拜星星眼 (金星閃爍)",
                ["wave"] = "雙手熱情打招呼 (揮手嗨嗨)",
                ["dance"] = "快樂扭扭舞 (搖擺律動)",
                ["sing"] = "引吭高歌 (張大圓嘴大喊)",
                ["giggle"] = "掩嘴偷笑 (羞怯扭動)",
                ["clone"] = "影分身百變怪 (身後分裂)",
                ["peek"] = "歪頭暗中觀察 (探頭看)",
                ["squish"] = "像麻糬壓扁拉長 (軟Q變形)",
                ["sigh"] = "吹泡泡放鬆 (呆呆嘆氣)",
                ["sweat"] = "滿頭大汗三條線 (尷尬冒汗)",
                ["mood"] = "晴雨雙重心情 (晴天雨天切換)",
                ["grumpy"] = "憋氣忍耐生悶氣 (氣噗噗發抖)",
                ["bye"] = "單手揮手掰掰 (優雅揮別)",
                ["surprise"] = "嚇一大跳 (圓嘴O型震驚)",
                ["bounce"] = "原地疑惑彈跳 (問號跳跳)",
                ["waddle"] = "左右搖曳晃動 (果凍擺動)",
                ["walkleft"] = "向左走 (果凍漫步)",
                ["walkright"] = "向右走 (果凍漫步)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["psyduck"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["stare"] = "湊近呆呆凝視 (雙眼放空)",
                ["thumbsup"] = "眨眼比讚 (閃亮登場)",
                ["nod"] = "閉眼乖巧點頭 (了解了解)",
                ["smirk"] = "眼神發亮偷瞄 (自信眨眼)",
                ["wave"] = "搖擺揮手打招呼 (嗨嗨搖晃)",
                ["bow"] = "鞠躬道歉 (低頭致意)",
                ["party"] = "拉炮慶祝歡呼 (派對撒花)",
                ["laugh"] = "仰天大笑 (開心拍腿)",
                ["soulout"] = "靈魂出竅 (微笑內心崩潰)",
                ["frizzy"] = "炸毛觸電 (呆毛炸開)",
                ["gloom"] = "陰鬱縮角落 (畫圈圈發抖)",
                ["sweat"] = "緊張冒冷汗 (手足無措)",
                ["peek"] = "圓窗探頭偷看 (大眼逼近)",
                ["cry"] = "趴地哭成淚海 (崩潰大哭)",
                ["sing"] = "哼歌開心跳舞 (音符飄揚)",
                ["headache"] = "抱頭頭痛煩惱 (腦筋轉不停)",
                ["shy"] = "搓手手害羞 (緊張不安)",
                ["shiver"] = "雙手摀嘴發抖 (驚嚇僵住)",
                ["tumble"] = "往後翻滾跌倒 (四腳朝天)",
                ["swim"] = "泡水沉浮冒泡 (只露呆毛)",
                ["heart"] = "高舉大愛心 (滿滿愛意)",
                ["cheer"] = "張嘴揮手歡呼 (大喊萬歲)",
                ["psychic"] = "念力覺醒爆發 (藍光爆氣)",
                ["slowpoke"] = "與呆呆獸對望 (雙呆發愣)",
                ["walkleft"] = "向左走 (呆萌搖擺)",
                ["walkright"] = "向右走 (呆萌搖擺)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["cinnamoroll"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["yay"] = "耶～愛心歡呼 (開心飛撲)",
                ["yahoo"] = "呀呼♪晴空飛翔 (雲朵漫遊)",
                ["thanks"] = "謝謝♡微笑致謝 (比心搖擺)",
                ["sorry"] = "對不起啦…低頭道歉 (垂耳委屈)",
                ["pretty"] = "好看嗎？蝴蝶結裝扮 (俏皮歪頭)",
                ["ok"] = "耳朵圈圈 OK (沒問題喔)",
                ["window"] = "開窗打招呼 (請多多指教)",
                ["coffee"] = "辛苦了♡咖啡廳端茶 (肉桂捲招待)",
                ["sure"] = "好啊！開心點頭 (雙手合十)",
                ["mocha"] = "不要這樣嘛～摩卡害羞 (跺腳扭動)",
                ["congrats"] = "恭喜你！禮物盒驚喜 (拉花慶祝)",
                ["wiggle"] = "好友貼貼扭動 (與戚風撒嬌)",
                ["boom"] = "拍耳登場咚！(大耳震撼)",
                ["nap"] = "呼嚕…趴墊打盹 (翻身賴床)",
                ["wake"] = "蛤！睡夢驚醒 (彈跳起床)",
                ["dream"] = "以上都是我夢到的 (賴床裝傻)",
                ["march"] = "噠噠噠！好友列隊跑 (歡樂遊行)",
                ["heartbreak"] = "心碎成片 (石化崩塌)",
                ["onmyway"] = "馬上到喔！光速飛奔 (音速飛行)",
                ["bike"] = "久等啦！加速騎腳踏車 (衝刺登場)",
                ["skate"] = "雲朵滑板特技 (帥氣騰空)",
                ["faint"] = "虛脫昏倒… (無力滾走)",
                ["stack"] = "好友疊羅漢 (全家福疊疊樂)",
                ["prince"] = "小王子揮手 (皇冠閃亮亮)",
                ["walkleft"] = "向左飛 (拍耳飄浮)",
                ["walkright"] = "向右飛 (拍耳飄浮)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["brachio"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["bouquet"] = "手捧黃花束 (溫柔送花微笑)",
                ["heartpull"] = "胸口掏出愛心 (真心獻給你)",
                ["texting"] = "滑手機傳愛心 (瘋狂發送愛意)",
                ["balloon"] = "愛心氣球漂浮 (趴著被帶飛)",
                ["punch"] = "一拳打穿大愛心 (直球暴擊)",
                ["bubble"] = "吹出愛心氣球 (嘟嘴慢慢吹大)",
                ["letter"] = "打開愛心卡片 (驚喜拆情書)",
                ["loveframe"] = "愛心相框對望 (甜蜜貼貼)",
                ["hugheart"] = "雙手緊抱大愛心 (滿滿愛意)",
                ["lovehug"] = "張開雙手討抱抱 (周圍冒愛心)",
                ["duo_run"] = "雙恐龍歡樂跳躍 (並肩向前跑)",
                ["diplo_nod"] = "迪布羅微微點頭 (溫柔注視)",
                ["sorry"] = "舉牌道歉 sorry (誠懇舉起牌子)",
                ["basket"] = "裝滿一籃愛心 (迪布羅獻心)",
                ["sitheart"] = "坐地接住愛心 (悄悄收進懷裡)",
                ["cheers"] = "舉杯暢飲乾杯 (一起喝一杯)",
                ["longhug"] = "伸長雙手大擁抱 (超長手臂環抱)",
                ["diplo_calm"] = "迪布羅抱胸淡定 (閉眼沉思)",
                ["hairflip"] = "飄逸秀髮回眸 (微風輕拂甩髮)",
                ["goodnight"] = "蓋棉被互道晚安 (Good Night)",
                ["grassdance"] = "草地牽手轉圈 (開心共舞)",
                ["shockduo"] = "雙恐龍呆滯石化 (震驚淋雨)",
                ["diplo_gasp"] = "迪布羅一臉驚訝 (嚇了一跳！)",
                ["shock"] = "震驚呆住！！ (雙驚嘆號發愣)",
                ["walkleft"] = "向左跳躍走 (呆萌小步跑)",
                ["walkright"] = "向右跳躍走 (呆萌小步跑)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["kedaengee"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["peace"] = "開心轉圈比耶 (元氣打招呼)",
                ["sparkle"] = "舉手閃亮比讚 (自信滿滿！)",
                ["rainbow"] = "腦袋開蓋冒彩虹 (靈感大爆發)",
                ["note"] = "認真抄筆記 (火速紀錄重點)",
                ["gohome"] = "好想回家 (腦中只有溫暖的家)",
                ["bow"] = "90度誠懇鞠躬 (感謝／非常抱歉)",
                ["polite"] = "職場假笑 (表面乖巧內心無言)",
                ["cheer"] = "舉手歡呼轉圈 (太棒啦萬歲！)",
                ["throw_badge"] = "怒摔識別證 (氣到臉紅不想幹了)",
                ["sweat"] = "緊張爆汗坐地 (壓力山大發抖中)",
                ["grumble"] = "內心崩潰碎念 (滿腦子亂碼消音)",
                ["chair"] = "辦公椅沉思 (坐著轉椅發呆)",
                ["panic"] = "抱頭崩潰發抖 (原地瑟瑟發抖)",
                ["melt"] = "融化趴地大哭 (化作一灘淚海)",
                ["peek"] = "辦公隔板偷看 (偷偷觀察同事)",
                ["paperwork"] = "埋在文件堆哭泣 (公文永遠做不完)",
                ["sit"] = "乖巧坐著晃動 (呆萌等待中)",
                ["boba"] = "狂吸珍珠奶茶 (喝飲料補充能量)",
                ["slump"] = "趴在筆電前放空 (電池耗盡軟爛中)",
                ["typing"] = "含淚狂敲鍵盤 (流淚加班趕工中)",
                ["clock"] = "盯著時鐘等下班 (時間怎麼過這麼慢)",
                ["party"] = "彩帶撒花慶祝 (終於下班囉！)",
                ["commute"] = "搭車通勤發呆 (望著窗外放空)",
                ["knockout"] = "倒地陣亡流淚 (在打翻杯中斷電)",
                ["walkleft"] = "向左搖擺走 (呆萌小步走)",
                ["walkright"] = "向右搖擺走 (呆萌小步走)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
            ["shark_sashimi"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["bounce"] = "開心蹦跳 (高高躍起！)",
                ["wave"] = "開心揮手 (元氣打招呼)",
                ["hi"] = "安！打招呼 (抱著喵喵問好)",
                ["hungry"] = "餓了討吃 (張大嘴喊餓了)",
                ["want"] = "我要那個 (興奮指指點點)",
                ["thanks"] = "趴地謝謝 (誠懇道謝)",
                ["angry"] = "生氣咬喵喵 (氣噗噗啃咬)",
                ["cry"] = "委屈爆哭 (淚流成河發抖)",
                ["sleep"] = "晚安蓋被被 (鑽進小窩睡覺)",
                ["phone"] = "躺床滑手機 (軟爛追劇中)",
                ["eat"] = "狂啃餅乾 (大口吃掉餅乾)",
                ["ok"] = "開心比 OK (沒問題交給我)",
                ["roger"] = "敬禮收到 (收到！！馬上辦)",
                ["hug"] = "抱住了～ (緊緊抱住喵喵)",
                ["heart"] = "貼貼冒愛心 (頭頂喵喵超開心)",
                ["burrow"] = "探頭偷看 (從被窩冒出來)",
                ["poke"] = "戳戳喵喵 (調皮狂戳中)",
                ["workhard"] = "辛苦了！ (元氣加油打氣)",
                ["walkleft"] = "向左搖擺走 (圓滾滾小步走)",
                ["walkright"] = "向右搖擺走 (圓滾滾小步走)"
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase)
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private sealed class CharacterInstanceData(
        string instanceId,
        string characterKey,
        int index,
        string displayName,
        CharacterWindow window,
        MenuItem playSubmenu,
        MenuItem kickItem,
        MenuItem stopResumeItem,
        MenuItem jumpItem,
        MenuItem walkItem,
        MenuItem clickThroughItem)
    {
        public string InstanceId { get; } = instanceId;
        public string CharacterKey { get; } = characterKey;
        public int Index { get; } = index;
        public string DisplayName { get; } = displayName;
        public CharacterWindow Window { get; } = window;
        public MenuItem PlaySubmenu { get; } = playSubmenu;
        public MenuItem KickItem { get; } = kickItem;
        public MenuItem StopResumeItem { get; } = stopResumeItem;
        public MenuItem JumpItem { get; } = jumpItem;
        public MenuItem WalkItem { get; } = walkItem;
        public MenuItem ClickThroughItem { get; } = clickThroughItem;
    }

    public static bool EnableWindowsNotifications { get; set; } = false;
    public static bool IsAllHidden { get; private set; } = false;

    private const string MutexName = @"Local\ChiikawaDesktopPet_SingleInstance_Mutex";
    private const string WakeupEventName = @"Local\ChiikawaDesktopPet_Wakeup_Event";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _wakeupEvent;
    private RegisteredWaitHandle? _registeredWaitHandle;

    private const int HOTKEY_ID = 0xB055;
    private HwndSource? _hotkeyHwndSource;
    private NotifyIcon? _trayIcon;
    private ContextMenuStrip? _trayContextMenu;
    private MenuItem? _unsealMenuItem;
    private ToolStripSeparator? _unsealSeparator;
    private MenuItem? _aliveMenu;
    private MenuItem? _playAnimationMenu;
    private MenuItem? _stopResumeMenu;
    private MenuItem? _jumpMenu;
    private MenuItem? _walkMenu;
    private MenuItem? _clickThroughMenu;
    private MenuItem? _toggleAllClickThroughItem;
    private ToolStripSeparator? _clickThroughSeparator;
    private MenuItem? _bongoMenu;
    private MenuItem? _toggleBongoItem;
    private MenuItem? _clickThroughBongoItem;
    private MenuItem? _bongoSkinsMenu;
    private BongoWindow? _bongoWindow;
    private AboutDialog? _aboutDialog;
    private StatsDashboardWindow? _statsDashboardWindow;
    private MorningGreetingWindow? _morningGreetingWindow;
    private HiddenReminderWindow? _hiddenReminderWindow;
    private DateTime? _hiddenSinceLocal;
    private System.Windows.Threading.DispatcherTimer? _hiddenReminderTimer;
    private readonly List<PetNoticeWindow> _activeNotices = new();
    private readonly WindowsStartupManager _startupManager = new();
    private MenuItem? _launchOnStartupItem;
    private MenuItem? _toggleStatsPauseItem;
    private ActivityTrackingCoordinator? _activityCoordinator;
    private GlobalKeyboardHook? _globalKeyboardHook;
    private GlobalMouseHook? _globalMouseHook;
    private BongoSkinManager? _bongoSkinManager;

    private readonly Dictionary<string, int> _characterCounters = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CharacterInstanceData> _instances = new(StringComparer.OrdinalIgnoreCase);

    private static DateTime _startupTime;
    private static AppSettings _settings = new();
    private bool _isShuttingDown;
    private bool _isRestoringProfile;
    private bool _hasCompletedStartup;
    private bool _isAutoSaveDirty;
    private bool _isSystemSuspended;
    private bool _bongoNeedsRecreateAfterHidden;
    private IntPtr _displayPowerNotifyHandle = IntPtr.Zero;
    private uint _taskbarCreatedMessage;
    private string? _pendingRecoveryReason;
    private System.Windows.Threading.DispatcherTimer? _autoSaveTimer;
    private System.Windows.Threading.DispatcherTimer? _autoSaveDebounceTimer;
    private static readonly TimeSpan AutoSaveDebounceInterval = TimeSpan.FromMilliseconds(500);
    private System.Windows.Threading.DispatcherTimer? _powerRecoveryDebounceTimer;
    private System.Windows.Threading.DispatcherTimer? _powerRecoveryTimer;
    private System.Windows.Threading.DispatcherTimer? _resumeDelayTimer;
    private System.Windows.Threading.DispatcherTimer? _zOrderWatchdogTimer;
    private static readonly TimeSpan ZOrderWatchdogInterval = TimeSpan.FromSeconds(4);
    private bool _settingsLoadLocked;
    private bool _autoSaveLoadLocked;
    private ShutdownSessionCoordinator? _shutdownCoordinator;
    // .ico 的 BitmapDecoder 綁建立它的執行緒，凍結後仍不能跨 STA 共用
    [ThreadStatic]
    private static ImageSource? _cachedWindowIcon;
    [ThreadStatic]
    private static bool _windowIconLoaded;

    private sealed class NoOpDisposable : IDisposable
    {
        public static readonly NoOpDisposable Instance = new();
        public void Dispose() { }
    }

    public static ImageSource? GetWindowIcon()
    {
        if (_windowIconLoaded) return _cachedWindowIcon;
        _windowIconLoaded = true;

        try
        {
            string icoPath = Path.Combine(AppContext.BaseDirectory, "assets", "app.ico");
            if (File.Exists(icoPath))
            {
                var frame = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                frame.Freeze();
                _cachedWindowIcon = frame;
                return _cachedWindowIcon;
            }

            var packUri = new Uri("pack://application:,,,/ChiikawaDesktopPet;component/app.ico", UriKind.Absolute);
            var resourceFrame = BitmapFrame.Create(packUri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            resourceFrame.Freeze();
            _cachedWindowIcon = resourceFrame;
            return _cachedWindowIcon;
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.GetWindowIcon");
            return null;
        }
    }

    internal static void ApplyWindowIcon(Window window)
    {
        if (window == null) return;
        var icon = GetWindowIcon();
        if (icon != null)
        {
            window.Icon = icon;
        }
    }

    internal static IDisposable BeginEditingDialogScope() =>
        (Current as App)?._shutdownCoordinator?.BeginEditingDialogScope() ?? NoOpDisposable.Instance;

    internal static bool HandleWindowQueryEndSession() =>
        (Current as App)?._shutdownCoordinator?.HandleQueryEndSession() ?? true;

    private bool IsShuttingDownOrSessionEnding =>
        _isShuttingDown ||
        (_shutdownCoordinator?.IsSessionEndingPending ?? false) ||
        Environment.HasShutdownStarted ||
        Dispatcher.HasShutdownStarted;

    internal static void HandleWindowEndSession(bool sessionEnding, string source)
    {
        if (Current is not App app) return;
        if (!sessionEnding)
        {
            CrashLogger.Info($"Session ending cancelled ({source}).", "App.Shutdown");
        }
        app._shutdownCoordinator?.HandleEndSession(sessionEnding, source);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        var startupSw = System.Diagnostics.Stopwatch.StartNew();
        _startupTime = DateTime.Now;
        base.OnStartup(e);
        _shutdownCoordinator = new ShutdownSessionCoordinator(
            createBlockReason: reason =>
            {
                if (_hotkeyHwndSource != null && _hotkeyHwndSource.Handle != IntPtr.Zero)
                {
                    NativeMethods.ShutdownBlockReasonCreate(_hotkeyHwndSource.Handle, reason);
                }
            },
            destroyBlockReason: () =>
            {
                if (_hotkeyHwndSource != null && _hotkeyHwndSource.Handle != IntPtr.Zero)
                {
                    NativeMethods.ShutdownBlockReasonDestroy(_hotkeyHwndSource.Handle);
                }
            },
            performAutoSave: PerformShutdownAutoSave,
            requestFastShutdown: () => RequestCleanShutdown("WM_ENDSESSION"));
        SetupGlobalExceptionHandling();
        CrashLogger.Info($"App started. Version: {AppVersionInfo.Current.FormatLogSummary()}, PID: {Environment.ProcessId}, OS: {Environment.OSVersion}, DotNet: {Environment.Version}, Args: {string.Join(" ", e.Args)}", "App.OnStartup");

        var (loadedSettings, settingsStatus) = SettingsManager.LoadWithStatus();
        _settings = loadedSettings;
        if (settingsStatus == PersistenceLoadStatus.LockedOrIoError)
        {
            _settingsLoadLocked = true;
            CrashLogger.Warn("settings.json could not be read due to lock/IO error; write-back protection enabled to prevent overwriting existing stats.", "App.OnStartup");
        }
        else if (settingsStatus == PersistenceLoadStatus.Corrupt)
        {
            CrashLogger.Warn("settings.json was corrupt; backed up as .corrupt and fell back to default settings.", "App.OnStartup");
        }
        if (_settings.SoftwareRendering)
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            CrashLogger.Info("Software rendering enabled on startup from settings.", "App.OnStartup");
        }
        CharacterWindow.ConfineToCurrentMonitor = _settings.ConfineToCurrentMonitor;
        EnableWindowsNotifications = _settings.EnableWindowsNotifications;

        try
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;
            Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.SystemEvents_Subscribe");
        }

        bool isFirstInstance;
        Mutex? mutex = null;
        try
        {
            mutex = new Mutex(true, MutexName, out isFirstInstance);
        }
        catch
        {
            isFirstInstance = false;
        }

        if (!isFirstInstance)
        {
            mutex?.Dispose();
            CrashLogger.Info("Secondary instance detected; signaling wakeup and exiting.", "App.OnStartup");

            // Another instance is already running. Signal it to wake up/unhide if hidden.
            try
            {
                if (EventWaitHandle.TryOpenExisting(WakeupEventName, out var existingEvent))
                {
                    existingEvent.Set();
                    existingEvent.Dispose();
                }
            }
            catch
            {
                // Ignore failure to signal
            }

            Shutdown();
            return;
        }

        _singleInstanceMutex = mutex;

        try
        {
            _wakeupEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeupEventName);
            _registeredWaitHandle = ThreadPool.RegisterWaitForSingleObject(
                _wakeupEvent,
                OnWakeupSignaled,
                null,
                -1,
                false);
        }
        catch
        {
            // Ignore if wakeup event registration fails
        }

        _bongoSkinManager = new BongoSkinManager();
        _startupManager.SyncExecutablePathIfEnabled();
        _settings.LaunchOnWindowsStartup = _startupManager.IsEnabled();
        _globalKeyboardHook = new GlobalKeyboardHook();
        _globalMouseHook = new GlobalMouseHook();
        _activityCoordinator = new ActivityTrackingCoordinator(
            _settings.ActivityStats,
            _globalKeyboardHook,
            _globalMouseHook,
            isBongoActivePredicate: () => _settings.Bongo.IsEnabled && _bongoWindow is { IsVisible: true });
        var statsOpenStatus = _activityCoordinator.Initialize();
        _activityCoordinator.ReminderTriggered += OnHealthReminderTriggered;
        _activityCoordinator.AchievementUnlocked += OnAchievementUnlocked;
        _activityCoordinator.DailyMilestoneReached += OnDailyMilestoneReached;
        _activityCoordinator.EveningWrapUpDue += OnEveningWrapUpDue;
        _bongoWindow = CreateBongoWindow();
        // ponytail: defer ShowBongo() & WH_MOUSE_LL hook installation until after character restore finishes to prevent OS-wide mouse freeze on startup
        ClickThroughManager.Instance.PauseHook();

        _trayContextMenu = new ContextMenuStrip();

        _unsealMenuItem = new MenuItem("與你訂下約定的我命令你，封印解除!");
        _unsealMenuItem.Font = new System.Drawing.Font(_unsealMenuItem.Font, System.Drawing.FontStyle.Bold);
        _unsealMenuItem.Click += (_, _) => UnhideAllCharacters();
        _unsealSeparator = new ToolStripSeparator();

        var spawnMenu = new MenuItem("生成角色");
        var spawnAllItem = new MenuItem("生成所有角色");
        spawnAllItem.Click += (_, _) => SpawnAllCharacters();
        spawnMenu.DropDownItems.Add(spawnAllItem);
        spawnMenu.DropDownItems.Add(new ToolStripSeparator());

        foreach (var (key, displayName, _) in CharacterRegistry.All)
        {
            var item = new MenuItem(displayName);
            string k = key;
            item.Click += (_, _) => SpawnCharacter(k);
            spawnMenu.DropDownItems.Add(item);
        }
        _trayContextMenu.Items.Add(spawnMenu);

        _bongoMenu = new MenuItem("🥁 Bongo 打字pet");
        _toggleBongoItem = new MenuItem("啟用 Bongo 打字pet")
        {
            CheckOnClick = true,
            Checked = _settings.Bongo.IsEnabled
        };
        _toggleBongoItem.Click += (_, _) =>
        {
            if (_toggleBongoItem.Checked)
            {
                if (IsAllHidden) UnhideAllCharacters();
                _bongoWindow?.ShowBongo();
            }
            else
            {
                _bongoWindow?.HideBongo();
            }
            _settings.Bongo.IsEnabled = _toggleBongoItem.Checked;
            SaveSettingsSafe();
            ScheduleAutoSave();
        };
        _bongoMenu.DropDownItems.Add(_toggleBongoItem);

        _clickThroughBongoItem = new MenuItem("滑鼠穿透 (點擊穿透)")
        {
            CheckOnClick = true,
            Checked = _settings.Bongo.ClickThrough
        };
        _clickThroughBongoItem.Click += (_, _) =>
        {
            if (_bongoWindow != null)
            {
                _bongoWindow.SetClickThrough(_clickThroughBongoItem.Checked);
                _settings.Bongo.ClickThrough = _clickThroughBongoItem.Checked;
                SaveSettingsSafe();
                ScheduleAutoSave();
            }
        };
        _bongoMenu.DropDownItems.Add(_clickThroughBongoItem);

        _bongoSkinsMenu = new MenuItem("更換造型 (Skins)");
        PopulateBongoSkinsMenu(_bongoSkinsMenu);
        _bongoMenu.DropDownItems.Add(_bongoSkinsMenu);

        var resetBongoPosItem = new MenuItem("重設位置至右下角");
        resetBongoPosItem.Click += (_, _) => _bongoWindow?.ResetPosition();
        _bongoMenu.DropDownItems.Add(resetBongoPosItem);

        _trayContextMenu.Items.Add(_bongoMenu);

        _aliveMenu = new MenuItem("現在存活的角色") { Enabled = false };
        _trayContextMenu.Items.Add(_aliveMenu);

        _playAnimationMenu = new MenuItem("播放動畫") { Enabled = false };
        _trayContextMenu.Items.Add(_playAnimationMenu);

        var sayHiItem = new MenuItem("打個招呼！");
        sayHiItem.Click += (_, _) => SayHi();
        _trayContextMenu.Items.Add(sayHiItem);

        var bringToFrontItem = new MenuItem("找回所有寵物 (重新置頂)");
        bringToFrontItem.Click += (_, _) => BringAllPetsToFront("TrayMenu.BringToFront");
        _trayContextMenu.Items.Add(bringToFrontItem);

        _stopResumeMenu = new MenuItem("停止/恢復隨機動畫...") { Enabled = false };
        _trayContextMenu.Items.Add(_stopResumeMenu);

        _jumpMenu = new MenuItem("停止/恢復隨機跳躍...") { Enabled = false };
        _trayContextMenu.Items.Add(_jumpMenu);

        _walkMenu = new MenuItem("停止/恢復左右移動...") { Enabled = false };
        _trayContextMenu.Items.Add(_walkMenu);

        _clickThroughMenu = new MenuItem("開啟/關閉滑鼠穿透...") { Enabled = false };
        _toggleAllClickThroughItem = new MenuItem(GetToggleAllClickThroughDisplayName(false));
        _toggleAllClickThroughItem.Click += (_, _) => ToggleAllClickThrough();
        _clickThroughSeparator = new ToolStripSeparator();
        _clickThroughMenu.DropDownItems.Add(_toggleAllClickThroughItem);
        _clickThroughMenu.DropDownItems.Add(_clickThroughSeparator);
        _trayContextMenu.Items.Add(_clickThroughMenu);

        var softwareRenderingItem = new MenuItem("防消失模式 (軟體渲染)")
        {
            CheckOnClick = true,
            Checked = RenderOptions.ProcessRenderMode == RenderMode.SoftwareOnly
        };
        softwareRenderingItem.Click += (_, _) =>
        {
            RenderOptions.ProcessRenderMode = softwareRenderingItem.Checked ? RenderMode.SoftwareOnly : RenderMode.Default;
            _settings.SoftwareRendering = softwareRenderingItem.Checked;
            SaveSettingsSafe();
            RefreshAllVisualSurfaces();
            CrashLogger.Info($"RenderMode changed to {RenderOptions.ProcessRenderMode}", "App.TrayMenu");
        };
        _trayContextMenu.Items.Add(softwareRenderingItem);

        var confineToMonitorItem = new MenuItem("限制角色只能在單一螢幕內移動")
        {
            CheckOnClick = true,
            Checked = CharacterWindow.ConfineToCurrentMonitor
        };
        confineToMonitorItem.Click += (_, _) =>
        {
            CharacterWindow.ConfineToCurrentMonitor = confineToMonitorItem.Checked;
            _settings.ConfineToCurrentMonitor = confineToMonitorItem.Checked;
            SaveSettingsSafe();
        };
        _trayContextMenu.Items.Add(confineToMonitorItem);

        var notificationItem = new MenuItem("啟用 Windows 系統通知")
        {
            CheckOnClick = true,
            Checked = EnableWindowsNotifications
        };
        notificationItem.Click += (_, _) =>
        {
            EnableWindowsNotifications = notificationItem.Checked;
            _settings.EnableWindowsNotifications = notificationItem.Checked;
            SaveSettingsSafe();
        };
        _trayContextMenu.Items.Add(notificationItem);

        var autoSaveItem = new MenuItem("自動存檔角色狀態")
        {
            CheckOnClick = true,
            Checked = _settings.AutoSaveProfile
        };
        autoSaveItem.Click += (_, _) =>
        {
            _settings.AutoSaveProfile = autoSaveItem.Checked;
            SaveSettingsSafe();
            if (_settings.AutoSaveProfile)
            {
                _autoSaveLoadLocked = false;
                SaveAutoSaveProfile(force: true);
            }
        };
        _trayContextMenu.Items.Add(autoSaveItem);

        _launchOnStartupItem = new MenuItem("隨 Windows 自動啟動")
        {
            CheckOnClick = true,
            Checked = _settings.LaunchOnWindowsStartup
        };
        _launchOnStartupItem.Click += (_, _) =>
        {
            SetLaunchOnWindowsStartup(_launchOnStartupItem.Checked);
        };
        _trayContextMenu.Items.Add(_launchOnStartupItem);

        _trayContextMenu.Items.Add(new ToolStripSeparator());

        var statsDashboardItem = new MenuItem("📊 活動統計與報告");
        statsDashboardItem.Click += (_, _) => ShowStatsDashboard();
        _trayContextMenu.Items.Add(statsDashboardItem);

        _toggleStatsPauseItem = new MenuItem("暫停活動統計")
        {
            CheckOnClick = true,
            Checked = _activityCoordinator?.IsManuallyPaused == true
        };
        _toggleStatsPauseItem.Click += (_, _) =>
        {
            _activityCoordinator?.SetManualPaused(_toggleStatsPauseItem.Checked);
        };
        if (_activityCoordinator != null)
        {
            _activityCoordinator.TrackingStateChanged += SyncStatsTrayMenuState;
        }
        _trayContextMenu.Items.Add(_toggleStatsPauseItem);

        _trayContextMenu.Items.Add(new ToolStripSeparator());

        var exportItem = new MenuItem("匯出角色配置...");
        exportItem.Click += (_, _) => ExportProfile();
        _trayContextMenu.Items.Add(exportItem);

        var importItem = new MenuItem("匯入角色配置...");
        importItem.Click += (_, _) => ImportProfile();
        _trayContextMenu.Items.Add(importItem);

        var restoreAutoSaveItem = new MenuItem("從自動存檔恢復...");
        restoreAutoSaveItem.Click += (_, _) => RestoreAutoSaveProfile(isManual: true);
        _trayContextMenu.Items.Add(restoreAutoSaveItem);

        _trayContextMenu.Items.Add(new ToolStripSeparator());

        var aboutItem = new MenuItem(AppVersionInfo.Current.TrayMenuLabel);
        aboutItem.Click += (_, _) => ShowAboutDialog();
        _trayContextMenu.Items.Add(aboutItem);

        var exitItem = new MenuItem("結束程式");
        exitItem.Click += (_, _) => RequestCleanShutdown("TrayMenu.Exit");
        _trayContextMenu.Items.Add(exitItem);

        string icoPath = Path.Combine(AppContext.BaseDirectory, "assets", "app.ico");
        string pngPath = Path.Combine(AppContext.BaseDirectory, "assets", "app_icon.png");
        System.Drawing.Icon trayIcon;

        if (File.Exists(icoPath))
        {
            trayIcon = new System.Drawing.Icon(icoPath);
        }
        else if (File.Exists(pngPath))
        {
            using var iconBitmap = new System.Drawing.Bitmap(pngPath);
            trayIcon = System.Drawing.Icon.FromHandle(iconBitmap.GetHicon());
        }
        else
        {
            string fallbackPath = Path.Combine(AppContext.BaseDirectory, "assets", "hachiware", "icons", "icon.png");
            if (File.Exists(fallbackPath))
            {
                using var fallbackBmp = new System.Drawing.Bitmap(fallbackPath);
                trayIcon = System.Drawing.Icon.FromHandle(fallbackBmp.GetHicon());
            }
            else
            {
                trayIcon = System.Drawing.SystemIcons.Application;
            }
        }

        _trayIcon = new NotifyIcon
        {
            Icon = trayIcon,
            Visible = true,
            ContextMenuStrip = _trayContextMenu,
            Text = AppVersionInfo.Current.TrayTooltipText
        };
        if (_settingsLoadLocked)
        {
            _trayIcon.ShowBalloonTip(5000, "設定檔被鎖定", "settings.json 目前無法讀取，本次執行期間的設定變更不會儲存。", ToolTipIcon.Warning);
        }

        if (statsOpenStatus == StatsRepositoryOpenStatus.LockedOrIoError)
        {
            _trayIcon.ShowBalloonTip(5000, "統計資料庫被鎖定", "stats.db 目前無法寫入，本次執行期間將暫停寫入活動統計。", ToolTipIcon.Warning);
        }
        _trayIcon.DoubleClick += (_, _) =>
        {
            if (IsAllHidden)
            {
                UnhideAllCharacters();
            }
        };

        try
        {
            var parameters = new HwndSourceParameters(AppVersionInfo.DisplayName)
            {
                Width = 0,
                Height = 0,
                PositionX = 0,
                PositionY = 0,
                WindowStyle = 0
            };
            _hotkeyHwndSource = new HwndSource(parameters);
            NativeMethods.SetWindowIcon(_hotkeyHwndSource.Handle, trayIcon.Handle);
            _hotkeyHwndSource.AddHook(HotkeyWndProc);
            _taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");
            NativeMethods.RegisterHotKey(_hotkeyHwndSource.Handle, HOTKEY_ID, NativeMethods.MOD_WIN | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.H);
            Guid displayStateGuid = NativeMethods.GUID_CONSOLE_DISPLAY_STATE;
            _displayPowerNotifyHandle = NativeMethods.RegisterPowerSettingNotification(
                _hotkeyHwndSource.Handle,
                ref displayStateGuid,
                NativeMethods.DEVICE_NOTIFY_WINDOW_HANDLE);
        }
        catch
        {
            // Gracefully ignore if hotkey registration fails
        }

        long initMs = startupSw.ElapsedMilliseconds;
        bool restored = false;
        if (_settings.AutoSaveProfile)
        {
            try
            {
                restored = RestoreAutoSaveProfile(isManual: false);
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "App.OnStartup.RestoreAutoSaveProfile");
                restored = false;
                // 下面會用新場景覆寫自動存檔，先保留原檔
                try { ProfileManager.BackupUnreadableFile(SettingsManager.GetAutoSaveProfilePath()); }
                catch (Exception backupEx) { CrashLogger.Log(backupEx, "App.OnStartup.RestoreAutoSaveProfile.Backup"); }
            }
        }

        if (!restored)
        {
            // Automatically spawn a random regular character on startup (excluding lai)
            string initialCharacter = CharacterRegistry.AutoSpawnCandidates[Random.Shared.Next(CharacterRegistry.AutoSpawnCandidates.Length)];
            SpawnCharacter(initialCharacter);
        }

        if (_settings.Bongo.IsEnabled && _bongoWindow != null && !_bongoWindow.IsVisible)
        {
            _bongoWindow.ShowBongo();
        }

        ClickThroughManager.Instance.ResumeHook();

        _hasCompletedStartup = true;
        _activityCoordinator?.Start();
        ScheduleMorningGreetingIfNeeded();
        if (!restored && _settings.AutoSaveProfile)
        {
            SaveAutoSaveProfile(force: true);
        }

        startupSw.Stop();
        CrashLogger.Info(
            $"Startup completed in {startupSw.ElapsedMilliseconds}ms (Init={initMs}ms, Restore={startupSw.ElapsedMilliseconds - initMs}ms). Characters={_instances.Count}, BongoEnabled={_settings.Bongo.IsEnabled}, {FormatDisplayTopologySummary()}",
            "App.OnStartup");

        StartAutoSaveTimer();
        CleanupStalePersistenceTempFiles();
        StartZOrderWatchdog();
    }

    private void SetupGlobalExceptionHandling()
    {
        DispatcherUnhandledException += (s, args) =>
        {
            // 這裡一律 Handled 讓程式繼續跑，不緊急存檔：還原到一半出錯時會用半套場景覆寫好的存檔
            CrashLogger.Log(args.Exception, "App.DispatcherUnhandledException");
            // If this is a PresentationCore render thread / D3D device lost OutOfMemoryException (e.g. during screen lock or sleep), mark handled to avoid process crash
            if (args.Exception is OutOfMemoryException && string.Equals(args.Exception.Source, "PresentationCore", StringComparison.OrdinalIgnoreCase))
            {
                args.Handled = true;
                return;
            }
            // General UI exceptions: keep the app alive if possible
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                CrashLogger.Log(ex, "AppDomain.UnhandledException");
                EmergencyAutoSave();
            }
        };

        TaskScheduler.UnobservedTaskException += (s, args) =>
        {
            CrashLogger.Log(args.Exception, "TaskScheduler.UnobservedTaskException");
            args.SetObserved();
        };
    }

    private void EmergencyAutoSave()
    {
        try
        {
            if (_settings.AutoSaveProfile && _instances.Count > 0)
            {
                SaveAutoSaveProfile(force: true);
                CrashLogger.Info("Emergency auto-save completed upon unhandled exception.", "App.EmergencyAutoSave");
            }
        }
        catch
        {
        }
    }

    private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        try
        {
            if (msg == NativeMethods.WM_QUERYENDSESSION)
            {
                bool allowShutdown = HandleWindowQueryEndSession();
                handled = true;
                return allowShutdown ? new IntPtr(1) : IntPtr.Zero;
            }
            else if (msg == NativeMethods.WM_ENDSESSION)
            {
                HandleWindowEndSession(wParam != IntPtr.Zero, "HotkeyWndProc.WM_ENDSESSION");
                handled = true;
                return IntPtr.Zero;
            }
            else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                HideAllCharacters();
                handled = true;
            }
            else if (msg == NativeMethods.WM_DISPLAYCHANGE || msg == NativeMethods.WM_DWMCOMPOSITIONCHANGED)
            {
                SchedulePowerStateRecovery("WM_DISPLAYCHANGE/WM_DWMCOMPOSITIONCHANGED");
            }
            else if (_taskbarCreatedMessage != 0 && (uint)msg == _taskbarCreatedMessage)
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Visible = true;
                }
                CrashLogger.Warn("Explorer taskbar recreated; refreshed tray icon.", "App.Shell");
            }
            else if (msg == NativeMethods.WM_POWERBROADCAST)
            {
                int powerEvent = wParam.ToInt32();
                if (powerEvent == NativeMethods.PBT_APMSUSPEND)
                {
                    EnterSystemSuspend("WM_POWERBROADCAST.PBT_APMSUSPEND");
                }
                else if (ShouldTriggerRecoveryForPowerBroadcast(powerEvent))
                {
                    ExitSystemSuspend($"WM_POWERBROADCAST (0x{powerEvent:X4})");
                }
                else if (powerEvent == NativeMethods.PBT_POWERSETTINGCHANGE && lParam != IntPtr.Zero)
                {
                    var setting = Marshal.PtrToStructure<NativeMethods.POWERBROADCAST_SETTING>(lParam);
                    if (setting.PowerSetting == NativeMethods.GUID_CONSOLE_DISPLAY_STATE)
                    {
                        if (setting.Data == 0)
                        {
                            EnterSystemSuspend("DisplayOff (GUID_CONSOLE_DISPLAY_STATE)");
                        }
                        else if (setting.Data == 1)
                        {
                            ExitSystemSuspend("DisplayOn (GUID_CONSOLE_DISPLAY_STATE)");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.HotkeyWndProc");
        }
        return IntPtr.Zero;
    }

    private void SpawnAllCharacters()
    {
        double screenWidth = SystemParameters.PrimaryScreenWidth;
        int minX = 50;
        int maxX = Math.Max(minX, (int)screenWidth - 200);

        foreach (var name in CharacterRegistry.AutoSpawnCandidates)
        {
            double randomX = Random.Shared.Next(minX, maxX);
            SpawnCharacter(name, randomX);
        }
    }

    private CharacterWindow SpawnCharacter(string name, double? initialX = null, CharacterProfileItem? profile = null)
    {
        if (IsAllHidden)
        {
            UnhideAllCharacters();
        }

        string key = name.ToLowerInvariant();
        int nextIndex = _characterCounters.TryGetValue(key, out int count) ? count + 1 : 1;
        _characterCounters[key] = nextIndex;

        string instanceId = $"{key}_{nextIndex}";
        string displayName = GetCharacterInstanceDisplayName(key, nextIndex);

        var window = new CharacterWindow(key, nextIndex, displayName)
        {
            PreventUserClose = true
        };
        window.Spawn(initialX, profile);

        var playSubmenu = new MenuItem(displayName);
        foreach (var animName in window.AllAnimationNames())
        {
            var item = new MenuItem(GetAnimationDisplayName(animName, key));
            string nameCopy = animName;
            item.Click += (_, _) => window.PlayAnimationByName(nameCopy);
            playSubmenu.DropDownItems.Add(item);
        }

        if (key is "chiikawa" or "momonga")
        {
            playSubmenu.DropDownItems.Add(new ToolStripSeparator());
            var coopItem = new MenuItem("【雙人互動】飛撲蹭臉 (Chiikawa & Momonga)");
            coopItem.Click += (_, _) =>
            {
                bool success = InteractionCoordinator.Instance.TriggerManualInteraction(window);
                if (!success)
                {
                    if (EnableWindowsNotifications)
                    {
                        _trayIcon?.ShowBalloonTip(1500, "雙人互動提示", "所需角色不足（需要 Chiikawa 與 Momonga 同時在場）", ToolTipIcon.Info);
                    }
                    else
                    {
                        System.Windows.MessageBox.Show(
                            "所需角色不足（需要 Chiikawa 與 Momonga 同時在場）",
                            "雙人互動提示",
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Information);
                    }
                }
            };
            playSubmenu.DropDownItems.Add(coopItem);
        }

        _playAnimationMenu!.DropDownItems.Add(playSubmenu);
        _playAnimationMenu.Enabled = true;

        var stopResumeItem = new MenuItem(window.RandomAnimationsEnabled ? $"{displayName}（點擊以停用）" : $"{displayName}（點擊以啟用）");
        stopResumeItem.Click += (_, _) => window.ToggleRandomAnimations();
        window.RandomAnimationsEnabledChanged += enabled =>
        {
            stopResumeItem.Text = enabled ? $"{displayName}（點擊以停用）" : $"{displayName}（點擊以啟用）";
        };
        _stopResumeMenu!.DropDownItems.Add(stopResumeItem);
        _stopResumeMenu.Enabled = true;

        var jumpItem = new MenuItem(window.JumpEnabled ? $"{displayName}（點擊以停用跳躍）" : $"{displayName}（點擊以啟用跳躍）");
        jumpItem.Click += (_, _) => window.ToggleJump();
        window.JumpEnabledChanged += enabled =>
        {
            jumpItem.Text = enabled ? $"{displayName}（點擊以停用跳躍）" : $"{displayName}（點擊以啟用跳躍）";
        };
        _jumpMenu!.DropDownItems.Add(jumpItem);
        _jumpMenu.Enabled = true;

        var walkItem = new MenuItem(window.WalkEnabled ? $"{displayName}（點擊以停用左右移動）" : $"{displayName}（點擊以啟用左右移動）");
        walkItem.Click += (_, _) => window.ToggleWalk();
        window.WalkEnabledChanged += enabled =>
        {
            walkItem.Text = enabled ? $"{displayName}（點擊以停用左右移動）" : $"{displayName}（點擊以啟用左右移動）";
        };
        _walkMenu!.DropDownItems.Add(walkItem);
        _walkMenu.Enabled = true;

        var clickThroughItem = new MenuItem(window.ClickThrough ? $"{displayName}（點擊以停用穿透）" : $"{displayName}（點擊以啟用穿透）");
        clickThroughItem.Click += (_, _) => window.ToggleClickThrough();
        window.ClickThroughChanged += enabled =>
        {
            clickThroughItem.Text = enabled ? $"{displayName}（點擊以停用穿透）" : $"{displayName}（點擊以啟用穿透）";
            UpdateToggleAllClickThroughText();
        };
        _clickThroughMenu!.DropDownItems.Add(clickThroughItem);
        _clickThroughMenu.Enabled = true;
        UpdateToggleAllClickThroughText();

        var kickItem = new MenuItem(displayName);
        kickItem.Click += (_, _) => KickCharacter(instanceId);
        _aliveMenu!.DropDownItems.Add(kickItem);
        _aliveMenu.Enabled = true;

        var instanceData = new CharacterInstanceData(
            instanceId,
            key,
            nextIndex,
            displayName,
            window,
            playSubmenu,
            kickItem,
            stopResumeItem,
            jumpItem,
            walkItem,
            clickThroughItem);

        _instances[instanceId] = instanceData;

        window.KickRequested += () => KickCharacter(instanceId);
        window.SayHiRequested += () => SayHi(instanceId);
        window.Closed += (_, _) =>
        {
            if (IsShuttingDownOrSessionEnding) return;
            if (_instances.ContainsKey(instanceId))
            {
                CrashLogger.Warn(
                    $"CharacterWindow closed unexpectedly outside shutdown: {instanceId}. Cleaning up UI state without overwriting autosave.",
                    "App.Lifecycle");
                RemoveCharacterInstanceState(instanceId, shutdownWindow: false);
            }
        };

        window.ProfileChanged += ScheduleAutoSave;
        window.RandomAnimationsEnabledChanged += _ => ScheduleAutoSave();
        window.JumpEnabledChanged += _ => ScheduleAutoSave();
        window.WalkEnabledChanged += _ => ScheduleAutoSave();
        window.OpacityChanged += (_, _) => ScheduleAutoSave();
        window.ClickThroughChanged += _ => ScheduleAutoSave();
        window.DefaultAnimationChanged += _ => ScheduleAutoSave();

        ScheduleAutoSave();

        return window;
    }

    private void RemoveCharacterInstanceState(string instanceId, bool shutdownWindow)
    {
        if (_instances.Remove(instanceId, out var data))
        {
            if (shutdownWindow)
            {
                data.Window.Shutdown();
            }
            _playAnimationMenu!.DropDownItems.Remove(data.PlaySubmenu);
            _aliveMenu!.DropDownItems.Remove(data.KickItem);
            _stopResumeMenu!.DropDownItems.Remove(data.StopResumeItem);
            _jumpMenu!.DropDownItems.Remove(data.JumpItem);
            _walkMenu!.DropDownItems.Remove(data.WalkItem);
            _clickThroughMenu!.DropDownItems.Remove(data.ClickThroughItem);
            UpdateToggleAllClickThroughText();
        }

        if (_instances.Count == 0)
        {
            _aliveMenu!.Enabled = false;
            _playAnimationMenu!.Enabled = false;
            _stopResumeMenu!.Enabled = false;
            _jumpMenu!.Enabled = false;
            _walkMenu!.Enabled = false;
            _clickThroughMenu!.Enabled = false;
        }
    }

    private void KickCharacter(string instanceId)
    {
        RemoveCharacterInstanceState(instanceId, shutdownWindow: true);

        if (_instances.Count == 0 && IsAllHidden)
        {
            UnhideAllCharacters();
        }

        ScheduleAutoSave();
    }

    private void KickAllCharacters()
    {
        var allIds = new List<string>(_instances.Keys);
        foreach (var id in allIds)
        {
            KickCharacter(id);
        }
        _characterCounters.Clear();
        ScheduleAutoSave();
    }

    internal static string GetToggleAllClickThroughDisplayName(bool allEnabled) =>
        allEnabled ? "全部角色停用穿透" : "全部角色啟用穿透";

    public void ToggleAllClickThrough()
    {
        if (_instances.Count == 0) return;
        bool allEnabled = _instances.Values.All(i => i.Window.ClickThrough);
        bool targetState = !allEnabled;
        foreach (var instance in _instances.Values)
        {
            instance.Window.SetClickThrough(targetState);
        }
        UpdateToggleAllClickThroughText();
    }

    private void UpdateToggleAllClickThroughText()
    {
        if (_toggleAllClickThroughItem == null) return;
        bool allEnabled = _instances.Count > 0 && _instances.Values.All(i => i.Window.ClickThrough);
        _toggleAllClickThroughItem.Text = GetToggleAllClickThroughDisplayName(allEnabled);
    }

    private BongoWindow CreateBongoWindow()
    {
        var window = new BongoWindow(_settings.Bongo, _bongoSkinManager!, _globalKeyboardHook!, _globalMouseHook!)
        {
            PreventUserClose = true
        };

        window.VisibilityChanged += () =>
        {
            if (_toggleBongoItem != null)
            {
                _toggleBongoItem.Checked = _settings.Bongo.IsEnabled;
            }
            if (!_isRestoringProfile && !IsAllHidden && _hasCompletedStartup)
            {
                SaveSettingsSafe();
                ScheduleAutoSave();
            }
        };
        window.ClickThroughChanged += (ct) =>
        {
            if (_clickThroughBongoItem != null)
            {
                _clickThroughBongoItem.Checked = ct;
            }
            _settings.Bongo.ClickThrough = ct;
            SaveSettingsSafe();
            ScheduleAutoSave();
        };
        window.ProfileChanged += () =>
        {
            if (_isRestoringProfile) return;
            if (_bongoSkinsMenu != null)
            {
                PopulateBongoSkinsMenu(_bongoSkinsMenu);
            }
            SaveSettingsSafe();
            ScheduleAutoSave();
        };
        window.BananaStatsChanged += () =>
        {
            SaveSettingsSafe();
        };

        return window;
    }

    internal void RecreateBongoWindow(string reason)
    {
        if (_bongoSkinManager == null || _globalKeyboardHook == null || _globalMouseHook == null)
        {
            return;
        }

        if (_bongoWindow != null)
        {
            CrashLogger.Info($"Recreating BongoWindow ({reason}). Previous: {_bongoWindow.FormatDiagnosticState()}", "App.BongoLifecycle");
            var oldWindow = _bongoWindow;
            _bongoWindow = null;
            try
            {
                oldWindow.ForceClose();
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "App.RecreateBongoWindow.Close");
            }
        }
        else
        {
            CrashLogger.Info($"Creating BongoWindow ({reason}).", "App.BongoLifecycle");
        }

        _bongoNeedsRecreateAfterHidden = false;
        _bongoWindow = CreateBongoWindow();
        if (_bongoSkinsMenu != null)
        {
            PopulateBongoSkinsMenu(_bongoSkinsMenu);
        }
    }

    public void HideAllCharacters()
    {
        if (IsAllHidden) return;
        IsAllHidden = true;
        _bongoNeedsRecreateAfterHidden = false;

        CrashLogger.Info($"HideAllCharacters invoked. Characters={_instances.Count}, Bongo=({_bongoWindow?.FormatDiagnosticState() ?? "null"})", "App.BossKey");

        StopZOrderWatchdog();
        InteractionCoordinator.Instance.PauseScanning();
        ClickThroughManager.Instance.PauseHook();

        foreach (var instance in _instances.Values)
        {
            instance.Window.HidePet();
        }

        _bongoWindow?.PauseForBossKey();
        _activityCoordinator?.EnterBossKeyPause();
        CloseStatsDashboardIfOpen();
        CloseMorningGreetingIfOpen();
        CloseHiddenReminderIfOpen();
        CloseActiveNoticesIfOpen();
        _hiddenSinceLocal = DateTime.Now;
        StartHiddenReminderTimer();

        if (_trayContextMenu != null && _unsealMenuItem != null && _unsealSeparator != null)
        {
            if (!_trayContextMenu.Items.Contains(_unsealMenuItem))
            {
                _trayContextMenu.Items.Insert(0, _unsealMenuItem);
                _trayContextMenu.Items.Insert(1, _unsealSeparator);
            }
        }
    }

    public void UnhideAllCharacters() => UnhideAllCharacters(skipBongoResume: false);

    private void UnhideAllCharacters(bool skipBongoResume)
    {
        if (!IsAllHidden) return;
        IsAllHidden = false;

        bool shouldRecreateBongo = _bongoNeedsRecreateAfterHidden;
        _bongoNeedsRecreateAfterHidden = false;

        CrashLogger.Info(
            $"UnhideAllCharacters invoked. SkipBongoResume={skipBongoResume}, NeedsRecreate={shouldRecreateBongo}, Foreground={NativeMethods.GetForegroundWindowClassNameSafe()}, {FormatAllPetsDiagnosticSummary()}",
            "App.BossKey");

        if (_trayContextMenu != null && _unsealMenuItem != null && _unsealSeparator != null)
        {
            _trayContextMenu.Items.Remove(_unsealMenuItem);
            _trayContextMenu.Items.Remove(_unsealSeparator);
        }

        foreach (var instance in _instances.Values.ToList())
        {
            if (instance.Window.IsShuttingDown) continue;
            try
            {
                instance.Window.ShowPet();
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, $"App.UnhideAllCharacters.{instance.InstanceId}");
            }
        }

        if (!skipBongoResume)
        {
            try
            {
                if ((shouldRecreateBongo || _bongoWindow is { IsClosed: true }) && _settings.Bongo.IsEnabled)
                {
                    RecreateBongoWindow("UnhideAfterSuspendOrDisplayChange");
                    _bongoWindow?.ShowBongo();
                }
                else
                {
                    _bongoWindow?.ResumeFromBossKey();
                }
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "App.UnhideAllCharacters.Bongo");
            }
        }

        ClickThroughManager.Instance.ResumeHook();
        InteractionCoordinator.Instance.ResumeScanning();
        StartZOrderWatchdog();
        _hiddenSinceLocal = null;
        StopHiddenReminderTimer();
        CloseHiddenReminderIfOpen();
        _activityCoordinator?.ExitBossKeyPause();
    }

    private void PopulateBongoSkinsMenu(MenuItem parent)
    {
        parent.DropDownItems.Clear();
        if (_bongoSkinManager == null || _bongoWindow == null) return;

        var skins = _bongoSkinManager.DiscoverSkins();
        foreach (var skin in skins)
        {
            var item = new MenuItem(skin.DisplayName)
            {
                CheckOnClick = true,
                Checked = string.Equals(skin.Key, _settings.Bongo.CurrentSkinKey, StringComparison.OrdinalIgnoreCase)
            };
            string k = skin.Key;
            item.Click += (_, _) =>
            {
                _bongoWindow.ApplySkin(k);
                _settings.Bongo.CurrentSkinKey = k;
                SaveSettingsSafe();
                PopulateBongoSkinsMenu(parent);
                ScheduleAutoSave();
            };
            parent.DropDownItems.Add(item);
        }
    }

    public static void HideAllCharactersStatic() => (Current as App)?.HideAllCharacters();
    public static void UnhideAllCharactersStatic() => (Current as App)?.UnhideAllCharacters();

    private BongoProfileState? CaptureBongoProfileState()
    {
        if (_bongoWindow == null || !_settings.Bongo.IsEnabled) return null;
        return new BongoProfileState
        {
            IsEnabled = _settings.Bongo.IsEnabled,
            SkinKey = _settings.Bongo.CurrentSkinKey,
            PositionX = _bongoWindow.SafeLeft,
            PositionY = _bongoWindow.SafeTop,
            Scale = double.IsFinite(_settings.Bongo.Scale) ? _settings.Bongo.Scale : 1.0,
            IsLocked = _settings.Bongo.IsLocked,
            ClickThrough = _settings.Bongo.ClickThrough,
            DialogueText = _settings.Bongo.DialogueText,
            DialogueAlignment = _settings.Bongo.DialogueAlignment,
            DialogueFontSize = _settings.Bongo.DialogueFontSize,
            AlwaysShowBubble = _settings.Bongo.AlwaysShowBubble,
            DialogueImageMaxWidth = _settings.Bongo.DialogueImageMaxWidth,
            DialogueImageMaxHeight = _settings.Bongo.DialogueImageMaxHeight
        };
    }

    private void RestoreBongoProfile(BongoProfileState? bongoState)
    {
        if (bongoState == null) return;

        _settings.Bongo.IsEnabled = bongoState.IsEnabled;
        _settings.Bongo.CurrentSkinKey = bongoState.SkinKey;
        _settings.Bongo.Scale = double.IsFinite(bongoState.Scale) ? Math.Clamp(bongoState.Scale, 0.2, 4.0) : 1.0;
        _settings.Bongo.PositionX = double.IsFinite(bongoState.PositionX) ? bongoState.PositionX : -1;
        _settings.Bongo.PositionY = double.IsFinite(bongoState.PositionY) ? bongoState.PositionY : -1;
        _settings.Bongo.IsLocked = bongoState.IsLocked;
        _settings.Bongo.ClickThrough = bongoState.ClickThrough;
        _settings.Bongo.DialogueText = string.IsNullOrWhiteSpace(bongoState.DialogueText) ? null : bongoState.DialogueText.Trim();
        _settings.Bongo.DialogueAlignment = string.IsNullOrWhiteSpace(bongoState.DialogueAlignment) ? "Center" : bongoState.DialogueAlignment;
        _settings.Bongo.DialogueFontSize = bongoState.DialogueFontSize > 0 ? Math.Clamp(bongoState.DialogueFontSize, 9.0, 36.0) : 13.0;
        _settings.Bongo.DialogueImageMaxWidth = bongoState.DialogueImageMaxWidth > 0 ? bongoState.DialogueImageMaxWidth : 260.0;
        _settings.Bongo.DialogueImageMaxHeight = bongoState.DialogueImageMaxHeight > 0 ? bongoState.DialogueImageMaxHeight : 200.0;
        _settings.Bongo.AlwaysShowBubble = bongoState.AlwaysShowBubble;

        // ponytail: always recreate BongoWindow on profile restore; in-place fallback had no callers
        RecreateBongoWindow("RestoreBongoProfile");
        if (_bongoWindow == null) return;

        if (_settings.Bongo.IsEnabled)
        {
            _bongoWindow.ShowBongo();
        }
        else
        {
            _bongoWindow.HideBongo();
        }

        if (_toggleBongoItem != null)
        {
            _toggleBongoItem.Checked = _settings.Bongo.IsEnabled;
        }
        if (_clickThroughBongoItem != null)
        {
            _clickThroughBongoItem.Checked = _settings.Bongo.ClickThrough;
        }
    }

    // 匯入與還原自動存檔共用：清空場上角色後依 profile 重建，期間暫停全域 Hook 避免滑鼠卡頓
    private void ReplaceSceneWithProfile(PetProfile profile, bool createBackup = true)
    {
        bool skippedBongoResume = false;
        if (IsAllHidden)
        {
            skippedBongoResume = profile.BongoState != null;
            UnhideAllCharacters(skipBongoResume: skippedBongoResume);
        }

        bool bongoRestored = false;
        try
        {
            _isRestoringProfile = true;
            _activityCoordinator?.BeginProfileRestore();
            _globalKeyboardHook?.Stop(force: true);
            _globalMouseHook?.Stop(force: true);
            ClickThroughManager.Instance.PauseHook();

            KickAllCharacters();

            double screenWidth = SystemParameters.PrimaryScreenWidth;
            int minX = 50;
            int maxX = Math.Max(minX, (int)screenWidth - 200);

            foreach (var charItem in profile.Characters)
            {
                if (string.IsNullOrWhiteSpace(charItem.CharacterName)) continue;
                double randomX = Random.Shared.Next(minX, maxX);
                SpawnCharacter(charItem.CharacterName, randomX, charItem);
            }

            RestoreBongoProfile(profile.BongoState);
            bongoRestored = true;
        }
        finally
        {
            _isRestoringProfile = false;
            if (skippedBongoResume && !bongoRestored && !IsAllHidden)
            {
                _bongoWindow?.ResumeFromBossKey();
            }
            if (!IsAllHidden && _hasCompletedStartup)
            {
                ClickThroughManager.Instance.ResumeHook();
                if (_settings.Bongo.IsEnabled && _bongoWindow != null && _bongoWindow.IsVisible)
                {
                    if (_globalKeyboardHook is { IsActive: false }) _globalKeyboardHook.Start();
                    if (_globalMouseHook is { IsActive: false }) _globalMouseHook.Start();
                }
            }
            _activityCoordinator?.EndProfileRestore();
        }

        // 還原期間 ScheduleAutoSave 被擋下、dirty 不會設起，必須 force；放在 finally 外，中途丟例外時不會用半套場景覆寫存檔
        SaveAutoSaveProfile(force: true, createBackup: createBackup);
    }

    private void ExportProfile()
    {
        if (_instances.Count == 0 && (_bongoWindow == null || !_settings.Bongo.IsEnabled))
        {
            if (EnableWindowsNotifications)
            {
                _trayIcon?.ShowBalloonTip(1500, "匯出提示", "目前沒有任何角色可以匯出！", ToolTipIcon.Info);
            }
            else
            {
                System.Windows.MessageBox.Show(
                    "目前沒有任何角色可以匯出！",
                    "匯出提示",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            return;
        }

        using var saveDialog = new System.Windows.Forms.SaveFileDialog
        {
            Title = "匯出角色配置",
            Filter = "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*",
            FileName = "chiikawapet_profile.json",
            DefaultExt = "json",
            AddExtension = true
        };

        System.Windows.Forms.DialogResult saveResult;
        using (BeginEditingDialogScope())
        {
            saveResult = saveDialog.ShowDialog();
        }

        if (saveResult != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        try
        {
            var profile = new PetProfile
            {
                Version = 1,
                Characters = new List<CharacterProfileItem>(),
                BongoState = CaptureBongoProfileState()
            };

            foreach (var instance in _instances.Values)
            {
                profile.Characters.Add(instance.Window.ToProfileItem());
            }

            ProfileManager.SaveToFile(saveDialog.FileName, profile);

            string bongoMsg = profile.BongoState != null ? "（含 Bongo 打字pet）" : string.Empty;
            string msg = $"成功匯出 {profile.Characters.Count} 個角色配置{bongoMsg}！";
            if (EnableWindowsNotifications)
            {
                _trayIcon?.ShowBalloonTip(1500, "匯出成功", msg, ToolTipIcon.Info);
            }
            else
            {
                System.Windows.MessageBox.Show(
                    msg,
                    "匯出成功",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"匯出失敗：{ex.Message}",
                "錯誤",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private void ImportProfile()
    {
        using var openDialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = "匯入角色配置",
            Filter = "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*",
            FileName = "chiikawapet_profile.json",
            DefaultExt = "json"
        };

        System.Windows.Forms.DialogResult openResult;
        using (BeginEditingDialogScope())
        {
            openResult = openDialog.ShowDialog();
        }

        if (openResult != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        PetProfile? profile;
        try
        {
            profile = ProfileManager.LoadFromFile(openDialog.FileName);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"讀取檔案失敗：{ex.Message}",
                "錯誤",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            return;
        }

        if (profile == null || (profile.Characters.Count == 0 && profile.BongoState == null))
        {
            System.Windows.MessageBox.Show(
                "設定檔格式不正確或未包含任何角色資料！",
                "匯入失敗",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        _autoSaveLoadLocked = false;
        ReplaceSceneWithProfile(profile);

        string bongoMsg = profile.BongoState != null ? "（含 Bongo 打字pet）" : string.Empty;
        string msg = $"成功匯入 {profile.Characters.Count} 個角色{bongoMsg}！";
        if (EnableWindowsNotifications)
        {
            _trayIcon?.ShowBalloonTip(1500, "匯入成功", msg, ToolTipIcon.Info);
        }
        else
        {
            System.Windows.MessageBox.Show(
                msg,
                "匯入成功",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
        }
    }

    // 啟動時讀不到 settings.json，記憶體裡是預設值；整個 session 都不寫回，免得蓋掉磁碟上的累計統計
    private void SaveSettingsSafe(bool flushToDisk = true)
    {
        if (_settingsLoadLocked) return;
        SettingsManager.Save(_settings, flushToDisk: flushToDisk);
    }

    public void SaveAutoSaveProfile(bool force = false, bool flushToDisk = true, bool createBackup = true)
    {
        if (!_settings.AutoSaveProfile || !_hasCompletedStartup || _autoSaveLoadLocked) return;
        if (!_isAutoSaveDirty && !force) return;

        _autoSaveDebounceTimer?.Stop();

        try
        {
            var profile = new PetProfile
            {
                Version = 1,
                Characters = new List<CharacterProfileItem>(),
                BongoState = CaptureBongoProfileState()
            };

            foreach (var instance in _instances.Values)
            {
                profile.Characters.Add(instance.Window.ToProfileItem());
            }

            string autoSavePath = SettingsManager.GetAutoSaveProfilePath();
            ProfileManager.SaveToFile(autoSavePath, profile, flushToDisk: flushToDisk, createBackup: createBackup);
            _isAutoSaveDirty = false;
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.SaveAutoSaveProfile");
        }
    }

    public void ScheduleAutoSave()
    {
        if (_isRestoringProfile || !_settings.AutoSaveProfile) return;
        // 先記 dirty 再擋關機：關機若被其他程式取消，這段期間的變更仍會在下次存檔寫入
        _isAutoSaveDirty = true;
        if (IsShuttingDownOrSessionEnding) return;

        if (!_hasCompletedStartup || _autoSaveLoadLocked) return;

        if (_autoSaveDebounceTimer == null)
        {
            _autoSaveDebounceTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = AutoSaveDebounceInterval
            };
            _autoSaveDebounceTimer.Tick += (_, _) =>
            {
                _autoSaveDebounceTimer?.Stop();
                if (!IsShuttingDownOrSessionEnding && _isAutoSaveDirty)
                {
                    SaveAutoSaveProfile();
                }
            };
        }
        else
        {
            _autoSaveDebounceTimer.Stop();
        }

        _autoSaveDebounceTimer.Start();
    }

    private static void CleanupStalePersistenceTempFiles()
    {
        try
        {
            string? configDir = Path.GetDirectoryName(SettingsManager.GetAutoSaveProfilePath());
            if (string.IsNullOrEmpty(configDir)) return;

            var cleaned = SettingsManager.CleanupStaleTempFiles(configDir, "autosave_profile.json", "settings.json");
            foreach (var (fileName, length) in cleaned)
            {
                CrashLogger.Warn(
                    $"Cleaned up stale temp file from interrupted write: {fileName} ({length} bytes).",
                    "App.AutoSave");
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.CleanupStalePersistenceTempFiles");
        }
    }

    private static PetProfile? TryLoadBackupAutoSaveProfile(string autoSavePath, PersistenceLoadStatus primaryStatus)
    {
        string backupPath = ProfileManager.GetBackupFilePath(autoSavePath);
        if (!File.Exists(backupPath)) return null;

        var (backupProfile, backupStatus) = ProfileManager.LoadFromFileWithStatus(backupPath);
        if (backupStatus == PersistenceLoadStatus.Loaded &&
            backupProfile != null &&
            (backupProfile.Characters.Count > 0 || backupProfile.BongoState != null))
        {
            CrashLogger.Warn(
                $"AutoSave primary file was {primaryStatus}; falling back to rolling backup {backupPath} (Characters={backupProfile.Characters.Count}, HasBongo={backupProfile.BongoState != null}).",
                "App.AutoSave");
            return backupProfile;
        }

        return null;
    }

    public bool RestoreAutoSaveProfile(bool isManual = false)
    {
        string autoSavePath = SettingsManager.GetAutoSaveProfilePath();
        if (!File.Exists(autoSavePath))
        {
            CrashLogger.Warn($"AutoSave profile not found at {autoSavePath} (IsManual={isManual}).", "App.AutoSave");
            if (isManual)
            {
                if (EnableWindowsNotifications)
                {
                    _trayIcon?.ShowBalloonTip(1500, "還原提示", "目前沒有任何自動存檔記錄！", ToolTipIcon.Info);
                }
                else
                {
                    System.Windows.MessageBox.Show(
                        "目前沒有任何自動存檔記錄！",
                        "還原提示",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                }
            }
            return false;
        }

        PetProfile? profile;
        PersistenceLoadStatus loadStatus;
        try
        {
            (profile, loadStatus) = ProfileManager.LoadFromFileWithStatus(autoSavePath);
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "App.RestoreAutoSaveProfile");
            if (isManual)
            {
                System.Windows.MessageBox.Show(
                    $"讀取自動存檔失敗：{ex.Message}",
                    "錯誤",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
            }
            return false;
        }

        if (loadStatus == PersistenceLoadStatus.LockedOrIoError)
        {
            if (!isManual)
            {
                _autoSaveLoadLocked = true;
                _trayIcon?.ShowBalloonTip(5000, "自動存檔被鎖定", "自動存檔目前無法讀取，暫停自動存檔以免覆寫；稍後可從系統匣手動還原。", ToolTipIcon.Warning);
            }
            CrashLogger.Warn($"AutoSave profile locked/unreadable at {autoSavePath} (IsManual={isManual}); write-back protection enabled.", "App.AutoSave");
            if (isManual)
            {
                System.Windows.MessageBox.Show(
                    "自動存檔目前正被其他程式鎖定，無法讀取，請稍後再試！",
                    "讀取失敗",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
            return false;
        }

        if (loadStatus == PersistenceLoadStatus.Corrupt)
        {
            try
            {
                string backupPath = ProfileManager.BackupUnreadableFile(autoSavePath);
                CrashLogger.Warn($"AutoSave profile unreadable, backed up to {backupPath}.", "App.AutoSave");
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "App.RestoreAutoSaveProfile.Backup");
            }
        }

        bool restoredFromBackup = false;
        if (profile == null || (profile.Characters.Count == 0 && profile.BongoState == null))
        {
            if (loadStatus is PersistenceLoadStatus.Corrupt or PersistenceLoadStatus.Empty)
            {
                profile = TryLoadBackupAutoSaveProfile(autoSavePath, loadStatus);
                restoredFromBackup = profile != null;
            }
        }

        if (profile == null || (profile.Characters.Count == 0 && profile.BongoState == null))
        {
            CrashLogger.Warn($"AutoSave profile is empty or invalid at {autoSavePath} (IsManual={isManual}).", "App.AutoSave");
            if (isManual)
            {
                System.Windows.MessageBox.Show(
                    "自動存檔記錄為空或未包含任何角色！",
                    "還原提示",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            return false;
        }

        _autoSaveLoadLocked = false;

        bool wasAllHidden = IsAllHidden;
        CrashLogger.Info(
            $"RestoreAutoSaveProfile started. IsManual={isManual}, WasAllHidden={wasAllHidden}, Characters={profile.Characters.Count}, HasBongo={profile.BongoState != null}" +
            (isManual ? $", Foreground={NativeMethods.GetForegroundWindowClassNameSafe()}, {FormatAllPetsDiagnosticSummary()}" : string.Empty),
            "App.AutoSave");

        ReplaceSceneWithProfile(profile, createBackup: !restoredFromBackup);

        CrashLogger.Info(
            $"RestoreAutoSaveProfile completed. IsManual={isManual}, Bongo=({_bongoWindow?.FormatDiagnosticState() ?? "null"})",
            "App.AutoSave");

        if (isManual)
        {
            string bongoMsg = profile.BongoState != null ? "（含 Bongo 打字pet）" : string.Empty;
            string msg = $"成功從自動存檔恢復 {profile.Characters.Count} 個角色{bongoMsg}！";
            if (EnableWindowsNotifications)
            {
                _trayIcon?.ShowBalloonTip(1500, "恢復成功", msg, ToolTipIcon.Info);
            }
            else
            {
                System.Windows.MessageBox.Show(
                    msg,
                    "恢復成功",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
        }

        return true;
    }

    private void StartAutoSaveTimer()
    {
        _autoSaveTimer?.Stop();
        _autoSaveTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(60)
        };
        _autoSaveTimer.Tick += (_, _) =>
        {
            if (_settings.AutoSaveProfile && !IsShuttingDownOrSessionEnding && !IsAllHidden && _isAutoSaveDirty)
            {
                SaveAutoSaveProfile();
            }
        };
        _autoSaveTimer.Start();
    }

    private string FormatAllPetsDiagnosticSummary()
    {
        string charsSummary = _instances.Count == 0
            ? "none"
            : string.Join("; ", _instances.Values.Select(i => i.Window.FormatDiagnosticState()));
        string bongoSummary = _bongoWindow?.FormatDiagnosticState() ?? "null";
        return $"LiveCharacters={_instances.Count} [{charsSummary}], Bongo=({bongoSummary})";
    }

    private void BringAllPetsToFront(string reason)
    {
        if (_isShuttingDown) return;

        CrashLogger.Info(
            $"BringAllPetsToFront invoked ({reason}). IsAllHidden={IsAllHidden}, Foreground={NativeMethods.GetForegroundWindowClassNameSafe()}, {FormatAllPetsDiagnosticSummary()}",
            "App.ZOrder");

        if (IsAllHidden)
        {
            UnhideAllCharacters();
            return;
        }

        foreach (var instance in _instances.Values)
        {
            instance.Window.EnsureTopmostAndVisible(out _, forceRefresh: true);
        }

        if (_bongoWindow != null && _settings.Bongo.IsEnabled)
        {
            _bongoWindow.EnsureTopmostAndVisible(out _, forceRefresh: true);
        }
    }

    private void StartZOrderWatchdog()
    {
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended) return;

        if (_zOrderWatchdogTimer == null)
        {
            _zOrderWatchdogTimer = new System.Windows.Threading.DispatcherTimer(
                ZOrderWatchdogInterval,
                System.Windows.Threading.DispatcherPriority.Background,
                (_, _) => RunZOrderWatchdogTick(),
                Dispatcher);
        }

        if (!_zOrderWatchdogTimer.IsEnabled)
        {
            _zOrderWatchdogTimer.Start();
        }
    }

    private void StopZOrderWatchdog()
    {
        _zOrderWatchdogTimer?.Stop();
    }

    private void RunZOrderWatchdogTick()
    {
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _isRestoringProfile) return;
        if (_trayContextMenu is { Visible: true }) return;
        if (NativeMethods.IsForegroundWindowFullscreen(out _)) return;

        List<string>? recovered = null;

        foreach (var instance in _instances.Values)
        {
            if (instance.Window.EnsureTopmostAndVisible(out var reason, forceRefresh: false))
            {
                recovered ??= new List<string>(4);
                recovered.Add($"{instance.InstanceId}:{reason}");
            }
        }

        if (_bongoWindow != null && _settings.Bongo.IsEnabled &&
            _bongoWindow.EnsureTopmostAndVisible(out var bongoReason, forceRefresh: false))
        {
            recovered ??= new List<string>(4);
            recovered.Add($"bongo:{bongoReason}");
        }

        if (recovered is { Count: > 0 })
        {
            CrashLogger.Info(
                $"Z-order watchdog recovered {recovered.Count} window(s): [{string.Join(", ", recovered)}], Foreground={NativeMethods.GetForegroundWindowClassNameSafe()}",
                "App.ZOrderWatchdog");
        }
    }

    private void SayHi(string? specificInstanceId = null)
    {
        if (_instances.Count == 0)
        {
            if (EnableWindowsNotifications)
            {
                _trayIcon!.ShowBalloonTip(500, "等等！", "你還沒有生成任何角色！", ToolTipIcon.Info);
            }
            return;
        }

        CharacterInstanceData chosen;
        if (specificInstanceId != null && _instances.TryGetValue(specificInstanceId, out var targetInstance))
        {
            chosen = targetInstance;
        }
        else
        {
            var list = new List<CharacterInstanceData>(_instances.Values);
            chosen = list[Random.Shared.Next(list.Count)];
        }

        chosen.Window.ShowSpeechBubble();
        if (EnableWindowsNotifications && chosen.Window.HasCustomText)
        {
            string dialogueText = chosen.Window.CurrentDialogueText;
            _trayIcon!.ShowBalloonTip(500, $"{chosen.DisplayName} 說：", dialogueText, ToolTipIcon.Info);
        }
    }

    public static string GetCharacterDisplayName(string characterName) =>
        CharacterRegistry.GetDisplayName(characterName);

    public static string GetCharacterInstanceDisplayName(string characterName, int index) =>
        $"{GetCharacterDisplayName(characterName)} {index}";

    public static string GetAnimationDisplayName(string animName, string? characterName = null)
    {
        if (!string.IsNullOrEmpty(characterName) &&
            CharacterSpecificAnimationDisplayNames.TryGetValue(characterName, out var charDict) &&
            charDict.TryGetValue(animName, out var specificName))
        {
            return specificName;
        }

        return AnimationDisplayNames.TryGetValue(animName, out var name) ? name : animName;
    }

    private void OnWakeupSignaled(object? state, bool timedOut)
    {
        if (timedOut) return;

        Dispatcher.BeginInvoke(() =>
        {
            if (IsAllHidden)
            {
                UnhideAllCharacters();
            }
        });
    }

    internal static bool ShouldTriggerRecoveryForPowerBroadcast(int powerEvent) =>
        powerEvent is NativeMethods.PBT_APMRESUMEAUTOMATIC or NativeMethods.PBT_APMRESUMESUSPEND;

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        NativeMethods.InvalidatePhysicalVirtualScreenCache();
        SchedulePowerStateRecovery("SystemEvents.DisplaySettingsChanged");
    }

    private void OnPowerModeChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.Suspend)
        {
            EnterSystemSuspend("SystemEvents.PowerModeChanged (Suspend)");
        }
        else if (e.Mode == Microsoft.Win32.PowerModes.Resume)
        {
            ExitSystemSuspend("SystemEvents.PowerModeChanged (Resume)");
        }
    }

    private void OnSessionSwitch(object? sender, Microsoft.Win32.SessionSwitchEventArgs e)
    {
        if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock)
        {
            EnterSystemSuspend("SystemEvents.SessionSwitch (SessionLock)");
        }
        else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock)
        {
            ExitSystemSuspend("SystemEvents.SessionSwitch (SessionUnlock)");
        }
    }

    public void EnterSystemSuspend(string reason)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => EnterSystemSuspend(reason));
            return;
        }

        if (_isShuttingDown || _isSystemSuspended) return;
        _isSystemSuspended = true;
        if (IsAllHidden)
        {
            _bongoNeedsRecreateAfterHidden = true;
        }

        _resumeDelayTimer?.Stop();
        _resumeDelayTimer = null;
        _powerRecoveryDebounceTimer?.Stop();
        _powerRecoveryDebounceTimer = null;
        _powerRecoveryTimer?.Stop();
        _powerRecoveryTimer = null;

        CrashLogger.Info($"Entering system suspend quiescence: {reason}", "App.PowerState");

        foreach (var instance in _instances.Values)
        {
            instance.Window.PauseForSystemSuspend();
        }
        _bongoWindow?.PauseForSystemSuspend();
        _activityCoordinator?.EnterSystemSuspend();
        StopHiddenReminderTimer();
        CloseHiddenReminderIfOpen();
        CloseActiveNoticesIfOpen();

        StopZOrderWatchdog();
        ClickThroughManager.Instance.PauseHook();
        InteractionCoordinator.Instance.PauseScanning();
    }

    public void ExitSystemSuspend(string reason)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => ExitSystemSuspend(reason));
            return;
        }

        if (_isShuttingDown) return;

        if (!_isSystemSuspended)
        {
            SchedulePowerStateRecovery(reason);
            return;
        }

        _resumeDelayTimer?.Stop();
        _resumeDelayTimer = new System.Windows.Threading.DispatcherTimer(
            TimeSpan.FromMilliseconds(500),
            System.Windows.Threading.DispatcherPriority.Normal,
            (_, _) =>
            {
                _resumeDelayTimer?.Stop();
                _resumeDelayTimer = null;
                if (_isShuttingDown || !_isSystemSuspended) return;

                _isSystemSuspended = false;
                CrashLogger.Info($"Resuming from system suspend: {reason}", "App.PowerState");

                foreach (var instance in _instances.Values)
                {
                    instance.Window.ResumeFromSystemSuspend();
                }
                _bongoWindow?.ResumeFromSystemSuspend();

                if (!IsAllHidden)
                {
                    ClickThroughManager.Instance.ResumeHook();
                    InteractionCoordinator.Instance.ResumeScanning();
                    StartZOrderWatchdog();
                }
                else
                {
                    StartHiddenReminderTimer();
                    ScheduleHiddenReminderCheckAfterResume();
                }
                _activityCoordinator?.ExitSystemSuspend();

                RefreshAllVisualSurfaces(clampToScreen: true);
            },
            Dispatcher);
        _resumeDelayTimer.Start();
    }

    public static void SchedulePowerStateRecoveryStatic(string reason)
    {
        if (Current is App app)
        {
            app.SchedulePowerStateRecovery(reason);
        }
    }

    public void SchedulePowerStateRecovery(string reason)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => SchedulePowerStateRecovery(reason));
            return;
        }

        if (_isShuttingDown || _isSystemSuspended) return;

        if (IsAllHidden)
        {
            _bongoNeedsRecreateAfterHidden = true;
        }

        _pendingRecoveryReason = reason;
        if (_powerRecoveryDebounceTimer == null)
        {
            _powerRecoveryDebounceTimer = new System.Windows.Threading.DispatcherTimer(
                TimeSpan.FromMilliseconds(250),
                System.Windows.Threading.DispatcherPriority.Normal,
                (_, _) =>
                {
                    _powerRecoveryDebounceTimer?.Stop();
                    if (_isShuttingDown || _isSystemSuspended) return;

                    string triggerReason = _pendingRecoveryReason ?? "Unknown";
                    _pendingRecoveryReason = null;
                    CrashLogger.Info($"Display/Power recovery executed: {triggerReason}", "App.PowerRecovery");

                    RefreshAllVisualSurfaces(clampToScreen: true);

                    _powerRecoveryTimer?.Stop();
                    _powerRecoveryTimer = new System.Windows.Threading.DispatcherTimer(
                        TimeSpan.FromMilliseconds(500),
                        System.Windows.Threading.DispatcherPriority.Normal,
                        (_, _) =>
                        {
                            _powerRecoveryTimer?.Stop();
                            _powerRecoveryTimer = null;
                            if (!_isShuttingDown && !_isSystemSuspended)
                            {
                                RefreshAllVisualSurfaces(clampToScreen: true);
                            }
                        },
                        Dispatcher);
                    _powerRecoveryTimer.Start();
                },
                Dispatcher);
        }
        else
        {
            _powerRecoveryDebounceTimer.Stop();
        }

        _powerRecoveryDebounceTimer.Start();
    }

    public void RefreshAllVisualSurfaces(bool clampToScreen = false)
    {
        if (Dispatcher.CheckAccess())
        {
            foreach (var instance in _instances.Values)
            {
                instance.Window.RefreshVisualSurface(clampToScreen);
            }

            if (_bongoWindow != null && _settings.Bongo.IsEnabled && !IsAllHidden && !_isSystemSuspended)
            {
                _bongoWindow.RefreshVisualSurface(clampToScreen);
            }
        }
        else
        {
            Dispatcher.BeginInvoke(() => RefreshAllVisualSurfaces(clampToScreen));
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        bool allowShutdown = _shutdownCoordinator?.HandleQueryEndSession() ?? true;
        if (!allowShutdown)
        {
            e.Cancel = true;
            CrashLogger.Info(
                $"Session ending deferred by active editing/file dialog. Reason: {e.ReasonSessionEnding}",
                "App.OnSessionEnding");
            return;
        }

        CrashLogger.Info($"Session ending allowed. Reason: {e.ReasonSessionEnding}", "App.OnSessionEnding");
    }

    private void PerformShutdownAutoSave(string source)
    {
        _autoSaveDebounceTimer?.Stop();

        if (_settings.AutoSaveProfile && _hasCompletedStartup)
        {
            SaveAutoSaveProfile(force: true, flushToDisk: false);
            CrashLogger.Info(
                $"Shutdown autosave completed ({source}). Characters={_instances.Count}, HasBongo={_bongoWindow != null && _settings.Bongo.IsEnabled}",
                "App.AutoSave");
        }

        if (_bongoWindow != null)
        {
            try
            {
                _bongoWindow.SyncStateToConfig();
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "App.PerformShutdownAutoSave.SyncBongo");
            }
        }

        SaveSettingsSafe(flushToDisk: false);
    }

    private void PrepareWindowsForShutdown()
    {
        foreach (var instance in _instances.Values)
        {
            instance.Window.PreventUserClose = false;
        }

        if (_bongoWindow != null)
        {
            _bongoWindow.PreventUserClose = false;
        }
    }

    private void RequestCleanShutdown(string source)
    {
        if (_isShuttingDown) return;
        _isShuttingDown = true;
        _autoSaveDebounceTimer?.Stop();

        _shutdownCoordinator?.ClearBlockReason();
        _shutdownCoordinator?.EnsureShutdownAutoSave(source);
        PrepareWindowsForShutdown();

        ClickThroughManager.Instance.PauseHook();
        StopHiddenReminderTimer();
        CloseHiddenReminderIfOpen();
        CloseMorningGreetingIfOpen();
        CloseActiveNoticesIfOpen();
        CloseStatsDashboardIfOpen();
        _activityCoordinator?.Dispose();
        _activityCoordinator = null;
        _globalKeyboardHook?.Dispose();
        _globalKeyboardHook = null;
        _globalMouseHook?.Dispose();
        _globalMouseHook = null;

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
        }

        Shutdown();
    }

    private static string FormatDisplayTopologySummary()
    {
        try
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            double dipScale = CharacterWindow.GetDipScale();
            double dpiPercent = dipScale > 0 ? Math.Round(100.0 / dipScale) : 100.0;
            string monitors = string.Join(", ", screens.Select(s =>
                $"{(s.Primary ? "*" : "")}{s.Bounds.Left},{s.Bounds.Top} {s.Bounds.Width}x{s.Bounds.Height}"));
            return $"Displays={screens.Length} [{monitors}], SystemDpi={dpiPercent:0}%";
        }
        catch
        {
            return "Displays=Unknown";
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _isShuttingDown = true;
        _autoSaveDebounceTimer?.Stop();
        _autoSaveDebounceTimer = null;
        _autoSaveTimer?.Stop();
        _autoSaveTimer = null;
        _powerRecoveryDebounceTimer?.Stop();
        _powerRecoveryDebounceTimer = null;
        _powerRecoveryTimer?.Stop();
        _powerRecoveryTimer = null;
        _resumeDelayTimer?.Stop();
        _resumeDelayTimer = null;
        _zOrderWatchdogTimer?.Stop();
        _zOrderWatchdogTimer = null;
        _shutdownCoordinator?.ClearBlockReason();
        _shutdownCoordinator?.EnsureShutdownAutoSave("App.OnExit");
        PrepareWindowsForShutdown();

        try
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;
        }
        catch
        {
            // ignore
        }

        var uptime = DateTime.Now - _startupTime;
        CrashLogger.Info($"App exiting normally. ExitCode: {e.ApplicationExitCode}, Total Uptime: {uptime:d\\.hh\\:mm\\:ss}", "App.OnExit");

        if (_registeredWaitHandle != null)
        {
            try
            {
                _registeredWaitHandle.Unregister(null);
            }
            catch
            {
                // ignore
            }
            _registeredWaitHandle = null;
        }

        if (_wakeupEvent != null)
        {
            try
            {
                _wakeupEvent.Dispose();
            }
            catch
            {
                // ignore
            }
            _wakeupEvent = null;
        }

        if (_singleInstanceMutex != null)
        {
            try
            {
                _singleInstanceMutex.ReleaseMutex();
            }
            catch
            {
                // ignore
            }
            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }

        if (_displayPowerNotifyHandle != IntPtr.Zero)
        {
            try
            {
                NativeMethods.UnregisterPowerSettingNotification(_displayPowerNotifyHandle);
            }
            catch
            {
                // ignore
            }
            _displayPowerNotifyHandle = IntPtr.Zero;
        }

        if (_hotkeyHwndSource != null)
        {
            try
            {
                NativeMethods.UnregisterHotKey(_hotkeyHwndSource.Handle, HOTKEY_ID);
                _hotkeyHwndSource.RemoveHook(HotkeyWndProc);
                _hotkeyHwndSource.Dispose();
            }
            catch
            {
                // ignore
            }
            _hotkeyHwndSource = null;
        }

        if (_bongoWindow != null)
        {
            _bongoWindow.ForceClose();
            _bongoWindow = null;
        }

        StopHiddenReminderTimer();
        CloseHiddenReminderIfOpen();
        CloseMorningGreetingIfOpen();
        CloseActiveNoticesIfOpen();
        CloseStatsDashboardIfOpen();
        _activityCoordinator?.Dispose();
        _activityCoordinator = null;

        _globalKeyboardHook?.Dispose();
        _globalKeyboardHook = null;
        _globalMouseHook?.Dispose();
        _globalMouseHook = null;

        _aboutDialog?.Close();
        _aboutDialog = null;

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        base.OnExit(e);
    }

    private void ShowAboutDialog()
    {
        if (_aboutDialog != null)
        {
            if (_aboutDialog.WindowState == WindowState.Minimized)
            {
                _aboutDialog.WindowState = WindowState.Normal;
            }
            _aboutDialog.Activate();
            return;
        }

        _aboutDialog = new AboutDialog(AppVersionInfo.Current);
        _aboutDialog.Closed += (_, _) => _aboutDialog = null;
        _aboutDialog.Show();
        _aboutDialog.Activate();
    }

    private void SyncStatsTrayMenuState()
    {
        if (_toggleStatsPauseItem == null || _activityCoordinator == null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(SyncStatsTrayMenuState);
            return;
        }
        _toggleStatsPauseItem.Checked = _activityCoordinator.IsManuallyPaused;
        _toggleStatsPauseItem.Enabled = _settings.ActivityStats.IsEnabled;
    }

    private bool SetLaunchOnWindowsStartup(bool enabled)
    {
        if (_startupManager.SetEnabled(enabled, out string? errorMessage))
        {
            _settings.LaunchOnWindowsStartup = enabled;
            if (_launchOnStartupItem != null)
            {
                _launchOnStartupItem.Checked = enabled;
            }
            SaveSettingsSafe();
            return true;
        }

        bool actual = _startupManager.IsEnabled();
        _settings.LaunchOnWindowsStartup = actual;
        if (_launchOnStartupItem != null)
        {
            _launchOnStartupItem.Checked = actual;
        }

        System.Windows.MessageBox.Show(
            $"無法更新 Windows 開機啟動設定：{errorMessage ?? "權限不足或被系統原則阻擋"}",
            "開機啟動設定失敗",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return false;
    }

    private void ScheduleMorningGreetingIfNeeded()
    {
        if (_activityCoordinator == null) return;
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        if (!MorningGreetingBuilder.ShouldShowToday(_settings.ActivityStats, today))
        {
            return;
        }

        var delayTimer = new System.Windows.Threading.DispatcherTimer(
            TimeSpan.FromMilliseconds(1200),
            System.Windows.Threading.DispatcherPriority.Background,
            (s, _) =>
            {
                if (s is System.Windows.Threading.DispatcherTimer t) t.Stop();
                if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _activityCoordinator == null)
                {
                    return;
                }

                // Skip popup if user is currently in a fullscreen game or presentation
                var probe = new Win32SystemActivityProbe();
                if (probe.IsFullscreenActive())
                {
                    return;
                }

                MorningGreetingBuilder.MarkShownToday(_settings.ActivityStats, DateOnly.FromDateTime(DateTime.Today));
                SaveSettingsSafe();
                ShowMorningGreetingCard();
            },
            Dispatcher);
        delayTimer.Start();
    }

    private void ShowMorningGreetingCard()
    {
        if (_activityCoordinator == null || _isShuttingDown || IsAllHidden) return;
        CloseMorningGreetingIfOpen();

        _activityCoordinator.Flush();
        bool includeHolidays = _settings.ActivityStats.HealthReminders.EnableHolidayEasterEggs;
        var summary = MorningGreetingBuilder.Build(_activityCoordinator.Repository, DateTime.Now, includeHolidays);
        _morningGreetingWindow = new MorningGreetingWindow(summary, () => ShowStatsDashboard(initialTabIndex: 3));
        _morningGreetingWindow.Closed += (_, _) => _morningGreetingWindow = null;
        _morningGreetingWindow.Show();

        TryTriggerPetReaction(summary.PetSpeakerId, $"{summary.GreetingTitle}\n{summary.PetMessage}", 7000, "wave");
    }

    private void OnHealthReminderTriggered(ReminderNotification reminder)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnHealthReminderTriggered(reminder));
            return;
        }
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _activityCoordinator == null) return;

        ShowPetNotice(offset => PetNoticeWindow.CreateForReminder(
            reminder,
            onSnooze: () => _activityCoordinator?.SnoozeReminder(reminder.Kind, reminder.ProcessName, minutes: 15),
            onDismissToday: () => _activityCoordinator?.DismissReminderForToday(reminder.Kind, reminder.ProcessName),
            verticalOffset: offset));

        TryTriggerPetReaction(reminder.PetSpeakerId, $"{reminder.Title}\n{reminder.Message}", 7500, reminder.PreferredAnimation);
    }

    private void OnAchievementUnlocked(AchievementDefinition achievement)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnAchievementUnlocked(achievement));
            return;
        }
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _activityCoordinator == null) return;

        ShowPetNotice(offset => PetNoticeWindow.CreateForAchievement(
            achievement,
            onOpenAchievementsTab: () => ShowStatsDashboard(initialTabIndex: 4),
            verticalOffset: offset));

        TryTriggerPetReaction(achievement.SpeakerId, $"{achievement.BadgeEmoji} 成就解鎖：{achievement.Title}\n{achievement.UnlockMessage}", 7500, achievement.PreferredAnimation, maxPets: 3);
    }

    private void OnDailyMilestoneReached(DailyMilestoneNotification milestone)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnDailyMilestoneReached(milestone));
            return;
        }
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _activityCoordinator == null) return;

        TryTriggerPetReaction(milestone.SpeakerId, $"{milestone.Title}\n{milestone.Message}", 7000, milestone.PreferredAnimation, maxPets: 2);
    }

    private void OnEveningWrapUpDue()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnEveningWrapUpDue);
            return;
        }
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended || _activityCoordinator == null) return;

        EveningWrapUpBuilder.MarkShownToday(_settings.ActivityStats.HealthReminders, DateOnly.FromDateTime(DateTime.Today));
        SaveSettingsSafe();
        ShowEveningWrapUpCard();
    }

    private void ShowEveningWrapUpCard()
    {
        if (_activityCoordinator == null || _isShuttingDown || IsAllHidden || _isSystemSuspended) return;

        _activityCoordinator.Flush();
        var summary = EveningWrapUpBuilder.Build(
            _activityCoordinator.Repository,
            DateTime.Now,
            includeHolidays: _settings.ActivityStats.HealthReminders.EnableHolidayEasterEggs,
            newlyUnlockedCount: _activityCoordinator.NewlyUnlockedTodayCount);

        ShowPetNotice(offset => PetNoticeWindow.CreateForEveningWrapUp(
            summary,
            onOpenReportTab: () => ShowStatsDashboard(initialTabIndex: 3),
            verticalOffset: offset));

        TryTriggerPetReaction(summary.PetSpeakerId, $"{summary.Title}\n{summary.PetMessage}", 8000, "wave");
    }

    private void ShowPetNotice(Func<double, PetNoticeWindow> factory)
    {
        // Cap simultaneous notices at 3 so they never stack past the screen height
        while (_activeNotices.Count >= 3)
        {
            var oldest = _activeNotices[0];
            _activeNotices.RemoveAt(0);
            try { oldest.Close(); } catch { }
        }

        double offset = _activeNotices.Count * 165.0;
        var win = factory(offset);
        _activeNotices.Add(win);
        win.Closed += (_, _) => _activeNotices.Remove(win);
        win.Show();
    }

    private void CloseActiveNoticesIfOpen()
    {
        if (_activeNotices.Count == 0) return;
        foreach (var win in _activeNotices.ToList())
        {
            try { win.Close(); } catch { }
        }
        _activeNotices.Clear();
    }

    private bool TryTriggerPetReaction(string speakerId, string message, int durationMs, string? preferredAnimation, int maxPets = 1, bool ignoreSetting = false)
    {
        if (_isShuttingDown || IsAllHidden || _isSystemSuspended) return false;
        if (!ignoreSetting && !_settings.ActivityStats.HealthReminders.EnablePetReactions) return false;

        var candidates = _instances.Values
            .Where(i => !i.Window.IsShuttingDown && !i.Window.IsPetHidden && !i.Window.IsInteracting && !i.Window.AlwaysShowBubble)
            .OrderByDescending(i => string.Equals(i.CharacterKey, speakerId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (candidates.Count == 0) return false;

        int limit = Math.Clamp(maxPets, 1, candidates.Count);
        int reactedCount = 0;
        for (int idx = 0; idx < candidates.Count && reactedCount < limit; idx++)
        {
            if (candidates[idx].Window.TryShowReaction(message, durationMs, preferredAnimation))
            {
                reactedCount++;
            }
        }
        return reactedCount > 0;
    }

    private void PreviewPetReactionFromSettings()
    {
        if (IsAllHidden)
        {
            System.Windows.MessageBox.Show(
                "目前角色正處於「一鍵隱藏」狀態，請先解除封印再測試桌寵互動。",
                "測試桌寵互動",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        bool triggered = TryTriggerPetReaction(
            "chiikawa",
            "🐾 桌寵主動互動測試！\n達標、久坐提醒或成就解鎖時，我們會這樣出來幫你加油喔～",
            6000,
            "cheer",
            maxPets: 2,
            ignoreSetting: true);

        if (!triggered)
        {
            System.Windows.MessageBox.Show(
                "目前畫面上沒有可互動的桌寵（可能尚未生成角色，或所有角色皆開啟了永久對話框／正在互動中）。",
                "測試桌寵互動",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void CloseMorningGreetingIfOpen()
    {
        if (_morningGreetingWindow == null) return;
        try
        {
            _morningGreetingWindow.Close();
        }
        catch
        {
            // Ignore close errors during Boss Key or shutdown
        }
        _morningGreetingWindow = null;
    }

    private void StartHiddenReminderTimer()
    {
        if (_isShuttingDown || _isSystemSuspended || !IsAllHidden) return;
        if (_hiddenReminderTimer == null)
        {
            _hiddenReminderTimer = new System.Windows.Threading.DispatcherTimer(
                TimeSpan.FromMinutes(1),
                System.Windows.Threading.DispatcherPriority.Background,
                (_, _) => EvaluateHiddenReminder(),
                Dispatcher);
        }
        _hiddenReminderTimer.Start();
    }

    private void StopHiddenReminderTimer()
    {
        _hiddenReminderTimer?.Stop();
    }

    private void ScheduleHiddenReminderCheckAfterResume()
    {
        var delayTimer = new System.Windows.Threading.DispatcherTimer(
            TimeSpan.FromMilliseconds(1500),
            System.Windows.Threading.DispatcherPriority.Background,
            (s, _) =>
            {
                if (s is System.Windows.Threading.DispatcherTimer t) t.Stop();
                EvaluateHiddenReminder();
            },
            Dispatcher);
        delayTimer.Start();
    }

    private void EvaluateHiddenReminder()
    {
        if (_isShuttingDown || _isSystemSuspended || !IsAllHidden) return;
        DateTime now = DateTime.Now;
        if (!HiddenReminderPolicy.ShouldRemind(_settings.ActivityStats, IsAllHidden, _hiddenSinceLocal, now))
        {
            return;
        }

        var probe = new Win32SystemActivityProbe();
        if (probe.IsFullscreenActive())
        {
            return;
        }

        HiddenReminderPolicy.MarkRemindedToday(_settings.ActivityStats, DateOnly.FromDateTime(now));
        SaveSettingsSafe();

        TimeSpan elapsed = _hiddenSinceLocal.HasValue ? now - _hiddenSinceLocal.Value : TimeSpan.FromMinutes(_settings.ActivityStats.HiddenReminderDelayMinutes);
        ShowHiddenReminderCard(elapsed);
    }

    private void ShowHiddenReminderCard(TimeSpan hiddenDuration)
    {
        if (_isShuttingDown) return;
        CloseHiddenReminderIfOpen();

        _hiddenReminderWindow = new HiddenReminderWindow(hiddenDuration, () => UnhideAllCharacters());
        _hiddenReminderWindow.Closed += (_, _) => _hiddenReminderWindow = null;
        _hiddenReminderWindow.Show();
    }

    private void PreviewHiddenReminderCard()
    {
        ShowHiddenReminderCard(TimeSpan.FromMinutes(_settings.ActivityStats.HiddenReminderDelayMinutes));
    }

    private void CloseHiddenReminderIfOpen()
    {
        if (_hiddenReminderWindow == null) return;
        try
        {
            _hiddenReminderWindow.Close();
        }
        catch
        {
            // Ignore close errors during Boss Key, suspend, or shutdown
        }
        _hiddenReminderWindow = null;
    }

    private void ShowStatsDashboard(int? initialTabIndex = null)
    {
        if (_activityCoordinator == null) return;
        if (IsAllHidden)
        {
            UnhideAllCharacters();
        }

        if (_statsDashboardWindow != null)
        {
            if (_statsDashboardWindow.WindowState == WindowState.Minimized)
            {
                _statsDashboardWindow.WindowState = WindowState.Normal;
            }
            if (initialTabIndex.HasValue)
            {
                _statsDashboardWindow.SelectTab(initialTabIndex.Value);
            }
            _statsDashboardWindow.RefreshAllViews();
            _statsDashboardWindow.Activate();
            return;
        }

        _statsDashboardWindow = new StatsDashboardWindow(
            _activityCoordinator,
            () => SaveSettingsSafe(),
            getStartupEnabled: () => _startupManager.IsEnabled(),
            setStartupEnabled: SetLaunchOnWindowsStartup,
            previewMorningGreeting: ShowMorningGreetingCard,
            previewEveningWrapUp: ShowEveningWrapUpCard,
            previewHiddenReminder: PreviewHiddenReminderCard,
            previewPetReaction: PreviewPetReactionFromSettings);
        if (initialTabIndex.HasValue)
        {
            _statsDashboardWindow.SelectTab(initialTabIndex.Value);
        }
        _statsDashboardWindow.Closed += (_, _) => _statsDashboardWindow = null;
        _statsDashboardWindow.Show();
        _statsDashboardWindow.Activate();
    }

    private void CloseStatsDashboardIfOpen()
    {
        if (_statsDashboardWindow == null) return;
        try
        {
            _statsDashboardWindow.Close();
        }
        catch
        {
            // Ignore close errors during Boss Key or shutdown
        }
        _statsDashboardWindow = null;
    }

}
