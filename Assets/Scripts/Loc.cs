using System.Collections.Generic;
using UnityEngine;

namespace WildIsle
{
    public static class Loc
    {
        static Dictionary<string, string[]> map;
        public static string Lang = "ru";

        public static void Boot()
        {
            Lang = PlayerPrefs.GetString("wild_lang", "ru");
            if (map != null) return;
            map = new Dictionary<string, string[]>();
            Add("title", "JACK: WILD ISLE", "JACK: WILD ISLE", "JACK: WILD ISLE", "JACK: WILD ISLE");
            Add("sub", "Лагуна, которая помнит", "The lagoon that remembers", "Лагуна, яка пам'ятає", "覚えている潟");
            Add("new", "Новая игра", "New game", "Нова гра", "はじめから");
            Add("continue", "Продолжить", "Continue", "Продовжити", "つづきから");
            Add("google", "Google Play", "Google Play", "Google Play", "Google Play");
            Add("settings", "Настройки", "Settings", "Налаштування", "設定");
            Add("credits", "Авторы", "Credits", "Автори", "クレジット");
            Add("quit", "Выход", "Quit", "Вихід", "終了");
            Add("back", "Назад", "Back", "Назад", "戻る");
            Add("resume", "Продолжить", "Resume", "Продовжити", "再開");
            Add("menu", "В меню", "Main menu", "До меню", "メニュー");
            Add("loading", "Собираем лагуну", "Raising the lagoon", "Збираємо лагуну", "潟を起こしています");
            Add("health", "Здоровье", "Health", "Здоров'я", "体力");
            Add("hunger", "Голод", "Hunger", "Голод", "空腹");
            Add("thirst", "Жажда", "Thirst", "Спрага", "水分");
            Add("stamina", "Силы", "Stamina", "Сили", "スタミナ");
            Add("warmth", "Тепло", "Warmth", "Тепло", "体温");
            Add("day", "День", "Day", "День", "日");
            Add("attack", "Бить", "Hit", "Бити", "攻撃");
            Add("jump", "Прыжок", "Jump", "Стрибок", "ジャンプ");
            Add("use", "Взять", "Use", "Взяти", "使う");
            Add("build", "Строить", "Build", "Будувати", "建築");
            Add("craft", "Крафт", "Craft", "Крафт", "クラフト");
            Add("bag", "Сумка", "Bag", "Сумка", "荷物");
            Add("journal", "Журнал", "Journal", "Журнал", "日誌");
            Add("cook", "Жарить", "Cook", "Смажити", "焼く");
            Add("fish", "Рыба", "Fish", "Риба", "釣り");
            Add("sleep", "Спать", "Sleep", "Спати", "眠る");
            Add("place", "Поставить", "Place", "Поставити", "置く");
            Add("rotate", "Поворот", "Rotate", "Поворот", "回転");
            Add("cancel", "Отмена", "Cancel", "Скасувати", "取消");
            Add("close", "Закрыть", "Close", "Закрити", "閉じる");
            Add("lang", "Язык", "Language", "Мова", "言語");
            Add("quality", "Графика", "Graphics", "Графіка", "画質");
            Add("q0", "Бережно", "Low", "Ощадно", "低");
            Add("q1", "Лагуна", "Medium", "Лагуна", "中");
            Add("q2", "Полная", "High", "Повна", "高");
            Add("dead", "Лагуна забрала тебя", "The lagoon took you", "Лагуна забрала тебе", "潟に還った");
            Add("respawn", "Открыть глаза", "Open your eyes", "Розплющити очі", "目を開ける");
            Add("need", "Не хватает", "Need", "Не вистачає", "足りない");
            Add("signed", "Вход выполнен", "Signed in", "Вхід виконано", "サインイン済み");
            Add("local", "Локальное сохранение", "Local save", "Локальне збереження", "ローカルセーブ");
            Add("cloud", "Облако", "Cloud", "Хмара", "クラウド");
            Add("nosave", "Сохранения нет", "No save yet", "Збереження немає", "セーブなし");
            Add("hook", "Клюнуло", "Bite", "Клювало", "ヒット");
            Add("end_ship", "Ждать корабль", "Wait for the ship", "Чекати корабель", "船を待つ");
            Add("end_stay", "Остаться хранителем", "Stay as keeper", "Лишитися хранителем", "島に残る");
            Add("end_ship_body", "На рассвете в полосе тумана загорается чужой огонь. Ты поднимаешь факел. Корабль отвечает.", "At dawn a foreign light answers your fire. You raise a torch. The ship answers.", "На світанку в смузі туману спалахує чуже світло. Корабель відповідає.", "夜明け、霧の向こうの光が応えた。");
            Add("end_stay_body", "Корабль уходит за горизонт. Лагуна остаётся твоей. Волки знают твоё имя.", "The ship slips under the horizon. The lagoon stays yours. The wolves know your name.", "Корабель зникає за обрієм. Лагуна лишається твоєю.", "船は水平線の向こうへ。潟はあなたのまま。");
            Add("item_wood", "Дерево", "Wood", "Деревина", "木");
            Add("item_stone", "Камень", "Stone", "Камінь", "石");
            Add("item_fiber", "Волокно", "Fiber", "Волокно", "繊維");
            Add("item_flint", "Кремень", "Flint", "Кремінь", "火打石");
            Add("item_berry", "Ягоды", "Berries", "Ягоди", "木の実");
            Add("item_coconut", "Кокос", "Coconut", "Кокос", "ココナッツ");
            Add("item_raw_meat", "Сырое мясо", "Raw meat", "Сире м'ясо", "生肉");
            Add("item_cooked_meat", "Жареное мясо", "Cooked meat", "Смажене м'ясо", "焼肉");
            Add("item_raw_fish", "Сырая рыба", "Raw fish", "Сира риба", "生魚");
            Add("item_cooked_fish", "Жареная рыба", "Cooked fish", "Смажена риба", "焼魚");
            Add("item_water", "Вода", "Water", "Вода", "水");
            Add("item_axe", "Топор", "Axe", "Сокира", "斧");
            Add("item_spear", "Копьё", "Spear", "Спис", "槍");
            Add("item_rod", "Удочка", "Rod", "Вудка", "釣竿");
            Add("item_bandage", "Повязка", "Bandage", "Пов'язка", "包帯");
            Add("item_radio", "Радио", "Radio", "Радіо", "無線");
            Add("j1", "Я очнулся на тёплом песке. Шторм забрал корабль, оставил имя и соль на губах. Если хочу дожить до ночи — нужен огонь и вода.", "I woke on warm sand. The storm took the ship and left salt on my lips. To see night through I need fire and water.", "Я отямився на теплому піску. Шторм забрав корабель. До ночі потрібні вогонь і вода.", "暖かい砂の上で目が覚めた。夜を越えるには火と水が要る。");
            Add("j2", "В роще стоит чужой шалаш. На пальмовом листе чужая рука: «Волки приходят, когда гаснет огонь. Святилище на пике берёт жареную рыбу».", "Someone else's lean-to stands in the grove. A note: wolves come when the fire dies. The peak shrine takes cooked fish.", "У гаю чужий намет. Записка: вовки приходять, коли гасне вогонь. Святилище на піку бере смажену рибу.", "林に誰かの小屋。火が消えると狼が来る。峰の祠は焼いた魚を求める。");
            Add("j3", "Первая ночь пройдена. Частокол помнит их когти. Я ещё здесь.", "The first night is behind me. The palisade remembers their claws. I am still here.", "Перша ніч позаду. Частокіл пам'ятає їхні кігті.", "最初の夜が終わった。柵には爪の跡。僕はまだここにいる。");
            Add("j4", "Я положил рыбу к каменному стражу. Ветер сменился. На востоке, за проливом, что-то отвечает светом.", "I laid the fish at the stone guardian. The wind turned. East, beyond the channel, something answers with light.", "Я поклав рибу кам'яному сторожу. На сході, за протокою, щось відповідає світлом.", "石の番人に魚を置いた。東の海峡の向こうが光で応える。");
            Add("j5", "На разбитой шлюпке восточного островка — корабельное радио. Ему нужна мачта, не молитва.", "On the broken launch of the eastern islet: a ship's radio. It wants a mast, not a prayer.", "На розбитій шлюпці східного острівця — корабельне радіо. Йому потрібна щогла.", "東の小島、壊れたボートに無線。祈りではなくマストが要る。");
            Add("j6", "Маяк горит. Лагуна больше не молчит.", "The beacon burns. The lagoon is no longer silent.", "Маяк горить. Лагуна більше не мовчить.", "灯台が燃えている。潟はもう黙っていない。");
            Add("offer_prompt", "Подношение святилищу", "Offer to the shrine", "Підношення святилищу", "祠に供える");
            Add("note_prompt", "Чужая записка", "A stranger's note", "Чужа записка", "誰かの書き置き");
            Add("radio_prompt", "Корабельное радио", "Ship radio", "Корабельне радіо", "船の無線");
            Add("spring_prompt", "Пить / набрать воду", "Drink / fill water", "Пити / набрати воду", "飲む / 水を汲む");
            Add("chest_prompt", "Северный сундук", "Northern chest", "Північна скриня", "北の箱");
            Add("fire_prompt", "Костёр", "Campfire", "Багаття", "焚き火");
            Add("tent_prompt", "Укрыться и спать", "Shelter and sleep", "Сховатися і спати", "休んで眠る");
            Add("boat_prompt", "Сесть в лодку", "Board the boat", "Сісти в човен", "舟に乗る");
            Add("leave_boat", "Сойти на берег", "Step ashore", "Зійти на берег", "岸に上がる");
            Add("storage_prompt", "Сундук", "Chest", "Скриня", "箱");
            Add("tower_prompt", "Зажечь маяк", "Light the beacon", "Запалити маяк", "灯台に火を");
            Add("cred_body", "Джек — картограф, которого шторм оставил лагуне.\nМодели: Quaternius, CC0.\nПлагин: Google Play Games 2.3.0.\nДвижок: Unity 7000.0.0b1, URP.\nПакет: com.artemiev.jackwildisle  ·  1.0.0 (1)", "Jack is a cartographer the storm left to the lagoon.\nModels: Quaternius, CC0.\nPlugin: Google Play Games 2.3.0.\nEngine: Unity 7000.0.0b1, URP.\nPackage: com.artemiev.jackwildisle  ·  1.0.0 (1)", "Джек — картограф, якого шторм лишив лагуні.\nМоделі: Quaternius, CC0.\nUnity 7000.0.0b1, URP.\ncom.artemiev.jackwildisle · 1.0.0 (1)", "ジャックは嵐が潟に残した地図描き。\nモデル: Quaternius, CC0.\nUnity 7000.0.0b1。\ncom.artemiev.jackwildisle · 1.0.0 (1)");
        }

        static void Add(string key, string ru, string en, string uk, string ja)
        {
            map[key] = new[] { ru, en, uk, ja };
        }

        public static string T(string key)
        {
            Boot();
            string[] row;
            if (!map.TryGetValue(key, out row)) return key;
            int i = Lang == "en" ? 1 : Lang == "uk" ? 2 : Lang == "ja" ? 3 : 0;
            if (i < row.Length && !string.IsNullOrEmpty(row[i])) return row[i];
            return row[0];
        }

        public static string Item(string id)
        {
            return T("item_" + id);
        }

        public static void SetLang(string lang)
        {
            Lang = lang;
            PlayerPrefs.SetString("wild_lang", lang);
            PlayerPrefs.Save();
        }
    }
}
