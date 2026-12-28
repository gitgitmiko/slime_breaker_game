# Desain gameplay

Dumpling Witch (nama kode proyek: Slime Breaker) adalah action roguelite 3D offline untuk Android, potret, target 60 fps.

Satu run berlangsung di arena radius 22 m selama **100 lantai**. Level hero terpisah, maksimum **999**. Setiap lantai, cuaca dan siang/malam berganti. Setiap 10 lantai biome map berganti. Setiap 10 lantai muncul slime boss unik. Mengalahkan **Royal Slime** di lantai 100 menamatkan permainan.

## Loop

Menu → arena lantai 1 (hutan siang cerah) → gerak dan dash → penyihir otomatis menembakkan bolt sihir pelacak **hanya saat diam** ke musuh terdekat yang terlihat (seluruh arena; batu/pohon memblokir tembakan) → orb EXP → setiap naik **level hero**, serangan dasar **+10**, lalu permainan jeda dan menawarkan 3 upgrade (hero max Lv 999) → setiap kelipatan 5 **level hero** satu kristal power-up muncul di map yang sama → lantai N butuh **N×10** slime (lantai 1 = 10, lantai 2 = 20, …) sebelum **pintu** muncul; hero masuk dulu baru naik lantai → setiap kelipatan 10 **lantai** slime biasa lenyap, peringatan **BOSS LANTAI N**, kamera zoom ke bos, lalu pertarungan (boss memanggil 10 slime kecil tiap 20 detik) → Royal Slime di lantai 100 = tamat → emas disimpan → upgrade permanen di menu.

### Nyawa dan lanjutkan

Hero punya **3 nyawa** per run (hati merah di bawah pil Lv; nyawa terpakai jadi abu-abu). HP habis memakai satu nyawa: hero langsung bangkit dengan HP penuh, kebal 2,5 detik, dan toast **Nyawa berkurang!**. Saat nyawa terakhir habis, arena beku dan panel **Nyawa Habis** muncul dengan hitung mundur **5 detik** (cincin emas):

- **Game Baru** — run berakhir sebagai kekalahan (emas tetap masuk), arena dimuat ulang dari lantai 1.
- **Lanjutkan** — iklan layar penuh tampil (audio game dijeda, hitung mundur panel berhenti). Tombol tutup (X) baru muncul setelah 5 detik; setelah ditutup hero bangkit dengan HP penuh dan 3 nyawa lagi, lantai/level/item tetap.
- Hitung mundur habis tanpa pilihan → layar hasil **Kalah** seperti biasa.

Iklan interstitial tampil saat masuk lantai boss dan setiap power-up muncul. Untuk power-up, arena beku dan kristal baru jatuh setelah iklan ditutup (tepat setelah kartu level-up dipilih); kalau semua skill sudah MAX tidak ada kristal, jadi tidak ada iklan.

Nyawa ikut tersimpan di run-save (`RunSave.lives`; save lama = 3). Belum ada SDK jaringan iklan di proyek, jadi `AdService` menampilkan iklan internal (house ad) layar penuh; SDK seperti AdMob bisa dipasang lewat `AdService.Provider` tanpa mengubah alur. Keluar di tengah run menyimpan progres ke `slimebreaker-run.json`; tombol **Lanjutkan** di menu memulihkan lantai, level, skill, HP, dan EXP.

Hero adalah penyihir chibi bertopi raksasa dengan rambut bob pirang-merah muda (lihat `docs/art_direction.md`). Serangan dasar dianimasikan sebagai pukulan tongkat; bolt sihir lepas tepat saat tongkat menghantam. Mengambil power-up atau Boss Breaker memutar animasi Cast; mengalahkan boss memutar Victory. Menu utama menampilkan hero dengan animasi Menu (melambai, memutar tongkat) yang berayun pelan menghadap kamera.

