using System;
using System.Collections.Generic;

namespace SlimeBreaker
{
    /// <summary>One conversation or memory: lines of "speaker|text", with an optional full-screen picture and title.</summary>
    public class StoryScene
    {
        public readonly string title;
        /// <summary>Name of the picture (STORY_&lt;name&gt;), null for scenes played in the world.</summary>
        public readonly string picture;
        public readonly (string who, string text)[] lines;

        public StoryScene(string title, string picture, params string[] script)
        {
            this.title = title;
            this.picture = picture;
            lines = Array.ConvertAll(script, line =>
            {
                int bar = line.IndexOf('|');
                return (line.Substring(0, bar), line.Substring(bar + 1));
            });
        }
    }

    /// <summary>
    /// "Topi yang Lupa": Nila gave her memories to be the heart of Bao, the dumpling she made for a lonely king, and forgot him on
    /// the way down the tower. Every boss is a brother Bao sent to look for her; each carries one shard of what she lost.
    /// Speakers: P the witch, L the town's leader, B Bao, K the king, V a voice, N narration; anything else is a name.
    /// </summary>
    public static class Story
    {
        public const string Witch = "P";
        public const string Leader = "L";
        public const string Bao = "B";
        public const string King = "K";
        public const string Voice = "V";
        public const string Narrator = "N";

        public const int Memories = 9;

        /// <summary>0 for the town on floor 5, 9 for the one on floor 95.</summary>
        public static int TownIndex(int floor) => floor / RunRules.BossEvery;

        public static StoryScene Town(int index) => Towns[index];

        /// <summary>Shard <paramref name="number"/> (1-9), found on floor 10 x number.</summary>
        public static StoryScene Memory(int number) => MemoryScenes[number - 1];

        public static IEnumerable<StoryScene> All
        {
            get
            {
                yield return Opening;
                foreach (var scene in Towns)
                    yield return scene;
                foreach (var scene in MemoryScenes)
                    yield return scene;
                yield return Duel;
                yield return Sorry;
                yield return Feast;
                yield return Finale;
            }
        }

        public static readonly StoryScene Opening = new StoryScene("Topi yang Lupa", "Opening",
            "N|Di kaki Menara Pangsit, seseorang terbangun di atas rumput yang basah.",
            "P|Aduh... kepalaku. Di mana ini?",
            "P|Topi ini kebesaran. Tapi tongkat ini, entah kenapa, terasa pas di tangan.",
            "P|Namaku... namaku...",
            "N|Tidak ada yang menjawab. Hanya angin, dan seratus lantai menara di atas sana.",
            "V|...pulang...",
            "P|Ada yang memanggil dari atas. Siapa pun itu, sepertinya dia mengenalku.",
            "P|Baiklah. Kita cari tahu.");

