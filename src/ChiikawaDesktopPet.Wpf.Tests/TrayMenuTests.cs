// src/ChiikawaDesktopPet.Wpf.Tests/TrayMenuTests.cs
using System;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class TrayMenuTests
{
    [Theory]
    [InlineData("chiikawa", "Chiikawa (吉伊卡哇)")]
    [InlineData("hachiware", "Hachiware (小八貓)")]
    [InlineData("usagi", "Usagi (兔兔烏薩奇)")]
    [InlineData("momonga", "Momonga (小桃)")]
    [InlineData("shisa", "Shisa (獅薩)")]
    [InlineData("jokebear", "JokeBear")]
    [InlineData("loverabbit", "LOVE RABBIT")]
    [InlineData("lai", "總統-賴")]
    [InlineData("poro", "普羅 (Poro)")]
    [InlineData("pochita", "波奇塔 (Pochita)")]
    [InlineData("capoo", "貓貓蟲咖波 (Capoo)")]
    [InlineData("chesthair_monkey", "胸毛公寓 猴子朋友")]
    [InlineData("chesthair_goblin", "胸毛公寓 哥布林喵喵怪")]
    [InlineData("armi", "廢貓阿米 - 左手畫的")]
    [InlineData("ketawan2", "けたわん (Ketawan2)")]
    [InlineData("sky_rapper", "Sky Rapper (天空饒舌歌手)")]
    [InlineData("linedog", "線條小狗 (Maltese Puppy)")]
    [InlineData("chesthair_emperor", "LV.67 野生喵喵怪(屬性:皇上)")]
    [InlineData("nailong", "奶龍 (Nai Long)")]
    [InlineData("chesthair_dog", "LV.76 野生喵喵怪(屬性:狗狗)")]
    [InlineData("ditto", "精靈寶可夢 百變怪 (Ditto)")]
    [InlineData("psyduck", "精靈寶可夢 可達鴨 (Psyduck)")]
    [InlineData("cinnamoroll", "大耳狗喜拿 (Cinnamoroll)")]
    [InlineData("brachio", "怪怪綠色恐龍 (JOGUMAN 布拉基歐)")]
    [InlineData("kedaengee", "米糕狗 (Kedaengee)")]
    [InlineData("shark_sashimi", "鯊魚沙西米 (Shark Sashimi)")]
    public void GetCharacterDisplayName_KnownCharacter_ReturnsExpectedDisplayName(string key, string expectedDisplayName)
    {
        string displayName = App.GetCharacterDisplayName(key);
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Fact]
    public void GetCharacterDisplayName_UnknownCharacter_ReturnsKeyItself()
    {
        string displayName = App.GetCharacterDisplayName("custom_pet");
        Assert.Equal("custom_pet", displayName);
    }

    [Theory]
    [InlineData("walkleft", "向左走")]
    [InlineData("walkright", "向右走")]
    [InlineData("bounce", "原地彈跳")]
    [InlineData("dance", "狂歡跳舞")]
    [InlineData("eat", "吃拉麵")]
    [InlineData("cheer", "拍手歡呼")]
    [InlineData("heart", "發送愛心")]
    [InlineData("party", "派對狂歡")]
    [InlineData("chainsaw", "鏈鋸狂飆")]
    [InlineData("spin", "旋轉狂舞")]
    [InlineData("bark", "汪汪叫")]
    [InlineData("roar", "張大嘴怒吼")]
    [InlineData("thunder", "小雞觸電")]
    [InlineData("squeeze", "胖到溢出來")]
    [InlineData("worship", "膜拜香蕉")]
    [InlineData("keyboard", "狂敲鍵盤")]
    [InlineData("chair", "辦公椅狂飆")]
    [InlineData("smash", "鐵鎚砸手機")]
    [InlineData("error", "筆電報錯")]
    [InlineData("toilet", "馬桶滑手機")]
    [InlineData("swing", "藤蔓擺盪")]
    [InlineData("flat", "趴平融化")]
    [InlineData("scream", "驚嚇尖叫")]
    [InlineData("fine", "火海喝茶")]
    [InlineData("melt", "融化成史萊姆")]
    [InlineData("rich", "撒錢暴富")]
    [InlineData("muscle", "秀二頭肌")]
    [InlineData("laugh", "仰天狂笑")]
    [InlineData("pompom", "彩球應援")]
    [InlineData("sparkle", "水汪汪大眼")]
    [InlineData("yay", "好耶舉手")]
    [InlineData("wave", "揮手掰掰")]
    [InlineData("hug", "雙貓互蹭")]
    [InlineData("sit", "乖乖坐好")]
    [InlineData("dash", "急速橫移")]
    [InlineData("butt", "開心扭屁股")]
    [InlineData("isolated", "角落畫圈自閉")]
    [InlineData("shy", "害羞雙手摀臉")]
    [InlineData("hulahoop", "瘋狂搖呼拉圈")]
    [InlineData("towel", "雙手搓毛巾")]
    [InlineData("legcircle", "躺平雙腿畫圈")]
    [InlineData("sillydance", "魔性魔幻舞步")]
    [InlineData("lookup", "抬頭看上面")]
    [InlineData("music", "戴耳機聽音樂")]
    [InlineData("iine", "雙手比讚")]
    [InlineData("kusao", "魔性大笑(草)")]
    [InlineData("bro", "BRO兄弟深情")]
    [InlineData("smoke", "抽菸一服中")]
    [InlineData("explosion", "身後大爆炸")]
    [InlineData("money", "咬鈔票搖擺")]
    [InlineData("beer", "來喝一杯")]
    [InlineData("night", "晚安星空")]
    [InlineData("saikou", "太棒了最高")]
    [InlineData("shirankedo", "雖然我也不清楚啦")]
    [InlineData("study", "認真讀書考照")]
    [InlineData("ramen", "郎拉麵打工")]
    [InlineData("drink", "乾杯暢飲")]
    [InlineData("stamp", "朕已閱(玉璽)")]
    [InlineData("angry", "龍顏大怒")]
    [InlineData("panic", "來人護駕")]
    [InlineData("dismiss", "眾卿退朝")]
    [InlineData("lazy", "朕乏了")]
    [InlineData("suspicious", "總有小人害朕")]
    [InlineData("reward", "這個賞你")]
    [InlineData("read", "批閱奏摺")]
    [InlineData("inspect", "驚喜烤地瓜")]
    [InlineData("fly", "超人飛撲(我來啦)")]
    [InlineData("watermelon", "大口吃西瓜")]
    [InlineData("snort", "傲嬌轉身(哼)")]
    [InlineData("liondance", "新春舞獅(恭喜發財)")]
    public void GetAnimationDisplayName_KnownAnimation_ReturnsExpectedDisplayName(string key, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(key);
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Fact]
    public void GetAnimationDisplayName_UnknownAnimation_ReturnsKeyItself()
    {
        string displayName = App.GetAnimationDisplayName("fly_away");
        Assert.Equal("fly_away", displayName);
    }

    [Theory]
    [InlineData("swat", "報紙打狗勾 (啪啪啪)")]
    [InlineData("beat_combo", "打狗連環大戲 (挨打➔暴怒➔冒煙➔哭哭)")]
    [InlineData("tantrum", "暴躁踢腿抗議 (啊！啊！)")]
    [InlineData("fume", "頭頂冒煙 (生悶氣)")]
    [InlineData("cry", "委屈掉眼淚 (哭哭發抖)")]
    [InlineData("skid", "急煞剎車 (地面噴煙)")]
    [InlineData("resist", "全身抗拒 (拉牽繩拔河)")]
    [InlineData("knife", "叼菜刀 (我去去就回)")]
    [InlineData("praise", "快點誇獎我 (金星閃爍)")]
    [InlineData("galaxy", "宇宙思考 (眼神放空)")]
    [InlineData("work", "瘋狂敲鍵盤 (加班打字)")]
    [InlineData("melt", "營業疲勞 (融化趴平)")]
    [InlineData("sleep", "安穩蓋被被 (呼呼大睡)")]
    [InlineData("peek", "桌邊探頭 (暗中盯著你)")]
    [InlineData("fly", "披風超狗 (凌空滑翔)")]
    [InlineData("eat", "趴在碗前 (大吃特吃)")]
    [InlineData("roll", "瘋狂打滾 (Zoomies)")]
    [InlineData("beg", "我要摸摸 (揮手撒嬌)")]
    public void GetAnimationDisplayName_ChestHairDog_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "chesthair_dog");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("pikachu", "變身皮卡丘 (真假對望)")]
    [InlineData("pokeball", "伸手抓精靈球 (飛撲捕捉)")]
    [InlineData("heart", "抱著大愛心 (心動撒嬌)")]
    [InlineData("melt", "融化成史萊姆 (攤成一灘)")]
    [InlineData("sleep", "抱枕頭安穩睡覺 (呼呼大睡)")]
    [InlineData("cry", "瀑布大噴淚 (哇哇大哭)")]
    [InlineData("shiver", "瑟瑟發抖 (果凍冷顫)")]
    [InlineData("stretch", "萬歲大伸展 (手臂伸高高)")]
    [InlineData("sparkle", "崇拜星星眼 (金星閃爍)")]
    [InlineData("wave", "雙手熱情打招呼 (揮手嗨嗨)")]
    [InlineData("dance", "快樂扭扭舞 (搖擺律動)")]
    [InlineData("sing", "引吭高歌 (張大圓嘴大喊)")]
    [InlineData("giggle", "掩嘴偷笑 (羞怯扭動)")]
    [InlineData("clone", "影分身百變怪 (身後分裂)")]
    [InlineData("peek", "歪頭暗中觀察 (探頭看)")]
    [InlineData("squish", "像麻糬壓扁拉長 (軟Q變形)")]
    [InlineData("sigh", "吹泡泡放鬆 (呆呆嘆氣)")]
    [InlineData("sweat", "滿頭大汗三條線 (尷尬冒汗)")]
    [InlineData("mood", "晴雨雙重心情 (晴天雨天切換)")]
    [InlineData("grumpy", "憋氣忍耐生悶氣 (氣噗噗發抖)")]
    [InlineData("bye", "單手揮手掰掰 (優雅揮別)")]
    [InlineData("surprise", "嚇一大跳 (圓嘴O型震驚)")]
    [InlineData("bounce", "原地疑惑彈跳 (問號跳跳)")]
    [InlineData("waddle", "左右搖曳晃動 (果凍擺動)")]
    [InlineData("walkleft", "向左走 (果凍漫步)")]
    [InlineData("walkright", "向右走 (果凍漫步)")]
    public void GetAnimationDisplayName_Ditto_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "ditto");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("stare", "湊近呆呆凝視 (雙眼放空)")]
    [InlineData("thumbsup", "眨眼比讚 (閃亮登場)")]
    [InlineData("nod", "閉眼乖巧點頭 (了解了解)")]
    [InlineData("smirk", "眼神發亮偷瞄 (自信眨眼)")]
    [InlineData("wave", "搖擺揮手打招呼 (嗨嗨搖晃)")]
    [InlineData("bow", "鞠躬道歉 (低頭致意)")]
    [InlineData("party", "拉炮慶祝歡呼 (派對撒花)")]
    [InlineData("laugh", "仰天大笑 (開心拍腿)")]
    [InlineData("soulout", "靈魂出竅 (微笑內心崩潰)")]
    [InlineData("frizzy", "炸毛觸電 (呆毛炸開)")]
    [InlineData("gloom", "陰鬱縮角落 (畫圈圈發抖)")]
    [InlineData("sweat", "緊張冒冷汗 (手足無措)")]
    [InlineData("peek", "圓窗探頭偷看 (大眼逼近)")]
    [InlineData("cry", "趴地哭成淚海 (崩潰大哭)")]
    [InlineData("sing", "哼歌開心跳舞 (音符飄揚)")]
    [InlineData("headache", "抱頭頭痛煩惱 (腦筋轉不停)")]
    [InlineData("shy", "搓手手害羞 (緊張不安)")]
    [InlineData("shiver", "雙手摀嘴發抖 (驚嚇僵住)")]
    [InlineData("tumble", "往後翻滾跌倒 (四腳朝天)")]
    [InlineData("swim", "泡水沉浮冒泡 (只露呆毛)")]
    [InlineData("heart", "高舉大愛心 (滿滿愛意)")]
    [InlineData("cheer", "張嘴揮手歡呼 (大喊萬歲)")]
    [InlineData("psychic", "念力覺醒爆發 (藍光爆氣)")]
    [InlineData("slowpoke", "與呆呆獸對望 (雙呆發愣)")]
    [InlineData("walkleft", "向左走 (呆萌搖擺)")]
    [InlineData("walkright", "向右走 (呆萌搖擺)")]
    public void GetAnimationDisplayName_Psyduck_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "psyduck");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("yay", "耶～愛心歡呼 (開心飛撲)")]
    [InlineData("yahoo", "呀呼♪晴空飛翔 (雲朵漫遊)")]
    [InlineData("thanks", "謝謝♡微笑致謝 (比心搖擺)")]
    [InlineData("sorry", "對不起啦…低頭道歉 (垂耳委屈)")]
    [InlineData("pretty", "好看嗎？蝴蝶結裝扮 (俏皮歪頭)")]
    [InlineData("ok", "耳朵圈圈 OK (沒問題喔)")]
    [InlineData("window", "開窗打招呼 (請多多指教)")]
    [InlineData("coffee", "辛苦了♡咖啡廳端茶 (肉桂捲招待)")]
    [InlineData("sure", "好啊！開心點頭 (雙手合十)")]
    [InlineData("mocha", "不要這樣嘛～摩卡害羞 (跺腳扭動)")]
    [InlineData("congrats", "恭喜你！禮物盒驚喜 (拉花慶祝)")]
    [InlineData("wiggle", "好友貼貼扭動 (與戚風撒嬌)")]
    [InlineData("boom", "拍耳登場咚！(大耳震撼)")]
    [InlineData("nap", "呼嚕…趴墊打盹 (翻身賴床)")]
    [InlineData("wake", "蛤！睡夢驚醒 (彈跳起床)")]
    [InlineData("dream", "以上都是我夢到的 (賴床裝傻)")]
    [InlineData("march", "噠噠噠！好友列隊跑 (歡樂遊行)")]
    [InlineData("heartbreak", "心碎成片 (石化崩塌)")]
    [InlineData("onmyway", "馬上到喔！光速飛奔 (音速飛行)")]
    [InlineData("bike", "久等啦！加速騎腳踏車 (衝刺登場)")]
    [InlineData("skate", "雲朵滑板特技 (帥氣騰空)")]
    [InlineData("faint", "虛脫昏倒… (無力滾走)")]
    [InlineData("stack", "好友疊羅漢 (全家福疊疊樂)")]
    [InlineData("prince", "小王子揮手 (皇冠閃亮亮)")]
    [InlineData("walkleft", "向左飛 (拍耳飄浮)")]
    [InlineData("walkright", "向右飛 (拍耳飄浮)")]
    public void GetAnimationDisplayName_Cinnamoroll_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "cinnamoroll");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("bouquet", "手捧黃花束 (溫柔送花微笑)")]
    [InlineData("heartpull", "胸口掏出愛心 (真心獻給你)")]
    [InlineData("texting", "滑手機傳愛心 (瘋狂發送愛意)")]
    [InlineData("balloon", "愛心氣球漂浮 (趴著被帶飛)")]
    [InlineData("punch", "一拳打穿大愛心 (直球暴擊)")]
    [InlineData("bubble", "吹出愛心氣球 (嘟嘴慢慢吹大)")]
    [InlineData("letter", "打開愛心卡片 (驚喜拆情書)")]
    [InlineData("loveframe", "愛心相框對望 (甜蜜貼貼)")]
    [InlineData("hugheart", "雙手緊抱大愛心 (滿滿愛意)")]
    [InlineData("lovehug", "張開雙手討抱抱 (周圍冒愛心)")]
    [InlineData("duo_run", "雙恐龍歡樂跳躍 (並肩向前跑)")]
    [InlineData("diplo_nod", "迪布羅微微點頭 (溫柔注視)")]
    [InlineData("sorry", "舉牌道歉 sorry (誠懇舉起牌子)")]
    [InlineData("basket", "裝滿一籃愛心 (迪布羅獻心)")]
    [InlineData("sitheart", "坐地接住愛心 (悄悄收進懷裡)")]
    [InlineData("cheers", "舉杯暢飲乾杯 (一起喝一杯)")]
    [InlineData("longhug", "伸長雙手大擁抱 (超長手臂環抱)")]
    [InlineData("diplo_calm", "迪布羅抱胸淡定 (閉眼沉思)")]
    [InlineData("hairflip", "飄逸秀髮回眸 (微風輕拂甩髮)")]
    [InlineData("goodnight", "蓋棉被互道晚安 (Good Night)")]
    [InlineData("grassdance", "草地牽手轉圈 (開心共舞)")]
    [InlineData("shockduo", "雙恐龍呆滯石化 (震驚淋雨)")]
    [InlineData("diplo_gasp", "迪布羅一臉驚訝 (嚇了一跳！)")]
    [InlineData("shock", "震驚呆住！！ (雙驚嘆號發愣)")]
    [InlineData("walkleft", "向左跳躍走 (呆萌小步跑)")]
    [InlineData("walkright", "向右跳躍走 (呆萌小步跑)")]
    public void GetAnimationDisplayName_Brachio_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "brachio");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("peace", "開心轉圈比耶 (元氣打招呼)")]
    [InlineData("sparkle", "舉手閃亮比讚 (自信滿滿！)")]
    [InlineData("rainbow", "腦袋開蓋冒彩虹 (靈感大爆發)")]
    [InlineData("note", "認真抄筆記 (火速紀錄重點)")]
    [InlineData("gohome", "好想回家 (腦中只有溫暖的家)")]
    [InlineData("bow", "90度誠懇鞠躬 (感謝／非常抱歉)")]
    [InlineData("polite", "職場假笑 (表面乖巧內心無言)")]
    [InlineData("cheer", "舉手歡呼轉圈 (太棒啦萬歲！)")]
    [InlineData("throw_badge", "怒摔識別證 (氣到臉紅不想幹了)")]
    [InlineData("sweat", "緊張爆汗坐地 (壓力山大發抖中)")]
    [InlineData("grumble", "內心崩潰碎念 (滿腦子亂碼消音)")]
    [InlineData("chair", "辦公椅沉思 (坐著轉椅發呆)")]
    [InlineData("panic", "抱頭崩潰發抖 (原地瑟瑟發抖)")]
    [InlineData("melt", "融化趴地大哭 (化作一灘淚海)")]
    [InlineData("peek", "辦公隔板偷看 (偷偷觀察同事)")]
    [InlineData("paperwork", "埋在文件堆哭泣 (公文永遠做不完)")]
    [InlineData("sit", "乖巧坐著晃動 (呆萌等待中)")]
    [InlineData("boba", "狂吸珍珠奶茶 (喝飲料補充能量)")]
    [InlineData("slump", "趴在筆電前放空 (電池耗盡軟爛中)")]
    [InlineData("typing", "含淚狂敲鍵盤 (流淚加班趕工中)")]
    [InlineData("clock", "盯著時鐘等下班 (時間怎麼過這麼慢)")]
    [InlineData("party", "彩帶撒花慶祝 (終於下班囉！)")]
    [InlineData("commute", "搭車通勤發呆 (望著窗外放空)")]
    [InlineData("knockout", "倒地陣亡流淚 (在打翻杯中斷電)")]
    [InlineData("walkleft", "向左搖擺走 (呆萌小步走)")]
    [InlineData("walkright", "向右搖擺走 (呆萌小步走)")]
    public void GetAnimationDisplayName_Kedaengee_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "kedaengee");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("bounce", "開心蹦跳 (高高躍起！)")]
    [InlineData("wave", "開心揮手 (元氣打招呼)")]
    [InlineData("hi", "安！打招呼 (抱著喵喵問好)")]
    [InlineData("hungry", "餓了討吃 (張大嘴喊餓了)")]
    [InlineData("want", "我要那個 (興奮指指點點)")]
    [InlineData("thanks", "趴地謝謝 (誠懇道謝)")]
    [InlineData("angry", "生氣咬喵喵 (氣噗噗啃咬)")]
    [InlineData("cry", "委屈爆哭 (淚流成河發抖)")]
    [InlineData("sleep", "晚安蓋被被 (鑽進小窩睡覺)")]
    [InlineData("phone", "躺床滑手機 (軟爛追劇中)")]
    [InlineData("eat", "狂啃餅乾 (大口吃掉餅乾)")]
    [InlineData("ok", "開心比 OK (沒問題交給我)")]
    [InlineData("roger", "敬禮收到 (收到！！馬上辦)")]
    [InlineData("hug", "抱住了～ (緊緊抱住喵喵)")]
    [InlineData("heart", "貼貼冒愛心 (頭頂喵喵超開心)")]
    [InlineData("burrow", "探頭偷看 (從被窩冒出來)")]
    [InlineData("poke", "戳戳喵喵 (調皮狂戳中)")]
    [InlineData("workhard", "辛苦了！ (元氣加油打氣)")]
    [InlineData("walkleft", "向左搖擺走 (圓滾滾小步走)")]
    [InlineData("walkright", "向右搖擺走 (圓滾滾小步走)")]
    public void GetAnimationDisplayName_SharkSashimi_ReturnsTraditionalChineseDisplayName(string animKey, string expectedDisplayName)
    {
        string displayName = App.GetAnimationDisplayName(animKey, "shark_sashimi");
        Assert.Equal(expectedDisplayName, displayName);
    }

    [Theory]
    [InlineData("chiikawa", 1, "Chiikawa (吉伊卡哇) 1")]
    [InlineData("chiikawa", 2, "Chiikawa (吉伊卡哇) 2")]
    [InlineData("lai", 3, "總統-賴 3")]
    [InlineData("capoo", 10, "貓貓蟲咖波 (Capoo) 10")]
    [InlineData("custom_pet", 5, "custom_pet 5")]
    public void GetCharacterInstanceDisplayName_FormatsExpectedInstanceName(string key, int index, string expectedDisplayName)
    {
        string instanceDisplayName = App.GetCharacterInstanceDisplayName(key, index);
        Assert.Equal(expectedDisplayName, instanceDisplayName);
    }

    [Fact]
    public void CharacterWindow_InstanceProperties_InitializeCorrectly()
    {
        var thread = new System.Threading.Thread(() =>
        {
            var window = new CharacterWindow("chiikawa", 3);
            Assert.Equal("chiikawa", window.CharacterName);
            Assert.Equal(3, window.InstanceIndex);
            Assert.Equal("Chiikawa (吉伊卡哇) 3", window.InstanceDisplayName);
            Assert.Equal("chiikawa_3", window.InstanceId);
            window.Close();
        });
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();
    }
}