Seluruh HUD dan menu memakai gaya yang sama dengan bar HP boss: kaca gelap, garis tepi tipis, pil berwarna untuk label (HP merah, EXP hijau, LANTAI biru, Lv ungu), track gelap dengan isi berkilap, dan teks tebal berbayang. Tombol utama berwarna solid (emas = aksi utama, ungu = pilihan aktif, merah = keluar/tutup), tombol lain kaca transparan; tombol bulat (jeda, pengaturan, dash) berupa cakram kaca dengan ikon. Dash menampilkan cincin cyan yang berputar saat cooldown terisi. HUD menampilkan **Lantai**, progres bunuh slime lantai itu (misalnya `3 / 10`), **Lv**, timer, HP, **EXP**, dan **kartu status** modern di kiri atas di bawah bar HP (panel kaca gelap, header STATUS, grid 2×5 sel label redup + nilai tebal; LS hijau, DEF/TAKEN biru, CRIT emas saat aktif, nilai 0 diredupkan): **DMG**, **CRIT**, **CRIT RATE**, **ATK SPD**, **RANGE**, **MOVE**, **EXP** (bonus), **LS**, dan **DEF** (pengurangan damage dari Defender) + **TAKEN** (persen damage yang masih masuk). Panah wayfinder menunjuk pintu dan power-up yang aktif. Angka damage mengambang di atas musuh (krem), critical (**CRIT** emas lebih besar), damage yang diterima hero (merah), dan heal lifesteal (**+N hijau** di atas kepala hero, digabung tiap 0,25 s). Bolt sihir dasar hanya tembak saat hero diam; jalan atau dash menahan serangan dasar. Skill power-up tetap jalan sambil bergerak.

## Kontrol

- Joystick di bawah tengah: tahan dan geser = jalan, usap cepat = dash ke arah usapan. Di luar joystick, geser = putar kamera.
- Di editor, dash = spasi.
- Dash punya cooldown dan jendela kebal singkat. Dash baru diabaikan selama cooldown — tekan beruntun tidak mengantri dash berikutnya. Terkena damage juga memberi kebal 0,35 s.
- Jeda: tombol II atau Escape. Dari jeda atau menu, ⚙ / Pengaturan memilih grafis Low / Medium / High (default High: bayangan 4096, soft, 2 cascade).

## Musuh

- Biasa: pelan, nyawa sedang.
- Cepat: kecil, lebih laju, nyawa rendah.
- Tank: besar, lambat, nyawa tinggi, menjatuhkan 2 orb.
- Jarak: menjaga jarak dan menembakkan bolt (`HostileProjectile`) yang terhalang obstacle.
- Semua slime menampilkan bar darah world-space di atas kepala.
- Kuota slime di lantai N adalah **N×10** (lantai 1 = 10, lantai 2 = 20, dst.). HUD di atas menampilkan progres itu. Lantai naik setelah hero **masuk pintu**, bukan otomatis. Slime sisa dihapus saat masuk pintu supaya kuota lantai berikutnya mulai dari nol.
- Setiap naik lantai, damage kontak slime **+1** dan HP slime **+10%** dari nyawa dasar. Boss menambah damage basic/skill/enrage **+3** per lantai.

## Boss (setiap 10 lantai)

Saat lantai mencapai kelipatan 10, arena masuk mode boss: minion lenyap, spawner berhenti, banner **BOSS LANTAI N** muncul, kamera zoom ke bos selama ~2,5 detik, lalu pertarungan dimulai. Boss memanggil **10 slime kecil setiap 20 detik** (maks ~14 hidup) supaya hero tetap bisa naik level dan mengambil power-up tiap 20 level. Setelah boss kalah, pintu muncul; masuk pintu baru ke lantai berikutnya.

HP boss = 22.500 per tingkat (lantai 10 = 22.500, lantai 20 = 45.000, … lantai 100 = 225.000; sejak 0.44.3, sebelumnya 7.500 per tingkat). Saat HP boss di bawah 30%, musik berganti ke `MUS_BossRage`. Damage boss naik tiap lantai: **basic 50 + 3×(lantai−1)**, **skill 100 + 3×(lantai−1)**, **skill enrage 200 + 3×(lantai−1)** (lantai 10 = 77 / 127 / 227). Ketika HP boss turun di bawah 30%, ia **enrage** dan bergantian memakai skill khas dan pamungkasnya (lihat tabel boss). Masuk enrage memutar **cutscene** 2,2 s: pertarungan beku, slow-motion, kamera zoom close-up ke boss, banner **ENRAGE!**, tubuh berdenyut merah-putih, gelombang kejut cincin api + guncangan kamera. Selama enrage tubuh boss terus berdenyut merah dan memercikkan bara; setiap skill enrage ditambah gelombang kejut cincin api, ledakan di target, dan guncangan kamera.