        static readonly StoryScene[] Towns =
        {
            new StoryScene(null, null,
                "L|Berhenti sebentar, Nak. Topi itu... dari mana kau dapat topi itu?",
                "P|Tidak tahu. Aku terbangun sudah memakainya. Kakek mengenal topi ini?",
                "L|Hm? Oh. Tidak, tidak. Kakek cuma suka topi. Lihat saja kepalaku.",
                "P|Kakek berkeringat.",
                "L|Itu embun. Jamur memang berembun.",
                "L|Dengar. Penjaga lantai 10 membawa sesuatu yang berkilau ungu. Warnanya persis topimu.",
                "P|Berarti itu milikku?",
                "L|Mungkin. Ambillah kembali. Tapi kalau nanti kau menyesal, jangan bilang Kakek tidak memperingatkan."),
            new StoryScene(null, null,
                "L|Nona Penyihir! Akhirnya kembali! Utang tiga kantong kurma masih saya catat.",
                "P|Kembali? Aku belum pernah ke sini.",
                "L|Belum pernah? Musim lalu Nona duduk persis di situ, menangis, lalu makan kurma. Banyak sekali kurma.",
                "P|Dan setelah itu aku naik ke utara?",
                "L|Justru tidak. Nona berjalan ke selatan. Ke bawah.",
                "P|Jadi ini bukan pertama kalinya aku di menara. Dulu aku turun.",
                "L|Dan setiap kali saya tanya nama Nona, jawabannya makin lama makin lambat.",
                "P|Catat saja utangnya. Kubayar kalau aku sudah ingat."),
            new StoryScene(null, null,
                "L|Kamu! Ya ampun, tanganmu masih sedingin malam itu.",
                "P|Malam yang mana, Bu?",
                "L|Malam waktu api kami padam. Kamu datang dari atas, sempoyongan, mengangkat tongkat, dan... wuuus!",
                "P|Aku yang menyalakan api sebesar ini?",
                "L|Lalu kamu bertanya, 'Bu, aku mau ke mana, ya?' Ibu tidak bisa menjawab.",
                "L|Kami memberimu selimut. Paginya kamu sudah pergi. Selimutnya terlipat rapi.",
                "P|Aku lupa semuanya, tapi rupanya tidak lupa melipat selimut.",
                "L|Orang baik tetap baik, Nak, biarpun lupa namanya. Ingat itu kalau nanti ada yang bilang sebaliknya."),
            new StoryScene(null, null,
                "L|Diam di situ! Jangan bergerak! Topimu membuat semua jarumku menunjuk ke satu arah!",
                "P|Itu bagus atau buruk?",
                "L|Itu ILMIAH! Lihat. Ini sisa jeli penjaga lantai 30. Dan ini sehelai benang topimu.",
                "L|Sihirnya sama. Seperti dua pangsit dari satu adonan.",
                "P|Maksud Profesor, para penjaga itu buatanku?",
                "L|Atau buatan seseorang yang belajar darimu. Mantranya sama, tapi ejaannya berantakan. Seperti tulisan anak kecil.",
                "P|Anak kecil...",
                "L|Nah! Kau bergerak! Ulang dari awal!"),
            new StoryScene(null, null,
                "L|Kau sudah datang, Nila. Mbok menunggu dari tadi pagi. Dari bulan lalu, sebenarnya.",
                "P|Mbok tahu namaku?",
                "L|Kualiku yang tahu. Ia mendengar semua yang menetes dari atas. Termasuk air mata.",
                "L|Minum ini. Rasanya seperti kaus kaki, tapi jujur.",
                "P|...Uhuk! Uhuk!",
                "V|Ibu...? Ibu, di mana?",
                "P|Suara itu! Suara yang memanggilku sejak lantai satu. Dia memanggilku... Ibu?",
                "L|Sup cuma menghangatkan, Nduk. Ramuan yang menyakitkan. Tapi hari ini kau butuh yang kedua."),
            new StoryScene(null, null,
                "L|Kau membawa suara anak kecil di dalam topimu.",
                "P|Namanya Bao. Aku harus menemukannya. Apa Penjaga tahu di mana dia?",
                "L|Gerbang Bulan menyimpan bayangan semua malam. Lihatlah malam yang paling kau takuti.",
                "V|Nila, hentikan! Makhluk itu membuat semua orang takut!",
                "P|Itu suara Raja. Lalu cahaya ungu... topiku pecah jadi cahaya.",
                "L|Malam itu kau memberikan sesuatu yang terlalu besar untuk diberikan.",
                "P|Apa yang kuberikan?",
                "L|Naiklah. Jawabannya dibawa penjaga berikutnya. Gerbang ini hanya memantulkan, tidak menjelaskan."),
            new StoryScene(null, null,
                "L|HAH! Tongkat itu! Buatan tangan ini! Pantas bunyinya lain dari yang lain!",
                "P|Empu yang membuat tongkatku?",
                "L|'Buatkan yang kuat, Empu. Sebentar lagi ada yang lahir.' Kukira kau menikah!",
                "P|Ternyata aku mengukus.",
                "L|Kau memesan satu lagi. Sendok kecil, gagangnya bintang. 'Supaya dia bisa makan bersama kami.' Tidak pernah kau ambil.",
                "P|...Boleh kubawa sekarang?",
                "L|Sudah kubungkus sejak dulu. Hei, jangan menangis dekat lava. Uapnya perih.",
                "L|...Tuh. Mataku juga jadi perih."),
            new StoryScene(null, null,
                "L|Berhenti di situ. Kabar dari atas sudah sampai. Katanya kau yang membuat para penjaga itu.",
                "P|Tidak semuanya benar. Tapi sebagian, ya.",
                "L|Kincir kami dua kali roboh karena mereka. Orang-orang takut padamu, Nila.",
                "P|Mereka berhak takut. Aku tidak minta dimaafkan. Aku cuma mau lewat, dan membereskan semuanya.",
                "L|Hm. Angin tidak pernah bohong, dan anginmu tidak berbau jahat. Baunya... kukusan.",
                "L|Penjaga lantai 80 selalu menghadap ke bawah, seperti mencari seseorang. Kurasa kau harus tahu itu."),
            new StoryScene(null, null,
                "L|Lagunya berubah waktu kau masuk. Dengar? Tadi sedih. Sekarang... menunggu.",
                "P|Kristalmu menyimpan kenangan. Bisakah kau putarkan punyaku? Semuanya?",
                "L|Kenangan utuh itu berat. Kebanyakan orang meminta separuh saja.",
                "P|Aku sudah hidup dengan separuh. Aku mau semuanya.",
                "L|Kau menciptakannya dengan sayang, memberinya hatimu, lalu lupa padanya. Itu bukan kejahatan. Itu kecelakaan.",
                "P|Buat Bao, apa bedanya? Dia tetap sendirian.",
                "L|Kalau begitu, jangan cuma menang di atas sana. Pulanglah."),
            new StoryScene(null, null,
                "L|Nila. Kau sudah ingat. Aku melihatnya di matamu.",
                "P|Baginda tahu sejak awal. Baginda bilang istana ini direbut monster.",
                "L|Karena kalau kukatakan yang sebenarnya, aku harus mengaku: aku meminta seorang teman, lalu takut padanya.",
                "L|Ia tidak merebut istanaku. Akulah yang lari, dan mengunci pintunya dari luar.",
                "P|Jadi selama ini dia sendirian di dalam sana?",
                "L|Di meja makan yang panjang itu. Aku tahu persis rasanya. Itu yang paling memalukan.",
                "P|Aku akan menjemputnya. Dan Baginda akan meminta maaf. Bersamaku.",
                "L|...Ya. Ya! Suruh dapur menyalakan semua kukusan!")
        };

