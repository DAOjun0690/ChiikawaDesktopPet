// src/ChiikawaDesktopPet.Wpf/CharacterQuotes.cs
using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Wpf;

public static class CharacterQuotes
{
    private static readonly FrozenDictionary<string, string> DefaultQuotes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["chiikawa"] = "わ…！（哇…！）",
        ["hachiware"] = "なんとかなれーッ！（船到橋頭自然直！）",
        ["usagi"] = "ウラ！ヤハ！プルャ！",
        ["momonga"] = "褒めろッ！叱るな！（誇獎我！不准罵我！）",
        ["jokebear"] = "（微笑凝視）",
        ["loverabbit"] = "啾～❤️ 最喜歡你了！",
        ["lai"] = "Team Taiwan！台灣加油！",
        ["poro"] = "咕嚕嚕～❤️（吐舌頭嚼普羅點心）",
        ["pochita"] = "汪！汪！（鏈鋸引擎轟鳴運轉）",
        ["capoo"] = "肉肉！肉肉！（興奮扭動討肉吃）",
        ["chesthair_monkey"] = "吱吱！吱吱吱！（翻譯蒟蒻：救命／想吃香蕉）",
        ["chesthair_goblin"] = "嘎嘎！咕嚕嚕！（哥布林喵喵怪正在警戒中）",
        ["armi"] = "爛成一坨了...不想努力了 (躺平)",
        ["ketawan2"] = "汪！汪汪～！（興奮地搖著尾巴晃動）",
        ["sky_rapper"] = "BRO...（從天空中比出大拇指凝視著你）",
        ["shisa"] = "うれシーサー！（好開心獅薩！）",
        ["linedog"] = "汪汪！今天也要開開心心！（搖尾巴）",
        ["chesthair_emperor"] = "眾卿退朝吧！陪朕出去走走！",
        ["nailong"] = "我來啦～！肚子餓了！",
        ["chesthair_dog"] = "汪！汪汪！快點誇獎我！（熱情搖尾巴繞圈圈）",
        ["ditto"] = "……（軟Q黏人中，呆呆地盯著你看）(•‿•)",
        ["psyduck"] = "呱…？（抱著頭呆呆地望向遠方，腦筋轉個不停）",
        ["cinnamoroll"] = "キミのそばにいるよ。（我會在你身邊喔。）",
        ["brachio"] = "「我們是微小的存在，但這並不代表我們不重要。」（We are tiny, that doesn't mean we aren't important.）",
        ["kedaengee"] = "今天也辛苦了，一起撐到下班吧!",
        ["shark_sashimi"] = "鯊西米參上！餓了～快拿餅乾來，不然我要咬喵喵囉！"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static string GetDefaultQuote(string characterName) =>
        DefaultQuotes.TryGetValue(characterName, out var quote) ? quote : "嗨！";
}