**HP boss** tampil di atas layar di bawah bar lantai selama boss hidup: pil **BOSS** (berubah **ENRAGE** berdenyut saat enrage), nama boss, bar merah (oranye saat enrage) dengan jejak damage kuning redup yang menyusul, dan angka `7.250 / 10.000` (pemisah ribuan titik). Bar lantai di stage boss hanya berlabel BOSS.

**Boss kebal power-up.** Hanya serangan dasar (bolt) yang melukai boss. Skill power-up (Cincin Es, Petir Berantai, Nova Api, Misil Arkana) tidak membidik boss dan sentuhan ke boss memunculkan **IMMUNE** abu-abu; skill tetap melukai minion. Setiap gelombang minion punya peluang **35%** berisi satu **slime emas pembawa** (berkilau emas). Bunuh slime itu untuk menjatuhkan kristal emas **Boss Breaker** (ditunjuk panah power-up). Mengambilnya membuat semua power-up yang dimiliki bisa melukai boss selama **60 detik**. Selama aktif hero memakai aura emas-merah (cincin cahaya di kaki, api naik, percikan, bara tiap 0,45 s) dan HUD menampilkan hitung mundur **BOSS BREAKER Ns**. Hanya satu Boss Breaker beredar sekaligus (pembawa/kristal/efek aktif), dan pembawa hanya muncul jika hero sudah punya minimal satu skill.

## Kota (0.42.0)

Lantai 5, 15, 25, ... 95 (`RunRules.IsTownFloor`) adalah kota aman: tanpa musuh, tanpa kuota, pintu utara langsung terbuka. Satu kota per bioma, memakai tanah, cahaya, dan cuaca bioma itu.

| Lantai | Kota | Bentuk | Bangunan khas | Pemimpin |
|---|---|---|---|---|
| 5 | Desa Jamur | lapangan bundar | balai tunggul pohon | Tetua Bolet |
| 15 | Kota Oasis | jalan pasar panjang | oasis dan obelisk | Saudagar Karim |
| 25 | Desa Perapian | setengah lingkaran | api besar | Bu Embun |
| 35 | Kota Penangkal | persimpangan empat blok | menara penangkal petir | Profesor Kilat |
| 45 | Kampung Kuali | jalan papan berkelok | kuali raksasa | Mbok Kuali |
| 55 | Kota Gerbang Bulan | jalan besar menyempit | gerbang bulan | Penjaga Luna |
| 65 | Kota Tempa | alun-alun persegi | landasan di atas lava | Empu Bara |
| 75 | Desa Kincir | jalan menanjak | kincir angin berputar | Kapten Bayu |
| 85 | Kota Prisma | segi enam | kristal raksasa | Nona Prisma |
| 95 | Ibu Kota Pangsit | dua jalan raya dan air mancur | pangsit emas | Raja Pangsit |

- Denah ada di `TownLayout` (jalan dan titik bangunan sebagai teks); bangunan menghadap jalan terdekat. Model: `asset_work/scripts/build_town.py`.
- Tiap kota dihuni 5 orang (`TownPerson`): pemimpin yang unik dan 4 warga dari 6 model, bajunya mengikuti warna kota. Model: `build_npc.py`, wajah: `build_hero_face.py` (`TEX_Npc_*`).
- Mendekat memunculkan tombol **Bicara** (`DialogueBox`): kamera pindah ke samping, teks mengetik sendiri, bibir dan suara mengikuti huruf. Ketuk = selesaikan baris / lanjut. Pemimpin memberi petunjuk jurus boss berikutnya.
- Di minimap, pemimpin = titik emas, warga = titik putih.

## Main story: Topi yang Lupa (0.43.0)

Naskah lengkap ada di `Story.cs` (baris "pembicara|teks"), alurnya dijalankan `StoryDirector`, dan ditampilkan `DialogueBox`.

Nila, penyihir istana, membuat Bao dari adonan bintang sebagai teman Raja Pangsit yang kesepian. Karena semua orang takut pada Bao, ia menuangkan seluruh ingatannya untuk menjadi hati Bao. Mantranya pecah, dan ia berjalan turun sambil melupakan semuanya. Bao membuat "adik-adik" (para boss) untuk mencarinya; masing-masing membawa satu pecahan ingatan Nila.