        static readonly StoryScene[] MemoryScenes =
        {
            new StoryScene("Kenangan 1 — Sebuah Nama", "Memory1",
                "N|Pecahan ungu itu hangat di telapak tanganmu. Lalu dunia berubah jadi loteng kecil berbau kayu.",
                "P|Seorang gadis menjahit pinggiran emas. Jahitannya miring, tapi dia bangga sekali.",
                "V|Nila, lilinnya sudah mau habis. Tidur, Nak.",
                "P|Nila... itu aku. Namaku Nila!",
                "P|Topi ini buatanku sendiri. Kujahit kebesaran supaya muat sampai aku dewasa.",
                "N|Satu pecahan kembali. Masih ada yang lain di atas sana."),
            new StoryScene("Kenangan 2 — Kursi-Kursi Kosong", "Memory2",
                "N|Sebuah meja makan sepanjang lorong. Lima puluh kursi. Satu orang.",
                "K|Masakan istana enak sekali, Nila. Sayang, makan sendirian membuat semuanya hambar.",
                "P|Baginda bisa mengundang rakyat, kan?",
                "K|Mereka takut pada mahkota ini. Bisakah sihirmu membuatkan aku... seorang teman?",
                "P|Aku mengenal Raja. Aku bekerja untuknya. Dan aku menjawab: 'Akan kucoba.'"),
            new StoryScene("Kenangan 3 — Api di Tengah Salju", "Memory3",
                "N|Salju. Wajah-wajah membiru. Dan jari-jarimu yang masih ingat satu mantra.",
                "P|Mereka kedinginan, jadi kunyalakan api. Sesederhana itu.",
                "P|Tapi setelah apinya menyala, aku tidak ingat lagi kenapa aku berjalan.",
                "N|Di setiap lantai yang kau turuni, satu pecahan jatuh dari topimu.",
                "P|Ingatanku tidak dicuri. Ia berjatuhan di sepanjang jalan turun."),
            new StoryScene("Kenangan 4 — Adonan Bintang", "Memory4",
                "N|Dapur istana, tengah malam. Tepung di mana-mana, bahkan di langit-langit.",
                "P|Tepung awan. Air embun. Sejumput cahaya bintang. Dan bahan terakhir...",
                "P|Di buku hanya tertulis satu kata: 'hati'.",
                "P|Tidak ada hati di rak dapur. Kalau begitu, kupinjamkan sedikit dari punyaku.",
                "N|Adonan itu berdenyut. Sekali. Dua kali."),
            new StoryScene("Kenangan 5 — Bao", "Memory5",
                "N|Tutup kukusan terangkat. Uap keemasan. Dua mata bulat mengerjap.",
                "B|...I... bu?",
                "P|Halo. Halo, kecil. Selamat datang.",
                "P|Kamu bulat sekali. Kunamai kamu Bao, ya?",
                "B|Bao! Bao, Bao!",
                "P|Aku yang membuatnya. Aku punya Bao. Dan aku... melupakannya."),
            new StoryScene("Kenangan 6 — Malam Mantra Itu Pecah", "Memory6",
                "N|Menara tertinggi. Hujan. Bao bersembunyi di balik jubahmu.",
                "K|Kembalikan dia jadi adonan, Nila. Rakyat takut. Aku juga.",
                "P|Dia tidak jahat, Baginda! Hatinya cuma belum penuh. Akan kupenuhi sekarang juga!",
                "N|Kau membuka topimu dan menuangkan semua kenanganmu, supaya menjadi hatinya.",
                "B|Ibu! Ibu, jangan!",
                "N|Cahaya ungu meledak. Ketika reda, kau berdiri di tangga, dan tidak tahu itu rumah siapa."),
            new StoryScene("Kenangan 7 — Di Balik Pintu", "Memory7",
                "N|Malam jamuan besar. Bao mengintip dari celah pintu.",
                "B|Banyak kursi! Bao boleh duduk?",
                "N|Gelas jatuh. Kursi terbalik. Seseorang menjerit, 'Monster!'",
                "B|...Bao salah apa?",
                "P|Kamu tidak salah apa-apa. Kami yang salah. Aku yang terlambat berdiri."),
            new StoryScene("Kenangan 8 — Lentera di Balkon", "Memory8",
                "N|Badai di puncak menara. Seekor pangsit kecil mengangkat lentera.",
                "B|Ibu turun, lalu tidak naik lagi. Bao tunggu. Bao tunggu lama.",
                "B|Bao buat adik-adik dari buku Ibu. Adik cari Ibu, ya? Bawa pulang.",
                "N|Tapi adonan tanpa hati hanya ingat separuh pesan. Mereka mencari. Lalu mereka mengamuk.",
                "P|Para penjaga itu tidak menghalangiku. Mereka dikirim untuk menjemputku."),
            new StoryScene("Kenangan 9 — Jalan Turun", "Memory9",
                "N|Tangga yang tidak habis-habis. Di setiap anak tangga, sesuatu berbunyi pecah.",
                "P|Di lantai sembilan puluh aku masih ingat wajahnya. Di lantai lima puluh, hanya namanya.",
                "P|Di lantai sepuluh aku cuma tahu bahwa aku harus kembali. Di lantai satu, aku tertidur.",
                "N|Pecahan terakhir pulang ke tempatnya. Topimu terasa lebih berat, dan akhirnya pas.",
                "P|Tunggu sebentar lagi, Bao. Ibu naik.")
        };

