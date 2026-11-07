using System;
using System.Collections.Generic;

namespace LuckyNumber
{
    /// <summary>One language's version of the story screen before a level.</summary>
    public class StoryPage
    {
        public string Number;
        public string Name;
        public string[] Paragraphs;
        public string Numbers;
        public string Rule;
    }

    /// <summary>
    /// The story screen before each level, written as the level's narrator speaks. The facts follow
    /// Design/Collaboration/CUTSCENE_PROMPTS_FOR_CODEX.md and the sources noted in CLAUDE_STATUS.md.
    /// </summary>
    public static class LevelIntros
    {
        const char ParagraphBreak = '\n';

        static readonly Dictionary<string, Dictionary<Language, string>> Texts = new Dictionary<string, Dictionary<Language, string>>
        {
            {
                "china", new Dictionary<Language, string>
                {
                    {
                        Language.Chinese,
                        "在这里,数字是有声音的。\n" +
                        "“八”听着像“发”,发财的发。“四”听着像“死”,有的楼连四楼都不标。\n" +
                        "传说年兽怕红色、火光和响声。今夜,年兽又醒了。"
                    },
                    {
                        Language.English,
                        "Here, numbers have a sound.\n" +
                        "Eight, ba, sounds like fa, to prosper. Four, si, sounds like the word for death. Some buildings will not even label a fourth floor.\n" +
                        "Legend says the Nian fears red, firelight and noise. Tonight, the Nian wakes again."
                    },
                    {
                        Language.Malay,
                        "Di sini, nombor ada bunyinya.\n" +
                        "Lapan, ba, berbunyi seperti fa, yang bermaksud makmur. Empat, si, berbunyi seperti perkataan mati. Ada bangunan yang langsung tidak menanda tingkat empat.\n" +
                        "Menurut legenda, raksasa Nian takut warna merah, api dan bunyi bising. Malam ini, Nian bangun lagi."
                    },
                    {
                        Language.Japanese,
                        "ここでは、数字には音があります。\n" +
                        "八の読みは、富を意味する「発」に似ています。四の読みは「死」に似ていて、四階の表示がない建物もあります。\n" +
                        "伝説では、獣の「年」は赤い色、火の光、大きな音を恐れるといいます。今夜、年がまた目を覚まします。"
                    },
                    {
                        Language.Russian,
                        "Здесь у чисел есть голос.\n" +
                        "Восемь, ба, звучит как фа, что значит процветать. Четыре, сы, звучит как слово смерть. В некоторых домах даже не обозначают четвёртый этаж.\n" +
                        "По преданию, зверь Нянь боится красного цвета, огня и шума. Сегодня ночью Нянь снова проснулся."
                    },
                    {
                        Language.Arabic,
                        "هنا للأرقام صوت.\n" +
                        "ثمانية، با، تشبه في النطق فا، أي الازدهار. أربعة، سي، تشبه كلمة الموت. بعض المباني لا تكتب الطابق الرابع أصلًا.\n" +
                        "تقول الأسطورة إن وحشًا يدعى نيان يخشى الأحمر والنار والضجيج. الليلة استيقظ نيان من جديد."
                    },
                    {
                        Language.Tamil,
                        "இங்கே எண்களுக்கு ஒலி உண்டு.\n" +
                        "எட்டு, பா, என்பது ஃபா போல ஒலிக்கும், அதன் பொருள் செழிப்பு. நான்கு, சி, என்பது மரணம் என்ற சொல் போல ஒலிக்கும். சில கட்டிடங்களில் நான்காம் தளம் என்று எழுதுவதே இல்லை.\n" +
                        "நியான் என்ற மிருகம் சிவப்பு நிறம், நெருப்பு, சத்தம் ஆகியவற்றுக்கு அஞ்சும் என்று புராணம் சொல்கிறது. இன்றிரவு நியான் மீண்டும் விழித்தது."
                    },
                }
            },
            {
                "vegas", new Dictionary<Language, string>
                {
                    {
                        Language.English,
                        "Nineteen thirty-one. Nevada made casino gambling legal, and this town was maybe five thousand people and a lot of dust.\n" +
                        "Roll two dice and seven shows up more than any other total. That's not magic, that's math.\n" +
                        "Thirteen? Some towers go straight from twelve to fourteen. And at the blackjack table, one card past twenty-one and you bust. Know when to stop, friend."
                    },
                    {
                        Language.Chinese,
                        "1931 年,内华达州让赌场合法化。那时这座城大概只有五千人,外加一堆沙子。\n" +
                        "掷两颗骰子,七出现得比任何点数都多。这不是魔法,是数学。\n" +
                        "十三?有些大楼从十二楼直接跳到十四楼。二十一点的牌桌上,多要一张牌,你就爆了。朋友,要知道什么时候该停手。"
                    },
                    {
                        Language.Malay,
                        "Tahun 1931. Nevada menghalalkan perjudian kasino, dan bandar ini cuma ada kira-kira lima ribu orang dan banyak debu.\n" +
                        "Baling dua dadu, dan tujuh muncul lebih kerap daripada jumlah lain. Itu bukan sihir, itu matematik.\n" +
                        "Tiga belas? Ada menara yang terus melompat dari tingkat dua belas ke empat belas. Di meja blackjack, lebih satu kad daripada dua puluh satu, dan kau tumbang. Tahu bila hendak berhenti, kawan."
                    },
                    {
                        Language.Japanese,
                        "一九三一年、ネバダ州はカジノ賭博を合法化しました。当時この町は、五千人ほどの人と砂ぼこりだけでした。\n" +
                        "サイコロを二つ振ると、七がいちばん多く出ます。魔法ではなく、数学です。\n" +
                        "十三は?十二階から十四階へ飛ぶビルもあります。ブラックジャックでは、二十一を一枚超えたら負けです。やめ時を知りなさい、友よ。"
                    },
                    {
                        Language.Russian,
                        "Тысяча девятьсот тридцать первый. Невада разрешила азартные игры, а в этом городе было тысяч пять человек и много пыли.\n" +
                        "Брось две кости, и семёрка выпадет чаще всех. Это не магия, это математика.\n" +
                        "Тринадцать? Некоторые башни сразу прыгают с двенадцатого на четырнадцатый. А за столом в блэкджек одна лишняя карта сверх двадцати одного, и ты погорел. Знай, когда остановиться, друг."
                    },
                    {
                        Language.Arabic,
                        "عام ألف وتسعمئة وواحد وثلاثين. شرّعت نيفادا القمار في الكازينوهات، وكانت هذه المدينة نحو خمسة آلاف نسمة وكثيرًا من الغبار.\n" +
                        "ارمِ نردين، وسيظهر السبعة أكثر من أي مجموع آخر. هذا ليس سحرًا، بل رياضيات.\n" +
                        "ثلاثة عشر؟ بعض الأبراج تقفز من الطابق الثاني عشر إلى الرابع عشر مباشرة. وعلى طاولة البلاك جاك، ورقة واحدة فوق الواحد والعشرين وتخسر كل شيء. اعرف متى تتوقف يا صديقي."
                    },
                    {
                        Language.Tamil,
                        "ஆயிரத்துத் தொள்ளாயிரத்து முப்பத்தொன்று. நெவாடா சூதாட்ட விடுதிகளைச் சட்டமாக்கியது. அப்போது இந்த நகரத்தில் சுமார் ஐயாயிரம் பேரும் நிறைய தூசியும் மட்டுமே இருந்தன.\n" +
                        "இரண்டு பகடைகளை உருட்டினால் மற்ற எந்தக் கூட்டுத்தொகையையும் விட ஏழு அதிகம் விழும். இது மாயம் அல்ல, கணக்கு.\n" +
                        "பதின்மூன்றா? சில கோபுரங்கள் பன்னிரண்டிலிருந்து நேராகப் பதினான்குக்குத் தாவுகின்றன. பிளாக்ஜாக் மேசையில் இருபத்தொன்றைத் தாண்டி ஒரு சீட்டு வந்தால் நீ காலி. எப்போது நிறுத்த வேண்டும் என்று தெரிந்துகொள், நண்பா."
                    },
                }
            },
            {
                "japan", new Dictionary<Language, string>
                {
                    {
                        Language.Japanese,
                        "旅の方、こんな山奥までようこそ。\n" +
                        "四は「し」、死を思わせる音。九は「く」、苦しみの苦です。反対に、七は縁起のいい数字とされることが多くて。\n" +
                        "大晦日の夜、多くのお寺では鐘を百八回つきます。でも、この山の鐘は、もう長いあいだ、誰にも鳴らせていません。"
                    },
                    {
                        Language.English,
                        "Traveller, welcome to these deep mountains.\n" +
                        "Four is shi, which sounds like death. Nine is ku, which sounds like suffering. Seven, on the other hand, is often seen as lucky.\n" +
                        "On New Year's Eve, many temples ring their bells 108 times. But the bell on this mountain... no one has been able to ring it for a long time."
                    },
                    {
                        Language.Chinese,
                        "旅人,欢迎来到这深山之中。\n" +
                        "四读作“shi”,让人想到死。九读作“ku”,是苦的音。相反地,七常被看作吉利的数字。\n" +
                        "除夕之夜,许多寺院会敲钟一百零八下。可是这座山的钟……已经很久没有人能敲响了。"
                    },
                    {
                        Language.Malay,
                        "Pengembara, selamat datang ke pergunungan ini.\n" +
                        "Empat disebut shi, bunyinya seperti mati. Sembilan disebut ku, bunyinya seperti derita. Tujuh pula sering dianggap bertuah.\n" +
                        "Pada malam Tahun Baharu, banyak kuil membunyikan loceng 108 kali. Tetapi loceng di gunung ini... sudah lama tiada siapa mampu membunyikannya."
                    },
                    {
                        Language.Russian,
                        "Путник, добро пожаловать в эти глубокие горы.\n" +
                        "Четыре это си, похоже на смерть. Девять это ку, похоже на страдание. А семёрку часто считают счастливой.\n" +
                        "В новогоднюю ночь во многих храмах бьют в колокол 108 раз. Но колокол на этой горе... давно уже никто не может заставить его зазвучать."
                    },
                    {
                        Language.Arabic,
                        "أيها المسافر، مرحبًا بك في هذه الجبال العميقة.\n" +
                        "أربعة تُنطق شي، وتشبه كلمة الموت. وتسعة تُنطق كو، وتشبه كلمة العذاب. أما السبعة فكثيرًا ما تُعد رقمًا سعيدًا.\n" +
                        "في ليلة رأس السنة تقرع معابد كثيرة أجراسها 108 مرات. لكن جرس هذا الجبل... لم يقدر أحد على قرعه منذ زمن طويل."
                    },
                    {
                        Language.Tamil,
                        "பயணியே, இந்த அடர்ந்த மலைகளுக்கு வரவேற்கிறேன்.\n" +
                        "நான்கு என்பது ஷி, மரணம் போல ஒலிக்கும். ஒன்பது என்பது கு, துன்பம் போல ஒலிக்கும். ஏழு பெரும்பாலும் அதிர்ஷ்டமாகக் கருதப்படுகிறது.\n" +
                        "புத்தாண்டு முன்னிரவில் பல கோயில்களில் மணி 108 முறை அடிக்கப்படுகிறது. ஆனால் இந்த மலையின் மணியை... நீண்ட காலமாக யாராலும் ஒலிக்க வைக்க முடியவில்லை."
                    },
                }
            },
            {
                "malaysia", new Dictionary<Language, string>
                {
                    {
                        Language.Malay,
                        "Selamat datang ke kampung, nak. Duduk dulu.\n" +
                        "Orang Cina takut nombor empat, tapi ada orang Melayu kata lain pula. Empat bunyinya macam dapat. Tujuh pula selalu kita jumpa dalam adat.\n" +
                        "Hati-hati, nak. Toyol suka main guli, dan malam ini Gergasi turun dari bukit."
                    },
                    {
                        Language.English,
                        "Welcome to the kampung, child. Sit down first.\n" +
                        "The Chinese fear the number four, but some Malays say otherwise. Empat, four, sounds like dapat, to receive. Seven comes up often in our customs too.\n" +
                        "Be careful, child. The toyol love their marbles, and tonight the Gergasi comes down from the hill."
                    },
                    {
                        Language.Chinese,
                        "孩子,欢迎来到村子,先坐下吧。\n" +
                        "华人怕四,但有些马来人的说法不一样。四叫 empat,听着像 dapat,就是“得到”。七也常出现在我们的习俗里。\n" +
                        "小心啊,孩子。Toyol 爱玩弹珠,今晚巨人 Gergasi 要从山上下来了。"
                    },
                    {
                        Language.Japanese,
                        "村へようこそ。まあ、座りなさい。\n" +
                        "華人は四を恐れますが、マレー人の中には違うことを言う人もいます。四はエンパット、「得る」を意味するダパットに似た音です。七も私たちの習わしによく出てきます。\n" +
                        "気をつけて。トヨルはビー玉が大好きで、今夜はゲルガシが丘から下りてきます。"
                    },
                    {
                        Language.Russian,
                        "Добро пожаловать в кампунг, дитя. Сначала присядь.\n" +
                        "Китайцы боятся четвёрки, но некоторые малайцы говорят иначе. Эмпат, четыре, звучит как дапат, получать. Семёрка тоже часто встречается в наших обычаях.\n" +
                        "Будь осторожно, дитя. Тойолы любят шарики, а сегодня ночью с холма спускается Гергаси."
                    },
                    {
                        Language.Arabic,
                        "أهلًا بك في القرية يا صغيري. اجلس أولًا.\n" +
                        "يخشى الصينيون الرقم أربعة، لكن بعض الملايو يقولون غير ذلك. إمبات، أي أربعة، يشبه في نطقه دابات، أي نال. والسبعة أيضًا تتكرر في عاداتنا.\n" +
                        "احذر يا صغيري. التويول يحبون الكرات الزجاجية، والليلة ينزل العملاق غيرغاسي من التل."
                    },
                    {
                        Language.Tamil,
                        "கிராமத்துக்கு வரவேற்கிறேன், குழந்தாய். முதலில் உட்கார்.\n" +
                        "சீனர்கள் நான்கு என்ற எண்ணுக்கு அஞ்சுவார்கள், ஆனால் சில மலாய்க்காரர்கள் வேறு விதமாகச் சொல்வார்கள். எம்பாட், நான்கு, டாபாட் போல ஒலிக்கும், அதன் பொருள் பெறுதல். ஏழும் எங்கள் வழக்கங்களில் அடிக்கடி வரும்.\n" +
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
                        "திருமணத்துக்குப் பணம் கொடுக்கும்போது நூறு கொடுக்க மாட்டோம், நூற்றியொன்று கொடுப்போம். அந்த ஒரு ரூபாய் இன்னும் வளரட்டும் என்று சொல்கிறது.\n" +
                        "அந்தப் பழைய மரமா? அதில் ஒரு வேதாளம் தலைகீழாகத் தொங்குகிறது. கதை சொல்லி ஒரு கேள்வி கேட்கும். பதில் சொல்லும் முன் நன்றாக யோசி, கண்ணு."
                    },
                    {
                        Language.English,
                        "Come, kannu, sit on the step. The kolam is still fresh.\n" +
                        "When we give money at a wedding, we do not give a hundred. We give a hundred and one. That one rupee says: may it keep growing.\n" +
                        "That old tree? A Vetala hangs in it, upside down. It tells a story and asks a question. Think well before you answer, kannu."
                    },
                    {
                        Language.Chinese,
                        "来,孩子,坐到门阶上来。这幅米粉画还是新的呢。\n" +
                        "婚礼上送钱,我们不送一百,要送一百零一。多出来的那一卢比是在说:愿它继续增长。\n" +
                        "那棵老树?上面倒挂着一个毗陀罗。它会讲个故事,再问你一个问题。回答之前要想清楚,孩子。"
                    },
                    {
                        Language.Malay,
                        "Mari, kannu, duduk di tangga. Kolam ini masih baharu.\n" +
                        "Kalau memberi wang di majlis perkahwinan, kami tidak beri seratus. Kami beri seratus satu. Satu rupee itu berkata: semoga terus bertambah.\n" +
                        "Pokok tua itu? Seekor Vetala tergantung di situ, terbalik. Ia bercerita dan bertanya. Fikir baik-baik sebelum menjawab, kannu."
                    },
                    {
                        Language.Japanese,
                        "さあ、カンヌ、石段にお座り。コーラムはまだ描きたてだよ。\n" +
                        "結婚式でお金を包むとき、百は包まない。百一を包むの。その一ルピーが「まだ増えますように」と言っているんだよ。\n" +
                        "あの古い木かい?ヴェータラが逆さにぶら下がっているよ。物語を語って、問いかけてくる。答える前によく考えるんだよ、カンヌ。"
                    },
                    {
                        Language.Russian,
                        "Иди сюда, канну, садись на ступеньку. Колам ещё свежий.\n" +
                        "На свадьбу мы не дарим сто. Мы дарим сто одну. Лишняя рупия говорит: пусть растёт дальше.\n" +
                        "Это старое дерево? На нём вниз головой висит Ветала. Расскажет историю и задаст вопрос. Хорошо подумай, прежде чем ответить, канну."
                    },
                    {
                        Language.Arabic,
                        "تعال يا صغيري، اجلس على العتبة. ما زال الكولام طازجًا.\n" +
                        "حين نهدي مالًا في عرس لا نعطي مئة، بل مئة وواحدًا. تلك الروبية الواحدة تقول: ليستمر في النمو.\n" +
                        "تلك الشجرة العجوز؟ تتدلى منها فيتالا رأسها إلى الأسفل، تحكي قصة ثم تسأل سؤالًا. فكر جيدًا قبل أن تجيب يا صغيري."
                    },
                }
            },
            {
                "arabia", new Dictionary<Language, string>
                {
                    {
                        Language.Arabic,
                        "اقترب يا صديقي. هنا الرقم الذي يحرسك هو الخمسة.\n" +
                        "يعلق كثيرون كفًا بخمس أصابع، ويقولون: خمسة في عينك، ليردوا عين الحسد.\n" +
                        "ما نخشاه ليس رقمًا، بل نظرة. والليلة استقرت العين على هذا السوق. العفريت لا يفي بوعد."
                    },
                    {
                        Language.English,
                        "Come closer, friend. Here, the number that guards you is five.\n" +
                        "Many hang up a hand of five fingers and say khamsa fi ainak, five in your eye, to turn the evil eye away.\n" +
                        "What we fear is not a number, it is a look. And tonight the Eye has settled on this bazaar. An ifrit keeps no promises."
                    },
                    {
                        Language.Chinese,
                        "靠近些,朋友。在这里,守护你的数字是五。\n" +
                        "许多人挂起五指手掌的护符,说一句 khamsa fi ainak,五指入你眼,把恶眼挡回去。\n" +
                        "我们怕的不是数字,是目光。今夜,那只眼睛落在了这座集市上。伊弗利特从不守信。"
                    },
                    {
                        Language.Malay,
                        "Mari dekat, kawan. Di sini, nombor yang menjaga anda ialah lima.\n" +
                        "Ramai menggantung tangan lima jari dan berkata khamsa fi ainak, lima di matamu, untuk menolak mata jahat.\n" +
                        "Yang kami takuti bukan nombor, tetapi pandangan. Malam ini Mata itu hinggap di pasar ini. Ifrit tidak pernah menepati janji."
                    },
                    {
                        Language.Japanese,
                        "もっと近くへ、友よ。ここであなたを守る数字は五です。\n" +
                        "多くの人が五本指の手のお守りを掛け、ハムサ・フィ・アイナク、「お前の目に五本の指を」と唱えて邪視を払います。\n" +
                        "恐れるのは数字ではなく、視線です。今夜、あの目がこのバザールに留まりました。イフリートは約束を守りません。"
                    },
                    {
                        Language.Russian,
                        "Подойди ближе, друг. Здесь тебя хранит число пять.\n" +
                        "Многие вешают руку с пятью пальцами и говорят хамса фи айнак, пять тебе в глаз, чтобы отвести дурной глаз.\n" +
                        "Мы боимся не числа, а взгляда. И сегодня Глаз остановился на этом базаре. Ифрит не держит слова."
                    },
                    {
                        Language.Tamil,
                        "அருகில் வா, நண்பா. இங்கே உன்னைக் காக்கும் எண் ஐந்து.\n" +
                        "பலர் ஐந்து விரல் கைச் சின்னத்தைத் தொங்கவிட்டு, கம்சா பி ஐனக், உன் கண்ணில் ஐந்து என்று சொல்லி, கண் திருஷ்டியை விரட்டுவார்கள்.\n" +
                        "நாங்கள் அஞ்சுவது எண்ணை அல்ல, பார்வையை. இன்றிரவு அந்தக் கண் இந்தச் சந்தையில் தங்கியுள்ளது. இஃப்ரித் வாக்கைக் காப்பதில்லை."
                    },
                }
            },
            {
                "russia", new Dictionary<Language, string>
                {
                    {
                        Language.Russian,
                        "Ваш билетик. Сложите первые три цифры. Теперь последние три. Сошлось? Значит, счастливый. Загадайте желание и съешьте его.\n" +
                        "Цветы дарят нечётным числом. Чётное несут на похороны.\n" +
                        "Следующая остановка далеко, за тридевять земель. Там живёт Кощей, и умереть он не может. Смотрите под ноги. Волки этой зимой голодные."
                    },
                    {
                        Language.English,
                        "Ticket, please. Add up the first three digits. Now the last three. The same? Then it's a lucky ticket. Make a wish and eat it.\n" +
                        "Flowers come in odd numbers. Even bouquets are for funerals.\n" +
                        "Next stop is far away, past thrice nine lands. Koschei lives there, and he cannot die. Watch your step. The wolves are hungry this winter."
                    },
                    {
                        Language.Chinese,
                        "请出示车票。把前三位数字加起来,再加后三位。一样?那就是幸运车票。许个愿,把它吃了。\n" +
                        "送花要送单数。双数的花束是给葬礼的。\n" +
                        "下一站很远,在三九之地以外。科谢伊住在那里,他死不了。当心脚下,今年冬天的狼很饿。"
                    },
                    {
                        Language.Malay,
                        "Tiket, tolong. Campurkan tiga digit pertama. Sekarang tiga yang terakhir. Sama? Maka itu tiket bertuah. Buat hajat dan makan tiket itu.\n" +
                        "Bunga diberi dalam bilangan ganjil. Jambangan genap untuk pengebumian.\n" +
                        "Perhentian seterusnya jauh, melepasi tiga kali sembilan negeri. Koschei tinggal di sana, dan dia tidak boleh mati. Jaga langkah. Serigala lapar musim sejuk ini."
                    },
                    {
                        Language.Japanese,
                        "切符を拝見。最初の三桁を足して。次に最後の三桁。同じ?それなら幸運の切符です。願いごとをして、食べてください。\n" +
                        "花は奇数で贈ります。偶数の花束は葬式のものです。\n" +
                        "次の停留所は遠い。三九の地の向こうです。そこにコシチェイが住んでいて、死ぬことができません。足もとに気をつけて。今年の冬の狼は腹を空かせています。"
                    },
                    {
                        Language.Arabic,
                        "تذكرتك من فضلك. اجمع الأرقام الثلاثة الأولى، ثم الثلاثة الأخيرة. متساويان؟ إذن هي تذكرة محظوظة. تمنَّ أمنية وكلها.\n" +
                        "تُهدى الزهور بعدد فردي. الباقات الزوجية للجنازات.\n" +
                        "المحطة التالية بعيدة، وراء ثلاث تسعات من البلاد. هناك يعيش كوشي، ولا يستطيع أن يموت. انتبه لخطواتك. الذئاب جائعة هذا الشتاء."
                    },
                    {
                        Language.Tamil,
                        "சீட்டைக் காட்டுங்கள். முதல் மூன்று எண்களைக் கூட்டுங்கள். இப்போது கடைசி மூன்றை. ஒன்றாக இருக்கிறதா? அப்படியானால் அதிர்ஷ்டச் சீட்டு. ஒரு வேண்டுதல் வைத்து அதைத் தின்றுவிடுங்கள்.\n" +
                        "பூக்கள் ஒற்றைப்படையில் கொடுக்கப்படும். இரட்டைப்படைப் பூங்கொத்து இறுதிச் சடங்குக்கு.\n" +
                        "அடுத்த நிறுத்தம் வெகு தூரம், மூவொன்பது நாடுகளுக்கு அப்பால். அங்கே கோஷ்சேய் வாழ்கிறான், அவனால் சாக முடியாது. கால் கவனம். இந்தக் குளிர்காலத்தில் ஓநாய்கள் பசியோடு இருக்கின்றன."
                    },
                }
            },
        };

        public static string Text(string regionId, Language language) => Texts[regionId][language];

        public static StoryPage Page(LevelRules level, Language language)
        {
            return new StoryPage
            {
                Number = string.Format(Loc.In(language, "level.number"), Array.IndexOf(LevelRules.Levels, level) + 1),
                Name = Loc.In(language, $"level.{level.id}.name"),
                Paragraphs = Text(level.id, language).Split(ParagraphBreak),
                Numbers = $":lucky: {level.LuckyText}    :cursed: {level.CursedText}    :bust: > {level.bustLimit}",
                Rule = Loc.In(language, $"level.{level.id}.twist"),
            };
        }
    }
}