| Saat | Adegan |
|---|---|
| Lantai 1 | Pembuka bergambar |
| Lantai 5, 15, ... 95 | Percakapan utama dengan pemimpin kota. Pertama kali: pintu utara baru terbuka sesudahnya |
| Sesudah boss 10-90 | Kenangan 1-9, bergambar. Kenangan 1 mengembalikan namanya: Nila |
| Lantai 100 | Bao bicara sebelum bertarung; sesudahnya "Pulang", jamuan 3D dengan sepuluh pemimpin, lalu TAMAT |

- Adegan yang sudah dilihat dicatat di save meta (`storyOpening`, `storyTowns`, `storyMemories`) dan tidak mengganggu run berikutnya. Semua adegan bisa dilewati (**Lewati**).
- Setiap run, bicara dengan pemimpin memberi berkah kota: HP penuh dan +2 level (`RunSave.blessedTowns`), pengganti EXP lantai yang jadi kota. Pemimpin yang menunggu bertanda seru emas.
- Tujuan main quest tampil di bawah minimap.
- Ilustrasi: `asset_work/scripts/gflow_story_queue.py`, hasil di `asset_work/output/UI/Story`.

## Side quest (0.44.0)

Data dan naskah di `SideQuest.cs`, jalannya di `QuestDirector.cs`, efek item unik di `RelicPowers.cs`. Semua milik satu run dan tersimpan di `RunSave.quests`.

**Titipan warga** (satu per kota, penanda seru biru, selesai sebelum kota berikutnya). Tantangan tambahan selesai = Legend, gagal = Rare. Item 1 level di atas lantai kotanya (maks. Lv 10).

| Kota | Pemberi | Misi | Syarat Legend | Hadiah |
|---|---|---|---|---|
| 5 | Tole | 5 kelereng dari slime | nyawa utuh | Sepatu |
| 15 | Safa | 30 slime biru | 6 menit | Topi |
| 25 | Teh Hangat Sari | 6 kaus kaki dari slime | maks. 15 luka | Celana |
| 35 | Watt | 60 slime cyan | 5 menit | Baju |
| 45 | Mpok Genjer | 7 kunang-kunang di arena | 8 menit | Staff |
| 55 | Remang | 40 slime batu | nyawa utuh | Topi |
| 65 | Percik | 8 bara dari slime | maks. 15 luka | Baju |
| 75 | Layang | 6 potong layangan di arena | 8 menit | Sepatu |
| 85 | Kilau | 8 kristal dari slime | nyawa utuh | Celana |
| 95 | Putri Bakpao | 300 slime | nyawa utuh | Staff |

**Quest rahasia** (tanpa penanda, hadiah Ultra unik yang tidak dijatuhkan boss):

| Quest | Pemicu | Misi | Hadiah |
|---|---|---|---|
| Slime yang Lolos | Penjaga Jati 2x, lalu temukan Moci di belakang rumah | sentuh 3x dengan dash; kena bolt = ulang di lantai berikutnya | Sepatu Moci: dash meninggalkan jejak yang memperlambat |
| Bara Terakhir | diam 10 detik dekat api besar (kota 25) | 3 api, tiap luka memadamkan satu, 60 slime menyalakan satu; sampai lantai 29 | Jubah Bara: membakar slime di dekat hero |
| Sumpah Senyap | Penjaga Senyap 3x (kota 55) | 100 slime berturut-turut tanpa terluka | Topi Senyap: menahan 1 serangan tiap 12 detik |
| Lagu untuk Budi | Ceu Permata, Mang Pahat, Kilau (kota 85) | hafalkan 6 nada, sentuh 4 kristal berurutan dalam 60 detik | Tongkat Budi: 40% damage bolt ke sekitar |
| Kursi Kosong | 3 rahasia selesai, lalu Nenek Sutra (kota 95) | boss acak yang mengamuk sejak awal di lantai 96 | Celana Kursi Kosong: 1x per lantai jatuh tanpa kehilangan nyawa |

- Tombol **Pakai terbaik** di inventori (0.44.1) memakai item dengan angka tertinggi di tiap slot (`Inventory.EquipBest`, urutan `ItemData.Power`); item unik yang sedang dipakai tidak pernah dilepas.
- Hadiah datang sebagai surat lalu paket bersinar di depan hero, karena kota lama tidak bisa dikunjungi lagi.

## Minimap, jatuhan, dan kematian boss (0.44.0)