        /// <summary>Floor 100, before the fight.</summary>
        public static readonly StoryScene Duel = new StoryScene(null, null,
            "B|Siapa di situ? Pergi! Semua yang datang cuma menjerit!",
            "P|Bao. Ini aku. Ini Ibu.",
            "B|Bohong! Ibu sudah lupa Bao! Semua adik tidak pernah pulang. Semuanya!",
            "P|Aku memang lupa. Aku naik seratus lantai supaya ingat lagi.",
            "B|Kalau begitu... kalau begitu tangkap Bao! BAO MARAH!");

        public static readonly StoryScene Sorry = new StoryScene("Pulang", "Sorry",
            "N|Cahaya pelanginya meredup. Yang tersisa hanya pangsit kecil yang terengah-engah.",
            "B|Bao capek marah. Bao cuma mau Ibu pulang.",
            "P|Maaf. Maaf Ibu lama sekali. Maaf Ibu lupa.",
            "P|Ibu tidak bisa janji tidak akan lupa lagi. Tapi Ibu janji akan selalu naik mencarimu.",
            "B|...Seratus lantai?",
            "P|Seribu pun boleh.",
            "P|Lihat, Ibu bawakan sesuatu. Sendok kecil, gagangnya bintang. Ini punyamu.",
            "B|Punya Bao? Berarti... Bao boleh duduk di meja?");

        public static readonly StoryScene Feast = new StoryScene("Jamuan di Puncak Menara", null,
            "N|Malam itu semua kukusan istana menyala, dan warga dari sepuluh kota datang.",
            "Raja Pangsit|Bao. Kursi di sebelahku sudah lama kosong. Maukah kau memaafkan raja tua ini?",
            "B|Raja boleh duduk dekat Bao. Tapi bagi pangsitnya dua.",
            "Raja Pangsit|Tiga!",
            "Tetua Bolet|Kakek mengaku. Kakek mengenali topi itu sejak awal. Yang waktu itu bukan embun.",
            "Saudagar Karim|Tiga kantong kurma, lunas! Hari ini semua gratis!",
            "Bu Embun|Selimutnya masih Ibu simpan, Nak. Kalau-kalau dingin.",
            "Empu Bara|HAH! Siapa yang menaruh cabai di pangsitku?!",
            "Mbok Kuali|Hihihi.",
            "B|Ibu... besok Ibu masih ada?",
            "P|Besok masih ada. Lusa juga.",
            "P|Namaku Nila. Aku lupa banyak hal, dan di jalan pulang kutemukan lebih banyak lagi.");

        public static readonly StoryScene Finale = new StoryScene("TAMAT", "Feast",
            "N|Ternyata bahan terakhir dalam resep itu sederhana saja: duduk bersama.",
            "B|Tambah!");
    }
}
