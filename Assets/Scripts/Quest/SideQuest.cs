using System;

namespace SlimeBreaker
{
    public enum QuestGoal
    {
        /// <summary>Slimes drop the thing now and then.</summary>
        Gather,
        /// <summary>A few lie around on every floor.</summary>
        Search,
        /// <summary>Beat slimes, of one kind or any.</summary>
        Defeat,
        // Secret quests, one of each:
        TouchMoci,
        CarryEmber,
        Unhurt,
        Song,
        Rival
    }

    /// <summary>What turns the Rare reward into a Legend.</summary>
    public enum QuestBonus { None, KeepLives, FewHits, InTime }

    public enum QuestThingKind { Marble, Sock, Firefly, Ember, Kite, Crystal }

    /// <summary>One-of-a-kind Ultra items of the secret quests; <see cref="RelicPowers"/> does what they promise.</summary>
    public enum Relic { None, Boots, Robe, Hat, Staff, Pants }

    [Serializable]
    public class QuestState
    {
        /// <summary>0 not met, 1 running, 2 rewarded, 3 failed.</summary>
        public int stage;
        public int progress;
        /// <summary>The extra challenge is lost: the reward is Rare.</summary>
        public bool spoiled;
        public int hits;
        public float seconds;
    }

    /// <summary>
    /// The errand of one townsperson per town (Rare, or Legend with the extra challenge) and five secret quests (a relic). Lines are
    /// "speaker|text" as in <see cref="Story"/>, L being the one who asks.
    /// </summary>
    public class SideQuest
    {
        public int town;
        /// <summary>Place in <see cref="TownPerson.Of"/>.</summary>
        public int giver;
        public string title;
        public QuestGoal goal;
        public int target = 1;
        public QuestThingKind thing;
        /// <summary>End of the asset name of the slime to beat ("Water"), null for any.</summary>
        public string slime;
        public QuestBonus bonus;
        public int limit;
        public ItemSlot slot;
        public Relic relic;
        public StoryScene offer;
        public StoryScene done;

        public bool Secret => relic != Relic.None;
        public int TownFloor => town * RunRules.BossEvery + RunRules.BossEvery / 2;

        public string BonusText => bonus switch
        {
            QuestBonus.KeepLives => "jangan kehilangan nyawa",
            QuestBonus.FewHits => "terkena serangan paling banyak " + limit + " kali",
            QuestBonus.InTime => "selesai dalam " + limit / 60 + " menit",
            _ => string.Empty
        };

        /// <summary>One level above what lies around on these floors.</summary>
        public ItemData Reward(bool spoiled)
        {
            var rarity = Secret ? UpgradeRarity.Ultra : spoiled ? UpgradeRarity.Rare : UpgradeRarity.Legend;
            var item = ItemCatalog.Create(slot, rarity, ItemCatalog.Band(TownFloor) + 1);
            item.relic = (int)relic;
            return item;
        }

        static StoryScene Talk(params string[] lines) => new StoryScene(null, null, lines);
        static StoryScene Letter(string title, params string[] lines) => new StoryScene(title, null, lines);