- Minimap memotret arena dari atas sekali per lantai (`Minimap.Photograph`), dengan cahaya siang yang rata di semua cuaca.
- Kristal power-up, item Ultra, paket, dan barang quest bersinar (`Radiance`) dan punya ikon di minimap. Panah penunjuk mengarah ke item Ultra kalau tidak ada kristal.
- Kematian boss (`BossController.Fall`, 4,9 detik): dunia meredup, kamera ke wajah boss, klip `Death` 3 detik, cahaya memancar, lalu pecah dan menjatuhkan item. Sesudahnya langsung ke kenangan. Bao tidak pecah, ia mengecil.

## Map dan cuaca

Masuk pintu meregenerasi arena (fade). Cuaca dan siang/malam berganti setiap lantai. Biome berganti setiap 10 lantai:

| Lantai | Biome | Nuansa |
|---|---|---|
| 1–10 | Hutan Rune | rumput, pohon, jamur |
| 11–20 | Reruntuhan Gurun | pasir, kaktus |
| 21–30 | Lembah Salju | es, duri es |
| 31–40 | Padang Petir | spire kilat |
| 41–50 | Rawa Beracun | akar, reed, spora |
| 51–60 | Lembah Bayangan | obelisk gelap |
| 61–70 | Kaldera Magma | batu lava, hujan abu |
| 71–80 | Puncak Badai | gerbang batu, hujan |
| 81–90 | Gua Kristal | spire kristal |
| 91–100 | Taman Kerajaan | kolom marmer emas |

| Lantai | Nama | HP | Skill khas | Pamungkas (setelah rage) |
|---|---|---|---|---|
| 10 | Rock Dumpling | 22.500 | Guling Batu: tiga batu menggelinding | Gempa Bumi: tiga gelombang tanah |
| 20 | Flame Dumpling | 45.000 | Napas Naga: semburan api menyapu | Cincin Neraka: gelombang api dan bola api |
| 30 | Frost Dumpling | 67.500 | Paku Es: tiga barisan paku es | Badai Beku: hujan es + hero melambat |
| 40 | Volt Dumpling | 90.000 | Petir Pemburu: enam sambaran mengejar hero | Pagar Listrik: enam garis petir, dua kali |
| 50 | Toxic Dumpling | 112.500 | Lumpur Racun: gumpalan racun + genangan | Gelembung Racun: spiral gelembung |
| 60 | Shadow Dumpling | 135.000 | Sergapan Bayangan: tenggelam, menyerang tiga kali dari tanah | Tebasan Gelap: lima tebasan silang |
| 70 | Magma Dumpling | 157.500 | Geyser Magma: semburan di bawah hero + lava | Lautan Lava: tiga cincin ledakan |
| 80 | Storm Dumpling | 180.000 | Tornado: dua tornado pemburu | Mata Badai: menarik hero, lalu meledak |
| 90 | Crystal Dumpling | 202.500 | Prisma: delapan kristal ditembakkan bergantian | Hujan Prisma: empat cincin peluru |
| 100 | Royal Dumpling | 225.000 | Titah Raja: spiral bintang pelangi | Pesta Kerajaan: dua jurus pamungkas boss lain |

Skill ada di `BossSkills`: tiap boss punya suara sendiri (`boss_rock` … `boss_royal`), gerak badan sendiri, dan tanda di tanah sebelum melukai. Saat rage boss mengaum (`rage`), membesar 15%, berdiri dalam pilar cahaya merah, dan bergantian memakai pamungkas. Crystal tetap punya perisai, Frost aura dingin, Magma jejak lava. Mengalahkan Royal = **Tamat!**

Pengaturan memuat dua slider volume (disimpan di save meta, `musicLevel`/`sfxLevel`): **Musik (BGM)** mengatur musik, **Suara game** mengatur efek suara dan ambience (hujan, angin, bed biome). Peluru musuh (slime ranged dan boss) tidak punya suara saat mengenai hero; yang terdengar hanya bunyi hit milik hero (`playerhit`).

## Keseimbangan (sejak 0.39.0 hanya satu mode)

Pilihan kesulitan dihapus; angka bekas mode Normal kini menjadi angka dasar di `RunRules` (HP slime x0,85, damage monster x0,75, jeda spawn x1,15, HP boss 22.500 per tingkat, EXP x1,25, power-up tiap 10 level), `BalanceConfig.baseHealth` 125, kartu level +0,2/0,6/1/2%, dan drop 8%. Run lama dari mode Easy/Hard dilanjutkan dengan angka ini.

