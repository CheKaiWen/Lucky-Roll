using System.Collections.Generic;

namespace LuckyNumber
{
    /// <summary>
    /// The black screen before each level, narrated in the level's own language. The facts follow
    /// Design/Collaboration/CUTSCENE_PROMPTS_FOR_CODEX.md and the sources noted in CLAUDE_STATUS.md.
    /// </summary>
    public static class LevelIntros
    {
        static readonly Dictionary<string, Dictionary<Language, string>> Texts = new Dictionary<string, Dictionary<Language, string>>
        {
            {
                "china", new Dictionary<Language, string>
                {
                    {
                        Language.Chinese,
                        "在这里,数字是有声音的。\n" +
                        "“八”听着像“发”,发财的发。二〇〇八年,北京奥运会就选在八月八日晚上八点零八分开幕。\n" +
                        "“四”听着像“死”,有的楼连四楼都不标。\n" +
                        "传说每到除夕,年兽就上岸害人。它怕红色、火光和响声,人们便贴红纸、挂灯笼、放鞭炮。\n" +
                        "老一辈这么传,信不信,各人自便。今夜,年兽又醒了。"
                    },
                    {
                        Language.English,
                        "Here, numbers have a sound.\n" +
                        "Eight, ba, sounds like fa, to prosper. The 2008 Beijing Olympics opened on August 8th, at 8:08 in the evening.\n" +
                        "Four, si, sounds like the word for death. Some buildings will not even label a fourth floor.\n" +
                        "Legend says a beast called the Nian came ashore every New Year's Eve. It feared red, firelight and noise, so people hung red paper and lanterns and lit firecrackers.\n" +
                        "That is what the old folks say. Believe it or not, as you like. Tonight, the Nian wakes again."
                    },
                    {
                        Language.Malay,
                        "Di sini, nombor ada bunyinya.\n" +
                        "Lapan, ba, berbunyi seperti fa, yang bermaksud makmur. Sukan Olimpik Beijing 2008 dibuka pada 8 Ogos, jam 8:08 malam.\n" +
                        "Empat, si, berbunyi seperti perkataan mati. Ada bangunan yang langsung tidak menanda tingkat empat.\n" +
                        "Menurut legenda, raksasa Nian naik ke darat setiap malam Tahun Baharu Cina. Ia takut warna merah, api dan bunyi bising, lalu orang menggantung kertas merah dan tanglung serta memasang mercun.\n" +
                        "Begitulah cerita orang tua-tua. Percaya atau tidak, terpulang. Malam ini, Nian bangun lagi."
                    },
                    {
                        Language.Japanese,
                        "ここでは、数字には音があります。\n" +
                        "八の読みは、富を意味する「発」に似ています。二〇〇八年の北京五輪は、八月八日の午後八時八分に開幕しました。\n" +
                        "四の読みは「死」に似ていて、四階の表示がない建物もあります。\n" +
                        "伝説では、大晦日になると獣の「年」が陸に上がってきました。赤い色、火の光、大きな音を恐れたので、人々は赤い紙を貼り、提灯を掛け、爆竹を鳴らしました。\n" +
                        "昔の人の言い伝えです。信じるかどうかは、あなた次第。今夜、年がまた目を覚まします。"
                    },
                    {
                        Language.Russian,
                        "Здесь у чисел есть голос.\n" +
                        "Восемь, ба, звучит как фа, что значит процветать. Олимпиада в Пекине открылась 8 августа 2008 года, в 8 часов 8 минут вечера.\n" +
                        "Четыре, сы, звучит как слово смерть. В некоторых домах даже не обозначают четвёртый этаж.\n" +
                        "По преданию, в канун Нового года на берег выходил зверь Нянь. Он боялся красного цвета, огня и шума, и люди вешали красную бумагу и фонари и взрывали хлопушки.\n" +
                        "Так говорят старики. Верить или нет, дело твоё. Сегодня ночью Нянь снова проснулся."
                    },
                    {
                        Language.Arabic,
                        "هنا للأرقام صوت.\n" +
                        "ثمانية، با، تشبه في النطق فا، أي الازدهار. وقد افتُتحت أولمبياد بكين 2008 في 8 أغسطس، الساعة 8:08 مساءً.\n" +
                        "أربعة، سي، تشبه كلمة الموت. بعض المباني لا تكتب الطابق الرابع أصلًا.\n" +
                        "تقول الأسطورة إن وحشًا يدعى نيان كان يصعد إلى البر كل ليلة رأس السنة. كان يخشى الأحمر والنار والضجيج، فعلق الناس الورق الأحمر والفوانيس وأشعلوا المفرقعات.\n" +
                        "هكذا يروي الكبار، صدّق أو لا تصدق. الليلة استيقظ نيان من جديد."
                    },
                    {
                        Language.Tamil,
                        "இங்கே எண்களுக்கு ஒலி உண்டு.\n" +
                        "எட்டு, பா, என்பது ஃபா போல ஒலிக்கும், அதன் பொருள் செழிப்பு. 2008 பெய்ஜிங் ஒலிம்பிக் ஆகஸ்ட் 8 அன்று இரவு 8:08 மணிக்குத் தொடங்கியது.\n" +
                        "நான்கு, சி, என்பது மரணம் என்ற சொல் போல ஒலிக்கும். சில கட்டிடங்களில் நான்காம் தளம் என்று எழுதுவதே இல்லை.\n" +
                        "புத்தாண்டு முன்னிரவில் நியான் என்ற மிருகம் கரைக்கு வந்ததாகப் புராணம் சொல்கிறது. அது சிவப்பு நிறம், நெருப்பு, சத்தம் ஆகியவற்றுக்கு அஞ்சியது. எனவே மக்கள் சிவப்புக் காகிதமும் விளக்குகளும் தொங்கவிட்டுப் பட்டாசு வெடித்தனர்.\n" +
                        "பெரியவர்கள் இப்படிச் சொல்கிறார்கள். நம்புவதும் நம்பாததும் உன் விருப்பம். இன்றிரவு நியான் மீண்டும் விழித்தது."
                    },
                }
            },
            {
                "vegas", new Dictionary<Language, string>
                {
                    {
                        Language.English,
                        "Nineteen thirty-one. Nevada made casino gambling legal, and this town was maybe five thousand people and a lot of dust.\n" +
                        "Roll two dice and seven shows up more than any other total. Six ways out of thirty-six. That's not magic, that's math.\n" +
                        "In the 1890s, a San Francisco mechanic named Charles Fey built a three-reel machine. Three bells paid the most. Now everybody dreams of triple seven.\n" +
                        "Thirteen? Some towers go straight from twelve to fourteen.\n" +
                        "And at the blackjack table, one card past twenty-one and you bust. Know when to stop, friend."
                    },
                    {
                        Language.Chinese,
                        "1931 年,内华达州让赌场合法化。那时这座城大概只有五千人,外加一堆沙子。\n" +
                        "掷两颗骰子,七出现得比任何点数都多,三十六种组合里占六种。这不是魔法,是数学。\n" +
                        "1890 年代,旧金山技师查尔斯·费造出一台三转轴机器,三个钟赔得最多。现在,人人都梦想三个七。\n" +
                        "十三?有些大楼从十二楼直接跳到十四楼。\n" +
                        "二十一点的牌桌上,多要一张牌,你就爆了。朋友,要知道什么时候该停手。"
                    },
                    {
                        Language.Malay,
                        "Tahun 1931. Nevada menghalalkan perjudian kasino, dan bandar ini cuma ada kira-kira lima ribu orang dan banyak debu.\n" +
                        "Baling dua dadu, dan tujuh muncul lebih kerap daripada jumlah lain. Enam cara daripada tiga puluh enam. Itu bukan sihir, itu matematik.\n" +
                        "Pada tahun 1890-an, seorang mekanik San Francisco bernama Charles Fey membina mesin tiga gelendong. Tiga loceng bayar paling banyak. Kini semua orang mengimpikan tiga angka tujuh.\n" +
                        "Tiga belas? Ada menara yang terus melompat dari tingkat dua belas ke empat belas.\n" +
                        "Di meja blackjack, lebih satu kad daripada dua puluh satu, dan kau tumbang. Tahu bila hendak berhenti, kawan."
                    },
                    {
                        Language.Japanese,
                        "一九三一年、ネバダ州はカジノ賭博を合法化しました。当時この町は、五千人ほどの人と砂ぼこりだけでした。\n" +
                        "サイコロを二つ振ると、七がいちばん多く出ます。三十六通りのうち六通り。魔法ではなく、数学です。\n" +
                        "一八九〇年代、サンフランシスコの機械工チャールズ・フェイが三リールの機械を作りました。鐘が三つそろうと最高の配当でした。今では誰もがスリーセブンを夢見ます。\n" +
                        "十三は?十二階から十四階へ飛ぶビルもあります。\n" +
                        "ブラックジャックでは、二十一を一枚超えたら負けです。やめ時を知りなさい、友よ。"
                    },
                    {
                        Language.Russian,
                        "Тысяча девятьсот тридцать первый. Невада разрешила азартные игры, а в этом городе было тысяч пять человек и много пыли.\n" +
                        "Брось две кости, и семёрка выпадет чаще всех. Шесть способов из тридцати шести. Это не магия, это математика.\n" +
                        "В 1890-х механик из Сан-Франциско Чарльз Фей построил автомат с тремя барабанами. Больше всего платили три колокола. Теперь все мечтают о трёх семёрках.\n" +
                        "Тринадцать? Некоторые башни сразу прыгают с двенадцатого на четырнадцатый.\n" +
                        "А за столом в блэкджек одна лишняя карта сверх двадцати одного, и ты погорел. Знай, когда остановиться, друг."
                    },
                    {
                        Language.Arabic,
                        "عام ألف وتسعمئة وواحد وثلاثين. شرّعت نيفادا القمار في الكازينوهات، وكانت هذه المدينة نحو خمسة آلاف نسمة وكثيرًا من الغبار.\n" +
                        "ارمِ نردين، وسيظهر السبعة أكثر من أي مجموع آخر. ست طرق من ست وثلاثين. هذا ليس سحرًا، بل رياضيات.\n" +
                        "في تسعينيات القرن التاسع عشر صنع ميكانيكي من سان فرانسيسكو اسمه تشارلز فاي آلة بثلاث بكرات، وكانت ثلاثة أجراس تدفع أعلى جائزة. الآن يحلم الجميع بثلاث سبعات.\n" +
                        "ثلاثة عشر؟ بعض الأبراج تقفز من الطابق الثاني عشر إلى الرابع عشر مباشرة.\n" +
                        "وعلى طاولة البلاك جاك، ورقة واحدة فوق الواحد والعشرين وتخسر كل شيء. اعرف متى تتوقف يا صديقي."
                    },
                    {
                        Language.Tamil,
                        "ஆயிரத்துத் தொள்ளாயிரத்து முப்பத்தொன்று. நெவாடா சூதாட்ட விடுதிகளைச் சட்டமாக்கியது. அப்போது இந்த நகரத்தில் சுமார் ஐயாயிரம் பேரும் நிறைய தூசியும் மட்டுமே இருந்தன.\n" +
                        "இரண்டு பகடைகளை உருட்டினால் மற்ற எந்தக் கூட்டுத்தொகையையும் விட ஏழு அதிகம் விழும். முப்பத்தாறில் ஆறு வழிகள். இது மாயம் அல்ல, கணக்கு.\n" +
                        "1890-களில் சான் பிரான்சிஸ்கோ இயந்திரவியலாளர் சார்லஸ் ஃபே மூன்று சக்கர இயந்திரத்தைச் செய்தார். மூன்று மணிகளுக்கே அதிகப் பரிசு. இப்போது எல்லோரும் மூன்று ஏழுகளைக் கனவு காண்கிறார்கள்.\n" +
                        "பதின்மூன்றா? சில கோபுரங்கள் பன்னிரண்டிலிருந்து நேராகப் பதினான்குக்குத் தாவுகின்றன.\n" +
                        "பிளாக்ஜாக் மேசையில் இருபத்தொன்றைத் தாண்டி ஒரு சீட்டு வந்தால் நீ காலி. எப்போது நிறுத்த வேண்டும் என்று தெரிந்துகொள், நண்பா."
                    },
                }
            },
            {
                "japan", new Dictionary<Language, string>
                {
                    {
                        Language.Japanese,
                        "旅の方、こんな山奥までようこそ。\n" +
                        "四は「し」、死を思わせる音。九は「く」、苦しみの苦です。四号室や九号室のない病院や宿もあるんです。\n" +
                        "反対に、七は縁起のいい数字とされることが多くて。七福神は、インドや中国から渡ってきた神さまも、日本の神さまも、ひとつの宝船に乗っています。\n" +
                        "大晦日の夜、多くのお寺では鐘を百八回つきます。人の煩悩は百八つあるといわれ、その音で取り除いていくのだそうです。\n" +
                        "でも、この山の鐘は、もう長いあいだ、誰にも鳴らせていません。"
                    },
                    {
                        Language.English,
                        "Traveller, welcome to these deep mountains.\n" +
                        "Four is shi, which sounds like death. Nine is ku, which sounds like suffering. Some hospitals and inns have no room four or room nine.\n" +
                        "Seven, on the other hand, is often seen as lucky. The Seven Lucky Gods, some from India and China and some from Japan, all sail on one treasure ship.\n" +
                        "On New Year's Eve, many temples ring their bells 108 times. It is said people carry 108 worldly desires, and the tolling clears them away.\n" +
                        "But the bell on this mountain... no one has been able to ring it for a long time."
                    },
                    {
                        Language.Chinese,
                        "旅人,欢迎来到这深山之中。\n" +
                        "四读作“shi”,让人想到死。九读作“ku”,是苦的音。有些医院和旅馆没有四号房和九号房。\n" +
                        "相反地,七常被看作吉利的数字。七福神里,有从印度、中国远渡而来的神明,也有日本的神明,同乘一艘宝船。\n" +
                        "除夕之夜,许多寺院会敲钟一百零八下。据说人有一百零八种烦恼,钟声会将它们除去。\n" +
                        "可是这座山的钟……已经很久没有人能敲响了。"
                    },
                    {
                        Language.Malay,
                        "Pengembara, selamat datang ke pergunungan ini.\n" +
                        "Empat disebut shi, bunyinya seperti mati. Sembilan disebut ku, bunyinya seperti derita. Ada hospital dan rumah penginapan yang tiada bilik empat atau sembilan.\n" +
                        "Tujuh pula sering dianggap bertuah. Tujuh Dewa Tuah, ada yang berasal dari India dan China, ada dari Jepun, semuanya belayar dalam satu kapal harta.\n" +
                        "Pada malam Tahun Baharu, banyak kuil membunyikan loceng 108 kali. Kata orang, manusia ada 108 nafsu duniawi, dan bunyi loceng menghapuskannya.\n" +
                        "Tetapi loceng di gunung ini... sudah lama tiada siapa mampu membunyikannya."
                    },
                    {
                        Language.Russian,
                        "Путник, добро пожаловать в эти глубокие горы.\n" +
                        "Четыре это си, похоже на смерть. Девять это ку, похоже на страдание. В некоторых больницах и гостиницах нет комнаты четыре и комнаты девять.\n" +
                        "А семёрку часто считают счастливой. Семь богов удачи, одни из Индии и Китая, другие из Японии, плывут на одном корабле сокровищ.\n" +
                        "В новогоднюю ночь во многих храмах бьют в колокол 108 раз. Говорят, у людей 108 мирских желаний, и звон их развеивает.\n" +
                        "Но колокол на этой горе... давно уже никто не может заставить его зазвучать."
                    },
                    {
                        Language.Arabic,
                        "أيها المسافر، مرحبًا بك في هذه الجبال العميقة.\n" +
                        "أربعة تُنطق شي، وتشبه كلمة الموت. وتسعة تُنطق كو، وتشبه كلمة العذاب. بعض المستشفيات والفنادق ليس فيها غرفة أربعة ولا غرفة تسعة.\n" +
                        "أما السبعة فكثيرًا ما تُعد رقمًا سعيدًا. آلهة الحظ السبعة، بعضها من الهند والصين وبعضها من اليابان، تبحر معًا في سفينة كنز واحدة.\n" +
                        "في ليلة رأس السنة تقرع معابد كثيرة أجراسها 108 مرات. يقال إن في الناس 108 رغبات دنيوية، وإن الرنين يزيلها.\n" +
                        "لكن جرس هذا الجبل... لم يقدر أحد على قرعه منذ زمن طويل."
                    },
                    {
                        Language.Tamil,
                        "பயணியே, இந்த அடர்ந்த மலைகளுக்கு வரவேற்கிறேன்.\n" +
                        "நான்கு என்பது ஷி, மரணம் போல ஒலிக்கும். ஒன்பது என்பது கு, துன்பம் போல ஒலிக்கும். சில மருத்துவமனைகளிலும் விடுதிகளிலும் நான்காம் அறையும் ஒன்பதாம் அறையும் இல்லை.\n" +
                        "ஏழு பெரும்பாலும் அதிர்ஷ்டமாகக் கருதப்படுகிறது. ஏழு அதிர்ஷ்டத் தெய்வங்கள், சிலர் இந்தியா, சீனாவிலிருந்தும் சிலர் ஜப்பானிலிருந்தும், ஒரே புதையல் கப்பலில் பயணிக்கிறார்கள்.\n" +
                        "புத்தாண்டு முன்னிரவில் பல கோயில்களில் மணி 108 முறை அடிக்கப்படுகிறது. மனிதர்களுக்கு 108 உலக ஆசைகள் உண்டு என்றும் மணியோசை அவற்றை நீக்கும் என்றும் சொல்வார்கள்.\n" +
                        "ஆனால் இந்த மலையின் மணியை... நீண்ட காலமாக யாராலும் ஒலிக்க வைக்க முடியவில்லை."
                    },
                }
            },
            {
                "malaysia", new Dictionary<Language, string>
                {
                    {
                        Language.Malay,
                        "Selamat datang ke kampung, nak. Duduk dulu.\n" +
                        "Orang Cina takut nombor empat, tapi ada orang Melayu kata lain pula. Empat bunyinya macam dapat. Bentuknya pun macam orang duduk bersila, tenang saja.\n" +
                        "Tujuh pula selalu kita jumpa dalam adat. Mandi bunga, misalnya, sering guna tujuh jenis bunga.\n" +
                        "Nombor sial? Dalam adat kita, tak ada satu nombor yang semua orang percaya. Tiga belas tu, ramai yang elak sebab cerita orang luar saja.\n" +
                        "Hati-hati, nak. Toyol suka main guli, dan malam ini Gergasi turun dari bukit."
                    },
                    {
                        Language.English,
                        "Welcome to the kampung, child. Sit down first.\n" +
                        "The Chinese fear the number four, but some Malays say otherwise. Empat, four, sounds like dapat, to receive. Its shape even looks like someone sitting cross-legged, at peace.\n" +
                        "Seven comes up often in our customs too. A traditional flower bath often uses seven kinds of flowers.\n" +
                        "Unlucky numbers? Our custom has no one number that everybody believes in. Thirteen, many avoid, but that story came from outside.\n" +
                        "Be careful, child. The toyol love their marbles, and tonight the Gergasi comes down from the hill."
                    },
                    {
                        Language.Chinese,
                        "孩子,欢迎来到村子,先坐下吧。\n" +
                        "华人怕四,但有些马来人的说法不一样。四叫 empat,听着像 dapat,就是“得到”。它的样子还像一个人盘腿安坐。\n" +
                        "七也常出现在我们的习俗里,比如传统花浴常用七种花。\n" +
                        "不吉利的数字?我们的习俗里,没有一个人人都信的数字。十三嘛,很多人会避开,不过那是外面传来的说法。\n" +
                        "小心啊,孩子。Toyol 爱玩弹珠,今晚巨人 Gergasi 要从山上下来了。"
                    },
                    {
                        Language.Japanese,
                        "村へようこそ。まあ、座りなさい。\n" +
                        "華人は四を恐れますが、マレー人の中には違うことを言う人もいます。四はエンパット、「得る」を意味するダパットに似た音です。形も、あぐらをかいて静かに座る人のようだといいます。\n" +
                        "七も私たちの習わしによく出てきます。伝統の花の沐浴では、七種類の花を使うことが多いのです。\n" +
                        "不吉な数字?私たちの習わしには、誰もが信じる数字はありません。十三を避ける人は多いですが、それは外から来た話です。\n" +
                        "気をつけて。トヨルはビー玉が大好きで、今夜はゲルガシが丘から下りてきます。"
                    },
                    {
                        Language.Russian,
                        "Добро пожаловать в кампунг, дитя. Сначала присядь.\n" +
                        "Китайцы боятся четвёрки, но некоторые малайцы говорят иначе. Эмпат, четыре, звучит как дапат, получать. И даже по форме похоже на человека, мирно сидящего со скрещёнными ногами.\n" +
                        "Семёрка тоже часто встречается в наших обычаях. Для цветочной ванны часто берут семь видов цветов.\n" +
                        "Несчастливые числа? В наших обычаях нет числа, в которое верили бы все. Тринадцати многие избегают, но эта история пришла извне.\n" +
                        "Будь осторожно, дитя. Тойолы любят шарики, а сегодня ночью с холма спускается Гергаси."
                    },
                    {
                        Language.Arabic,
                        "أهلًا بك في القرية يا صغيري. اجلس أولًا.\n" +
                        "يخشى الصينيون الرقم أربعة، لكن بعض الملايو يقولون غير ذلك. إمبات، أي أربعة، يشبه في نطقه دابات، أي نال. وشكله يشبه شخصًا يجلس متربعًا في سلام.\n" +
                        "والسبعة أيضًا تتكرر في عاداتنا. فحمام الزهور التقليدي كثيرًا ما يستعمل سبعة أنواع من الزهور.\n" +
                        "الأرقام المشؤومة؟ ليس في عاداتنا رقم واحد يؤمن به الجميع. الثلاثة عشر يتجنبها كثيرون، لكن تلك حكاية جاءت من الخارج.\n" +
                        "احذر يا صغيري. التويول يحبون الكرات الزجاجية، والليلة ينزل العملاق غيرغاسي من التل."
                    },
                    {
                        Language.Tamil,
                        "கிராமத்துக்கு வரவேற்கிறேன், குழந்தாய். முதலில் உட்கார்.\n" +
                        "சீனர்கள் நான்கு என்ற எண்ணுக்கு அஞ்சுவார்கள், ஆனால் சில மலாய்க்காரர்கள் வேறு விதமாகச் சொல்வார்கள். எம்பாட், நான்கு, டாபாட் போல ஒலிக்கும், அதன் பொருள் பெறுதல். அதன் வடிவமும் அமைதியாகச் சம்மணமிட்டு அமர்ந்த ஒருவரைப் போல இருக்கும்.\n" +
                        "ஏழும் எங்கள் வழக்கங்களில் அடிக்கடி வரும். மரபான மலர்க் குளியலில் பெரும்பாலும் ஏழு வகை மலர்கள் பயன்படும்.\n" +
                        "கெட்ட எண்களா? எங்கள் வழக்கத்தில் எல்லோரும் நம்பும் ஓர் எண் இல்லை. பதின்மூன்றைப் பலர் தவிர்ப்பார்கள், ஆனால் அந்தக் கதை வெளியிலிருந்து வந்தது.\n" +
                        "கவனமாக இரு, குழந்தாய். தொயோல்களுக்குக் கோலி பிடிக்கும், இன்றிரவு கெர்காசி மலையிலிருந்து இறங்கி வருகிறது."
                    },
                }
            },
            {
                "india", new Dictionary<Language, string>
                {
                    {
                        Language.Tamil,
                        "வா கண்ணு, படியில் உட்கார். கோலம் இன்னும் புதிதாக இருக்கிறது.\n" +
                        "தினமும் காலையில் பெண்கள் வாசலில் அரிசி மாவால் கோலம் போடுவார்கள். எறும்புகளும் பறவைகளும் அதைத் தின்னும், நாளை மீண்டும் போடுவோம்.\n" +
                        "திருமணத்துக்குப் பணம் கொடுக்கும்போது நூறு கொடுக்க மாட்டோம், நூற்றியொன்று கொடுப்போம். முழு எண் முடிந்துபோனது போலத் தோன்றும், அந்த ஒரு ரூபாய் இன்னும் வளரட்டும் என்று சொல்கிறது.\n" +
                        "நீ பாம்பு ஏணி என்று சொல்லும் ஆட்டம் இந்த மண்ணில் வளர்ந்தது, மோட்ச படம் என்ற பெயரில். ஏணி நல்ல செயல்கள், பாம்பு கெட்ட செயல்கள்.\n" +
                        "அந்தப் பழைய மரமா? அதில் ஒரு வேதாளம் தலைகீழாகத் தொங்குகிறது. கதை சொல்லி ஒரு கேள்வி கேட்கும். பதில் சொல்லும் முன் நன்றாக யோசி, கண்ணு."
                    },
                    {
                        Language.English,
                        "Come, kannu, sit on the step. The kolam is still fresh.\n" +
                        "Every morning, women draw it at the door in rice flour. The ants and the birds eat it, and tomorrow we draw it again.\n" +
                        "When we give money at a wedding, we do not give a hundred. We give a hundred and one. A round number feels finished, and that one rupee says: may it keep growing.\n" +
                        "The game you call Snakes and Ladders grew up on this soil, as Moksha Patam. Ladders for good deeds, snakes for bad ones.\n" +
                        "That old tree? A Vetala hangs in it, upside down. It tells a story and asks a question. Think well before you answer, kannu."
                    },
                    {
                        Language.Chinese,
                        "来,孩子,坐到门阶上来。这幅米粉画还是新的呢。\n" +
                        "每天清晨,女人们用米粉在门口画下它。蚂蚁和小鸟吃掉它,明天我们再画一遍。\n" +
                        "婚礼上送钱,我们不送一百,要送一百零一。整数听起来像到头了,多出来的那一卢比是在说:愿它继续增长。\n" +
                        "你们叫蛇梯棋的游戏,就是在这片土地上长大的,当时叫解脱棋(Moksha Patam)。梯子是善行,蛇是恶行。\n" +
                        "那棵老树?上面倒挂着一个毗陀罗。它会讲个故事,再问你一个问题。回答之前要想清楚,孩子。"
                    },
                    {
                        Language.Malay,
                        "Mari, kannu, duduk di tangga. Kolam ini masih baharu.\n" +
                        "Setiap pagi, kaum wanita melukisnya di muka pintu dengan tepung beras. Semut dan burung memakannya, dan esok kami melukis lagi.\n" +
                        "Kalau memberi wang di majlis perkahwinan, kami tidak beri seratus. Kami beri seratus satu. Nombor bulat terasa sudah tamat, dan satu rupee itu berkata: semoga terus bertambah.\n" +
                        "Permainan yang kamu panggil Ular dan Tangga membesar di tanah ini, dengan nama Moksha Patam. Tangga untuk perbuatan baik, ular untuk perbuatan buruk.\n" +
                        "Pokok tua itu? Seekor Vetala tergantung di situ, terbalik. Ia bercerita dan bertanya. Fikir baik-baik sebelum menjawab, kannu."
                    },
                    {
                        Language.Japanese,
                        "さあ、カンヌ、石段にお座り。コーラムはまだ描きたてだよ。\n" +
                        "毎朝、女たちは戸口に米の粉でこれを描くの。アリや鳥が食べてしまうから、明日また描くんだよ。\n" +
                        "結婚式でお金を包むとき、百は包まない。百一を包むの。切りのいい数は終わった感じがするから、その一ルピーが「まだ増えますように」と言っているんだよ。\n" +
                        "あなたたちが蛇と梯子と呼ぶ遊びは、モークシャ・パタムとしてこの土地で育ったの。梯子は善い行い、蛇は悪い行い。\n" +
                        "あの古い木かい?ヴェータラが逆さにぶら下がっているよ。物語を語って、問いかけてくる。答える前によく考えるんだよ、カンヌ。"
                    },
                    {
                        Language.Russian,
                        "Иди сюда, канну, садись на ступеньку. Колам ещё свежий.\n" +
                        "Каждое утро женщины рисуют его у порога рисовой мукой. Муравьи и птицы склюют его, а завтра мы нарисуем снова.\n" +
                        "На свадьбу мы не дарим сто. Мы дарим сто одну. Круглое число кажется законченным, а лишняя рупия говорит: пусть растёт дальше.\n" +
                        "Игра, которую ты зовёшь «Змеи и лестницы», выросла на этой земле и звалась Мокша Патам. Лестницы для добрых дел, змеи для дурных.\n" +
                        "Это старое дерево? На нём вниз головой висит Ветала. Расскажет историю и задаст вопрос. Хорошо подумай, прежде чем ответить, канну."
                    },
                    {
                        Language.Arabic,
                        "تعال يا صغيري، اجلس على العتبة. ما زال الكولام طازجًا.\n" +
                        "كل صباح ترسمه النساء عند الباب بدقيق الأرز. يأكله النمل والطيور، وغدًا نرسمه من جديد.\n" +
                        "حين نهدي مالًا في عرس لا نعطي مئة، بل مئة وواحدًا. الرقم المدور يبدو منتهيًا، وتلك الروبية الواحدة تقول: ليستمر في النمو.\n" +
                        "اللعبة التي تسميها السلالم والأفاعي نشأت في هذه الأرض باسم موكشا باتام. السلالم للأعمال الصالحة، والأفاعي للأعمال السيئة.\n" +
                        "تلك الشجرة العجوز؟ تتدلى منها فيتالا رأسها إلى الأسفل، تحكي قصة ثم تسأل سؤالًا. فكر جيدًا قبل أن تجيب يا صغيري."
                    },
                }
            },
            {
                "arabia", new Dictionary<Language, string>
                {
                    {
                        Language.Arabic,
                        "اقترب يا صديقي. في مقاهي دمشق القديمة كان الحكواتي يمسك الناس بكلمة واحدة، ليلة بعد ليلة.\n" +
                        "وشهرزاد سبقتنا جميعًا، حكت للملك شهريار ألف ليلة وليلة، وكانت تقف عند أشد لحظة في الحكاية، فيؤجل موتها إلى الغد.\n" +
                        "هنا الرقم الذي يحرسك هو الخمسة. يعلق كثيرون كفًا بخمس أصابع، ويقولون: خمسة في عينك، ليردوا عين الحسد.\n" +
                        "أي رقم مشؤوم؟ لا رقم واحدًا يخشاه الجميع. ما نخشاه ليس رقمًا، بل نظرة. والليلة استقرت العين على هذا السوق.\n" +
                        "احذر غيلان الطريق، واحذر ما يحترق داخل المصباح. العفريت لا يفي بوعد."
                    },
                    {
                        Language.English,
                        "Come closer, friend. In the old cafés of Damascus, a hakawati could hold a room with a single word, night after night.\n" +
                        "Scheherazade came before us all. She told King Shahryar stories for a thousand and one nights, stopping each dawn at the worst moment, so that he would let her live until the next.\n" +
                        "Here, the number that guards you is five. Many hang up a hand of five fingers and say khamsa fi ainak, five in your eye, to turn the evil eye away.\n" +
                        "Which number is unlucky? No one number that everybody fears. What we fear is not a number, it is a look. And tonight the Eye has settled on this bazaar.\n" +
                        "Beware the ghouls of the road, and what burns inside the lamp. An ifrit keeps no promises."
                    },
                    {
                        Language.Chinese,
                        "靠近些,朋友。在大马士革的老咖啡馆里,说书人一句话就能镇住满屋的人,一夜又一夜。\n" +
                        "山鲁佐德比我们都早。她给国王山鲁亚尔讲了一千零一夜的故事,每到天亮就停在最要紧的地方,好让国王留她活到下一夜。\n" +
                        "在这里,守护你的数字是五。许多人挂起五指手掌的护符,说一句 khamsa fi ainak,五指入你眼,把恶眼挡回去。\n" +
                        "哪个数字不吉利?没有一个人人都怕的数字。我们怕的不是数字,是目光。今夜,那只眼睛落在了这座集市上。\n" +
                        "小心路上的食尸鬼,也小心灯里烧着的东西。伊弗利特从不守信。"
                    },
                    {
                        Language.Malay,
                        "Mari dekat, kawan. Di kafe lama Damsyik, seorang hakawati boleh memukau seisi bilik dengan sepatah kata, malam demi malam.\n" +
                        "Scheherazade mendahului kami semua. Dia bercerita kepada Raja Shahryar selama seribu satu malam, berhenti setiap subuh pada saat paling genting, supaya raja membiarkannya hidup sehingga malam berikutnya.\n" +
                        "Di sini, nombor yang menjaga anda ialah lima. Ramai menggantung tangan lima jari dan berkata khamsa fi ainak, lima di matamu, untuk menolak mata jahat.\n" +
                        "Nombor mana yang sial? Tiada satu nombor yang semua orang takuti. Yang kami takuti bukan nombor, tetapi pandangan. Malam ini Mata itu hinggap di pasar ini.\n" +
                        "Awas ghoul di jalanan, dan awas apa yang menyala dalam pelita. Ifrit tidak pernah menepati janji."
                    },
                    {
                        Language.Japanese,
                        "もっと近くへ、友よ。ダマスカスの古いカフェでは、語り部ハカワーティーが一言で客を引きつけ、夜ごと語りました。\n" +
                        "シェヘラザードは私たちの大先輩です。シャフリヤール王に千一夜の物語を語り、夜明けごとに一番いいところで話を止めて、次の夜まで命をつないだのです。\n" +
                        "ここであなたを守る数字は五です。多くの人が五本指の手のお守りを掛け、ハムサ・フィ・アイナク、「お前の目に五本の指を」と唱えて邪視を払います。\n" +
                        "不吉な数字ですか?誰もが恐れる数字はありません。恐れるのは数字ではなく、視線です。今夜、あの目がこのバザールに留まりました。\n" +
                        "道のグールに気をつけなさい。ランプの中で燃えているものにも。イフリートは約束を守りません。"
                    },
                    {
                        Language.Russian,
                        "Подойди ближе, друг. В старых кафе Дамаска хакавати мог одним словом удержать целый зал, ночь за ночью.\n" +
                        "Шахерезада опередила нас всех. Она рассказывала царю Шахрияру истории тысячу и одну ночь и каждый рассвет обрывала на самом страшном месте, чтобы он оставил её в живых до следующей ночи.\n" +
                        "Здесь тебя хранит число пять. Многие вешают руку с пятью пальцами и говорят хамса фи айнак, пять тебе в глаз, чтобы отвести дурной глаз.\n" +
                        "Какое число несчастливое? Нет числа, которого боялись бы все. Мы боимся не числа, а взгляда. И сегодня Глаз остановился на этом базаре.\n" +
                        "Берегись дорожных гулей и того, что горит внутри лампы. Ифрит не держит слова."
                    },
                    {
                        Language.Tamil,
                        "அருகில் வா, நண்பா. டமாஸ்கஸின் பழைய தேநீர் கடைகளில் ஒரு ஹகவாத்தி ஒரே சொல்லால் முழு அறையையும் கட்டிப்போடுவார், இரவுதோறும்.\n" +
                        "ஷெஹரசாத் எங்கள் எல்லோருக்கும் முன்னவர். அவள் ஷஹ்ரியார் மன்னனுக்கு ஆயிரத்தொரு இரவுகள் கதை சொன்னாள், ஒவ்வொரு விடியலிலும் முக்கியமான இடத்தில் நிறுத்தினாள், அடுத்த இரவு வரை அவன் அவளை உயிரோடு விடுவதற்காக.\n" +
                        "இங்கே உன்னைக் காக்கும் எண் ஐந்து. பலர் ஐந்து விரல் கைச் சின்னத்தைத் தொங்கவிட்டு, கம்சா பி ஐனக், உன் கண்ணில் ஐந்து என்று சொல்லி, கண் திருஷ்டியை விரட்டுவார்கள்.\n" +
                        "எந்த எண் கெட்டது? எல்லோரும் அஞ்சும் ஓர் எண் இல்லை. நாங்கள் அஞ்சுவது எண்ணை அல்ல, பார்வையை. இன்றிரவு அந்தக் கண் இந்தச் சந்தையில் தங்கியுள்ளது.\n" +
                        "வழியில் உள்ள கூல்களிடம் கவனம், விளக்குக்குள் எரிவதிடமும் கவனம். இஃப்ரித் வாக்கைக் காப்பதில்லை."
                    },
                }
            },
            {
                "russia", new Dictionary<Language, string>
                {
                    {
                        Language.Russian,
                        "Ваш билетик. Так. Сложите первые три цифры. Теперь последние три. Сошлось? Значит, счастливый. Загадайте желание и съешьте его. Да, съешьте.\n" +
                        "Цветы дарят нечётным числом. Чётное несут на похороны. Нечётное для живых.\n" +
                        "Тринадцать? Чёртова дюжина. А вот три дело другое: Бог любит троицу, говорим мы, и пробуем в третий раз.\n" +
                        "Следующая остановка далеко, за тридевять земель, там, где кончаются сказки. Там живёт Кощей, и умереть он не может. Смерть его спрятана: игла в яйце, яйцо в утке, утка в зайце, заяц в сундуке.\n" +
                        "Найдёте её, если успеете. И смотрите под ноги. Волки этой зимой голодные."
                    },
                    {
                        Language.English,
                        "Ticket, please. Right. Add up the first three digits. Now the last three. The same? Then it's a lucky ticket. Make a wish and eat it. Yes, eat it.\n" +
                        "Flowers come in odd numbers. Even bouquets are for funerals. Odd is for the living.\n" +
                        "Thirteen? The devil's dozen. But three is another matter: God loves a trinity, we say, and we try a third time.\n" +
                        "Next stop is far away, past thrice nine lands, where the fairy tales end. Koschei lives there, and he cannot die. His death is hidden: a needle in an egg, the egg in a duck, the duck in a hare, the hare in a chest.\n" +
                        "Find it if you can. And watch your step. The wolves are hungry this winter."
                    },
                    {
                        Language.Chinese,
                        "请出示车票。好。把前三位数字加起来,再加后三位。一样?那就是幸运车票。许个愿,把它吃了。对,吃了。\n" +
                        "送花要送单数。双数的花束是给葬礼的。单数属于活人。\n" +
                        "十三?魔鬼的一打。不过三就不一样了,我们有句老话,上帝爱三,第三次总要试试。\n" +
                        "下一站很远,在三九之地以外,童话到头的地方。科谢伊住在那里,他死不了。他的死亡藏得很好:针在蛋里,蛋在鸭里,鸭在兔里,兔在箱里。\n" +
                        "找得到就去找吧。当心脚下,今年冬天的狼很饿。"
                    },
                    {
                        Language.Malay,
                        "Tiket, tolong. Baik. Campurkan tiga digit pertama. Sekarang tiga yang terakhir. Sama? Maka itu tiket bertuah. Buat hajat dan makan tiket itu. Ya, makan.\n" +
                        "Bunga diberi dalam bilangan ganjil. Jambangan genap untuk pengebumian. Ganjil untuk yang hidup.\n" +
                        "Tiga belas? Dozen syaitan. Tetapi tiga lain ceritanya: kata kami, kali ketiga biasanya bertuah, jadi kami cuba sekali lagi.\n" +
                        "Perhentian seterusnya jauh, melepasi tiga kali sembilan negeri, di hujung segala dongeng. Koschei tinggal di sana, dan dia tidak boleh mati. Kematiannya tersembunyi: jarum dalam telur, telur dalam itik, itik dalam arnab, arnab dalam peti.\n" +
                        "Carilah jika mampu. Dan jaga langkah. Serigala lapar musim sejuk ini."
                    },
                    {
                        Language.Japanese,
                        "切符を拝見。はい。最初の三桁を足して。次に最後の三桁。同じ?それなら幸運の切符です。願いごとをして、食べてください。ええ、食べるんです。\n" +
                        "花は奇数で贈ります。偶数の花束は葬式のもの。奇数は生きている人のものです。\n" +
                        "十三?悪魔のダース。でも三は別です。三度目の正直と言うでしょう、私たちも三回目を試します。\n" +
                        "次の停留所は遠い。三九の地の向こう、おとぎ話の果てです。そこにコシチェイが住んでいて、死ぬことができません。彼の死は隠されています。針は卵の中、卵はカモの中、カモはウサギの中、ウサギは箱の中に。\n" +
                        "見つけられるものなら。足もとに気をつけて。今年の冬の狼は腹を空かせています。"
                    },
                    {
                        Language.Arabic,
                        "تذكرتك من فضلك. حسنًا. اجمع الأرقام الثلاثة الأولى، ثم الثلاثة الأخيرة. متساويان؟ إذن هي تذكرة محظوظة. تمنَّ أمنية وكلها. نعم، كلها.\n" +
                        "تُهدى الزهور بعدد فردي. الباقات الزوجية للجنازات. الفردي للأحياء.\n" +
                        "ثلاثة عشر؟ دزينة الشيطان. أما الثلاثة فشأن آخر: الثالثة ثابتة كما يقال، فنحاول مرة ثالثة.\n" +
                        "المحطة التالية بعيدة، وراء ثلاث تسعات من البلاد، حيث تنتهي الحكايات. هناك يعيش كوشي، ولا يستطيع أن يموت. موته مخبأ: إبرة في بيضة، والبيضة في بطة، والبطة في أرنب، والأرنب في صندوق.\n" +
                        "جده إن استطعت. وانتبه لخطواتك. الذئاب جائعة هذا الشتاء."
                    },
                    {
                        Language.Tamil,
                        "சீட்டைக் காட்டுங்கள். சரி. முதல் மூன்று எண்களைக் கூட்டுங்கள். இப்போது கடைசி மூன்றை. ஒன்றாக இருக்கிறதா? அப்படியானால் அதிர்ஷ்டச் சீட்டு. ஒரு வேண்டுதல் வைத்து அதைத் தின்றுவிடுங்கள். ஆம், தின்றுவிடுங்கள்.\n" +
                        "பூக்கள் ஒற்றைப்படையில் கொடுக்கப்படும். இரட்டைப்படைப் பூங்கொத்து இறுதிச் சடங்குக்கு. ஒற்றைப்படை உயிருள்ளவர்களுக்கு.\n" +
                        "பதின்மூன்றா? பிசாசின் டஜன். ஆனால் மூன்று வேறு விஷயம்: மூன்றாவது முயற்சியில் அதிர்ஷ்டம் என்போம், மூன்றாம் முறை முயல்வோம்.\n" +
                        "அடுத்த நிறுத்தம் வெகு தூரம், மூவொன்பது நாடுகளுக்கு அப்பால், விசித்திரக் கதைகள் முடியும் இடத்தில். அங்கே கோஷ்சேய் வாழ்கிறான், அவனால் சாக முடியாது. அவன் மரணம் ஒளிந்திருக்கிறது: முட்டைக்குள் ஊசி, வாத்துக்குள் முட்டை, முயலுக்குள் வாத்து, பெட்டிக்குள் முயல்.\n" +
                        "முடிந்தால் கண்டுபிடியுங்கள். கால் கவனம். இந்தக் குளிர்காலத்தில் ஓநாய்கள் பசியோடு இருக்கின்றன."
                    },
                }
            },
        };