        /// <summary>0-9: the errand of town 0-9. 10-14: secret.</summary>
        public static readonly SideQuest[] All =
        {
            new SideQuest
            {
                town = 0, giver = 2, title = "Kelereng Tole", goal = QuestGoal.Gather, target = 5, thing = QuestThingKind.Marble, bonus = QuestBonus.KeepLives, slot = ItemSlot.Boots,
                offer = Talk("L|Kak Penyihir! Kakak mau naik, kan? Tolong aku, dong!", "L|Kelerengku menggelinding ke tangga menara, terus... glek. Ditelan slime. Lima-limanya!",
                    "P|Kelereng ditelan slime. Baiklah, itu masalah yang bisa kupahami.", "L|Kalau Kakak pulang tanpa jatuh pingsan, kukasih sepatu Bapak yang paling bagus!"),
                done = Letter("Surat dari Tole", "N|Seekor burung pipit mendarat dan menjatuhkan bungkusan.", "Tole|Kelerengku lengkap! Yang biru ini kunamai pakai nama Kakak.", "Tole|Ini sepatunya. Bapak belum tahu. Jangan bilang, ya!")
            },
            new SideQuest
            {
                town = 1, giver = 3, title = "Slime Oasis", goal = QuestGoal.Defeat, target = 30, slime = "Water", bonus = QuestBonus.InTime, limit = 360, slot = ItemSlot.Hat,
                offer = Talk("L|Kak, air oasisnya makin sedikit. Tahu tidak kenapa?", "L|Slime biru di atas menara meminumnya! Kuhitung tadi pagi. Ada tiga puluh yang gendut-gendut.",
                    "P|Kau menghitung slime sebelum sarapan?", "L|Kalau Kakak cepat, airnya sempat balik sebelum siang. Kutunggu, ya!"),
                done = Letter("Surat dari Safa", "N|Sebuah botol kecil berisi air jernih terguling ke kakimu. Ada surat di lehernya.", "Safa|Airnya naik lagi, Kak! Ikan-ikannya sampai lompat.", "Safa|Topi ini hadiah dari Ayah. Katanya, kepala Kakak pasti kepanasan.")
            },
            new SideQuest
            {
                town = 2, giver = 2, title = "Kaus Kaki Sari", goal = QuestGoal.Gather, target = 6, thing = QuestThingKind.Sock, bonus = QuestBonus.FewHits, limit = 15, slot = ItemSlot.Pants,
                offer = Talk("L|Aduh, gawat. Enam pasang kaus kaki pesanan hilang dari jemuran!", "P|Diterbangkan angin?", "L|Dimakan slime. Mereka kedinginan juga, rupanya. Tapi pelangganku lebih kedinginan.",
                    "L|Ambilkan, ya. Pelan-pelan saja, jangan sampai kamu ikut babak belur."),
                done = Letter("Surat dari Teh Hangat Sari", "N|Bungkusan hangat jatuh ke salju. Baunya seperti jahe.", "Teh Hangat Sari|Enam pasang, lengkap! Sedikit lengket, tapi hangat.", "Teh Hangat Sari|Celana ini kurajut dobel. Lututmu akan berterima kasih.")
            },
            new SideQuest
            {
                town = 3, giver = 3, title = "Hitungan Watt", goal = QuestGoal.Defeat, target = 60, slime = "Fast", bonus = QuestBonus.InTime, limit = 300, slot = ItemSlot.Armor,
                offer = Talk("L|Kak, aku punya teori! Slime cyan itu larinya secepat petir.", "L|Profesor bilang teori harus diuji. Jadi tolong kalahkan enam puluh. Aku yang menghitung.",
                    "P|Dari bawah sini?", "L|Suaranya kedengaran, kok. DUAR, satu. DUAR, dua. Kalau cepat, datanya lebih rapi!"),
                done = Letter("Surat dari Watt", "N|Selembar kertas penuh angka melayang turun, diikat ke sebuah bungkusan.", "Watt|ENAM PULUH! Teoriku benar! Atau salah. Profesor masih memeriksa.", "Watt|Baju ini anti-setrum. Sudah kucoba sendiri. Dua kali.")
            },
            new SideQuest
            {
                town = 4, giver = 3, title = "Kunang-kunang Mpok Genjer", goal = QuestGoal.Search, target = 7, thing = QuestThingKind.Firefly, bonus = QuestBonus.InTime, limit = 480, slot = ItemSlot.Staff,
                offer = Talk("L|Neng! Botolnya kesenggol, kunang-kunangnya kabur semua!", "L|Tujuh ekor. Mereka naik ke menara, kesenangan lihat tempat gelap.", "P|Katanya mereka digaji?",
                    "L|Justru itu! Ini jam kerja! Tolong jemput, Neng, sebelum madunya basi."),
                done = Letter("Surat dari Mpok Genjer", "N|Tujuh titik cahaya berputar mengelilingimu, lalu pergi. Sebuah bungkusan tertinggal.", "Mpok Genjer|Sudah pada pulang, Neng. Kupotong gajinya setetes.", "Mpok Genjer|Tongkat ini dulu tiang jemuran penyihir. Eh, jangan dibuang dulu, sakti itu.")
            },
            new SideQuest
            {
                town = 5, giver = 3, title = "Bayangan Remang", goal = QuestGoal.Defeat, target = 40, slime = "Tank", bonus = QuestBonus.KeepLives, slot = ItemSlot.Hat,
                offer = Talk("L|Bayanganku tidak mau keluar dari kolong tempat tidur.", "P|Dia takut apa?", "L|Slime batu yang besar-besar. Kalau mereka lewat, dia terinjak. Empat puluh kali.",
                    "L|Kalau mereka berkurang, mungkin dia mau main lagi. Kamu jangan sampai jatuh juga, ya. Dia gampang cemas."),
                done = Letter("Surat dari Remang", "N|Bayanganmu melambai duluan. Di tangannya ada bungkusan, dan bungkusan itu nyata.", "Remang|Dia sudah keluar! Sekarang malah tidak mau pulang.", "Remang|Topi ini dia yang pilih. Seleranya lebih bagus daripada aku.")
            },
            new SideQuest
            {
                town = 6, giver = 3, title = "Bara untuk Percik", goal = QuestGoal.Gather, target = 8, thing = QuestThingKind.Ember, bonus = QuestBonus.FewHits, limit = 15, slot = ItemSlot.Armor,
                offer = Talk("L|Kak! Aku sudah bisa angkat palunya! Setinggi mata kaki!", "L|Sekarang Empu mengizinkanku menempa satu barang. Tapi baranya harus kucari sendiri.",
                    "L|Delapan bara segar dari perut slime. Aku belum boleh naik. Kakak mau, kan?", "P|Demi palu setinggi mata kaki? Tentu.", "L|Hati-hati, ya! Kalau Kakak gosong, Empu pasti menyalahkanku."),
                done = Letter("Surat dari Percik", "N|Sesuatu yang masih mengepul jatuh berdentang di depanmu.", "Percik|Ini buatanku! Yang pertama! Sebelah kiri agak miring, tapi itu gaya.", "Percik|Empu cuma bilang 'hm'. Kata Kang Arang, itu pujian paling tinggi.")
            },
            new SideQuest
            {
                town = 7, giver = 2, title = "Layangan Layang", goal = QuestGoal.Search, target = 6, thing = QuestThingKind.Kite, bonus = QuestBonus.InTime, limit = 480, slot = ItemSlot.Boots,
                offer = Talk("L|Talinya putus, Kak. Anginnya terlalu riang.", "L|Layang-layangku pecah jadi enam dan nyangkut di atas sana.", "P|Akan kucari. Sebesar apa?",
                    "L|Sebesar rindu. ...Kata Nenek begitu. Cepat ya, Kak, nanti terbang lagi."),
                done = Letter("Surat dari Layang", "N|Layang-layang penuh tambalan turun membawa bungkusan, lalu naik lagi sendiri.", "Layang|Sudah terbang lagi! Tambalannya ada enam. Aku suka semuanya.", "Layang|Sepatu ini ringan sekali. Kalau Kakak melompat, jangan lupa turun.")
            },
            new SideQuest
            {
                town = 8, giver = 1, title = "Rasa Kristal Kilau", goal = QuestGoal.Gather, target = 8, thing = QuestThingKind.Crystal, bonus = QuestBonus.KeepLives, slot = ItemSlot.Pants,
                offer = Talk("L|Kak, kristal ungu rasanya ungu. Tapi yang merah muda rasanya apa?", "P|Kristal tidak untuk dimakan.", "L|Dijilat. Beda. Slime di atas menyimpan delapan. Ini demi ilmu pengetahuan!",
                    "P|Kubawakan. Tapi yang menjilat kau sendiri.", "L|Kakak harus tetap sehat, ya. Aku butuh saksi."),
                done = Letter("Surat dari Kilau", "N|Bungkusan berkilauan jatuh. Ujung pitanya basah.", "Kilau|Hasilnya: merah muda rasanya merah muda. Ilmu pengetahuan maju selangkah!", "Kilau|Lidahku sekarang berkilau. Ibu marah. Ini celananya, sebelum disita.")
            },
            new SideQuest
            {
                town = 9, giver = 3, title = "Perintah Putri Bakpao", goal = QuestGoal.Defeat, target = 300, bonus = QuestBonus.KeepLives, slot = ItemSlot.Staff,
                offer = Talk("L|Penyihir! Dengan ini aku memberimu perintah kerajaan. Yang pertama!", "L|Halaman istana penuh slime. Kapten Garda bilang tiga ratus. Usir semuanya!",
                    "P|Siap, Tuan Putri. Ada lagi?", "L|Kamu tidak boleh jatuh. Itu juga perintah. Ayah sudah cukup sedih."),
                done = Letter("Surat dari Putri Bakpao", "N|Merpati bermahkota kertas menjatuhkan bungkusan bersegel istana.", "Putri Bakpao|Perintah dilaksanakan dengan baik. Kunaikkan pangkatmu jadi Teman.", "Putri Bakpao|Tongkat ini dari lemari yang tidak boleh kubuka. Selamat memakai!")
            },

            // ------------------------------------------------ secret
            new SideQuest
            {
                town = 0, title = "Slime yang Lolos", goal = QuestGoal.TouchMoci, target = 3, slot = ItemSlot.Boots, relic = Relic.Boots,
                offer = Talk("N|Seekor slime kecil gemetar di balik rumah. Ia menatapmu, lalu menatap tongkatmu.", "P|Ssst. Aku tidak akan menembak. ...Kalau aku tidak berdiri diam.",
                    "N|Slime itu menyentuh ujung jubahmu, tertawa, dan melesat ke tangga menara.", "P|Kejar-kejaran? Baiklah. Tiga sentuhan, pakai dash. Dan jangan sampai kena bolt-ku."),
                done = Letter("Moci", "N|Slime kecil itu berguling kelelahan, lalu duduk di atas kakimu.", "P|Kau kunamai Moci. Boleh?", "N|Moci memuntahkan sepasang sepatu yang lengket dan bangga sekali karenanya.")
            },
            new SideQuest
            {
                town = 2, title = "Bara Terakhir", goal = QuestGoal.CarryEmber, target = 1, slot = ItemSlot.Armor, relic = Relic.Robe,
                offer = Talk("N|Dari jantung api besar, sebutir bara melompat ke telapak tanganmu. Tidak panas.", "V|...kau yang menyalakanku dulu...", "P|Aku?",
                    "V|...bawa aku naik. Lihatkan padaku menara ini. Jangan biarkan aku padam...", "P|Sampai lantai 29. Aku janji."),
                done = Letter("Bara Terakhir", "V|...tinggi sekali. Jadi, dari sinilah kau turun dulu...", "N|Bara itu mekar, dan apinya menjahit dirinya menjadi jubah di bahumu.", "V|...sekarang giliranku menghangatkanmu...")
            },
            new SideQuest
            {
                town = 5, giver = 1, title = "Sumpah Senyap", goal = QuestGoal.Unhurt, target = 100, slot = ItemSlot.Hat, relic = Relic.Hat,
                offer = Talk("L|...", "L|...Tiga kali. Belum pernah ada yang mengajakku bicara tiga kali.", "L|Dulu kami para penjaga punya sumpah. Berjalan seperti malam, tak tersentuh apa pun.",
                    "L|Kalahkan seratus slime berturut-turut tanpa terkena serangan. Kalau terkena, mulai lagi dari nol.", "P|Kenapa kau ceritakan padaku?", "L|...Karena kau mendengarkan."),
                done = Letter("Sumpah Senyap", "N|Tidak ada suara. Tidak ada burung. Hanya sebuah topi, tiba-tiba sudah ada di sana.", "Penjaga Senyap|...Bagus.", "N|Untuk seorang Penjaga Senyap, itu pidato yang panjang.")
            },
            new SideQuest
            {
                town = 8, giver = 1, title = "Lagu untuk Budi", goal = QuestGoal.Song, target = 6, slot = ItemSlot.Staff, relic = Relic.Staff,
                offer = Talk("L|Mang Pahat menyuruh Kakak? Berarti Kakak sudah tahu soal Budi.", "L|Budi berhenti bernyanyi waktu saudara-saudaranya pindah ke atas. Aku pernah menjilat lagunya!",
                    "L|Empat kristal, empat warna. Lagunya muncul sebentar. Ingat urutannya, lalu sentuh satu-satu dalam semenit!", "P|Aku bahkan lupa namaku sendiri kemarin.", "L|Lagu beda, Kak. Lagu diingat pakai kaki."),
                done = Letter("Lagu untuk Budi", "N|Nada terakhir menggantung. Jauh di bawah, sebuah kristal menjawabnya.", "Ceu Permata|Budi bernyanyi lagi! Sumbang, tapi bernyanyi!", "Ceu Permata|Dia minta ikut denganmu. Kubilang dia tidak dijual. Jadi kuberikan.")
            },
            new SideQuest
            {
                town = 9, giver = 4, title = "Kursi Kosong", goal = QuestGoal.Rival, target = 1, slot = ItemSlot.Pants, relic = Relic.Pants,
                offer = Talk("L|Nak, kau membawa bau orang-orang yang dilupakan. Moci, bara, sumpah, lagu...", "L|Raja selalu menyisakan satu kursi kosong. Bukan untuk tamu. Untuk adik Bao yang tak pernah pulang.",
                    "P|Adik Bao? Bukankah sudah kukalahkan semuanya?", "L|Yang satu ini bangkit lagi, karena rindunya lebih besar daripada amarahnya. Ia menunggu di lantai 96.", "L|Ia akan mengamuk sejak awal. Peluk dia dengan caramu sendiri, Nak."),
                done = Letter("Kursi Kosong", "N|Cahayanya tidak pecah kali ini. Ia mengecil, menguap, lalu tertidur.", "Nenek Sutra|Kursinya sudah kuberi bantal. Terima kasih, Nak.", "Nenek Sutra|Ini jahitan terakhirku. Selama kau memakainya, kau boleh jatuh sekali tanpa takut.")
            }
        };