Serangan dasar menjangkau seluruh arena (musuh terdekat, mengutamakan yang tidak terhalang); upgrade Reach dihapus. Peringkat permanen di lobi (+2 damage, +20 HP maksimal, +5% laju) dihitung oleh `RunStats.ApplyPermanent`, juga untuk run yang dilanjutkan.

## Kontrol satu jempol, EXP, dan sinar item (0.39.1)

- Dash hanya ada di joystick (`VirtualJoystick`): usap cepat (< 0,25 detik) = dash ke arah usapan; cooldown-nya cincin di sekeliling joystick. Joystick selalu diam di tempat; seluruh layar di luarnya memutar kamera (`CameraDragZone`). Sejak 0.40.0 mode mengambang, ketuk = dash, dan dash jari kedua dihapus.
- Butir EXP terbang ke hero dari mana pun di arena (`XPOrb`).
- Perlengkapan Legend (ungu) atau Ultra (oranye) yang dipakai membuat hero bersinar sesuai rarity tertinggi (`RarityAura`); makin banyak, makin tinggi sinarnya.

## Kehilangan nyawa dan lampu malam (0.40.0)

- HP habis: hero menghadap kamera, jatuh terduduk 1,8 detik (`RunRules.DownSeconds`, musuh berhenti), lalu bangkit dengan HP penuh dan kebal 3 detik; selama kebal ia berkedip di dalam pilar cahaya biru.
- Lantai malam mendapat sampai 14 lampion (`ArenaGenerator.PlaceLanterns`). Cahaya di tanah adalah sprite; satu lampu asli berpindah ke lampion terdekat (`NightLamps`).
- Iklan yang diblokir: setelah sekali diblokir, SDK AdMob di proses yang sama bisa terus menjawab "Internal error" walau jaringannya sudah bersih. **Coba Lagi** mengecek apakah server iklan terjangkau; kalau ya, game memulai ulang prosesnya dan langsung kembali ke run (`RunSaveService.ResumeAfterRestart`, `BootLoader`).
- Iklan yang belum ditonton ikut tersimpan: menutup game di layar iklan lalu Lanjutkan menampilkan iklannya lagi (lantai boss yang bossnya belum mulai, atau `RunSave.crystalsOwed` untuk power-up). `RunSave.floorCleared` menyimpan pintu boss yang sudah terbuka.

## Slime dan cara menyerangnya

| Slime | Ciri | Serangan (`AttackStyle`) |
|---|---|---|
| Hijau | tunas daun | Leap: merunduk, lalu melompat ke titik hero berdiri |
| Cyan | sirip | Charge: jalur panah di tanah, lalu menyeruduk lurus |
| Ungu batu | tempurung | Slam: hantaman melingkar |
| Biru | tetes air | Shoot: jalan acak, tembak air (memperlambat), jalan acak lagi |
| Merah | api di kepala | Shoot: jalan acak, bola api (bara di tanah), jalan acak lagi |
| Kuning | sumbu bom | Bomb: mendekat, membengkak, meledak (dihitung sebagai kalah) |

Semua serangan jarak dekat memberi tanda di tanah (`GroundMark`) sebelum melukai. Sebelum slime muncul ada rune di tanah selama 0,9 detik dan denyut di minimap (`EnemySpawner.Arrive`, `Minimap`).

## Item dan inventori

Monster menjatuhkan perlengkapan (5% per slime; boss menjatuhkan **4 item, salah satunya pasti Ultra**). Rarity memakai chance yang sama dengan kartu upgrade (Normal 65%, Rare 20%, Legend 10%, Ultra 5%). Stat dikali **band lantai** tempat item jatuh (lantai 1–10 = ×1, 11–20 = ×2, … 91–100 = ×10).

| Slot | Stat | Normal | Rare | Legend | Ultra |
|---|---|---|---|---|---|
| Staff | ATK serangan dasar | +100 | +250 | +500 | +1000 |
| Topi | HP | +20 | +50 | +120 | +250 |
| Baju | HP + DEF | +30, 1% | +75, 2% | +180, 3,5% | +360, 5% |
| Celana | HP | +15 | +40 | +100 | +200 |
| Sepatu | Move speed | +2% | +4% | +6% | +9% |

