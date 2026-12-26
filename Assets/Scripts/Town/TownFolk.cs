using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    public enum NpcModel { Leader, Merchant, Guard, Grandma, Boy, Girl, Worker }

    /// <summary>Who stands on a town's N spots, in the order of <see cref="TownLayout"/>: the leader first.</summary>
    public class TownPerson
    {
        public readonly NpcModel model;
        public readonly string name;
        public readonly string[] lines;

        TownPerson(NpcModel model, string name, params string[] lines)
        {
            this.model = model;
            this.name = name;
            this.lines = lines;
        }

        /// <summary>Small talk: all lines.</summary>
        public StoryScene Chat() => new StoryScene(null, null, System.Array.ConvertAll(lines, line => Story.Leader + "|" + line));

        /// <summary>A leader's last line, the advice against the next boss.</summary>
        public StoryScene Hint() => new StoryScene(null, null, Story.Leader + "|" + lines[lines.Length - 1]);

        /// <summary>A scene that ends with the leader's advice.</summary>
        public StoryScene WithHint(StoryScene scene)
        {
            var script = new List<string>();
            foreach (var (who, text) in scene.lines)
                script.Add(who + "|" + text);
            script.Add(Story.Leader + "|" + lines[lines.Length - 1]);
            return new StoryScene(scene.title, scene.picture, script.ToArray());
        }

        public static TownPerson[] Of(Biome biome) => People[biome];

        /// <summary>Colour of the townsfolk's tinted cloth.</summary>
        public static Color Cloth(Biome biome) => biome switch
        {
            Biome.Desert => new Color(0.95f, 0.50f, 0.14f),
            Biome.Snow => new Color(0.30f, 0.56f, 0.90f),
            Biome.Thunder => new Color(0.95f, 0.76f, 0.18f),
            Biome.Swamp => new Color(0.46f, 0.62f, 0.22f),
            Biome.Shadow => new Color(0.50f, 0.32f, 0.82f),
            Biome.Volcano => new Color(0.82f, 0.24f, 0.14f),
            Biome.Storm => new Color(0.24f, 0.44f, 0.82f),
            Biome.Crystal => new Color(0.72f, 0.50f, 0.96f),
            Biome.Royal => new Color(0.84f, 0.18f, 0.24f),
            _ => new Color(0.36f, 0.62f, 0.24f)
        };

        static readonly Dictionary<Biome, TownPerson[]> People = new Dictionary<Biome, TownPerson[]>
        {
            [Biome.Forest] = new[]
            {
                new TownPerson(NpcModel.Leader, "Tetua Bolet", "Ah, penyihir muda! Selamat datang di Desa Jamur.", "Hutan ini dulu tenang. Lalu para slime datang dari atas menara, lantai demi lantai.",
                    "Di lantai 10 menunggu Rock Dumpling. Kalau ia menggulingkan batu, jangan lari lurus. Menghindarlah ke samping!"),
                new TownPerson(NpcModel.Merchant, "Mbak Pandan", "Jamur segar, jamur panggang, jamur rasa jamur!", "Tenang, yang merah berbintik itu atap rumah. Yang itu jangan digigit."),
                new TownPerson(NpcModel.Boy, "Tole", "Wah, topimu besar sekali! Muat berapa slime?", "Kalau sudah besar aku mau jadi penyihir. Atau tukang pangsit. Aku belum memutuskan."),
                new TownPerson(NpcModel.Guard, "Penjaga Jati", "Gerbang selatan aman. Tidak ada slime yang lolos sepanjang giliranku.", "...Ada satu yang lolos, tapi dia lucu, jadi tidak kuhitung."),
                new TownPerson(NpcModel.Grandma, "Nenek Pakis", "Duduklah sebentar, Nak. Perjalananmu masih panjang.", "Pintu utara membawa ke lantai berikutnya. Lewatlah kalau kau sudah siap.")
            },
            [Biome.Desert] = new[]
            {
                new TownPerson(NpcModel.Leader, "Saudagar Karim", "Selamat datang di Kota Oasis, permata di tengah pasir!", "Karavanku berhenti berjalan sejak api menutup jalan ke utara.",
                    "Itu ulah Flame Dumpling di lantai 20. Napasnya menyapu dari satu sisi ke sisi lain. Berjalanlah mendahului apinya."),
                new TownPerson(NpcModel.Merchant, "Bu Kurma", "Kurma manis, kain sejuk, dan bayangan gratis!", "Bayangannya sungguhan gratis. Duduk saja."),
                new TownPerson(NpcModel.Worker, "Mang Pasir", "Setiap pagi kusapu pasir dari jalan. Setiap sore pasirnya kembali.", "Kami sudah berteman sekarang."),
                new TownPerson(NpcModel.Girl, "Safa", "Aku pernah lihat slime berenang di oasis!", "Airnya jadi biru muda seharian. Kata Ayah, jangan diminum."),
                new TownPerson(NpcModel.Guard, "Penjaga Rimal", "Siang di sini membakar, malamnya menggigit.", "Kalau panas, berdirilah di balik batu. Slime api tidak bisa menembaknya tembus.")
            },
            [Biome.Snow] = new[]
            {
                new TownPerson(NpcModel.Leader, "Bu Embun", "Masuk, masuk! Hangatkan tanganmu di api besar kami.", "Kami menjaga api ini bergiliran, siang dan malam.",
                    "Frost Dumpling di lantai 30 membekukan langkahmu. Jangan berdiri diam di barisan paku esnya."),
                new TownPerson(NpcModel.Grandma, "Nenek Salju", "Dulu aku juga berpetualang, tahu?", "Sampai lantai 31. Lalu lututku bilang cukup.", "Coba berdiri diam di dekat api besar. Kalau kau sabar, kadang baranya mau ikut."),
                new TownPerson(NpcModel.Merchant, "Teh Hangat Sari", "Cokelat panas? Teh jahe? Kaus kaki kering?", "Yang paling laku kaus kaki. Selalu kaus kaki."),
                new TownPerson(NpcModel.Boy, "Beku", "Aku membuat orang-orangan salju, tapi dia mirip slime.", "Jadi kuberi topi. Sekarang dia mirip kamu!"),
                new TownPerson(NpcModel.Worker, "Pak Cemara", "Kayu bakar cukup untuk semusim lagi.", "Di sini musim cuma satu, jadi hitungannya mudah.")
            },
            [Biome.Thunder] = new[]
            {
                new TownPerson(NpcModel.Leader, "Profesor Kilat", "Jangan sentuh yang berputar! ...Atau yang menyala. Selamat datang!", "Penangkal ini menampung petir untuk seluruh kota. Rambutku cuma efek samping.",
                    "Volt Dumpling di lantai 40 mengejarmu dengan petir. Tandanya muncul di tanah lebih dulu. Teruslah bergerak!"),
                new TownPerson(NpcModel.Merchant, "Neng Tembaga", "Payung karet, sepatu karet, topi karet!", "Lengkap satu set, dijamin kering dan tidak kesetrum."),
                new TownPerson(NpcModel.Worker, "Mas Kabel", "Kata Profesor, kabel biru ke lubang biru.", "Masalahnya, sejak kemarin semua kabelnya biru."),
                new TownPerson(NpcModel.Boy, "Watt", "Satu, dua, tiga... DUAR! Tiga hitungan, berarti petirnya masih jauh.", "Kalau hitungannya nol, lari."),
                new TownPerson(NpcModel.Guard, "Penjaga Guruh", "Hati-hati di luar tembok. Slime cyan suka menyeruduk lurus.", "Tunggu dia maju, lalu melangkah ke samping.")
            },
            [Biome.Swamp] = new[]
            {
                new TownPerson(NpcModel.Leader, "Mbok Kuali", "Hihihi, jangan takut. Yang ini sup, bukan ramuan.", "...Yang kiri sup. Yang kanan ramuan. Atau sebaliknya.",
                    "Toxic Dumpling di lantai 50 suka melempar lumpur. Genangannya tinggal lama, jadi jangan sampai terpojok."),
                new TownPerson(NpcModel.Girl, "Ciput", "Rumah kami berkaki, jadi kalau air naik kami tidak basah.", "Kodok-kodok iri sekali."),
                new TownPerson(NpcModel.Worker, "Bang Rawa", "Papan jalannya licin. Injak yang berbunyi, jangan yang diam.", "Yang diam biasanya buaya."),
                new TownPerson(NpcModel.Merchant, "Mpok Genjer", "Kunang-kunang dalam botol, terang sampai pagi!", "Mereka digaji, kok. Pakai madu."),
                new TownPerson(NpcModel.Grandma, "Nenek Lumut", "Kau membawa bau hutan di jubahmu, Nak.", "Sudah lama tidak ada yang datang dari bawah.")
            },
            [Biome.Shadow] = new[]
            {
                new TownPerson(NpcModel.Leader, "Penjaga Luna", "Pelankan langkahmu. Gerbang Bulan sedang mendengarkan.", "Di sini malam tidak pernah benar-benar pergi. Kami belajar melihat dengan cahaya kecil.",
                    "Shadow Dumpling di lantai 60 tenggelam ke dalam tanah. Saat ia hilang, jangan diam di tempat."),
                new TownPerson(NpcModel.Guard, "Penjaga Senyap", "...", "...Maaf. Jarang ada yang mengajakku bicara duluan."),
                new TownPerson(NpcModel.Merchant, "Nyai Kelam", "Lilin ungu, lilin hitam, lilin yang lebih hitam.", "Yang ketiga itu cuma untuk pajangan."),
                new TownPerson(NpcModel.Girl, "Remang", "Bayanganku tadi melambai duluan. Kamu lihat, tidak?", "Dia memang lebih ramah daripada aku."),
                new TownPerson(NpcModel.Grandma, "Nenek Temaram", "Kau sudah melewati separuh menara, Nak.", "Yang di atas lebih gelap daripada malam kami. Jaga cahayamu.")
            },
            [Biome.Volcano] = new[]
            {
                new TownPerson(NpcModel.Leader, "Empu Bara", "HAH! Akhirnya tamu yang tidak meleleh di jalan!", "Landasan ini menempa tongkat para penyihir sejak gunung masih muda.",
                    "Magma Dumpling di lantai 70 menyemburkan geyser dari bawah kakimu. Tanah menyala? Pindah!"),
                new TownPerson(NpcModel.Worker, "Kang Arang", "Kipas lavanya jangan terlalu kencang. Jangan terlalu pelan juga.", "Tiga puluh tahun, aku masih belum tahu yang pas."),
                new TownPerson(NpcModel.Merchant, "Teteh Sekam", "Sate bakar lava! Matang dalam dua detik!", "Tiga detik jadi arang. Jadi makannya cepat, ya."),
                new TownPerson(NpcModel.Boy, "Percik", "Kata Empu, aku boleh pegang palu kalau sudah kuat mengangkatnya.", "Hari ini sudah bergeser sedikit!"),
                new TownPerson(NpcModel.Guard, "Penjaga Kawah", "Abu turun lagi. Pakai topi itu sudah pilihan bagus.", "Slime merah meninggalkan bara di tanah. Perhatikan pijakanmu.")
            },
            [Biome.Storm] = new[]
            {
                new TownPerson(NpcModel.Leader, "Kapten Bayu", "Pegang topimu! Anginnya sedang riang hari ini.", "Kincir ini menggiling gandum untuk separuh menara. Kalau ia berhenti, semua orang lapar.",
                    "Storm Dumpling di lantai 80 memanggil tornado yang mengejarmu. Larilah memutar, jangan lurus."),
                new TownPerson(NpcModel.Merchant, "Mbak Gandum", "Roti hangat dari kincir! Yang ini sempat terbang dua kali.", "Jadi lebih ringan."),
                new TownPerson(NpcModel.Girl, "Layang", "Layang-layangku tidak pernah turun sejak bulan lalu.", "Talinya kuikat ke pagar supaya dia tidak kesepian."),
                new TownPerson(NpcModel.Worker, "Pakde Giling", "Dengar bunyi kincirnya? Kriet, kriet, wuus.", "Kalau jadi kriet, kriet, kriet, artinya aku harus naik."),
                new TownPerson(NpcModel.Grandma, "Nenek Awan", "Rumahku dulu di sebelah sana.", "Tadi malam anginnya kencang.")
            },
            [Biome.Crystal] = new[]
            {
                new TownPerson(NpcModel.Leader, "Nona Prisma", "Ssst... kristalnya sedang bernyanyi. Kau mendengarnya juga?", "Setiap kristal menyimpan satu kenangan menara ini. Akhir-akhir ini lagunya sedih.",
                    "Crystal Dumpling di lantai 90 berlindung di balik perisai. Tunggu perisainya redup, baru serang."),
                new TownPerson(NpcModel.Boy, "Kilau", "Aku menjilat satu kristal kemarin.", "Rasanya ungu."),
                new TownPerson(NpcModel.Merchant, "Ceu Permata", "Semua kristal di sini asli dan punya nama.", "Yang ini Budi. Dia tidak dijual."),
                new TownPerson(NpcModel.Guard, "Penjaga Bening", "Pantulannya membingungkan. Kemarin aku menangkap bayanganku sendiri.", "Dia tidak melawan."),
                new TownPerson(NpcModel.Worker, "Mang Pahat", "Kristal tidak dipotong. Diminta baik-baik.", "Butuh kira-kira seminggu per potong.")
            },
            [Biome.Royal] = new[]
            {
                new TownPerson(NpcModel.Leader, "Raja Pangsit", "Mendekatlah, penyihir. Mahkotaku berat, tapi hatiku lebih berat.", "Royal Dumpling merebut istanaku di lantai 100. Ia meniru semua jurus para penjaga di bawahnya.",
                    "Kau sudah mengalahkan mereka satu per satu. Tidak ada orang lain yang lebih siap darimu."),
                new TownPerson(NpcModel.Guard, "Kapten Garda", "Garda kerajaan berjaga siang dan malam.", "Kami bukan takut naik ke lantai 100. Kami... menunggu saat yang tepat."),
                new TownPerson(NpcModel.Merchant, "Nyonya Kukus", "Pangsit kerajaan! Resep asli, kulit setipis awan!", "Raja menghabiskan dua keranjang tiap pagi. Tolong jangan bilang siapa-siapa."),
                new TownPerson(NpcModel.Girl, "Putri Bakpao", "Kalau Ayah dapat istananya kembali, kamu boleh main ke kamarku.", "Ada perosotannya!"),
                new TownPerson(NpcModel.Grandma, "Nenek Sutra", "Aku menjahit jubah untuk tiga raja, Nak.", "Yang berikutnya kusiapkan untukmu.", "Di meja Raja ada kursi yang selalu kosong. Datanglah lagi kalau kau sudah menolong mereka yang dilupakan.")
            }
        };
    }
}