        // ---------------------------------------------------------------- hints that lead to the secret quests

        public const int Moci = 10, Ember = 11, Silence = 12, Song = 13, Rival = 14;

        public static readonly StoryScene JatiAdmits = Talk("L|...Baiklah. Yang lolos itu masih di sini.", "L|Kecil, bulat, bersembunyi di belakang salah satu rumah. Aku pura-pura tidak lihat.", "L|Kalau kau menemukannya, jangan galak-galak.");
        public static readonly StoryScene SenyapWarms = Talk("L|...Kau lagi.", "L|...Kursi ini biasanya kosong. Bicaralah sekali lagi, kalau mau.");
        public static readonly StoryScene PermataAsks = Talk("L|Semua kristal di sini asli dan punya nama. Yang ini Budi. Dia tidak dijual.", "L|Dulu dia bernyanyi, lho. Lalu berhenti. Mang Pahat yang memahatnya, mungkin dia tahu.");
        public static readonly StoryScene PahatAsks = Talk("L|Budi? Ah. Kristal bernyanyi hanya kalau ada yang ingat lagunya.", "L|Kilau pernah menjilat lagu itu. Jangan tanya aku bagaimana. Tanya dia.");

        // ---------------------------------------------------------------- relics

        public static string RelicName(Relic relic) => relic switch
        {
            Relic.Boots => "Sepatu Moci",
            Relic.Robe => "Jubah Bara Terakhir",
            Relic.Hat => "Topi Senyap",
            Relic.Staff => "Tongkat Budi",
            Relic.Pants => "Celana Kursi Kosong",
            _ => string.Empty
        };

        public static string RelicEffect(Relic relic) => relic switch
        {
            Relic.Boots => "Dash meninggalkan jejak lengket yang memperlambat slime.",
            Relic.Robe => "Slime di dekatmu terus terbakar.",
            Relic.Hat => "Menahan satu serangan sepenuhnya, setiap 12 detik.",
            Relic.Staff => "Bolt bergema: slime di sekitar sasaran ikut terluka.",
            Relic.Pants => "Sekali per lantai, jatuh tidak mengurangi nyawa.",
            _ => string.Empty
        };
    }
}