(Nilai di atas untuk level item 1 = lantai 1–10 (band 1); level 2 = lantai 11–20 dst. Staff terbaik level 1 = +1000, level 2 = +2000, level 3 = +3000. ATK dan HP dikali band; DEF +0,25% dan move +0,3% per band. Total DEF dibatasi 75%.)

Item diambil dengan berjalan ke permata berwarna rarity (ikon item melayang di atasnya; makin langka makin tinggi pilar cahayanya). Slot kosong langsung terpakai; item lain masuk tas (40 slot). Tombol tas di HUD membuka **Inventori** (game dijeda): kolom perlengkapan kiri, grid tas kanan, panel detail dengan perbandingan dan tombol **Pakai/Lepas** dan **Buang**. Item yang tertinggal saat masuk pintu/naik lantai otomatis diambil. Tas dan perlengkapan ikut tersimpan di save run (Lanjutkan).

## Upgrade run (level-up)

Setiap kartu level-up mendapat **rarity** acak (berlaku untuk semua jenis upgrade):

| Rarity | Warna | Chance | Kenaikan |
|---|---|---|---|
| Normal | hijau | 65% | +0,1% |
| Rare | biru | 20% | +0,3% |
| Legend | ungu | 10% | +0,5% |
| Ultra | oranye | 5% | +1% |

Kenaikan berlaku sebagai persen stat: DMG, HP, MOVE dikali (1 + p); cooldown serangan/dash dikali (1 − p); EXP, DEF, LS, CRIT RATE, CRIT ditambah p poin persen. DMG dan HP menyimpan pecahan (`damageCarry`/`healthCarry`) agar kartu kecil tetap terakumulasi. Status HUD menampilkan persen dengan 0,1% presisi.


Setiap naik level, serangan dasar otomatis **+10**, lalu pilihan 3 upgrade (nama berbahasa Inggris): **Power** (+20% damage), **Swiftness** (+12% gerak), **Vitality** (+25 HP), **Attack Speed**, **Dash**, **EXP**, **Defender** (-8% damage masuk, cap 60%), **Lifesteal**, **Crit Rate** (+8% peluang, cap 70%), dan **Critical** (+30% pengali crit, cap 3,5×). Hero mulai hanya dengan damage dasar — **tidak ada critical** sampai mengambil Crit Rate atau Critical. Crit Rate membuka peluang 8% dengan pengali 1,5×; Critical sendiri membuka crit (peluang 8%) dan menaikkan pengali. Serangan yang crit menampilkan angka **CRIT** emas.

## Skill power-up (tiap 20 level hero)

`StageManager` menjatuhkan kristal di arena yang sama (tanpa ganti peta). Menyentuh kristal memberi skill baru; jika semua sudah dimiliki, level skill naik (maks **10**). Slot skill di HUD menampilkan `Lv N`, dan **MAX** emas saat level 10. Jika keempat skill sudah MAX, kristal tidak muncul lagi. **Tekan tahan** slot skill (~0,45 s) untuk membuka kartu deskripsi: garis aksen warna skill, ikon, nama, pil level (`Lv 2/10`, emas `MAX`), deskripsi, tiga chip statistik (DMG + pecahan/lompatan/misil/radius + CD), baris bonus MAX (★ saat aktif), dan titik status boss; lepas untuk menutup.

Skala per level (1 → 10): damage +30%/level (×3,7 di level 10), +1 pecahan/lompatan/misil tiap 2 level, cooldown ×0,92/level (×0,47), radius +8%/level (×1,72). Level 10 membuka bonus MAX per skill (lihat kolom terakhir). Skill dijalankan `SkillController`. Nova Api adalah cincin api yang membesar dari hero (`FireNova`).

| Skill | Efek | Naik level | Bonus MAX (Lv 10) |
|---|---|---|---|
| Cincin Es | 3 pecahan es mengorbit hero (r 1,5 m). Musuh yang tersentuh terkena 7 damage per 0,5 s dan melambat 55% selama 1,6 s. | pecahan, radius, damage, putaran lebih cepat | slow 40% lebih kuat (hampir membeku) |
| Petir Berantai | Tiap 2,6 s menyambar musuh terdekat (≤ 8 m) lalu melompat ke ≤ 3 musuh lain dalam 3,8 m. | lompatan, damage, cooldown | lompatan tanpa penurunan damage (100%) |
| Nova Api | Tiap 4,2 s cincin api meledak keluar dari hero (radius 2,6 m). Musuh terkena saat tepi cincin menjangkau mereka, lalu terbakar 3 tick. Obstacle memblokir LOS. | radius, damage, cooldown | bakar 2× lebih kuat |
| Misil Arkana | Tiap 1,9 s menembakkan 2 misil pelacak ke musuh acak dalam 9,5 m. | misil, damage, cooldown | +2 misil tambahan |