        public static string Text(string regionId, Language language) => Texts[regionId][language];

        /// <summary>The level's rules, in the given language, to end the intro on.</summary>
        public static string Rules(LevelRules level, Language language)
        {
            string lucky = level.LuckyText;
            string cursed = level.CursedText;
            string twist = $"level.{level.id}.twist";
            switch (language)
            {
                case Language.Chinese: return $"幸运数字 {lucky}    诅咒数字 {cursed}    超过 {level.bustLimit} 就爆\n{Loc.In(language, twist)}";
                case Language.Malay: return $"Nombor bertuah {lucky}    Nombor sial {cursed}    Lebih {level.bustLimit} meletup\n{Loc.In(language, twist)}";
                case Language.Japanese: return $"幸運の数字 {lucky}    呪いの数字 {cursed}    {level.bustLimit} を超えると破裂\n{Loc.In(language, twist)}";
                case Language.Russian: return $"Счастливые числа {lucky}    Проклятые {cursed}    Перебор после {level.bustLimit}\n{Loc.In(language, twist)}";
                case Language.Arabic: return $"أرقام الحظ {lucky}    أرقام اللعنة {cursed}    التجاوز بعد {level.bustLimit}\n{Loc.In(language, twist)}";
                case Language.Tamil: return $"அதிர்ஷ்ட எண்கள் {lucky}    சாப எண்கள் {cursed}    {level.bustLimit} தாண்டினால் சிதறல்\n{Loc.In(language, twist)}";
                default: return $"Lucky {lucky}    Cursed {cursed}    Bust over {level.bustLimit}\n{Loc.In(language, twist)}";
            }
        }
    }
}