## Progres permanen

Emas membeli peringkat damage, HP, dan laju. Kalau ada run tersimpan, tombol besar di menu adalah **LANJUTKAN**; **Main baru** (kecil, di atasnya) meminta konfirmasi sebelum menghapus run. Pilihan grafis ikut tersimpan. Meta-save: `Application.persistentDataPath/slimebreaker-save.json`. Progres run: `slimebreaker-run.json` (dihapus saat menang/kalah/Main baru).

## Audio

Orb EXP memakai bunyi "bloop" lembut bernada rendah; pemutaran beruntun pada id yang sama (pickup, kematian slime, hit) otomatis dilembutkan (`crowdFalloff`), jadi panen puluhan orb terdengar tenang. `AudioService` memutar musik per bioma (10 track + `MUS_Boss` saat boss, crossfade equal-power 1,6 s), ambience alam per bioma (`AMB_Night` untuk hutan/kerajaan malam) ditambah lapisan cuaca (hujan, angin), dan efek lewat pool 10 AudioSource dengan variasi pitch dan interval minimum per id supaya kerumunan tidak menumpuk jadi derau. Kamera utama membawa `AudioListener` (dipasang `ProjectSetup` dan dijaga `UrpSceneBootstrap`).

## Jual item

Di Inventori, tombol **Mode jual** membuat ketukan pada item menandainya (bukan memilihnya). Harga jual per rarity: Normal (hijau) 1 emas, Rare (biru) 3, Legend (ungu) 6, Ultra (oranye) 10. Tombol **rarity** dan **level** memilih filter, **Auto pilih** menandai semua item yang cocok (level "Semua" = semua level), **Jual** menjual semua yang ditandai dan emas langsung masuk ke save. Item yang sedang dipakai tidak pernah ikut terjual.

## Riwayat boss di menu

Save menyimpan `bossesDefeated` (rekor terbanyak boss lantai 10, 20, ... yang sudah dilewati; berdiri di lantai 11 berarti boss 10 terlewati, menang = 10). Dicatat saat jeda, keluar ke menu, tutup aplikasi, dan akhir run. Di menu utama, tiap boss itu berdiri sebagai dumpling kecil berwarna bosnya di belakang hero (boss 100 pelangi).

Latar menu utama memakai generator arena yang sama dengan game: biome, cuaca, dan siang/malam lantai terjauh yang pernah dicapai (`highestFloor`). Save baru menampilkan hutan siang (lantai 1). Area sekitar hero dan boss pajangan dikosongkan dari pohon/properti besar.

## Kamera

Pengaturan > Kamera punya dua mode (`ControlSettings.FixedCamera`, disimpan di `fixedCamera`): **3D** (bawaan) bebas diputar dengan geser layar; **2.5D** sudutnya tetap dan kamera hanya bergerak mengikuti hero. Di kedua mode, daun di antara kamera dan hero membuka (`_SB_SeeThrough` di `SlimeBreaker/Lit`), jadi pohon tidak menutupi hero.

Geser jari di mana pun di luar joystick dan tombol memutar kamera mengelilingi hero: ke samping = putar kiri/kanan (0,16° per piksel), ke atas/bawah = sudut kamera (dibatasi 32°–78°). Pengaturan > Putar (hanya di 3D): **Normal** (bawaan; geser kanan memutar pandangan ke kanan, geser atas menurunkan kamera = melihat ke atas) atau **Inverted** (dunia mengikuti jari: kedua arah dibalik). Pilihan tersimpan di save (`invertCamera`). Sudut menuju target dengan peredaman, dan fokus kamera saja yang tertinggal dari hero, sehingga putaran tidak mengayun. Joystick bergerak relatif kamera, jadi arah jalan mengikuti sudut baru. Tidak aktif saat jeda atau cutscene boss.
