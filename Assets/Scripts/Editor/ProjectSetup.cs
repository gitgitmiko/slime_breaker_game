using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimeBreaker.EditorTools
{
    public static class ProjectSetup
    {
        const string ArtRoot = "Assets/Art";
        const string AudioRoot = "Assets/Audio";
        const string OutputRoot = "asset_work/output";
        const string TextureSource = "asset_work/textures";

        const string AppVersion = "0.44.3";

        static Sprite panelSprite;
        static Sprite buttonSprite;
        static Sprite dangerSprite;
        static Sprite goldSprite;
        static Sprite slotSprite;
        static Sprite barSprite;
        static Sprite joystickBaseSprite;
        static Sprite joystickKnobSprite;
        static Sprite circleSprite;
        static Sprite whiteSprite;
        static Sprite cardSprite;
        static Sprite pillSprite;
        static Sprite trackSprite;
        static Sprite fillSprite;
        static Sprite ghostSprite;
        static Sprite circleGlassSprite;
        static GameObject itemPickupPrefab;
        static readonly string[] ItemIconNames = { "Staff", "Hat", "Armor", "Pants", "Boots" };

        static Sprite[] ItemIcons()
        {
            var icons = new Sprite[ItemIconNames.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/ICON_Item_" + ItemIconNames[i] + ".png");
                if (icons[i] == null)
                    Debug.LogWarning("Ikon item hilang: " + ItemIconNames[i]);
            }
            return icons;
        }
        static Sprite ringSprite;
        static Sprite gearSprite;
        static Sprite pauseIconSprite;
        static Sprite heartSprite;
        static Sprite greenSprite;
        static Sprite blueSprite;
        static Sprite skillSlotSprite;
        static Sprite cardTintSprite;
        static Sprite tagSprite;
        static Sprite washSprite;
        static Sprite circleGoldSprite;
        static Sprite circleRedSprite;
        static Sprite ribbonSprite;
        static Sprite ribbonVioletSprite;
        static Sprite burstSprite;
        static Sprite fadeSprite;
        static Sprite closeSprite;
        static Sprite pointerSprite;
        static Sprite playIconSprite;
        static Sprite logoSprite;
        static Sprite avatarSprite;
        static Sprite keyArtSprite;
        static Font displayFont;
        static Font bodyFont;
        static readonly Color Ink = new Color(0.133f, 0.07f, 0.247f);
        static readonly Color Cream = new Color(1f, 0.957f, 0.847f);
        static readonly Color Gold = new Color(1f, 0.83f, 0.3f);
        static readonly Color AccentViolet = new Color(0.62f, 0.5f, 1f);
        static readonly Color AccentRed = new Color(0.86f, 0.22f, 0.3f);
        static readonly Color AccentGreen = new Color(0.36f, 0.86f, 0.46f);
        static readonly Color AccentBlue = new Color(0.36f, 0.72f, 1f);
        static readonly Color TextDim = new Color(0.76f, 0.7f, 0.98f);
        static Material additiveParticleMaterial;
        static Material trailMaterial;
        static Material forestGroundMaterial;
        static Material snowGroundMaterial;
        static Material sandGroundMaterial;
        static Material thunderGroundMaterial;
        static Material swampGroundMaterial;
        static Material shadowGroundMaterial;
        static Material volcanoGroundMaterial;
        static Material stormGroundMaterial;
        static Material crystalGroundMaterial;
        static Material royalGroundMaterial;
        static RenderPipelineAsset[] graphicsPresets;

        [MenuItem("Slime Breaker/Build Android APK")]
        public static void BuildAndroidApk()
        {
            BuildAndroid(false);
        }

        /// <summary>
        /// Google Play upload: an Android App Bundle signed with the upload key from
        /// ~/.slimebreaker/upload-keystore.properties (outside the repository; see docs/play_store.md).
        /// </summary>
        [MenuItem("Slime Breaker/Build Android App Bundle (Play Store)")]
        public static void BuildAndroidAab()
        {
            BuildAndroid(true);
        }

        static void BuildAndroid(bool bundle)
        {
            string marker = bundle ? "SLIMEBREAKER_AAB" : "SLIMEBREAKER_APK";
            try
            {
                ConfigurePlayerSettings();
                EditorUserBuildSettings.buildAppBundle = bundle;
                if (bundle)
                    UseUploadKeystore();
                else
                    PlayerSettings.Android.useCustomKeystore = false;

                var output = AndroidOutputPath(bundle ? "Builds/SlimeBreaker.aab" : "Builds/SlimeBreaker.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)) ?? "Builds");

                BuildReport report;
                try
                {
                    report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                    {
                        scenes = new[]
                        {
                            "Assets/Scenes/Boot.unity",
                            "Assets/Scenes/MainMenu.unity",
                            "Assets/Scenes/GameArena.unity"
                        },
                        locationPathName = output,
                        target = BuildTarget.Android,
                        options = BuildOptions.CompressWithLz4,
                        // Sideload APKs only ever request AdMob test ads; the Play bundle uses the real unit.
                        extraScriptingDefines = bundle ? Array.Empty<string>() : new[] { "SB_ADMOB_TEST" }
                    });
                }
                finally
                {
                    // Never leave signing secrets in ProjectSettings.asset.
                    PlayerSettings.Android.useCustomKeystore = false;
                    PlayerSettings.Android.keystorePass = string.Empty;
                    PlayerSettings.Android.keyaliasPass = string.Empty;
                    PlayerSettings.Android.keystoreName = string.Empty;
                    PlayerSettings.Android.keyaliasName = string.Empty;
                    EditorUserBuildSettings.buildAppBundle = false;
                    AssetDatabase.SaveAssets();
                }

                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError(marker + "_FAIL " + report.summary.result);
                    if (Application.isBatchMode)
                        EditorApplication.Exit(1);
                    return;
                }

                Debug.Log(marker + "_OK " + Path.GetFullPath(output));
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogError(marker + "_FAIL\n" + error);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                else
                    throw;
            }
        }

        static void UseUploadKeystore()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string file = Environment.GetEnvironmentVariable("SLIMEBREAKER_KEYSTORE_PROPERTIES");
            if (string.IsNullOrEmpty(file))
                file = Path.Combine(home, ".slimebreaker", "upload-keystore.properties");
            if (!File.Exists(file))
                throw new InvalidOperationException("Upload keystore tidak ditemukan: " + file + " (lihat docs/play_store.md).");
            var values = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(file))
            {
                int split = line.IndexOf('=');
                if (split > 0)
                    values[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = values["keystore"];
            PlayerSettings.Android.keystorePass = values["storePass"];
            PlayerSettings.Android.keyaliasName = values["alias"];
            PlayerSettings.Android.keyaliasPass = values["keyPass"];
        }

        static string AndroidOutputPath(string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildOutput")
                    return args[i + 1];
            }
            return fallback;
        }

        [MenuItem("Slime Breaker/Build Project")]
        public static void BuildAll()
        {
            try
            {
                Run();
                Debug.Log("SLIMEBREAKER_SETUP_OK");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogError("SLIMEBREAKER_SETUP_FAIL\n" + error);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                else
                    throw;
            }
        }

        static void Run()
        {
            foreach (var dir in new[]
            {
                "Assets/Prefabs/Player", "Assets/Prefabs/Enemies", "Assets/Prefabs/Bosses", "Assets/Prefabs/Environment",
                "Assets/Prefabs/Pickups", "Assets/Prefabs/VFX", "Assets/Prefabs/Skills", "Assets/Prefabs/UI", "Assets/Animations",
                "Assets/ScriptableObjects/Enemies", "Assets/ScriptableObjects/Upgrades", "Assets/ScriptableObjects/Skills",
                "Assets/ScriptableObjects/Balance", "Assets/Scenes", "Assets/Art/Textures", "Assets/Art/VFX"
            })
                Directory.CreateDirectory(dir);

            EnsureObstacleLayer();
            SyncArt();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureTextures();
            ConfigureAudio();
            LoadUiArt();
            SharedMaterials();
            var models = AssetDatabase.FindAssets("t:Model", new[] { ArtRoot });
            foreach (var guid in models)
                ConfigureModel(AssetDatabase.GUIDToAssetPath(guid));
            ConvertMaterials();
            ConfigureRenderPipeline();

            var heroClips = LoadClips("Assets/Art/Characters/Hero/CHR_Hero_Main.fbx");
            // Mixamo clips take the place of the hero's own clip of the same name (when the uncommitted FBX is there).
            var mixamoClips = LoadClips("Assets/Art/Characters/Hero/CHR_Hero_Mixamo.fbx");
            var ownMenu = heroClips["Menu"];
            foreach (var pair in mixamoClips)
                heroClips[pair.Key] = pair.Value;
            var normalClips = LoadClips("Assets/Art/Enemies/Slime/ENM_Slime_Normal.fbx");
            var fastClips = LoadClips("Assets/Art/Enemies/Slime/ENM_Slime_Fast.fbx");
            var tankClips = LoadClips("Assets/Art/Enemies/Slime/ENM_Slime_Tank.fbx");
            var bossClips = LoadClips("Assets/Art/Enemies/SlimeKing/BOSS_SlimeKing.fbx");

            var heroController = BuildController("Assets/Animations/CHR_Hero_Main.controller", heroClips, "Run", true, false);
            var heroMenuController = BuildMenuController("Assets/Animations/CHR_Hero_Menu.controller", ownMenu, mixamoClips);
            var normalController = BuildController("Assets/Animations/ENM_Slime_Normal.controller", normalClips, "Move", false, false);
            var fastController = BuildController("Assets/Animations/ENM_Slime_Fast.controller", fastClips, "Move", false, false);
            var tankController = BuildController("Assets/Animations/ENM_Slime_Tank.controller", tankClips, "Move", false, false);
            RuntimeAnimatorController SlimeController(string name) => BuildController("Assets/Animations/" + name + ".controller", LoadClips("Assets/Art/Enemies/Slime/" + name + ".fbx"), "Move", false, false);
            var waterController = SlimeController("ENM_Slime_Water");
            var fireController = SlimeController("ENM_Slime_Fire");
            var bombController = SlimeController("ENM_Slime_Bomb");
            var bossController = BuildController("Assets/Animations/BOSS_SlimeKing.controller", bossClips, "Move", false, true);

            var vfx = VfxSet();

            var normalDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Normal.asset", "Slime", 24, 2.35f, 8, 1.15f, 1.0f, 3, false, AttackStyle.Leap, sign: new Color(0.35f, 1f, 0.5f));
            var fastDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Fast.asset", "Slime Cepat", 14, 3.4f, 6, 1.0f, 1.6f, 4, false, AttackStyle.Charge, sign: new Color(0.3f, 0.95f, 1f));
            var tankDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Tank.asset", "Slime Tank", 64, 1.35f, 14, 1.4f, 1.3f, 8, false, AttackStyle.Slam, sign: new Color(0.72f, 0.45f, 1f));
            var waterDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Water.asset", "Slime Air", 18, 2.15f, 7, 1f, 0f, 4, false, AttackStyle.Shoot, sign: new Color(0.25f, 0.55f, 1f));
            var fireDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Fire.asset", "Slime Api", 18, 2.15f, 7, 1f, 0f, 4, false, AttackStyle.Shoot, sign: new Color(1f, 0.3f, 0.15f));
            var bombDef = Enemy("Assets/ScriptableObjects/Enemies/ENM_Slime_Bomb.asset", "Slime Bom", 16, 3.0f, 15, 1.2f, 0f, 5, false, AttackStyle.Bomb, sign: new Color(1f, 0.8f, 0.15f));
            int bossHit = RunRules.BossBasicDamage;
            var bossDef = Enemy("Assets/ScriptableObjects/Enemies/BOSS_SlimeKing.asset", "Royal Dumpling", 100000, 2.1f, bossHit, 1.7f, 0.8f, 80, true, kind: BossKind.Royal);
            var bossDefs = new[]
            {
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_RockSlime.asset", "Rock Slime", 10000, 1.8f, bossHit, 1.8f, 0.85f, 40, true, incoming: 0.65f, kind: BossKind.Rock, tint: BossCatalog.Tint(BossKind.Rock)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_FlameSlime.asset", "Flame Slime", 20000, 2.15f, bossHit, 1.7f, 0.8f, 45, true, kind: BossKind.Flame, tint: BossCatalog.Tint(BossKind.Flame)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_FrostSlime.asset", "Frost Slime", 30000, 1.9f, bossHit, 1.7f, 0.8f, 50, true, kind: BossKind.Frost, tint: BossCatalog.Tint(BossKind.Frost)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_VoltSlime.asset", "Volt Slime", 40000, 2.55f, bossHit, 1.6f, 0.7f, 55, true, kind: BossKind.Volt, tint: BossCatalog.Tint(BossKind.Volt)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_ToxicSlime.asset", "Toxic Slime", 50000, 2.0f, bossHit, 1.7f, 0.8f, 60, true, kind: BossKind.Toxic, tint: BossCatalog.Tint(BossKind.Toxic)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_ShadowSlime.asset", "Shadow Slime", 60000, 2.4f, bossHit, 1.6f, 0.7f, 65, true, kind: BossKind.Shadow, tint: BossCatalog.Tint(BossKind.Shadow)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_MagmaSlime.asset", "Magma Slime", 70000, 1.85f, bossHit, 1.8f, 0.85f, 70, true, kind: BossKind.Magma, tint: BossCatalog.Tint(BossKind.Magma)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_StormSlime.asset", "Storm Slime", 80000, 2.2f, bossHit, 1.7f, 0.75f, 75, true, kind: BossKind.Storm, tint: BossCatalog.Tint(BossKind.Storm)),
                Enemy("Assets/ScriptableObjects/Enemies/BOSS_CrystalSlime.asset", "Crystal Slime", 90000, 1.7f, bossHit, 1.7f, 0.8f, 80, true, incoming: 0.8f, kind: BossKind.Crystal, tint: BossCatalog.Tint(BossKind.Crystal)),
                bossDef
            };

            var upgrades = new[]
            {
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Damage.asset", UpgradeKind.Damage, "Power", "+20% magic damage", 0.2f, "Assets/Art/UI/Icons/ICON_Upgrade_Damage.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Speed.asset", UpgradeKind.Speed, "Swiftness", "+12% move speed", 0.12f, "Assets/Art/UI/Icons/ICON_Upgrade_Speed.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Health.asset", UpgradeKind.Health, "Vitality", "+25 max HP", 25f, "Assets/Art/UI/Icons/ICON_Upgrade_Health.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_AttackRate.asset", UpgradeKind.AttackRate, "Attack Speed", "Shorter attack cooldown", 0.15f, "Assets/Art/UI/Icons/ICON_Upgrade_AttackRate.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Dash.asset", UpgradeKind.Dash, "Dash", "Dash more often", 0.15f, "Assets/Art/UI/Icons/ICON_Upgrade_Dash.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Xp.asset", UpgradeKind.Xp, "EXP", "+25% EXP gain", 0.25f, "Assets/Art/UI/Icons/ICON_Upgrade_Xp.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Armor.asset", UpgradeKind.Armor, "Defender", "-8% damage taken", 0.08f, "Assets/Art/UI/Icons/ICON_Upgrade_Armor.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_Lifesteal.asset", UpgradeKind.Lifesteal, "Lifesteal", "Heal 8% of damage dealt", 0.08f, "Assets/Art/UI/Icons/ICON_Upgrade_Lifesteal.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_CritRate.asset", UpgradeKind.CritChance, "Crit Rate", "+8% critical chance", 0.08f, "Assets/Art/UI/Icons/ICON_Upgrade_CritRate.png"),
                Upgrade("Assets/ScriptableObjects/Upgrades/ICON_Upgrade_CritDamage.asset", UpgradeKind.CritDamage, "Critical", "+30% critical damage", 0.3f, "Assets/Art/UI/Icons/ICON_Upgrade_CritDamage.png")
            };

            var skills = new[]
            {
                Skill("Assets/ScriptableObjects/Skills/SKILL_IceOrbit.asset", SkillKind.IceOrbit, "Cincin Es",
                    "Pecahan es mengitari penyihir. Musuh yang tersentuh terluka dan melambat.",
                    "Assets/Art/UI/Icons/ICON_Skill_Ice.png", new Color(0.55f, 0.85f, 1f), 7, 0f, 1.5f, 3, 0.45f, 1.6f),
                Skill("Assets/ScriptableObjects/Skills/SKILL_LightningChain.asset", SkillKind.LightningChain, "Petir Berantai",
                    "Petir menyambar musuh terdekat lalu melompat ke musuh lain.",
                    "Assets/Art/UI/Icons/ICON_Skill_Lightning.png", new Color(1f, 0.95f, 0.45f), 16, 2.6f, 0f, 3, 1f, 0f),
                Skill("Assets/ScriptableObjects/Skills/SKILL_FireNova.asset", SkillKind.FireNova, "Nova Api",
                    "Gelombang api meledak di sekitar penyihir dan membakar musuh.",
                    "Assets/Art/UI/Icons/ICON_Skill_Fire.png", new Color(1f, 0.5f, 0.2f), 14, 4.2f, 2.6f, 0, 1f, 1.5f),
                Skill("Assets/ScriptableObjects/Skills/SKILL_ArcaneMissile.asset", SkillKind.ArcaneMissile, "Misil Arkana",
                    "Menembakkan misil pelacak ke musuh acak di sekitar arena.",
                    "Assets/Art/UI/Icons/ICON_Skill_Arcane.png", new Color(0.75f, 0.45f, 1f), 11, 1.9f, 0f, 2, 1f, 0f)
            };

            var balance = Scriptable("Assets/ScriptableObjects/Balance/Balance.asset", ScriptableObject.CreateInstance<BalanceConfig>());
            balance.baseHealth = 125;
            balance.baseAttackCooldown = 0.55f;
            balance.maxAliveEnemies = 28;
            balance.phases = new[]
            {
                Phase(30f, 2.3f, 3, 0, 0, 1, 0),
                Phase(120f, 1.7f, 6, 3, 1, 4, 1),
                Phase(210f, 1.35f, 5, 4, 2, 5, 2),
                Phase(300f, 1.0f, 4, 5, 3, 6, 3)
            };
            EditorUtility.SetDirty(balance);

            var xpPrefab = PickupPrefab<XPOrb>("Assets/Prefabs/Pickups/VFX_XP_Orb.prefab", "Assets/Art/VFX/VFX_XP_Orb.fbx");
            var bolt = ProjectilePrefab("Assets/Prefabs/Skills/PRJ_Magic_Bolt.prefab", "Assets/Art/VFX/VFX_Magic_Bolt.fbx", new Color(0.85f, 0.6f, 1f), 0.16f, 0.22f);
            var missile = ProjectilePrefab("Assets/Prefabs/Skills/PRJ_Arcane_Missile.prefab", "Assets/Art/VFX/VFX_Arcane_Missile.fbx", new Color(0.7f, 0.35f, 1f), 0.14f, 0.3f);
            var hostileBolt = HostileBoltPrefab("Assets/Prefabs/Skills/PRJ_Hostile_Bolt.prefab", "Assets/Art/VFX/VFX_Magic_Bolt.fbx", new Color(1f, 0.45f, 0.2f), 0.16f, 0.2f);
            var shard = ModelOnlyPrefab("Assets/Prefabs/Skills/SKL_Ice_Shard.prefab", "Assets/Art/VFX/VFX_Ice_Shard.fbx");
            var fireRing = FireNovaPrefab("Assets/Prefabs/Skills/SKL_Fire_Nova.prefab");
            var lightning = LightningPrefab("Assets/Prefabs/Skills/SKL_Lightning.prefab");
            var powerUp = PowerUpPrefab("Assets/Prefabs/Pickups/PWR_Crystal.prefab");
            itemPickupPrefab = ItemPickupPrefab("Assets/Prefabs/Pickups/PCK_Item.prefab");

            var hero = CharacterPrefab("Assets/Prefabs/Player/CHR_Hero_Main.prefab", "Assets/Art/Characters/Hero/CHR_Hero_Main.fbx", heroController, 1.35f, true, null, null);
            var breakerAura = BreakerAuraPrefab("Assets/Prefabs/VFX/VFX_BossBreaker_Aura.prefab");
            ConfigureHero(hero, bolt, shard, missile, fireRing, lightning, breakerAura);
            var normal = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Normal.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Normal.fbx", normalController, 0.9f, false, normalDef, xpPrefab);
            var fast = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Fast.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Fast.fbx", fastController, 0.7f, false, fastDef, xpPrefab);
            var tank = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Tank.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Tank.fbx", tankController, 1.15f, false, tankDef, xpPrefab);
            var water = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Water.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Water.fbx", waterController, 0.95f, false, waterDef, xpPrefab);
            WireBolt(water, ElementBoltPrefab("Assets/Prefabs/Skills/PRJ_Water.prefab", HostileElement.Water, new Color(0.2f, 0.55f, 1f), 7.5f));
            var fire = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Fire.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Fire.fbx", fireController, 1.0f, false, fireDef, xpPrefab);
            WireBolt(fire, ElementBoltPrefab("Assets/Prefabs/Skills/PRJ_Fire.prefab", HostileElement.Fire, new Color(1f, 0.4f, 0.08f), 9f));
            var bomb = CharacterPrefab("Assets/Prefabs/Enemies/ENM_Slime_Bomb.prefab", "Assets/Art/Enemies/Slime/ENM_Slime_Bomb.fbx", bombController, 1.0f, false, bombDef, xpPrefab);
            var boss = BossPrefab("Assets/Prefabs/Bosses/BOSS_SlimeKing.prefab", bossController, bossDef);

            var env = new Dictionary<string, GameObject>();
            env["ground"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Forest_Ground.prefab", "Assets/Art/Environment/ForestArena/ENV_Forest_Ground.fbx", 3f, true);
            var propHeights = new Dictionary<string, float>
            {
                { "Tree_A", 2.2f }, { "Tree_B", 2.4f }, { "Rock_A", 0.7f }, { "Rock_B", 0.6f }, { "Mushroom", 0.5f },
                { "Bush", 0.5f }, { "RuinPillar", 1.6f }, { "Grass", 0.3f }, { "Flower", 0.35f }, { "BoundaryStone", 0.9f }
            };
            foreach (var pair in propHeights)
                env[pair.Key] = StaticPrefab("Assets/Prefabs/Environment/ENV_Forest_" + pair.Key + ".prefab", "Assets/Art/Environment/ForestArena/ENV_Forest_" + pair.Key + ".fbx", pair.Value, false);
            env["RuneRing"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Arena_RuneRing.prefab", "Assets/Art/Environment/ForestArena/ENV_Arena_RuneRing.fbx", 0.05f, false);
            env["Cactus"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Desert_Cactus.prefab", "Assets/Art/Environment/Biomes/ENV_Desert_Cactus.fbx", 1.7f, false);
            env["IceSpike"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Snow_IceSpike.prefab", "Assets/Art/Environment/Biomes/ENV_Snow_IceSpike.fbx", 1.4f, false);
            env["ThunderSpire"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Thunder_Spire.prefab", "Assets/Art/Environment/Biomes/ENV_Thunder_Spire.fbx", 2.2f, false);
            env["SwampRoot"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Swamp_Root.prefab", "Assets/Art/Environment/Biomes/ENV_Swamp_Root.fbx", 1.4f, false);
            env["SwampReed"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Swamp_Reed.prefab", "Assets/Art/Environment/Biomes/ENV_Swamp_Reed.fbx", 0.7f, false);
            env["ShadowObelisk"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Shadow_Obelisk.prefab", "Assets/Art/Environment/Biomes/ENV_Shadow_Obelisk.fbx", 2.1f, false);
            env["VolcanoRock"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Volcano_Rock.prefab", "Assets/Art/Environment/Biomes/ENV_Volcano_Rock.fbx", 0.8f, false);
            env["VolcanoPillar"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Volcano_Pillar.prefab", "Assets/Art/Environment/Biomes/ENV_Volcano_Pillar.fbx", 1.8f, false);
            env["StormArch"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Storm_Arch.prefab", "Assets/Art/Environment/Biomes/ENV_Storm_Arch.fbx", 1.7f, false);
            env["CrystalSpire"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Crystal_Spire.prefab", "Assets/Art/Environment/Biomes/ENV_Crystal_Spire.fbx", 1.8f, false);
            env["RoyalColumn"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Royal_Column.prefab", "Assets/Art/Environment/Biomes/ENV_Royal_Column.fbx", 2.1f, false);
            // The arena edge: a woven-bamboo steamer wall (the floor and props stay as they were).
            env["SteamerWall"] = StaticPrefab("Assets/Prefabs/Environment/ENV_Dimsum_Wall.prefab", "Assets/Art/Environment/Dimsum/ENV_Dimsum_Wall.fbx", 3.5f, false);
            env["Lantern"] = LanternPrefab("Assets/Prefabs/Environment/ENV_Dimsum_Lantern.prefab");
            foreach (Biome biome in Enum.GetValues(typeof(Biome)))
            {
                foreach (var part in new[] { "HouseA", "HouseB", "Landmark", "Stall", "Paver" })
                    env["Town" + biome + part] = TownPrefab("TWN_" + biome + "_" + part);
            }
            foreach (var part in new[] { "Crates", "Bench", "Sign", "Storm_Blades", "Feast" })
                env["Town" + part] = TownPrefab("TWN_" + part);
            foreach (Biome biome in Enum.GetValues(typeof(Biome)))
                env["Npc" + biome] = NpcPrefab("NPC_Lead_" + biome, 1f);
            env["Bao"] = BaoPrefab(bossController);
            foreach (NpcModel model in Enum.GetValues(typeof(NpcModel)))
            {
                if (model != NpcModel.Leader)
                    env["Npc" + model] = NpcPrefab("NPC_Folk_" + model, model == NpcModel.Boy || model == NpcModel.Girl ? 0.78f : 1f);
            }
            env["ArenaDoor"] = DoorPrefab("Assets/Prefabs/Environment/ENV_Dimsum_Door.prefab");

            WireBossSkills(boss, env);

            var obstacles = new[]
            {
                ObstaclePrefab("Assets/Prefabs/Environment/OBS_RockCluster.prefab", Obstacle.Kind.Rock, 1.15f, env["Rock_A"], env["Rock_B"]),
                ObstaclePrefab("Assets/Prefabs/Environment/OBS_Tree.prefab", Obstacle.Kind.Tree, 0.85f, env["Tree_A"]),
                ObstaclePrefab("Assets/Prefabs/Environment/OBS_Pillar.prefab", Obstacle.Kind.Ruin, 0.7f, env["RuinPillar"]),
                ObstaclePrefab("Assets/Prefabs/Environment/OBS_Boulder.prefab", Obstacle.Kind.Rock, 1.25f, env["Rock_A"]),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_Cactus.prefab", Obstacle.Kind.Tree, 0.7f, env["Cactus"], Biome.Desert),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_IceSpike.prefab", Obstacle.Kind.Rock, 0.7f, env["IceSpike"], Biome.Snow, Biome.Crystal),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_ThunderSpire.prefab", Obstacle.Kind.Ruin, 0.65f, env["ThunderSpire"], Biome.Thunder),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_SwampRoot.prefab", Obstacle.Kind.Tree, 0.8f, env["SwampRoot"], Biome.Swamp),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_Obelisk.prefab", Obstacle.Kind.Ruin, 0.7f, env["ShadowObelisk"], Biome.Shadow),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_VolcanoRock.prefab", Obstacle.Kind.Rock, 1.05f, env["VolcanoRock"], Biome.Volcano),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_StormArch.prefab", Obstacle.Kind.Ruin, 1.1f, env["StormArch"], Biome.Storm),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_CrystalSpire.prefab", Obstacle.Kind.Ruin, 0.75f, env["CrystalSpire"], Biome.Crystal),
                BiomeObstacle("Assets/Prefabs/Environment/OBS_RoyalColumn.prefab", Obstacle.Kind.Ruin, 0.75f, env["RoyalColumn"], Biome.Royal)
            };
            // Weather sprites (build_pbr_textures.fx_textures): streaks for rain, flakes for snow, soft glows, mist puffs.
            var rainMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Rain.mat", "TEX_FX_Rain", false);
            var snowMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Snow.mat", "TEX_FX_Snow", false);
            var glowMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Glow.mat", "TEX_FX_Glow", true);
            var softMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Soft.mat", "TEX_FX_Glow", false);
            var ringMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Ring.mat", "TEX_FX_Ring", false);
            var mistMat = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_Mist.mat", "TEX_FX_Mist", false);
var rain = RainPrefab("Assets/Prefabs/VFX/VFX_Weather_Rain.prefab", rainMat, ringMat);
            var snowWx = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Snow.prefab", new Color(0.95f, 0.97f, 1f, 0.9f), 320, 1.2f, 0.11f, 0.22f, ParticleSystemShapeType.Box, 22f, "wind", snowMat, true);
            // Ground-level drifters (fireflies, dust, spores, sparks) live in a low slab around the hero, well below the camera.
            var fireflies = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Fireflies.prefab", new Color(1f, 0.92f, 0.45f, 0.8f), 44, 0.35f, 0.07f, -0.02f, ParticleSystemShapeType.Box, 22f, null, glowMat, true, 1.3f);
            var dust = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Dust.prefab", new Color(1f, 0.85f, 0.6f, 0.35f), 90, 0.5f, 0.14f, -0.02f, ParticleSystemShapeType.Box, 20f, "wind", softMat, true, 1.2f);
            var ash = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Ash.prefab", new Color(0.45f, 0.4f, 0.38f, 0.75f), 130, 0.6f, 0.08f, 0.1f, ParticleSystemShapeType.Box, 20f, "wind", snowMat, true);
            var spores = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Spores.prefab", new Color(0.6f, 0.9f, 0.35f, 0.7f), 70, 0.25f, 0.1f, -0.02f, ParticleSystemShapeType.Box, 18f, null, glowMat, true, 1.5f);
            var sparks = WeatherPrefab("Assets/Prefabs/VFX/VFX_Weather_Sparks.prefab", new Color(1f, 0.85f, 0.4f), 50, 1.0f, 0.06f, -0.03f, ParticleSystemShapeType.Box, 18f, null, glowMat, true, 1.5f);
            var mist = MistPrefab("Assets/Prefabs/VFX/VFX_Weather_Mist.prefab", mistMat);
            var portal = PortalPrefab("Assets/Prefabs/Environment/ENV_Exit_Portal.prefab");

            BuildBoot();
            BuildMenu(hero, heroMenuController, bossController, env, rain, snowWx, fireflies, dust, ash, spores, sparks, mist);
            BuildArena(balance, upgrades, skills, hero, normal, fast, tank, water, fire, bomb, boss, bossDefs, hostileBolt, lightning, env, vfx, powerUp, portal, obstacles, rain, snowWx, fireflies, dust, ash, spores, sparks, mist);
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ asset sync

        /// <summary>Mirrors asset_work/output into Assets so a Blender/audio rebuild is picked up by the next setup run.</summary>
        static void SyncArt()
        {
            if (!Directory.Exists(OutputRoot))
            {
                Debug.LogWarning("asset_work/output tidak ada; memakai aset yang sudah ada di Assets/Art.");
                return;
            }
            // Generated FBX materials are rebuilt from scratch so renamed Blender materials do not leave orphans.
            foreach (var dir in Directory.GetDirectories(ArtRoot, "Materials", SearchOption.AllDirectories))
                AssetDatabase.DeleteAsset(dir.Replace('\\', '/'));

            foreach (var folder in new[] { "Characters", "Enemies", "Environment", "VFX", "UI" })
                Mirror(Path.Combine(OutputRoot, folder), Path.Combine(ArtRoot, folder), new[] { ".fbx", ".png" });
            Mirror(Path.Combine(OutputRoot, "Audio"), AudioRoot, new[] { ".ogg", ".wav" });
            if (Directory.Exists(TextureSource))
                Mirror(TextureSource, Path.Combine(ArtRoot, "Textures"), new[] { ".png" });
        }

        static void Mirror(string source, string destination, string[] extensions)
        {
            if (!Directory.Exists(source))
                return;
            Directory.CreateDirectory(destination);
            var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                if (Array.IndexOf(extensions, Path.GetExtension(file).ToLowerInvariant()) < 0)
                    continue;
                var relative = Path.GetRelativePath(source, file);
                var target = Path.Combine(destination, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target) ?? destination);
                wanted.Add(Path.GetFullPath(target));
                if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) != File.GetLastWriteTimeUtc(file) || new FileInfo(target).Length != new FileInfo(file).Length)
                {
                    File.Copy(file, target, true);
                    File.SetLastWriteTimeUtc(target, File.GetLastWriteTimeUtc(file));
                }
            }
            foreach (var file in Directory.GetFiles(destination, "*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (Array.IndexOf(extensions, ext) < 0 || wanted.Contains(Path.GetFullPath(file)))
                    continue;
                if (Path.GetFileName(file) == "UI_White.png")
                    continue;
                if (file.Replace('\\', '/').Contains(".fbm/"))
                    continue;
                AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
            }
        }

        static void ConfigureTextures()
        {
            if (AssetDatabase.IsValidFolder("Assets/Art/UI"))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                        continue;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = 1024;
                    if (path.Contains("/AppIcon/"))
                    {
                        importer.textureType = TextureImporterType.Default;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.SaveAndReimport();
                        continue;
                    }
                    // Frames are authored at twice the canvas size (build_ui_modern.py): 200 PPU keeps their borders crisp.
                    // Borders are (left, bottom, right, top) in texture pixels.
                    string file = Path.GetFileNameWithoutExtension(path);
                    importer.spriteBorder = Vector4.zero;
                    if (path.Contains("/Panels/"))
                    {
                        importer.spritePixelsPerUnit = 200f;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.filterMode = FilterMode.Bilinear;
                    }
                    else if (path.Contains("/Story/"))
                    {
                        importer.maxTextureSize = 2048;
                        importer.textureCompression = TextureImporterCompression.Compressed;
                    }
                    else if (path.Contains("/UI/Art/"))
                    {
                        importer.maxTextureSize = 2048;
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    }
                    else
                    {
                        importer.maxTextureSize = 256;
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    }
                    if (file == "UI_Panel")
                        importer.spriteBorder = new Vector4(120f, 136f, 120f, 120f);
                    else if (file.StartsWith("UI_Button"))
                        importer.spriteBorder = new Vector4(80f, 92f, 80f, 80f);
                    else if (file == "UI_Card_Tint")
                        importer.spriteBorder = new Vector4(88f, 100f, 88f, 88f);
                    else if (file == "UI_Card_Glass")
                        importer.spriteBorder = new Vector4(56f, 56f, 56f, 56f);
                    else if (file.StartsWith("UI_Slot"))
                        importer.spriteBorder = new Vector4(60f, 60f, 60f, 60f);
                    else if (file == "UI_Bar_Back" || file == "UI_Bar_Track")
                        importer.spriteBorder = new Vector4(40f, 36f, 40f, 36f);
                    else if (file == "UI_Bar_Fill")
                        importer.spriteBorder = new Vector4(20f, 16f, 20f, 28f);
                    else if (file == "UI_Pill")
                        importer.spriteBorder = new Vector4(48f, 42f, 48f, 42f);
                    else if (file == "UI_Tag")
                        importer.spriteBorder = new Vector4(52f, 44f, 52f, 40f);
                    else if (file == "UI_Wash")
                        importer.spriteBorder = new Vector4(32f, 32f, 32f, 32f);
                    else if (file.StartsWith("UI_Ribbon"))
                        importer.spriteBorder = new Vector4(148f, 0f, 148f, 0f);
                    importer.SaveAndReimport();
                }
            }
            if (AssetDatabase.IsValidFolder("Assets/Art/Textures"))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                        continue;
                    bool normal = path.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                    // PBR sets (build_pbr_textures.py): albedo alpha = height, _Mask = AO/smoothness/metallic (linear).
                    bool linear = path.EndsWith("_Mask.png", StringComparison.OrdinalIgnoreCase) || path.Contains("TEX_Noise");
                    importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    importer.sRGBTexture = !normal && !linear;
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = false;
                    importer.mipmapEnabled = true;
                    importer.anisoLevel = 4;
                    importer.filterMode = FilterMode.Trilinear;
                    bool fx = Path.GetFileName(path).StartsWith("TEX_FX_", StringComparison.OrdinalIgnoreCase);
                    importer.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    if (fx)
                        importer.alphaIsTransparency = true;
                    importer.maxTextureSize = 2048;
                    // Cut-out foliage atlases: keep alpha-test coverage in the mips so grass does not thin out with distance.
                    bool atlas = path.Contains("_Atlas");
                    importer.mipMapsPreserveCoverage = atlas && !normal && !linear;
                    importer.alphaTestReferenceValue = 0.42f;
                    importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = "Android",
                        overridden = true,
                        maxTextureSize = 2048,
                        format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6,
                        compressionQuality = 50
                    });
                    importer.SaveAndReimport();
                }
            }
        }

        static void ConfigureModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return;
            importer.globalScale = 1f;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = false;
            // Arena props are merged at runtime (static batching, ground-cover combine), which needs CPU-readable meshes.
            importer.isReadable = path.Contains("/Environment/");
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            // Name extracted materials after the Blender material (MAT_hd_*), not after their preview texture.
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            importer = AssetImporter.GetAtPath(path) as ModelImporter;
            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                foreach (var clip in clips)
                {
                    int bar = clip.name.LastIndexOf('|');
                    if (bar >= 0)
                        clip.name = clip.name.Substring(bar + 1);
                    clip.loopTime = clip.name == "Idle" || clip.name == "Run" || clip.name == "Move" || clip.name == "Menu" || clip.name == "MenuIdle" || clip.name == "Talk";
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootPositionXZ = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        static Texture2D TextureNamed(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/" + name + ".png");
        }

        /// <summary>Converts the Blender-exported materials to URP Lit and applies a per-material look table.</summary>
        static void ConvertMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Shader URP Lit tidak ditemukan.");
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { ArtRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                    continue;
                // Hand-made particle/trail/beam materials keep their unlit shaders.
                if (mat.shader != null && (mat.shader.name.Contains("Particles") || mat.shader.name.Contains("Unlit")))
                    continue;
                // Inverted-hull outlines (hero, slimes, boss): flat ink that ignores tints and hit flashes.
                if (mat.name.ToLowerInvariant().Contains("outline"))
                {
                    var outlineShader = Shader.Find("SlimeBreaker/Outline");
                    if (outlineShader == null)
                        throw new InvalidOperationException("Shader SlimeBreaker/Outline tidak ditemukan.");
                    mat.shader = outlineShader;
                    mat.SetColor("_OutlineColor", new Color(0.1f, 0.05f, 0.2f));
                    EditorUtility.SetDirty(mat);
                    continue;
                }
                // Slime bodies (and the boss body, not its cape) are gel.
                if (IsJellyMaterial(mat.name))
                {
                    ConfigureJelly(mat);
                    continue;
                }
                // Hand-built HD materials (ground sets) already use the Slime Breaker shaders; leave them alone.
                if (mat.shader != null && mat.shader.name.StartsWith("SlimeBreaker/") && !mat.name.StartsWith("MAT_hd_", StringComparison.OrdinalIgnoreCase))
                    continue;
                // HD props from build_props_hd.py use SlimeBreaker/Lit with a PBR texture set per surface.
                if (mat.name.StartsWith("MAT_hd_", StringComparison.OrdinalIgnoreCase))
                {
                    ConfigureHdMaterial(mat, mat.name.Substring(7).ToLowerInvariant());
                    // Houses, lanterns and the wall are taller than the hero: they open up like the leaves when she stands behind one.
                    SetKeyword(mat, "_SEETHROUGH", AssetDatabase.GetAssetPath(mat).Contains("/Town/") || AssetDatabase.GetAssetPath(mat).Contains("/Dimsum/"));
                    continue;
                }
                Color color = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    color = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    color = mat.GetColor("_Color");
                Texture texture = null;
                if (mat.HasProperty("_BaseMap"))
                    texture = mat.GetTexture("_BaseMap");
                if (texture == null && mat.HasProperty("_MainTex"))
                    texture = mat.GetTexture("_MainTex");
                mat.shader = shader;
                mat.SetColor("_BaseColor", color);
                if (texture != null)
                    mat.SetTexture("_BaseMap", texture);
                mat.SetFloat("_Smoothness", 0.3f);
                mat.SetFloat("_Metallic", 0f);
                mat.DisableKeyword("_EMISSION");
                mat.DisableKeyword("_NORMALMAP");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

                string name = mat.name.ToLowerInvariant();
                void Emissive(float strength)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * strength);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                void Normal(string textureName, float scale)
                {
                    var normal = TextureNamed(textureName);
                    if (normal == null)
                        return;
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", scale);
                    if (mat.GetTexture("_BaseMap") == null)
                    {
                        var baseMap = TextureNamed(textureName.Replace("_Normal", ""));
                        if (baseMap != null)
                            mat.SetTexture("_BaseMap", baseMap);
                    }
                }

                // Unity names the eye material after its texture (TEX_Hero_Eye); older imports used MAT_eye_decal.
                if (name.Contains("eye_decal") || name.Contains("hero_eye"))
                {
                    // Painted anime eye (TEX_Hero_Eye from build_assets.py) on the face decal.
                    var eye = TextureNamed("TEX_Hero_Eye");
                    if (eye != null)
                        mat.SetTexture("_BaseMap", eye);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Smoothness", 0.55f);
                }
                else if (name.Contains("ground"))
                {
                    mat.SetFloat("_Smoothness", 0.12f);
                    Normal("TEX_Forest_Ground_Normal", 0.9f);
                }
                else if (name.Contains("bark"))
                {
                    mat.SetFloat("_Smoothness", 0.18f);
                    Normal("TEX_Bark_Normal", 1f);
                }
                else if (name.Contains("rock"))
                {
                    mat.SetFloat("_Smoothness", 0.2f);
                    Normal("TEX_Rock_Normal", 0.8f);
                }
                else if (name.Contains("gold"))
                {
                    mat.SetFloat("_Metallic", 0.75f);
                    mat.SetFloat("_Smoothness", 0.78f);
                }
                else if (name.Contains("star"))
                {
                    // Boss forehead star: self-lit gold so it still reads at night (metal would go black with no reflections).
                    mat.SetFloat("_Metallic", 0f);
                    mat.SetFloat("_Smoothness", 0.6f);
                    Emissive(0.9f);
                }
                else if (name.Contains("flame_tip"))
                    Emissive(0.9f);
                else if (name.Contains("skin"))
                    mat.SetFloat("_Smoothness", 0.38f);
                else if (name.Contains("hair"))
                    mat.SetFloat("_Smoothness", 0.58f);
                else if (name.Contains("highlight"))
                {
                    mat.SetFloat("_Smoothness", 0.95f);
                    Emissive(1.4f);
                }
                else if (name.Contains("iris") || name.Contains("crystal") || name.Contains("gem"))
                {
                    mat.SetFloat("_Smoothness", 0.9f);
                    Emissive(0.8f);
                }
                else if (name.Contains("lava") || name.Contains("thunder"))
                {
                    mat.SetFloat("_Smoothness", 0.62f);
                    Emissive(1.3f);
                }
                else if (name.Contains("ice") || name.Contains("rune"))
                {
                    mat.SetFloat("_Smoothness", 0.85f);
                    Emissive(0.55f);
                }
                else if (name.Contains("arcane") || name.Contains("fire") || name.Contains("powerup") || name.Contains("xp") || name.Contains("ring"))
                {
                    mat.SetFloat("_Smoothness", 0.85f);
                    Emissive(1.1f);
                }
                else if (name.Contains("marble"))
                    mat.SetFloat("_Smoothness", 0.62f);
                else if (name.Contains("cactus") || name.Contains("reed"))
                    mat.SetFloat("_Smoothness", 0.22f);
                else if (name.Contains("slime") || name.Contains("king"))
                {
                    mat.SetFloat("_Smoothness", 0.78f);
                    Emissive(0.35f);
                }
                else if (name.Contains("leaf") || name.Contains("grass") || name.Contains("bush") || name.Contains("petal") || name.Contains("flower"))
                    mat.SetFloat("_Smoothness", 0.22f);
                else if (name.Contains("robe") || name.Contains("hat") || name.Contains("cape"))
                    mat.SetFloat("_Smoothness", 0.32f);
                // The witch is lit a little from within so she stays bright and colourful in shadow and at night.
                if (name.Contains("hero_") && !name.Contains("hero_ink"))
                {
                    float glow = name.Contains("boot") ? 0.12f : name.Contains("hero_trim") ? 0.2f
                        : name.Contains("hero_skin") || name.Contains("hero_face") ? 0.42f : 0.3f;
                    // Townspeople stand in lamplight and close to the camera, so they need less of it.
                    if (name.Contains("npc"))
                        glow *= 0.4f;
                    mat.EnableKeyword("_EMISSION");
                    var map = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                    if (map != null)
                    {
                        mat.SetTexture("_EmissionMap", map);
                        mat.SetColor("_EmissionColor", Color.white * glow);
                    }
                    else
                        mat.SetColor("_EmissionColor", color * glow);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    mat.SetFloat("_Smoothness", 0.28f);
                }
                EditorUtility.SetDirty(mat);
            }
        }

        /// <summary>Surface table for MAT_hd_* (see SURFACES in build_props_hd.py).</summary>
        class HdLook
        {
            public string texture;
            public Color color = Color.white;
            public bool alpha;
            public float cutoff = 0.45f;
            public float wind;
            public float flutter;
            public float translucency;
            public Color translucencyColor = new Color(0.55f, 0.8f, 0.25f);
            public float cover;
            public float vertexAO;
            public float smoothness = 1f;
            public float metallic = 1f;
            public float bump = 1f;
            public Color emission = Color.black;
            public bool emissionFromTexture;
            public float rim;
            public Color rimColor = Color.white;
        }

        static readonly Dictionary<string, HdLook> HdLooks = new Dictionary<string, HdLook>
        {
            { "bark", new HdLook { texture = "TEX_Bark_HD", cover = 0.6f, vertexAO = 0.7f } },
            { "leaf", new HdLook { texture = "TEX_Leaf_Atlas", alpha = true, cutoff = 0.42f, wind = 0.06f, flutter = 0.035f, translucency = 0.9f, cover = 0.2f, vertexAO = 0.8f, bump = 0.6f } },
            { "grass", new HdLook { texture = "TEX_Grass_Atlas", alpha = true, cutoff = 0.4f, wind = 0.1f, translucency = 0.7f, translucencyColor = new Color(0.6f, 0.75f, 0.3f), vertexAO = 0.85f, bump = 0.5f } },
            { "rock", new HdLook { texture = "TEX_Rock_HD", cover = 1f, vertexAO = 0.7f } },
            { "stone", new HdLook { texture = "TEX_Stone_Ruin", cover = 0.8f, vertexAO = 0.6f } },
            { "marble", new HdLook { texture = "TEX_Marble_HD", cover = 0.3f, vertexAO = 0.5f } },
            { "gold", new HdLook { color = new Color(1f, 0.78f, 0.36f), smoothness = 0.82f, metallic = 1f } },
            { "obsidian", new HdLook { texture = "TEX_Obsidian", cover = 0.15f, rim = 0.35f, rimColor = new Color(0.5f, 0.3f, 0.9f) } },
            { "glyph", new HdLook { color = new Color(0.2f, 0.1f, 0.35f), emission = new Color(2.2f, 1.0f, 4.0f), smoothness = 0.6f, metallic = 0f } },
            { "cactus", new HdLook { texture = "TEX_Cactus_Skin", cover = 0.05f, vertexAO = 0.5f, bump = 0.6f } },
            { "flower", new HdLook { color = new Color(0.62f, 0.12f, 0.2f), smoothness = 0.35f, metallic = 0f } },
            { "mushcap", new HdLook { texture = "TEX_Mushroom_Cap", vertexAO = 0.4f } },
            { "mushstem", new HdLook { color = new Color(0.9f, 0.87f, 0.78f), smoothness = 0.25f, metallic = 0f, vertexAO = 0.6f } },
            { "gills", new HdLook { color = new Color(0.82f, 0.76f, 0.62f), smoothness = 0.15f, metallic = 0f } },
            { "ice", new HdLook { texture = "TEX_Ice_HD", color = new Color(0.85f, 0.95f, 1f), emission = new Color(0.08f, 0.14f, 0.2f), rim = 0.9f, rimColor = new Color(0.7f, 0.9f, 1f), cover = 0.3f } },
            { "crystal", new HdLook { texture = "TEX_Ice_HD", color = new Color(0.72f, 0.5f, 1f), emission = new Color(0.45f, 0.22f, 0.8f), rim = 1.2f, rimColor = new Color(0.85f, 0.6f, 1f) } },
            { "glow_yellow", new HdLook { color = new Color(1f, 0.85f, 0.4f), emission = new Color(3.2f, 2.4f, 0.8f), smoothness = 0.9f, metallic = 0f } },
            { "basalt", new HdLook { texture = "TEX_Volcano_Ground", emissionFromTexture = true, emission = new Color(1.6f, 0.62f, 0.18f), cover = 0.4f, vertexAO = 0.6f } },
            { "slate", new HdLook { texture = "TEX_Storm_Ground", cover = 0.5f, vertexAO = 0.6f } },
            { "rune", new HdLook { color = new Color(0.2f, 0.6f, 0.7f), emission = new Color(0.6f, 2.4f, 3.0f), smoothness = 0.7f, metallic = 0f } },
            // Dim sum steamer wall (build_arena_dimsum.py)
            { "steamwood", new HdLook { texture = "TEX_Steamer_Wood", vertexAO = 0.7f, bump = 0.8f } },
            { "bambooband", new HdLook { color = new Color(0.74f, 0.54f, 0.28f), smoothness = 0.55f, metallic = 0f, vertexAO = 0.5f } },
            { "weave", new HdLook { texture = "TEX_Bamboo_Weave", vertexAO = 0.6f } },
            { "doorred", new HdLook { color = new Color(0.62f, 0.09f, 0.07f), smoothness = 0.62f, metallic = 0f, vertexAO = 0.5f } },
            // Mild in sRGB terms, strong enough for bloom to put a halo round the lamp.
            { "lanternpaper", new HdLook { color = new Color(1f, 0.6f, 0.26f), emission = new Color(1.7f, 0.62f, 0.13f), smoothness = 0.3f, metallic = 0f } },
            // Towns (build_town.py). Painted things take the pale marble grain, tinted.
            { "window", new HdLook { color = new Color(1f, 0.8f, 0.42f), emission = new Color(1.25f, 0.52f, 0.11f), smoothness = 0.7f, metallic = 0f } },
            { "timber", new HdLook { texture = "TEX_Bark_HD", color = new Color(1.25f, 0.82f, 0.55f), vertexAO = 0.5f, bump = 0.5f } },
            { "plaster", new HdLook { texture = "TEX_Marble_HD", color = new Color(1f, 0.93f, 0.78f), vertexAO = 0.7f, bump = 0.5f, cover = 0.2f } },
            { "adobe", new HdLook { texture = "TEX_Marble_HD", color = new Color(1f, 0.7f, 0.44f), vertexAO = 0.7f, cover = 0.35f } },
            { "snowcap", new HdLook { color = new Color(0.93f, 0.96f, 1f), smoothness = 0.35f, metallic = 0f, rim = 0.3f, rimColor = new Color(0.7f, 0.85f, 1f) } },
            { "copper", new HdLook { texture = "TEX_Marble_HD", color = new Color(0.32f, 0.72f, 0.62f), vertexAO = 0.5f } },
            { "tile_green", Painted(0.30f, 0.52f, 0.20f) }, { "tile_teal", Painted(0.10f, 0.55f, 0.58f) }, { "tile_blue", Painted(0.18f, 0.34f, 0.78f) }, { "tile_violet", Painted(0.42f, 0.24f, 0.68f) },
            { "cloth_red", Painted(0.86f, 0.17f, 0.15f) }, { "cloth_orange", Painted(1f, 0.50f, 0.12f) }, { "cloth_blue", Painted(0.24f, 0.50f, 0.92f) }, { "cloth_yellow", Painted(1f, 0.80f, 0.20f) },
            { "cloth_green", Painted(0.38f, 0.62f, 0.20f) }, { "cloth_violet", Painted(0.58f, 0.32f, 0.86f) }, { "cloth_white", Painted(1f, 0.97f, 0.90f) },
            { "gilt", new HdLook { color = new Color(1f, 0.68f, 0.2f), smoothness = 0.72f, metallic = 0.25f, vertexAO = 0.4f, rim = 0.4f, rimColor = new Color(1f, 0.85f, 0.5f) } },
            // Paving stays bare: the biome cover would turn it back into meadow.
            { "pave_grey", Paving(0.62f, 0.62f, 0.58f) }, { "pave_sand", Paving(1f, 0.74f, 0.48f) }, { "pave_snow", Paving(0.86f, 0.93f, 1f) }, { "pave_slate", Paving(0.42f, 0.50f, 0.58f) },
            { "pave_dark", Paving(0.34f, 0.28f, 0.46f) }, { "pave_wood", Paving(0.62f, 0.42f, 0.24f) }, { "pave_marble", Paving(1f, 0.98f, 0.93f) },
            { "slime_glow", new HdLook { color = new Color(0.5f, 1f, 0.3f), emission = new Color(0.5f, 1.6f, 0.25f), smoothness = 0.8f, metallic = 0f } },
            { "lava_glow", new HdLook { color = new Color(1f, 0.42f, 0.1f), emission = new Color(2.4f, 0.75f, 0.12f), smoothness = 0.6f, metallic = 0f } },
            { "water", new HdLook { color = new Color(0.25f, 0.62f, 0.85f), emission = new Color(0.02f, 0.10f, 0.16f), smoothness = 0.92f, metallic = 0f, rim = 0.5f, rimColor = new Color(0.8f, 0.95f, 1f) } },
            { "doorbrass", new HdLook { color = new Color(0.95f, 0.68f, 0.24f), smoothness = 0.75f, metallic = 0.85f } },
        };

        static HdLook Painted(float r, float g, float b) => new HdLook { texture = "TEX_Marble_HD", color = new Color(r, g, b), vertexAO = 0.5f, bump = 0.4f, cover = 0.15f };

        static HdLook Paving(float r, float g, float b) => new HdLook { texture = "TEX_Marble_HD", color = new Color(r, g, b), vertexAO = 1f, bump = 0.7f, smoothness = 0.6f };

        static void ConfigureHdMaterial(Material mat, string key)
        {
            var shader = Shader.Find("SlimeBreaker/Lit");
            if (shader == null)
                throw new InvalidOperationException("Shader SlimeBreaker/Lit tidak ditemukan (Assets/Shaders/SBLit.shader).");
            if (!HdLooks.TryGetValue(key, out var look))
            {
                Debug.LogWarning("Material HD tanpa look: " + mat.name);
                look = new HdLook();
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", look.color);
            Texture2D albedo = look.texture != null ? TextureNamed(look.texture) : null;
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_BumpMap", look.texture != null ? TextureNamed(look.texture + "_Normal") : null);
            mat.SetTexture("_MaskMap", look.texture != null ? TextureNamed(look.texture + "_Mask") : null);
            if (look.texture != null && albedo == null)
                Debug.LogWarning("Tekstur HD hilang: " + look.texture);
            mat.SetFloat("_BumpScale", look.bump);
            mat.SetFloat("_Smoothness", look.smoothness);
            mat.SetFloat("_Metallic", look.texture == null && key != "gold" ? 0f : look.metallic);
            if (look.texture == null)
            {
                // No mask texture: the white default means AO 1, smoothness 1, metallic 1, so the scales are the values.
                mat.SetFloat("_Smoothness", look.smoothness);
            }
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_VertexAO", look.vertexAO);
            mat.SetFloat("_CoverWeight", look.cover);
            SetKeyword(mat, "_COVER", look.cover > 0f);
            mat.SetFloat("_Cutoff", look.cutoff);
            SetKeyword(mat, "_ALPHATEST_ON", look.alpha);
            mat.SetFloat("_Cull", look.alpha ? (float)CullMode.Off : (float)CullMode.Back);
            mat.SetFloat("_FlipBackNormals", look.alpha ? 0f : 1f);
            mat.SetFloat("_AlphaToMask", look.alpha ? 1f : 0f);
            mat.renderQueue = look.alpha ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            mat.SetOverrideTag("RenderType", look.alpha ? "TransparentCutout" : "Opaque");
            mat.SetFloat("_WindStrength", look.wind);
            mat.SetFloat("_Flutter", look.flutter);
            SetKeyword(mat, "_WIND", look.wind > 0f || look.flutter > 0f);
            mat.SetFloat("_Translucency", look.translucency);
            mat.SetColor("_TranslucencyColor", look.translucencyColor);
            SetKeyword(mat, "_TRANSLUCENT", look.translucency > 0f);
            mat.SetFloat("_RimStrength", look.rim);
            mat.SetColor("_RimColor", look.rimColor);
            bool emissive = look.emission.maxColorComponent > 0f;
            mat.SetColor("_EmissionColor", look.emission);
            mat.SetTexture("_EmissionMap", look.emissionFromTexture ? TextureNamed(look.texture + "_Emit") : null);
            SetKeyword(mat, "_EMISSION", emissive);
            mat.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        static bool IsJellyMaterial(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("slime") || (n.StartsWith("mat_king") && !n.Contains("cape"));
        }

        /// <summary>SlimeBreaker/Jelly with the Blender colour; tank slimes are denser, the king glows more.</summary>
        static void ConfigureJelly(Material mat)
        {
            var shader = Shader.Find("SlimeBreaker/Jelly");
            if (shader == null)
                throw new InvalidOperationException("Shader SlimeBreaker/Jelly tidak ditemukan.");
            Color color = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.green;
            mat.shader = shader;
            string n = mat.name.ToLowerInvariant();
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_EmissionColor", Color.black);
            mat.SetTexture("_NoiseMap", TextureNamed("TEX_Noise_Macro"));
            mat.SetFloat("_Smoothness", 0.88f);
            mat.SetFloat("_Wrap", 0.5f);
            mat.SetFloat("_Subsurface", n.Contains("tank") ? 0.22f : 0.3f);
            mat.SetFloat("_RimStrength", 0.45f);
            mat.SetFloat("_RimPower", 3.2f);
            mat.SetFloat("_CoreDarken", n.Contains("tank") ? 0.7f : 0.6f);
            mat.SetFloat("_GlowStrength", n.Contains("king") ? 0.12f : 0.08f);
            mat.SetFloat("_NoiseScale", n.Contains("king") ? 0.9f : 1.6f);
            if (n.Contains("king"))
            {
                // Squishy glitter dumpling boss: glossier, more see-through core, glitter flecks.
                mat.SetFloat("_Smoothness", 0.95f);
                mat.SetFloat("_Subsurface", 0.5f);
                mat.SetFloat("_CoreDarken", 0.22f);
                mat.SetFloat("_Wrap", 0.65f);
                mat.SetFloat("_RimStrength", 0.6f);
                mat.SetFloat("_Glitter", 1f);
                mat.SetFloat("_GlitterScale", 22f);
            }
            else
            {
                mat.SetFloat("_Glitter", 0f);
            }
            mat.SetFloat("_Rainbow", 0f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        static void SetKeyword(Material mat, string keyword, bool on)
        {
            if (on)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        static void SharedMaterials()
        {
            Directory.CreateDirectory("Assets/Art/VFX/Materials");
            Directory.CreateDirectory("Assets/Art/Environment/Materials");
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            additiveParticleMaterial = AdditiveMaterial("Assets/Art/VFX/Materials/MAT_Particle_Additive.mat", shader, true);
            trailMaterial = AdditiveMaterial("Assets/Art/VFX/Materials/MAT_Trail_Additive.mat", shader, false);
            var lavaGlow = new Color(1.6f, 0.62f, 0.18f);
            forestGroundMaterial = GroundMaterial("MAT_Ground_Forest", "TEX_Forest_Ground", 6f, 1.0f, 0.95f);
            snowGroundMaterial = GroundMaterial("MAT_Ground_Snow", "TEX_Snow_Ground", 6f, 0.8f, 1.0f);
            sandGroundMaterial = GroundMaterial("MAT_Ground_Sand", "TEX_Sand_Ground", 6f, 1.0f, 1.0f);
            thunderGroundMaterial = GroundMaterial("MAT_Ground_Thunder", "TEX_Thunder_Ground", 5f, 1.0f, 1.0f);
            swampGroundMaterial = GroundMaterial("MAT_Ground_Swamp", "TEX_Swamp_Ground", 5f, 1.0f, 1.0f);
            shadowGroundMaterial = GroundMaterial("MAT_Ground_Shadow", "TEX_Shadow_Ground", 5f, 1.0f, 1.0f, new Color(1.4f, 0.9f, 2.2f), 0.5f);
            volcanoGroundMaterial = GroundMaterial("MAT_Ground_Volcano", "TEX_Volcano_Ground", 5f, 1.0f, 1.0f, lavaGlow, 0.35f);
            stormGroundMaterial = GroundMaterial("MAT_Ground_Storm", "TEX_Storm_Ground", 5f, 1.0f, 1.0f);
            crystalGroundMaterial = GroundMaterial("MAT_Ground_Crystal", "TEX_Crystal_Ground", 5f, 1.0f, 1.0f, new Color(1.1f, 0.8f, 1.8f), 0.4f);
            royalGroundMaterial = GroundMaterial("MAT_Ground_Royal", "TEX_Royal_Ground", 5f, 1.0f, 1.0f);
        }

        /// <summary>Arena floor on SlimeBreaker/Ground: albedo(+height), normal, mask, macro noise, optional pulsing emission.</summary>
        static Material GroundMaterial(string name, string baseName, float tileMeters, float bumpScale, float smoothScale,
            Color emission = default, float pulse = 0f)
        {
            string path = "Assets/Art/Environment/Materials/" + name + ".mat";
            var shader = Shader.Find("SlimeBreaker/Ground");
            if (shader == null)
                throw new InvalidOperationException("Shader SlimeBreaker/Ground tidak ditemukan (Assets/Shaders/SBGround.shader).");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", TextureNamed(baseName));
            material.SetTexture("_BumpMap", TextureNamed(baseName + "_Normal"));
            material.SetTexture("_MaskMap", TextureNamed(baseName + "_Mask"));
            material.SetTexture("_MacroMap", TextureNamed("TEX_Noise_Macro"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_TileMeters", tileMeters);
            material.SetFloat("_BumpScale", bumpScale);
            material.SetFloat("_SmoothnessScale", smoothScale);
            material.SetFloat("_OcclusionStrength", 1f);
            material.SetFloat("_MacroStrength", 0.2f);
            material.SetFloat("_AntiTile", 1f);
            var emit = TextureNamed(baseName + "_Emit");
            if (emit != null && emission.maxColorComponent > 0f)
            {
                material.SetTexture("_EmissionMap", emit);
                material.SetColor("_EmissionColor", emission);
                material.SetFloat("_EmissionPulse", pulse);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            foreach (var texture in new[] { baseName, baseName + "_Normal", baseName + "_Mask", "TEX_Noise_Macro" })
            {
                if (TextureNamed(texture) == null)
                    Debug.LogWarning("Tekstur tanah hilang: " + texture);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material AdditiveMaterial(string path, Shader shader, bool softParticle)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 2f);
            if (material.HasProperty("_SrcBlend"))
                material.SetInt("_SrcBlend", (int)BlendMode.One);
            if (material.HasProperty("_DstBlend"))
                material.SetInt("_DstBlend", (int)BlendMode.One);
            if (material.HasProperty("_ZWrite"))
                material.SetInt("_ZWrite", 0);
            if (material.HasProperty("_Cull"))
                material.SetInt("_Cull", (int)CullMode.Off);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", Color.white);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (softParticle && material.HasProperty("_BaseMap"))
            {
                var soft = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
                if (soft != null)
                    material.SetTexture("_BaseMap", soft);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static void ConfigureRenderPipeline()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            // Default project quality stays High so a missing GraphicsService still looks sharp.
            WriteUrp(mobile, 1f, 2, true, 32f, 2048, 2, true, 2, 1, 3);
            WriteUrp(pc, 1f, 4, true, 48f, 4096, 2, true, 3, 1, 3);

            graphicsPresets = new RenderPipelineAsset[3];
            if (mobile == null)
                return;
            // The portrait camera stands 15 m from the hero: shadows have to reach well past that to be seen at all, and a second
            // cascade would spend half the shadow map on the empty air in front of the camera.
            // Low: hard shadows, no MSAA or HDR, vertex-lit extra lights.
            graphicsPresets[0] = MakeUrpPreset("Assets/Settings/URP_Low.asset", mobile, 1f, 1, false, 24f, 1024, 1, false, 1, 2, 1);
            // Medium: mobile GPUs are fill-rate bound, so no MSAA. GraphicsProfile caps the resolution of each level.
            graphicsPresets[1] = MakeUrpPreset("Assets/Settings/URP_Medium.asset", mobile, 1f, 1, true, 28f, 1024, 1, true, 1, 1, 1);
            graphicsPresets[2] = MakeUrpPreset("Assets/Settings/URP_High.asset", mobile, 1f, 2, true, 32f, 2048, 1, true, 1, 1, 1);
            ConfigureQualityLevels();
        }

        /// <summary>One quality level per preset: URP only keeps the shader variants of pipeline assets that quality levels list.</summary>
        static void ConfigureQualityLevels()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var so = new SerializedObject(settings);
            var levels = so.FindProperty("m_QualitySettings");
            levels.arraySize = graphicsPresets.Length;
            for (int i = 0; i < graphicsPresets.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = GraphicsService.Label(i);
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = graphicsPresets[i];
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
                level.FindPropertyRelative("vSyncCount").intValue = 0;
            }
            so.FindProperty("m_CurrentQuality").intValue = GraphicsService.Medium;
            var defaults = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
                defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = GraphicsService.Medium;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static UniversalRenderPipelineAsset MakeUrpPreset(string path, UniversalRenderPipelineAsset source, float scale, int msaa, bool hdr, float shadowDistance, int shadowMap, int cascades, bool soft, int softQuality, int additionalLights, int upscaling)
        {
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);
            var copy = UnityEngine.Object.Instantiate(source);
            AssetDatabase.CreateAsset(copy, path);
            WriteUrp(copy, scale, msaa, hdr, shadowDistance, shadowMap, cascades, soft, softQuality, additionalLights, upscaling);
            return AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        }

        static void WriteUrp(UniversalRenderPipelineAsset asset, float scale, int msaa, bool hdr, float shadowDistance, int shadowMap, int cascades, bool soft, int softQuality, int additionalLights, int upscaling)
        {
            if (asset == null)
                return;
            var so = new SerializedObject(asset);
            Set(so, "m_RenderScale", scale);
            Set(so, "m_MSAA", msaa);
            Set(so, "m_SupportsHDR", hdr);
            Set(so, "m_ShadowDistance", shadowDistance);
            Set(so, "m_MainLightShadowmapResolution", shadowMap);
            Set(so, "m_ShadowCascadeCount", cascades);
            Set(so, "m_Cascade2Split", 0.22f);
            Set(so, "m_SoftShadowsSupported", soft);
            Set(so, "m_SoftShadowQuality", softQuality);
            Set(so, "m_AdditionalLightsRenderingMode", additionalLights);
            Set(so, "m_MainLightShadowsSupported", true);
            Set(so, "m_AnyShadowsSupported", true);
            Set(so, "m_RequireDepthTexture", false);
            Set(so, "m_RequireOpaqueTexture", false);
            // The upscaler runs whenever the render scale is below 1 (1 = linear, 3 = FSR 1); 32-bit HDR (R11G11B10) halves bandwidth.
            Set(so, "m_UpscalingFilter", upscaling);
            Set(so, "m_FsrOverrideSharpness", true);
            Set(so, "m_FsrSharpness", 0.85f);
            Set(so, "m_HDRColorBufferPrecision", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static void Set(SerializedObject so, string name, float value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
                prop.floatValue = value;
        }

        static void Set(SerializedObject so, string name, int value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
                prop.intValue = value;
        }

        static void Set(SerializedObject so, string name, bool value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
                prop.boolValue = value;
        }

        static void EnsureObstacleLayer()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            if (layers == null || layers.arraySize <= 8)
                return;
            var slot = layers.GetArrayElementAtIndex(8);
            if (slot != null && slot.stringValue != Obstacles.LayerName)
            {
                slot.stringValue = Obstacles.LayerName;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ------------------------------------------------------------------ animation

        static Dictionary<string, AnimationClip> LoadClips(string path)
        {
            var result = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is not AnimationClip clip || clip.name.StartsWith("__"))
                    continue;
                var name = clip.name;
                int bar = name.LastIndexOf('|');
                if (bar >= 0)
                    name = name.Substring(bar + 1);
                result[name] = clip;
            }
            Debug.Log(path + " clips: " + string.Join(",", result.Keys));
            return result;
        }

        static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips, string moveClip, bool combat, bool boss)
        {
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);
            if (combat)
            {
                controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
                controller.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
                controller.AddParameter("Cast", AnimatorControllerParameterType.Trigger);
                controller.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
            }
            if (boss)
            {
                controller.AddParameter("Telegraph", AnimatorControllerParameterType.Trigger);
                controller.AddParameter("Slam", AnimatorControllerParameterType.Trigger);
            }
            var machine = controller.layers[0].stateMachine;
            AnimatorState State(string stateName, string clipName)
            {
                var state = machine.AddState(stateName);
                if (clips != null && clips.TryGetValue(clipName, out var clip))
                    state.motion = clip;
                else
                    Debug.LogWarning(path + " tidak punya clip " + clipName);
                return state;
            }
            var idle = State("Idle", "Idle");
            machine.defaultState = idle;
            var move = State("Move", moveClip);
            var toMove = idle.AddTransition(move);
            toMove.hasExitTime = false;
            toMove.duration = 0.1f;
            toMove.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var toIdle = move.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.12f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            // One-shot states return to Idle when they finish; Idle hands off to Move via Speed.
            void OneShot(string stateName, string clipName, float exitTime)
            {
                var state = State(stateName, clipName);
                Any(machine, state, stateName);
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = exitTime;
                back.duration = 0.08f;
            }
            OneShot("Hit", "Hit", 0.9f);
            var death = State("Death", "Death");
            // The hero has to hit the ground well before she gets back up (RunRules.DownSeconds).
            death.speed = combat ? 1.4f : 1f;
            Any(machine, death, "Death");
            if (combat)
            {
                OneShot("Attack", "Attack", 0.82f);
                OneShot("Dash", "Dash", 0.9f);
                OneShot("Cast", "Cast", 0.9f);
                OneShot("Victory", "Victory", 0.94f);
            }
            if (boss)
            {
                OneShot("Telegraph", "Telegraph", 0.95f);
                OneShot("Slam", "Slam", 0.92f);
            }
            return controller;
        }

        /// <summary>
        /// Main-menu showcase: the Mixamo idle, with a greeting, a laugh and a look around in turn (MenuHero.cs sets the
        /// face to match). CHR_Hero_Mixamo.fbx is not in the public repository; without it the hero plays her own Menu clip.
        /// </summary>
        static AnimatorController BuildMenuController(string path, AnimationClip own, Dictionary<string, AnimationClip> mixamo)
        {
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var first = machine.AddState("Menu");
            machine.defaultState = first;
            first.motion = own;
            if (!mixamo.TryGetValue("MenuIdle", out var idle))
                return controller;
            first.motion = idle;
            void Link(AnimatorState from, AnimatorState to, float exitTime)
            {
                var transition = from.AddTransition(to);
                transition.hasExitTime = true;
                transition.exitTime = exitTime;
                transition.hasFixedDuration = true;
                transition.duration = 0.3f;
            }
            string[] acts = { "Wave", "Laugh", "Look" };
            var rest = first;
            for (int i = 0; i < acts.Length; i++)
            {
                var act = machine.AddState(acts[i]);
                act.motion = mixamo["Menu" + acts[i]];
                Link(rest, act, 1.9f);
                bool last = i == acts.Length - 1;
                var next = last ? first : machine.AddState("Rest" + acts[i]);
                next.motion = idle;
                Link(act, next, 0.93f);
                rest = next;
            }
            return controller;
        }

        static void Any(AnimatorStateMachine machine, AnimatorState destination, string trigger)
        {
            var transition = machine.AddAnyStateTransition(destination);
            transition.hasExitTime = false;
            transition.duration = 0.05f;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        // ------------------------------------------------------------------ VFX

        static VfxPlayer.Entry Vfx(string id, GameObject prefab, float lifetime = 1.6f)
        {
            return new VfxPlayer.Entry { id = id, prefab = prefab, lifetime = lifetime };
        }

        /// <summary>One particle system of an effect. Sprites are TEX_FX_* (build_fx_sprites.py).</summary>
        class FxLayer
        {
            public string sprite = "Orb";
            public Color color = Color.white;
            /// <summary>Keeps <see cref="color"/> when the caller tints the effect.</summary>
            public bool fixedColor;
            public bool additive = true;
            public int count = 1;
            public float speed;
            public float size = 0.3f;
            public float life = 0.4f;
            public float radius = 0.15f;
            public float gravity;
            /// <summary>Lies flat on the ground instead of facing the camera.</summary>
            public bool flat;
            /// <summary>Size at the end of life relative to the start (sprites start small when this is above 1).</summary>
            public float growth = 0.2f;
            public bool stretch;
            public float rise;
            public float spin;
        }

        static Material SpriteMaterial(string sprite, bool additive)
        {
            var material = ParticleMaterial("Assets/Art/VFX/Materials/MAT_FX_" + sprite + (additive ? "_Add" : "_Alpha") + ".mat", "TEX_FX_" + sprite, additive);
            // Fading particles need their alpha in the additive sum too.
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            return material;
        }

        static GameObject Fx(string name, params FxLayer[] layers)
        {
            var root = new GameObject(name);
            foreach (var layer in layers)
                AddLayer(root.transform, layer);
            return SavePrefab(root, "Assets/Prefabs/VFX/" + name + ".prefab");
        }

        static ParticleSystem AddLayer(Transform parent, FxLayer layer)
        {
            var go = new GameObject(layer.fixedColor ? "Fixed" : layer.sprite);
            go.transform.SetParent(parent, false);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = Mathf.Max(0.3f, layer.life);
            main.loop = false;
            main.startLifetime = layer.count > 1 ? new ParticleSystem.MinMaxCurve(layer.life * 0.6f, layer.life) : new ParticleSystem.MinMaxCurve(layer.life);
            main.startSpeed = layer.count > 1 ? new ParticleSystem.MinMaxCurve(layer.speed * 0.4f, layer.speed) : new ParticleSystem.MinMaxCurve(layer.speed);
            float peak = Mathf.Max(1f, layer.growth);
            main.startSize = layer.count > 1 ? new ParticleSystem.MinMaxCurve(layer.size * 0.6f * peak, layer.size * 1.25f * peak) : new ParticleSystem.MinMaxCurve(layer.size * peak);
            if (!layer.stretch)
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, layer.sprite == "Flames" ? 0.3f : Mathf.PI * 2f);
            main.startColor = layer.color;
            main.maxParticles = layer.count + 2;
            main.gravityModifier = layer.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)layer.count) });
            var shape = particles.shape;
            shape.enabled = !layer.flat && (layer.count > 1 || layer.speed > 0f);
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = layer.radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            if (layer.rise != 0f)
            {
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.y = new ParticleSystem.MinMaxCurve(layer.rise);
            }
            if (layer.spin != 0f)
            {
                var rotation = particles.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(layer.spin * Mathf.Deg2Rad);
            }
            FadeAndScale(particles, layer.growth);
            if (layer.sprite == "Flames")
                FlameFrames(particles);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SpriteMaterial(layer.sprite, layer.additive);
            renderer.renderMode = layer.flat ? ParticleSystemRenderMode.HorizontalBillboard : layer.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.6f;
            renderer.maxParticleSize = 2f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        static void FadeAndScale(ParticleSystem particles, float growth)
        {
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            // Quick start, slow finish: growing rings and shrinking sparks both read snappier that way.
            float start = growth > 1f ? 1f / growth : 1f;
            float end = growth > 1f ? 1f : growth;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, start, 0f, (end - start) * 2.2f), new Keyframe(1f, end, 0f, 0f)));
        }

        /// <summary>Picks and flickers through the four tongues of TEX_FX_Flames.</summary>
        static void FlameFrames(ParticleSystem particles)
        {
            var sheet = particles.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 2;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
            sheet.cycleCount = 2;
        }

        /// <summary>Every effect of the game: a flash, a shock ring and debris in different mixes.</summary>
        static List<VfxPlayer.Entry> VfxSet()
        {
            var gold = new Color(1f, 0.85f, 0.35f);
            var smoke = new Color(0.75f, 0.72f, 0.8f, 0.55f);
            FxLayer Flash(float size, Color color, string sprite = "Flash") => new FxLayer { sprite = sprite, size = size, life = 0.16f, growth = 0.5f, color = color };
            FxLayer Shock(float size, Color color, float life = 0.35f, string sprite = "Shock") => new FxLayer { sprite = sprite, size = size / 5f, growth = 5f, life = life, flat = true, color = color };
            FxLayer Sparks(int count, float speed, Color color, float size = 0.16f, float gravity = 1f) => new FxLayer { sprite = "Orb", stretch = true, count = count, speed = speed, size = size, life = 0.45f, gravity = gravity, color = color };
            FxLayer Smoke(int count, float size, float speed, float life = 0.6f) => new FxLayer { sprite = "Smoke", additive = false, fixedColor = true, color = smoke, count = count, size = size, speed = speed, life = life, growth = 1.6f, rise = 0.5f, spin = 50f };
            FxLayer Stars(int count, float speed, Color color, float size = 0.35f, float rise = 0f, float radius = 0.3f) => new FxLayer { sprite = "Star", count = count, speed = speed, size = size, life = 0.65f, rise = rise, radius = radius, color = color, spin = 120f };
            FxLayer Drops(int count, float speed, Color color) => new FxLayer { sprite = "Orb", additive = false, count = count, speed = speed, size = 0.17f, life = 0.55f, gravity = 2.2f, growth = 0.5f, color = color };
            FxLayer Flames(int count, float size, float speed, float radius) => new FxLayer { sprite = "Flames", count = count, size = size, speed = speed, radius = radius, life = 0.55f, rise = 1.4f, color = new Color(1f, 0.55f, 0.15f) };
            var white = new Color(1f, 1f, 1f, 0.9f);
            var arcane = new Color(0.78f, 0.45f, 1f);
            var water = new Color(0.35f, 0.7f, 1f);
            var fire = new Color(1f, 0.5f, 0.12f);
            var ice = new Color(0.65f, 0.92f, 1f);
            return new List<VfxPlayer.Entry>
            {
                Vfx("hit", Fx("VFX_Hit", Flash(0.85f, arcane), Sparks(7, 5f, new Color(1f, 0.8f, 1f)))),
                Vfx("cast", Fx("VFX_Cast", Flash(0.6f, arcane, "Star"), new FxLayer { sprite = "Twirl", size = 0.7f, life = 0.25f, growth = 1.4f, spin = 500f, color = arcane })),
                Vfx("death", Fx("VFX_Enemy_Death", Drops(12, 4.5f, new Color(0.4f, 0.9f, 0.5f)), Smoke(5, 0.55f, 1.2f), Shock(1.8f, white, 0.3f), Stars(4, 2.5f, gold, 0.3f, 1.2f))),
                Vfx("splat", Fx("VFX_Splat", Drops(8, 3f, Color.green), new FxLayer { sprite = "Splat", additive = false, flat = true, size = 1.0f, growth = 1.4f, life = 0.5f, color = Color.green })),
                Vfx("splash", Fx("VFX_Splash", Drops(9, 3.6f, water), Shock(1.5f, water, 0.4f), Flash(0.5f, water, "Orb"))),
                Vfx("spawn", Fx("VFX_Spawn", Shock(2.2f, white, 0.4f), Stars(8, 1.5f, white, 0.3f, 2f), Smoke(4, 0.5f, 1.4f, 0.45f))),
                Vfx("explosion", Fx("VFX_Explosion", Flash(3f, gold), new FxLayer { sprite = "Fire", count = 8, size = 1.3f, speed = 3f, life = 0.45f, growth = 1.4f, color = fire, spin = 90f }, Smoke(9, 1.1f, 2.6f, 0.9f), Shock(5f, gold, 0.4f), Sparks(16, 9f, gold, 0.22f))),
                Vfx("slam", Fx("VFX_Slam", Shock(4.6f, new Color(1f, 0.75f, 0.45f), 0.45f), Smoke(12, 0.9f, 3.4f, 0.7f), new FxLayer { sprite = "Splat", additive = false, fixedColor = true, color = new Color(0.35f, 0.28f, 0.22f, 0.9f), count = 7, size = 0.35f, speed = 5f, gravity = 2f, life = 0.6f, growth = 0.8f }, Flash(1.6f, new Color(1f, 0.8f, 0.5f)))),
                Vfx("dash", Fx("VFX_Dash", Smoke(6, 0.5f, 1.2f, 0.5f), new FxLayer { sprite = "Twirl", flat = true, size = 1.2f, growth = 1.5f, life = 0.3f, spin = 400f, color = ice }, Sparks(6, 3f, ice, 0.14f, 0f))),
                Vfx("levelup", Fx("VFX_LevelUp", Shock(3.6f, gold, 0.6f), Shock(2.6f, gold, 0.9f, "Sigil"), Stars(16, 1.2f, gold, 0.4f, 3f, 0.8f), Flash(1.8f, white)), 1.8f),
                Vfx("powerup", Fx("VFX_PowerUp", Flash(2.2f, Color.white), Shock(3f, Color.white, 0.55f, "Sigil"), Stars(18, 3.2f, Color.white, 0.42f, 1.4f)), 1.8f),
                Vfx("pickup", Fx("VFX_Pickup", Flash(0.6f, new Color(0.5f, 0.8f, 1f), "Twinkle"), Stars(4, 1.4f, new Color(0.5f, 0.8f, 1f), 0.18f, 1.2f, 0.1f))),
                Vfx("playerhit", Fx("VFX_Player_Hit", new FxLayer { sprite = "Scratch", size = 1.3f, growth = 1.2f, life = 0.2f, color = new Color(1f, 0.35f, 0.35f) }, Sparks(10, 5f, new Color(1f, 0.4f, 0.35f)))),
                Vfx("ice", Fx("VFX_Ice_Hit", Flash(0.8f, ice, "Twinkle"), Stars(6, 2.6f, ice, 0.24f), Shock(1.2f, ice, 0.25f))),
                Vfx("zap", Fx("VFX_Zap", new FxLayer { sprite = "Bolt", count = 3, size = 1.4f, radius = 0.05f, life = 0.18f, growth = 1.1f, color = new Color(1f, 1f, 0.65f) }, Sparks(10, 7f, new Color(1f, 1f, 0.6f)), Shock(1.8f, new Color(0.8f, 0.9f, 1f), 0.25f))),
                Vfx("fire", Fx("VFX_Fire_Burst", Flash(1.8f, fire), Flames(12, 0.7f, 2f, 0.5f), Sparks(12, 5f, gold, 0.14f, -0.3f))),
                Vfx("burn", Fx("VFX_Burn_Tick", Flames(4, 0.45f, 0.4f, 0.25f))),
                Vfx("ember", Fx("VFX_Ember", Flames(3, 0.5f, 0.3f, 0.2f), Sparks(3, 1.4f, gold, 0.09f, -0.4f))),
                Vfx("arcane", Fx("VFX_Arcane_Hit", Flash(1.2f, arcane), new FxLayer { sprite = "Sigil", size = 0.9f, growth = 1.7f, life = 0.35f, spin = 200f, color = arcane }, Stars(6, 3f, arcane, 0.28f)))
            };
        }

        // ------------------------------------------------------------------ data

        static T Scriptable<T>(string path, T asset) where T : ScriptableObject
        {
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static EnemyDefinition Enemy(string path, string displayName, int health, float speed, int damage, float range, float cooldown, int xp, bool boss,
            AttackStyle style = AttackStyle.Leap, float incoming = 1f, BossKind kind = BossKind.None, Color tint = default, Color sign = default)
        {
            var asset = ScriptableObject.CreateInstance<EnemyDefinition>();
            asset.displayName = displayName;
            asset.maxHealth = health;
            asset.moveSpeed = speed;
            asset.contactDamage = damage;
            asset.contactRange = range;
            asset.contactCooldown = cooldown;
            asset.xp = xp;
            asset.isBoss = boss;
            asset.style = style;
            asset.signColor = sign != default ? sign : boss ? new Color(1f, 0.2f, 0.25f) : Color.white;
            asset.incomingDamageScale = incoming;
            asset.bossKind = kind;
            asset.tint = tint == default ? Color.white : tint;
            return Scriptable(path, asset);
        }

        static UpgradeDefinition Upgrade(string path, UpgradeKind kind, string title, string description, float amount, string iconPath)
        {
            var asset = ScriptableObject.CreateInstance<UpgradeDefinition>();
            asset.kind = kind;
            asset.title = title;
            asset.description = description;
            asset.amount = amount;
            asset.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            if (asset.icon == null)
                Debug.LogWarning("Ikon hilang: " + iconPath);
            return Scriptable(path, asset);
        }

        static SkillDefinition Skill(string path, SkillKind kind, string title, string description, string iconPath, Color color,
            int damage, float cooldown, float radius, int count, float slow, float duration)
        {
            var asset = ScriptableObject.CreateInstance<SkillDefinition>();
            asset.kind = kind;
            asset.title = title;
            asset.description = description;
            asset.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            if (asset.icon == null)
                Debug.LogWarning("Ikon skill hilang: " + iconPath);
            asset.color = color;
            asset.baseDamage = damage;
            asset.cooldown = cooldown;
            asset.radius = radius;
            asset.count = count;
            asset.slowFactor = slow;
            asset.effectDuration = duration;
            asset.maxLevel = SkillDefinition.MaxSkillLevel;
            return Scriptable(path, asset);
        }

        static SpawnPhase Phase(float until, float interval, int normal, int fast, int tank, int ranged, int bomb)
        {
            return new SpawnPhase { untilSeconds = until, interval = interval, normal = normal, fast = fast, tank = tank, ranged = ranged, bomb = bomb };
        }

        // ------------------------------------------------------------------ prefabs

        static GameObject LoadModel(string modelPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new FileNotFoundException(modelPath);
            return model;
        }

        static GameObject PickupPrefab<T>(string path, string modelPath) where T : Component
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(modelPath));
            visual.transform.SetParent(root.transform, false);
            visual.name = "Visual";
            root.AddComponent<T>();
            return SavePrefab(root, path);
        }

        static GameObject ModelOnlyPrefab(string path, string modelPath)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(modelPath));
            instance.name = Path.GetFileNameWithoutExtension(path);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            return SavePrefab(instance, path);
        }

        static GameObject ProjectilePrefab(string path, string modelPath, Color trailColor, float width, float time)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(modelPath));
            visual.transform.SetParent(root.transform, false);
            visual.name = "Spinner";
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = time;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.04f;
            trail.numCapVertices = 4;
            trail.sharedMaterial = trailMaterial;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(trailColor, Color.white, 0.4f), 0f), new GradientColorKey(trailColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            var projectile = root.AddComponent<HomingProjectile>();
            projectile.speed = 17f;
            return SavePrefab(root, path);
        }

        static GameObject HostileBoltPrefab(string path, string modelPath, Color trailColor, float width, float time)
        {
            var prefab = ProjectilePrefab(path, modelPath, trailColor, width, time);
            var contents = PrefabUtility.LoadPrefabContents(path);
            var homing = contents.GetComponent<HomingProjectile>();
            if (homing != null)
                UnityEngine.Object.DestroyImmediate(homing);
            var bolt = contents.GetComponent<HostileProjectile>();
            if (bolt == null)
                bolt = contents.AddComponent<HostileProjectile>();
            bolt.speed = 9f;
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? prefab;
        }

        /// <summary>Glowing ball with looping droplets or flames behind it; the colour tells the element.</summary>
        static GameObject ElementBoltPrefab(string path, HostileElement element, Color color, float speed)
        {
            HostileBoltPrefab(path, "Assets/Art/VFX/VFX_Magic_Bolt.fbx", color, 0.3f, 0.28f);
            var root = PrefabUtility.LoadPrefabContents(path);
            var bolt = root.GetComponent<HostileProjectile>();
            bolt.element = element;
            bolt.speed = speed;
            bolt.hitVfx = element == HostileElement.Water ? "splash" : "fire";
            bolt.hitSfx = element == HostileElement.Water ? "splash" : "rangedhit";
            root.transform.GetChild(0).localScale *= 1.5f;
            foreach (var renderer in root.transform.GetChild(0).GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = GlowMaterial("MAT_Bolt_" + element, color);
            Tail(root.transform, new FxLayer { sprite = "Orb", size = 0.95f, life = 0.12f, growth = 0.9f, color = new Color(color.r, color.g, color.b, 0.75f) }, 24f, false);
            Tail(root.transform, element == HostileElement.Water
                ? new FxLayer { sprite = "Orb", additive = false, size = 0.15f, life = 0.45f, gravity = 0.9f, growth = 0.3f, color = Color.Lerp(color, Color.white, 0.35f) }
                : new FxLayer { sprite = "Flames", size = 0.6f, life = 0.35f, rise = 0.8f, growth = 0.3f, color = new Color(1f, 0.55f, 0.15f) }, 30f, true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Turns a burst layer into a steady stream; <paramref name="world"/> streams stay behind a moving parent.</summary>
        static ParticleSystem Tail(Transform parent, FxLayer layer, float rate, bool world)
        {
            var particles = AddLayer(parent, layer);
            var main = particles.main;
            main.loop = true;
            main.maxParticles = 40;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            var emission = particles.emission;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.enabled = world;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.14f;
            return particles;
        }

        static Material GlowMaterial(string name, Color color)
        {
            string path = "Assets/Art/VFX/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.9f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.1f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void WireBolt(GameObject prefab, GameObject bolt)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var ai = root.GetComponent<EnemyChaseAI>();
            if (ai != null)
            {
                ai.boltPrefab = bolt;
                ai.arenaRadius = RunRules.ArenaRadius;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static GameObject FireNovaPrefab(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var nova = root.AddComponent<FireNova>();
            nova.wall = FirePart(root.transform, FireNova.BuildWall(64, "MESH_Fire_Wall"), 1f);
            nova.band = FirePart(root.transform, FireNova.BuildBand(64, 0.62f, "MESH_Fire_Band"), 0f);
            nova.flames = RingStream(root.transform, new FxLayer { sprite = "Flames", size = 0.8f, life = 0.45f, rise = 1.6f, growth = 0.4f, color = new Color(1f, 0.6f, 0.18f) }, 110f);
            nova.embers = RingStream(root.transform, new FxLayer { sprite = "Orb", size = 0.1f, life = 0.8f, rise = 2.2f, gravity = -0.3f, color = new Color(1f, 0.8f, 0.35f) }, 60f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.2f);
            glow.shadows = LightShadows.None;
            nova.glow = glow;
            return SavePrefab(root, path);
        }

        static Transform FirePart(Transform parent, Mesh mesh, float wall)
        {
            string meshPath = "Assets/Art/VFX/" + mesh.name + ".asset";
            if (File.Exists(meshPath))
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            string materialPath = "Assets/Art/VFX/Materials/MAT_Fire_" + (wall > 0f ? "Wall" : "Band") + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("SlimeBreaker/Fire"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_NoiseMap", TextureNamed("TEX_Noise_Macro"));
            material.SetFloat("_Wall", wall);
            EditorUtility.SetDirty(material);
            var part = new GameObject(mesh.name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        /// <summary>Particles born along a circle on the ground; FireNova widens the circle with the front.</summary>
        static ParticleSystem RingStream(Transform parent, FxLayer layer, float rate)
        {
            var particles = Tail(parent, layer, rate, true);
            var main = particles.main;
            main.playOnAwake = false;
            main.maxParticles = 160;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radiusThickness = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            return particles;
        }

        static GameObject BiomeObstacle(string path, Obstacle.Kind kind, float footprint, GameObject part, params Biome[] biomes)
        {
            var prefab = ObstaclePrefab(path, kind, footprint, part);
            var marker = prefab.GetComponent<Obstacle>();
            if (marker != null)
            {
                marker.allowedBiomes = biomes;
                EditorUtility.SetDirty(prefab);
                PrefabUtility.SavePrefabAsset(prefab);
            }
            return prefab;
        }

        static GameObject ObstaclePrefab(string path, Obstacle.Kind kind, float footprint, params GameObject[] parts)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null)
                    continue;
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(parts[i]);
                visual.transform.SetParent(root.transform, false);
                visual.name = parts[i].name;
                if (parts.Length > 1)
                {
                    float side = i == 0 ? -0.28f : 0.32f;
                    visual.transform.localPosition = new Vector3(side, 0f, i == 0 ? 0.1f : -0.12f);
                    visual.transform.localScale = parts[i].transform.localScale * (i == 0 ? 1f : 0.82f);
                }
                else if (path.Contains("Boulder"))
                    visual.transform.localScale = parts[i].transform.localScale * 1.35f;
                else if (path.Contains("OBS_Tree"))
                    // In-arena trees stay young (~3 m) so the canopy never hides the hero from the high camera.
                    visual.transform.localScale = parts[i].transform.localScale * 0.72f;
            }

            // Colliders hug the visible shape (an invisible, wider collider reads as "something is blocking me").
            Bounds solid = default;
            bool firstRenderer = true;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                    continue;
                if (firstRenderer)
                {
                    solid = renderer.bounds;
                    firstRenderer = false;
                }
                else
                {
                    solid.Encapsulate(renderer.bounds);
                }
            }
            float half = Mathf.Max(solid.extents.x, solid.extents.z);
            float height = Mathf.Max(0.6f, solid.max.y);
            if (kind == Obstacle.Kind.Tree)
            {
                // Trunk only: the canopy stays walkable-under visually, the trunk is what stops you.
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = path.Contains("OBS_Tree") ? 0.42f : Mathf.Clamp(half * 0.7f, 0.35f, 0.7f);
                capsule.height = Mathf.Min(height, 2.6f);
                capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
            }
            else if (kind == Obstacle.Kind.Ruin)
            {
                var box = root.AddComponent<BoxCollider>();
                float width = Mathf.Clamp(solid.extents.x * 2f * 0.85f, 0.45f, 1.4f);
                float depth = Mathf.Clamp(solid.extents.z * 2f * 0.85f, 0.45f, 1.4f);
                box.size = new Vector3(width, height, depth);
                box.center = new Vector3(0f, height * 0.5f, 0f);
            }
            else
            {
                var sphere = root.AddComponent<SphereCollider>();
                sphere.radius = Mathf.Clamp(half * 0.85f, 0.38f, 1.3f);
                sphere.center = new Vector3(0f, Mathf.Clamp(solid.size.y * 0.5f, 0.3f, 0.6f), 0f);
            }

            var marker = root.AddComponent<Obstacle>();
            marker.kind = kind;
            marker.footprint = footprint;
            SetLayerRecursive(root.transform, Obstacles.Layer);
            return SavePrefab(root, path);
        }

        static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
                SetLayerRecursive(root.GetChild(i), layer);
        }

        static GameObject WeatherPrefab(string path, Color color, int count, float speed, float size, float gravity, ParticleSystemShapeType shapeType, float shapeSize, string ambience,
            Material material = null, bool turbulence = false, float height = 10f)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var particles = root.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 2.4f;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = color;
            main.maxParticles = count * 3;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = count;
            var shape = particles.shape;
            shape.shapeType = shapeType;
            if (shapeType == ParticleSystemShapeType.Box)
                shape.scale = new Vector3(shapeSize, 1.2f, shapeSize);
            else
                shape.radius = shapeSize;
            if (turbulence)
            {
                // Wind drift: flakes, ash and dust wander instead of falling on rails.
                var noise = particles.noise;
                noise.enabled = true;
                noise.strength = 0.7f;
                noise.frequency = 0.35f;
                noise.scrollSpeed = 0.25f;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material != null ? material : additiveParticleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Never let a flake or firefly that drifts past the lens fill the screen (it read as a white flash + bloom).
            renderer.maxParticleSize = 0.02f;
            var rig = root.AddComponent<WeatherRig>();
            rig.height = height;
            rig.ambienceId = ambience;
            return SavePrefab(root, path);
        }

        /// <summary>
        /// Rain in three depths, all falling along the same light wind: a fine distant veil, the main curtain, and a few
        /// long soft streaks close to the lens. Thin and see-through, so it reads as water and never hides the fight.
        /// </summary>
        static GameObject RainPrefab(string path, Material streak, Material splash)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            RainLayer(root.transform, "Veil", streak, 2000f, 24f, 0.034f, 20f, 0.42f);
            RainLayer(root.transform, "Curtain", streak, 1100f, 28f, 0.052f, 20f, 0.62f);
            RainLayer(root.transform, "Close", streak, 60f, 32f, 0.08f, 22f, 0.30f);
            AddRainSplashes(root.transform, splash, 650);
            var rig = root.AddComponent<WeatherRig>();
            rig.height = 10f;
            rig.ambienceId = "rain";
            return SavePrefab(root, path);
        }

        static void RainLayer(Transform rig, string name, Material material, float rate, float speed, float width, float stretch, float alpha)
        {
            const float top = 14f;
            var go = new GameObject(name);
            go.transform.SetParent(rig, false);
            // The rig floats at 10 m; the portrait camera sees far ahead of the hero, hence the box in front.
            go.transform.localPosition = new Vector3(0f, top - 10f, 5f);
            // Emit straight down, leaning a few degrees with the wind.
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 7f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 1f;
            main.startLifetime = top / speed;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.9f, speed * 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(width * 0.7f, width * 1.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.80f, 0.92f, alpha * 0.6f), new Color(0.86f, 0.92f, 1f, alpha));
            main.maxParticles = Mathf.CeilToInt(rate * top / speed * 1.4f) + 10;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 34f, 0.5f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = stretch;
            renderer.velocityScale = 0f;
            renderer.maxParticleSize = 0.4f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Little expanding rings on the ground under the rain (child of the rain rig, which floats at 10 m).</summary>
        static void AddRainSplashes(Transform rig, Material material, int rainRate)
        {
            var go = new GameObject("Splashes");
            go.transform.SetParent(rig, false);
            go.transform.localPosition = new Vector3(0f, -9.97f, 4f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(0.82f, 0.88f, 1f, 0.45f);
            main.startRotation3D = true;
            main.startRotationX = Mathf.PI * 0.5f;
            main.maxParticles = rainRate;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = rainRate * 0.45f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 0.01f, 30f);
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 3.2f));
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Low ground mist: a few large, very faint puffs drifting around the hero (tinted to the fog at runtime).</summary>
        static GameObject MistPrefab(string path, Material material)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var particles = root.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startColor = new Color(0.8f, 0.85f, 0.9f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 7f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 0.4f, 28f);
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            // Lying flat: upright sheets this big cut the ground in hard lines, plain to see at night.
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sortingFudge = -10f;
            var rig = root.AddComponent<WeatherRig>();
            rig.height = 0.7f;
            return SavePrefab(root, path);
        }

        /// <summary>URP particle material with a sprite: additive (rain, glows) or alpha-blended (snow, rings, mist).</summary>
        static Material ParticleMaterial(string path, string textureName, bool additive)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetInt("_SrcBlend", (int)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            material.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", TextureNamed(textureName));
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            if (TextureNamed(textureName) == null)
                Debug.LogWarning("Sprite partikel hilang: " + textureName);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject PortalPrefab(string path)
        {
            // Sits on the arena side of the open north door: the curtain fills the doorway, 1 m behind the trigger.
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var curtain = GameObject.CreatePrimitive(PrimitiveType.Quad);
            curtain.name = "Curtain";
            UnityEngine.Object.DestroyImmediate(curtain.GetComponent<Collider>());
            curtain.transform.SetParent(root.transform, false);
            curtain.transform.localPosition = new Vector3(0f, 1.5f, 1.1f);
            curtain.transform.localScale = new Vector3(2.9f, 3f, 1f);
            var curtainRenderer = curtain.GetComponent<MeshRenderer>();
            curtainRenderer.sharedMaterial = TranslucentMaterial("Assets/Art/VFX/Materials/MAT_Portal_Core.mat", new Color(0.35f, 0.9f, 1f, 0.55f));
            curtainRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var lightObject = new GameObject("Glow");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.4f, 0.4f);
            var glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 7f;
            glow.intensity = 1.8f;
            glow.color = new Color(0.35f, 0.9f, 1f);
            glow.shadows = LightShadows.None;

            var swirlObject = new GameObject("Swirl");
            swirlObject.transform.SetParent(root.transform, false);
            swirlObject.transform.localPosition = new Vector3(0f, 0.2f, 0.9f);
            var swirl = swirlObject.AddComponent<ParticleSystem>();
            var main = swirl.main;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 1.1f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.45f, 0.95f, 1f);
            main.maxParticles = 50;
            var emission = swirl.emission;
            emission.rateOverTime = 28f;
            var shape = swirl.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.6f, 0.1f, 0.4f);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var swirlRenderer = swirlObject.GetComponent<ParticleSystemRenderer>();
            swirlRenderer.sharedMaterial = additiveParticleMaterial;
            swirlRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var portal = root.AddComponent<ExitPortal>();
            portal.frame = curtain.transform;
            portal.spin = 0f;
            portal.glow = glow;
            portal.color = new Color(0.3f, 0.9f, 1f, 0.5f);
            return SavePrefab(root, path);
        }

        static GameObject DoorPrefab(string path)
        {
            const string folder = "Assets/Art/Environment/Dimsum/";
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var frame = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(folder + "ENV_Dimsum_DoorFrame.fbx"));
            frame.name = "Frame";
            frame.transform.SetParent(root.transform, false);
            var door = root.AddComponent<ArenaDoor>();
            door.leftHinge = DoorLeaf(root.transform, folder, "HingeLeft", -1.4f, 0f);
            door.rightHinge = DoorLeaf(root.transform, folder, "HingeRight", 1.4f, 180f);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.On;
            return SavePrefab(root, path);
        }

        static Transform DoorLeaf(Transform root, string folder, string name, float hingeX, float yaw)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(hingeX, 0f, -0.9f);
            hinge.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var leaf = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(folder + "ENV_Dimsum_DoorLeaf.fbx"));
            leaf.name = "Leaf";
            leaf.transform.SetParent(hinge, false);
            leaf.transform.localPosition = new Vector3(0.7f, 0f, 0f);
            return hinge;
        }

        /// <summary>Stands a door in one of the gaps of a steamer wall centred on <paramref name="wallCentre"/>; local -Z faces the arena.</summary>
        static ArenaDoor PlaceDoor(GameObject prefab, Vector3 wallCentre, bool north)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            door.transform.position = wallCentre + new Vector3(0f, 0f, north ? 24f : -24f);
            door.transform.rotation = north ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            return door.GetComponent<ArenaDoor>();
        }

        static GameObject LightningPrefab(string path)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = trailMaterial;
            line.startWidth = 0.1f;
            line.endWidth = 0.05f;
            line.numCapVertices = 2;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 1f, 0.75f), 0f), new GradientColorKey(new Color(0.7f, 0.85f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            line.colorGradient = gradient;
            go.AddComponent<LightningBolt>();
            return SavePrefab(go, path);
        }

        static GameObject PowerUpPrefab(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var crystal = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/VFX/VFX_PowerUp_Crystal.fbx"));
            crystal.name = "Crystal";
            crystal.transform.SetParent(root.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 1f, 0f);
            crystal.transform.localScale = Vector3.one * 1.45f;

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Beam";
            UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            beam.transform.localScale = new Vector3(0.28f, 2.2f, 0.28f);
            var beamRenderer = beam.GetComponent<MeshRenderer>();
            beamRenderer.sharedMaterial = TranslucentMaterial("Assets/Art/VFX/Materials/MAT_PowerUp_Beam.mat", new Color(1f, 1f, 1f, 0.12f));
            beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;

            var sparkObject = new GameObject("Sparkle");
            sparkObject.transform.SetParent(root.transform, false);
            sparkObject.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var sparkle = sparkObject.AddComponent<ParticleSystem>();
            var main = sparkle.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 0.9f;
            main.startSize = 0.12f;
            main.startColor = Color.white;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparkle.emission;
            emission.rateOverTime = 18f;
            var shape = sparkle.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;
            var velocity = sparkle.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(1.2f);
            var sparkRenderer = sparkObject.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.sharedMaterial = additiveParticleMaterial;
            sparkRenderer.shadowCastingMode = ShadowCastingMode.Off;

            AddRadiance(root.transform);
            var pickup = root.AddComponent<PowerUpPickup>();
            pickup.crystal = crystal.transform;
            pickup.beam = beam.transform;
            return SavePrefab(root, path);
        }

        /// <summary>Equipment drop: small spinning gem + rarity beam + the item icon floating above (billboard).</summary>
        static GameObject ItemPickupPrefab(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var gem = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/VFX/VFX_PowerUp_Crystal.fbx"));
            gem.name = "Gem";
            gem.transform.SetParent(root.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            gem.transform.localScale = Vector3.one * 0.75f;
            foreach (var r in gem.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Beam";
            UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 1f, 0f);
            beam.transform.localScale = new Vector3(0.16f, 1f, 0.16f);
            var beamRenderer = beam.GetComponent<MeshRenderer>();
            beamRenderer.sharedMaterial = TranslucentMaterial("Assets/Art/VFX/Materials/MAT_Item_Beam.mat", new Color(1f, 1f, 1f, 0.16f));
            beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;

            var iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(root.transform, false);
            iconObject.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            iconObject.transform.localScale = Vector3.one * 0.32f;
            var icon = iconObject.AddComponent<SpriteRenderer>();
            icon.sortingOrder = 5;

            var pickup = root.AddComponent<ItemPickup>();
            pickup.gem = gem.transform;
            pickup.beam = beam.transform;
            pickup.icon = icon;
            pickup.radiance = AddRadiance(root.transform);
            pickup.radiance.SetActive(false);
            return SavePrefab(root, path);
        }

        /// <summary>White additive glow, coloured per renderer. Its own asset: the lamps' pools of light colour theirs.</summary>
        static Material LootGlow()
        {
            var material = ParticleMaterial("Assets/Art/VFX/Materials/MAT_Loot_Glow.mat", "TEX_FX_Glow", true);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            return material;
        }

        /// <summary>Halo and turning rune on the ground, a flare behind the loot and a tall shaft of light; tinted by the pickup.</summary>
        static GameObject AddRadiance(Transform parent)
        {
            var root = new GameObject("Radiance");
            root.transform.SetParent(parent, false);
            Transform Sheet(string name, PrimitiveType shape, Material material, Vector3 position, Quaternion turn, Vector3 scale)
            {
                var sheet = GameObject.CreatePrimitive(shape);
                sheet.name = name;
                UnityEngine.Object.DestroyImmediate(sheet.GetComponent<Collider>());
                sheet.transform.SetParent(root.transform, false);
                sheet.transform.localPosition = position;
                sheet.transform.localRotation = turn;
                sheet.transform.localScale = scale;
                var renderer = sheet.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return sheet.transform;
            }
            var flat = Quaternion.Euler(90f, 0f, 0f);
            var radiance = root.AddComponent<Radiance>();
            // Halo and rune are not additive: they have to show on snow and sand as well.
            radiance.halo = Sheet("Halo", PrimitiveType.Quad, SpriteMaterial("Glow", false), new Vector3(0f, 0.05f, 0f), flat, Vector3.one * 3.6f);
            radiance.rune = Sheet("Rune", PrimitiveType.Quad, SpriteMaterial("Rune", false), new Vector3(0f, 0.07f, 0f), flat, Vector3.one * 2.4f);
            radiance.flare = Sheet("Flare", PrimitiveType.Quad, LootGlow(), new Vector3(0f, 0.9f, 0f), Quaternion.identity, Vector3.one * 2.5f);
            Sheet("Shaft", PrimitiveType.Cylinder, TranslucentMaterial("Assets/Art/VFX/Materials/MAT_Loot_Shaft.mat", new Color(1f, 1f, 1f, 0.32f)), new Vector3(0f, 4f, 0f), Quaternion.identity, new Vector3(0.22f, 4f, 0.22f));
            return root;
        }

        static Material TranslucentMaterial(string path, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetColor("_BaseColor", color);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject CharacterPrefab(string path, string modelPath, RuntimeAnimatorController controller, float expectedHeight, bool player, EnemyDefinition definition, GameObject xp)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(modelPath));
            visual.transform.SetParent(root.transform, false);
            FitHeight(visual, expectedHeight);
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                skinned.updateWhenOffscreen = false;
            if (player)
            {
                var body = root.AddComponent<CharacterController>();
                body.height = 1.3f;
                body.radius = 0.28f;
                body.center = new Vector3(0f, 0.65f, 0f);
                body.skinWidth = 0.03f;
                body.stepOffset = 0.2f;
                root.AddComponent<PlayerHealth>();
                var mover = root.AddComponent<PlayerController>();
                mover.arenaRadius = RunRules.ArenaRadius;
                root.AddComponent<DashController>();
                root.AddComponent<AutoAttackController>();
                root.AddComponent<SkillController>();
                root.AddComponent<HatFit>();
                AddRarityAura(root.transform);
                AddShield(root);
                // Her lips move in the story scenes.
                visual.AddComponent<HeroFace>();
            }
            else
            {
                var health = root.AddComponent<EnemyHealth>();
                health.definition = definition;
                health.xpOrbPrefab = xp;
                var chase = root.AddComponent<EnemyChaseAI>();
                chase.arenaRadius = RunRules.ArenaRadius;
            }
            return SavePrefab(root, path);
        }

        /// <summary>Pale light round the hero while she cannot be hurt after losing a life.</summary>
        static void AddShield(GameObject hero)
        {
            var go = new GameObject("Shield", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(hero.transform, false);
            go.transform.localScale = new Vector3(0.75f, 2.1f, 0.75f);
            go.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/VFX/MESH_Fire_Wall.asset");
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = LightMaterial("Shield", new Color(0.6f, 0.95f, 1f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            hero.GetComponent<PlayerHealth>().shield = renderer;
        }

        /// <summary>Material of the light curtain shader (SlimeBreaker/Aura).</summary>
        static Material LightMaterial(string name, Color color)
        {
            string path = "Assets/Art/VFX/Materials/MAT_" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("SlimeBreaker/Aura"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_NoiseMap", TextureNamed("TEX_Noise_Macro"));
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Light of worn Legend / Ultra gear; <see cref="RarityAura"/> sets the colour and switches it on.</summary>
        static void AddRarityAura(Transform hero)
        {
            var go = new GameObject("RarityAura");
            go.transform.SetParent(hero, false);
            var aura = go.AddComponent<RarityAura>();
            var rays = new GameObject("Rays", typeof(MeshFilter), typeof(MeshRenderer));
            rays.transform.SetParent(go.transform, false);
            // The fire ring's cylinder: a unit circle with U round it and V from the ground up.
            rays.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/VFX/MESH_Fire_Wall.asset");
            aura.rays = rays.GetComponent<Renderer>();
            aura.rays.sharedMaterial = LightMaterial("Rarity_Rays", new Color(1f, 0.55f, 0.12f));
            var sigil = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sigil.name = "Sigil";
            UnityEngine.Object.DestroyImmediate(sigil.GetComponent<Collider>());
            sigil.transform.SetParent(go.transform, false);
            sigil.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            sigil.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sigil.transform.localScale = Vector3.one * 2.9f;
            aura.sigil = sigil.GetComponent<Renderer>();
            aura.sigil.sharedMaterial = SpriteMaterial("Sigil", false);
            foreach (var renderer in new[] { aura.rays, aura.sigil })
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
            }
            aura.glints = Tail(go.transform, new FxLayer { sprite = "Twinkle", size = 0.34f, life = 1.1f, rise = 1.2f, spin = 90f }, 9f, true);
            var glintMain = aura.glints.main;
            glintMain.playOnAwake = false;
            var glintShape = aura.glints.shape;
            glintShape.shapeType = ParticleSystemShapeType.Circle;
            glintShape.radius = 0.75f;
            glintShape.rotation = new Vector3(-90f, 0f, 0f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            glow.type = LightType.Point;
            glow.range = 5.5f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            aura.glow = glow;
        }

        /// <summary>Looping gold-red aura the hero wears while Boss Breaker is active: ground halo, rising flames, sparks.</summary>
        static GameObject BreakerAuraPrefab(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            AuraLayer(root.transform, "Halo", new Color(1f, 0.35f, 0.08f), 0.95f, true, 60f, 0.45f, 0f, 0.42f, 0.08f);
            AuraLayer(root.transform, "Flames", new Color(1f, 0.68f, 0.18f), 0.55f, false, 34f, 0.85f, 1.8f, 0.26f, 0.15f);
            AuraLayer(root.transform, "Sparks", new Color(1f, 0.92f, 0.55f), 0.7f, false, 14f, 1.2f, 2.8f, 0.09f, 0.4f);
            return SavePrefab(root, path);
        }

        static void AuraLayer(Transform parent, string name, Color color, float radius, bool edge, float rate, float lifetime, float rise, float size, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.startColor = color;
            main.maxParticles = Mathf.CeilToInt(rate * lifetime) + 8;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = edge ? 0f : 1f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            if (rise > 0f)
            {
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.x = new ParticleSystem.MinMaxCurve(0f);
                velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise);
                velocity.z = new ParticleSystem.MinMaxCurve(0f);
            }
            var colorOverLife = particles.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = additiveParticleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void ConfigureHero(GameObject heroPrefab, GameObject bolt, GameObject shard, GameObject missile, GameObject fireRing, GameObject lightning, GameObject breakerAura)
        {
            var path = AssetDatabase.GetAssetPath(heroPrefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var attack = root.GetComponent<AutoAttackController>();
            attack.boltPrefab = bolt;
            var skills = root.GetComponent<SkillController>();
            skills.iceShardPrefab = shard;
            skills.missilePrefab = missile;
            skills.fireRingPrefab = fireRing;
            skills.lightningPrefab = lightning;
            skills.breakerAuraPrefab = breakerAura;
            var tip = SkillController.FindDeep(root.transform, "StaffTip");
            Debug.Log("Hero StaffTip " + (tip != null ? tip.position.ToString("F2") : "tidak ditemukan"));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static GameObject BossPrefab(string path, RuntimeAnimatorController controller, EnemyDefinition definition)
        {
            var root = new GameObject("BOSS_SlimeKing");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/Enemies/SlimeKing/BOSS_SlimeKing.fbx"));
            visual.transform.SetParent(root.transform, false);
            FitHeight(visual, 2.1f);
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            var ring = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/VFX/VFX_Boss_Ring.fbx"));
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            foreach (var renderer in ring.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            ring.SetActive(false);
            var health = root.AddComponent<EnemyHealth>();
            health.definition = definition;
            var boss = root.AddComponent<BossController>();
            boss.ring = ring.transform;
            boss.arenaRadius = RunRules.ArenaRadius;
            root.AddComponent<BossSkills>();
            return SavePrefab(root, path);
        }

        /// <summary>The skills throw arena props around, so this waits until the environment prefabs exist.</summary>
        static void WireBossSkills(GameObject boss, Dictionary<string, GameObject> env)
        {
            var skills = boss.GetComponent<BossSkills>();
            boss.GetComponent<BossController>().rayMaterial = LootGlow();
            skills.boulderPrefab = env["Rock_A"];
            skills.spikePrefab = env["IceSpike"];
            skills.crystalPrefab = env["CrystalSpire"];
            skills.wallMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/VFX/MESH_Fire_Wall.asset");
            skills.lightMaterial = LightMaterial("Boss_Light", Color.white);
            skills.fireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/Materials/MAT_Fire_Wall.mat");
            PrefabUtility.SavePrefabAsset(boss);
        }

        static GameObject StaticPrefab(string path, string modelPath, float expectedHeight, bool ground)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(modelPath));
            instance.name = Path.GetFileNameWithoutExtension(path);
            FitHeight(instance, expectedHeight);
            if (!ground)
            {
                bool small = path.Contains("Grass") || path.Contains("Flower") || path.Contains("Mushroom") || path.Contains("RuneRing");
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                    renderer.shadowCastingMode = small ? ShadowCastingMode.Off : ShadowCastingMode.On;
                // Yaw-free size for runtime collider fitting (measured here, in the prefab's own unrotated pose).
                Bounds shape = default;
                bool firstShape = true;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    if (renderer is ParticleSystemRenderer)
                        continue;
                    if (firstShape) { shape = renderer.bounds; firstShape = false; }
                    else shape.Encapsulate(renderer.bounds);
                }
                if (!firstShape)
                {
                    var propShape = instance.AddComponent<PropShape>();
                    propShape.halfWidth = Mathf.Max(shape.extents.x, shape.extents.z);
                    propShape.halfX = shape.extents.x;
                    propShape.halfZ = shape.extents.z;
                    propShape.height = shape.max.y;
                }
                return SavePrefab(instance, path);
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            instance.transform.SetParent(root.transform, false);
            instance.name = "Visual";
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.5f, 0f);
            box.size = new Vector3(100f, 1f, 100f);
            return SavePrefab(root, path);
        }

        /// <summary>Exclamation mark: a drop over a ball.</summary>
        static GameObject QuestMark(Transform parent, string name, Color color)
        {
            string path = "Assets/Art/VFX/Materials/MAT_" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            var mark = new GameObject("QuestMark");
            mark.transform.SetParent(parent, false);
            foreach (var (type, y, size) in new[] { (PrimitiveType.Capsule, 0.24f, new Vector3(0.13f, 0.17f, 0.13f)), (PrimitiveType.Sphere, -0.04f, Vector3.one * 0.13f) })
            {
                var part = GameObject.CreatePrimitive(type);
                UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(mark.transform, false);
                part.transform.localPosition = new Vector3(0f, y, 0f);
                part.transform.localScale = size;
                var renderer = part.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            mark.SetActive(false);
            return mark;
        }

        /// <summary>Bao without the fight: the boss model at the size of a small child.</summary>
        static GameObject BaoPrefab(RuntimeAnimatorController controller)
        {
            var root = new GameObject("NPC_Bao");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/Enemies/SlimeKing/BOSS_SlimeKing.fbx"));
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale *= 0.42f;
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            return SavePrefab(root, "Assets/Prefabs/Npc/NPC_Bao.prefab");
        }

        static GameObject NpcPrefab(string name, float scale)
        {
            string model = "Assets/Art/Characters/Npc/" + name + ".fbx";
            var clips = LoadClips(model);
            string controllerPath = "Assets/Animations/" + name + ".controller";
            if (File.Exists(controllerPath))
                AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            AnimatorState State(string clip)
            {
                var state = machine.AddState(clip);
                state.motion = clips[clip];
                return state;
            }
            void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter)
            {
                var link = from.AddTransition(to);
                link.duration = 0.2f;
                link.hasExitTime = parameter == null;
                link.exitTime = 0.95f;
                if (parameter != null)
                    link.AddCondition(mode, 0f, parameter);
            }
            var idle = State("Idle");
            var talk = State("Talk");
            var wave = State("Wave");
            machine.defaultState = idle;
            Link(idle, talk, AnimatorConditionMode.If, "Talking");
            Link(wave, talk, AnimatorConditionMode.If, "Talking");
            Link(talk, idle, AnimatorConditionMode.IfNot, "Talking");
            Link(idle, wave, AnimatorConditionMode.If, "Wave");
            Link(wave, idle, AnimatorConditionMode.If, null);

            var root = new GameObject(name);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(model));
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale *= scale;
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            root.layer = Obstacles.Layer;
            var body = root.AddComponent<CapsuleCollider>();
            body.radius = 0.32f;
            body.height = 1.4f * scale;
            body.center = new Vector3(0f, 0.7f * scale, 0f);
            var npc = root.AddComponent<Npc>();
            npc.animator = animator;
            npc.face = visual.AddComponent<HeroFace>();
            npc.questMark = name.Contains("_Lead_")
                ? QuestMark(root.transform, "Quest_Mark", new Color(1f, 0.74f, 0.12f))
                : QuestMark(root.transform, "Errand_Mark", new Color(0.25f, 0.72f, 1f));
            return SavePrefab(root, "Assets/Prefabs/Npc/" + name + ".prefab");
        }

        /// <summary>Town piece on an upright root, with a box collider round its walls (not the eaves).</summary>
        static GameObject TownPrefab(string name)
        {
            var root = new GameObject(name);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/Environment/Town/" + name + ".fbx"));
            visual.transform.SetParent(root.transform, false);
            visual.name = "Visual";
            var bounds = visual.GetComponentInChildren<Renderer>().bounds;
            if (name.EndsWith("Paver"))
                visual.GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            else if (name.EndsWith("Feast"))
            {
                // Guests stand right at it and nobody walks here any more: no collider.
            }
            else if (name.EndsWith("Blades"))
                root.AddComponent<Spinner>();
            else
            {
                float walls = name.Contains("House") ? 0.78f : name.EndsWith("Sign") ? 0.3f : 0.9f;
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(bounds.center.x, bounds.size.y * 0.5f, bounds.center.z);
                box.size = new Vector3(bounds.size.x * walls, bounds.size.y, bounds.size.z * walls);
                root.AddComponent<Obstacle>().footprint = Mathf.Max(box.size.x, box.size.z) * 0.5f;
                if (name.Contains("House"))
                    LightPool(root.transform, new Vector3(0f, 0.05f, box.size.z * 0.5f + 0.9f), 5f);
            }
            return SavePrefab(root, "Assets/Prefabs/Environment/Town/" + name + ".prefab");
        }

        /// <summary>Lamp plus its pool of light on the ground: a real light for each would cost too much on a phone.</summary>
        static GameObject LanternPrefab(string path)
        {
            StaticPrefab(path, "Assets/Art/Environment/Dimsum/ENV_Dimsum_Lantern.fbx", 2f, false);
            var root = PrefabUtility.LoadPrefabContents(path);
            LightPool(root.transform, new Vector3(0f, 0.04f, 0f), 8f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return prefab;
        }

        /// <summary>Warm glow lying on the ground, named "Pool"; towns switch it off by day.</summary>
        static void LightPool(Transform parent, Vector3 position, float size)
        {
            var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pool.name = "Pool";
            UnityEngine.Object.DestroyImmediate(pool.GetComponent<Collider>());
            pool.transform.SetParent(parent, true);
            pool.transform.position = position;
            pool.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pool.transform.localScale = Vector3.one * (size / parent.lossyScale.x);
            var renderer = pool.GetComponent<Renderer>();
            var material = SpriteMaterial("Glow", true);
            material.SetColor("_BaseColor", new Color(1f, 0.55f, 0.2f, 0.55f));
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void FitHeight(GameObject visual, float expectedHeight)
        {
            var renderer = visual.GetComponentInChildren<Renderer>();
            if (renderer == null)
                return;
            float height = renderer.bounds.size.y;
            Debug.Log(visual.name + " bounds " + renderer.bounds.size);
            if (height > expectedHeight * 4f || (height > 0.001f && height < expectedHeight * 0.25f))
                visual.transform.localScale *= expectedHeight / height;
        }

        static GameObject SavePrefab(GameObject instance, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        // ------------------------------------------------------------------ scenes

        static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera("Camera", new Color(0.08f, 0.1f, 0.18f));
            new GameObject("UrpBootstrap").AddComponent<UrpSceneBootstrap>();
            new GameObject("Boot").AddComponent<BootLoader>();
            AttachGraphics(new GameObject("Graphics"));
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Boot.unity");
        }

        static void BuildMenu(GameObject hero, RuntimeAnimatorController heroController, RuntimeAnimatorController bossController, Dictionary<string, GameObject> env,
            GameObject rain, GameObject snowWx, GameObject fireflies, GameObject dust, GameObject ash, GameObject spores, GameObject sparks, GameObject mist)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = MakeCamera("Camera", new Color(0.09f, 0.12f, 0.2f));
            // The hero stands between the logo above and the upgrade cards below.
            camera.fieldOfView = 44f;
            camera.transform.position = new Vector3(1.2f, 1.5f, -6.3f);
            camera.transform.rotation = Quaternion.LookRotation(new Vector3(1.55f, 0.36f, 0f) - camera.transform.position, Vector3.up);
            new GameObject("UrpBootstrap").AddComponent<UrpSceneBootstrap>();
            var sun = Light();
            sun.transform.rotation = Quaternion.Euler(42f, 18f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.5f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.3f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.18f);
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.09f, 0.12f, 0.2f);
            RenderSettings.fogStartDistance = 8f;
            RenderSettings.fogEndDistance = 30f;

            // Showcase: ground, rune ring and the idle sorceress to the right of the menu.
            var ground = (GameObject)PrefabUtility.InstantiatePrefab(env["ground"]);
            foreach (var groundRenderer in ground.GetComponentsInChildren<Renderer>())
                groundRenderer.sharedMaterial = forestGroundMaterial;
            ground.transform.position = Vector3.zero;
            var menuVisual = ground.transform.Find("Visual");
            if (menuVisual != null)
                menuVisual.localScale = new Vector3(1.6f, 1f, 1.6f);
            var menuWall = (GameObject)PrefabUtility.InstantiatePrefab(env["SteamerWall"]);
            menuWall.transform.position = new Vector3(0f, 0f, -9f);
            MarkStatic(menuWall);
            PlaceDoor(env["ArenaDoor"], new Vector3(0f, 0f, -9f), true);
            PlaceDoor(env["ArenaDoor"], new Vector3(0f, 0f, -9f), false);
            var showcase = new GameObject("HeroShowcase");
            showcase.transform.position = new Vector3(1.55f, 0f, 0f);
            showcase.transform.rotation = Quaternion.Euler(0f, 195f, 0f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/Characters/Hero/CHR_Hero_Main.fbx"));
            model.transform.SetParent(showcase.transform, false);
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = heroController;
            animator.applyRootMotion = false;
            model.AddComponent<HeroFace>();
            model.AddComponent<MenuHero>();
            // History: one dumpling per stage boss beaten (shown by MenuTrophies), in two arcs behind the hero.
            var trophyRoot = new GameObject("BossTrophies").AddComponent<MenuTrophies>();
            trophyRoot.trophies = new GameObject[10];
            float[] trophyAngles = { 0f, -26f, 26f, -52f, 52f, -13f, 13f, -39f, 39f, 65f };
            for (int t = 0; t < 10; t++)
            {
                var trophy = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel("Assets/Art/Enemies/SlimeKing/BOSS_SlimeKing.fbx"));
                trophy.name = "Trophy" + (t + 1) * 10;
                trophy.transform.localScale = Vector3.one * 0.4f;
                float radius = t < 5 ? 2.2f : 3.6f;
                float angle = trophyAngles[t] * Mathf.Deg2Rad;
                trophy.transform.position = new Vector3(1.9f + Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                trophy.transform.rotation = Quaternion.Euler(0f, 180f - trophyAngles[t] * 0.4f, 0f);
                var trophyAnimator = trophy.GetComponentInChildren<Animator>();
                if (trophyAnimator == null)
                    trophyAnimator = trophy.AddComponent<Animator>();
                trophyAnimator.runtimeAnimatorController = bossController;
                trophyAnimator.applyRootMotion = false;
                trophy.SetActive(false);
                trophyRoot.trophies[t] = trophy;
            }
            var rng = new System.Random(5);
            // The backdrop is the real arena generator: it shows the biome of the furthest floor reached.
            var menuGenerator = new GameObject("MenuArena").AddComponent<ArenaGenerator>();
            ConfigureGenerator(menuGenerator, env, null, ground.GetComponentInChildren<Renderer>(), sun, camera, rain, snowWx, fireflies, dust, ash, spores, sparks, mist);
            menuGenerator.generateOnStart = false;
            menuGenerator.placeObstacles = false;
            menuGenerator.keepClearCenter = new Vector3(1.9f, 0f, 0.5f);
            menuGenerator.keepClearRadius = 7f;
            var menuArena = menuGenerator.gameObject.AddComponent<MenuArena>();
            menuArena.generator = menuGenerator;
            menuArena.showcase = showcase.transform;

            var audio = new GameObject("Audio").AddComponent<AudioService>();
            audio.music = Clip("Assets/Audio/Music/MUS_Menu.ogg");
            audio.musicVolume = 0.5f;
            audio.biomeAmbience = new[] { Clip("Assets/Audio/Ambience/AMB_Forest.ogg") };
            audio.ambienceVolume = 0.35f;
            audio.entries = new[] { Sfx("ui", "SFX_UI", 0.45f, 0.03f) };

            EventSystem();
            var menuCanvas = Canvas(out var safe);
            var menu = new GameObject("Menu").AddComponent<MainMenuController>();
            menu.showcase = showcase.transform;
            var font = Font();
            // Lobby layout, top to bottom: currencies and settings, logo, the hero, permanent upgrades, New Game, Continue (or Play).
            var topFade = Graphic(menuCanvas.transform, "TopFade", fadeSprite, new Color(0.07f, 0.03f, 0.18f, 0.7f));
            topFade.transform.SetAsFirstSibling();
            topFade.rectTransform.anchorMin = new Vector2(0f, 1f);
            topFade.rectTransform.anchorMax = new Vector2(1f, 1f);
            topFade.rectTransform.pivot = new Vector2(0.5f, 1f);
            topFade.rectTransform.sizeDelta = new Vector2(0f, 560f);
            var bottomFade = Graphic(menuCanvas.transform, "BottomFade", fadeSprite, new Color(0.07f, 0.03f, 0.18f, 0.8f));
            bottomFade.transform.SetSiblingIndex(1);
            bottomFade.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomFade.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomFade.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bottomFade.rectTransform.sizeDelta = new Vector2(0f, 900f);
            bottomFade.rectTransform.anchoredPosition = new Vector2(0f, 450f);
            bottomFade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            var logo = Graphic(safe, "Logo", logoSprite != null ? logoSprite : whiteSprite, Color.white);
            logo.preserveAspect = true;
            AnchorBox(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(-380f, -130f), new Vector2(760f, 380f));
            var logoPulse = logo.gameObject.AddComponent<UiPulse>();
            logoPulse.scaleAmount = 0f;
            logoPulse.bob = 7f;
            logoPulse.scaleSpeed = 1.7f;
            if (logoSprite == null)
            {
                logo.enabled = false;
                var title = Text(safe, "Title", "Dumpling Witch", 96, TextAnchor.MiddleLeft, font);
                title.color = Gold;
                title.fontStyle = FontStyle.Bold;
                AnchorBox(title.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(900f, 130f));
            }

            // Top row: gold, best time, settings.
            var goldPill = Graphic(safe, "GoldPill", cardSprite, Color.white);
            AnchorBox(goldPill.rectTransform, new Vector2(0f, 1f), new Vector2(56f, -38f), new Vector2(280f, 72f));
            IconAt(goldPill.transform, "Icon", Icon("ICON_Coin"), new Vector2(0.06f, 0.5f), 82f);
            var gold = Text(goldPill.transform, "Gold", "0", 36, TextAnchor.MiddleRight, font);
            gold.fontStyle = FontStyle.Bold;
            gold.color = Gold;
            Stretch(gold.rectTransform);
            gold.rectTransform.offsetMin = new Vector2(60f, 0f);
            gold.rectTransform.offsetMax = new Vector2(-24f, 0f);
            var bestPill = Graphic(safe, "BestPill", cardSprite, Color.white);
            AnchorBox(bestPill.rectTransform, new Vector2(0f, 1f), new Vector2(420f, -38f), new Vector2(280f, 72f));
            IconAt(bestPill.transform, "Icon", Icon("ICON_Trophy"), new Vector2(0.06f, 0.5f), 82f);
            var best = Text(bestPill.transform, "Best", "00:00", 36, TextAnchor.MiddleRight, font);
            best.fontStyle = FontStyle.Bold;
            Stretch(best.rectTransform);
            best.rectTransform.offsetMin = new Vector2(60f, 0f);
            best.rectTransform.offsetMax = new Vector2(-24f, 0f);
            var settingsButton = Button(safe, "Settings", "", font, Color.white, circleGlassSprite);
            AnchorBox((RectTransform)settingsButton.transform, new Vector2(1f, 1f), new Vector2(-140f, -20f), new Vector2(108f, 108f));
            var gearIcon = Graphic(settingsButton.transform, "Icon", gearSprite, Color.white);
            Place(gearIcon.gameObject, settingsButton.transform, new Vector2(0.5f, 0.54f), new Vector2(62f, 62f));

            // Permanent upgrades as three cards (icon, name + rank, price).
            var upgradesLabel = Text(safe, "UpgradesLabel", "PENINGKATAN PERMANEN", 26, TextAnchor.MiddleLeft, font);
            upgradesLabel.fontStyle = FontStyle.Bold;
            upgradesLabel.color = Cream;
            upgradesLabel.alignment = TextAnchor.MiddleCenter;
            AnchorBox(upgradesLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(-400f, 748f), new Vector2(800f, 44f));
            string[] upgradeNames = { "Damage", "Health", "Speed" };
            string[] upgradeTitles = { "Damage", "HP", "Laju" };
            string[] upgradeIcons = { "ICON_Upgrade_Damage", "ICON_Upgrade_Health", "ICON_Upgrade_Speed" };
            var upgradeButtons = new Button[3];
            var upgradeCosts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var card = Button(safe, upgradeNames[i], upgradeTitles[i], font, Color.white, ghostSprite);
                AnchorBox((RectTransform)card.transform, new Vector2(0.5f, 0f), new Vector2(-500f + i * 340f, 692f), new Vector2(320f, 280f));
                IconAt(card.transform, "Icon", Icon(upgradeIcons[i]), new Vector2(0.5f, 0.69f), 130f);
                var name = card.GetComponentInChildren<Text>();
                name.fontSize = 32;
                Place(name.gameObject, card.transform, new Vector2(0.5f, 0.38f), new Vector2(300f, 44f));
                var price = Graphic(card.transform, "Price", pillSprite, new Color(0.09f, 0.05f, 0.2f, 0.7f));
                Place(price.gameObject, card.transform, new Vector2(0.5f, 0.17f), new Vector2(150f, 46f));
                IconAt(price.transform, "Coin", Icon("ICON_Coin"), new Vector2(0.14f, 0.5f), 48f);
                upgradeCosts[i] = Text(price.transform, "Cost", "30", 28, TextAnchor.MiddleCenter, font);
                upgradeCosts[i].fontStyle = FontStyle.Bold;
                upgradeCosts[i].color = Gold;
                upgradeCosts[i].raycastTarget = false;
                Stretch(upgradeCosts[i].rectTransform);
                upgradeCosts[i].rectTransform.offsetMin = new Vector2(34f, 0f);
                upgradeButtons[i] = card;
            }
            var damage = upgradeButtons[0];
            var health = upgradeButtons[1];
            var speed = upgradeButtons[2];
            var version = Text(safe, "Version", "v" + AppVersion, 20, TextAnchor.MiddleLeft, font);
            version.color = new Color(1f, 1f, 1f, 0.55f);
            AnchorBox(version.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(300f, 28f));

            // Largest, at the thumb: Continue when a run is saved, otherwise Play (the menu shows one of them).
            var playHolder = new GameObject("PlayHolder", typeof(RectTransform), typeof(UiPulse));
            Place(playHolder, safe, new Vector2(0.5f, 0f), new Vector2(760f, 180f)).anchoredPosition = new Vector2(0f, 150f);
            playHolder.GetComponent<UiPulse>().scaleAmount = 0.025f;
            var play = Button(playHolder.transform, "Play", "MAIN", font, Color.white, goldSprite);
            Stretch((RectTransform)play.transform);
            var playLabel = play.GetComponentInChildren<Text>();
            playLabel.fontSize = 88;
            playLabel.rectTransform.offsetMin = new Vector2(110f, 14f);
            ButtonIcon(play, playIconSprite, 84f, 0.2f);
            var cont = Button(playHolder.transform, "Continue", "LANJUTKAN", font, Color.white, goldSprite);
            Stretch((RectTransform)cont.transform);
            var contLabel = cont.GetComponentInChildren<Text>();
            contLabel.fontSize = 64;
            contLabel.rectTransform.offsetMin = new Vector2(110f, 14f);
            ButtonIcon(cont, playIconSprite, 84f, 0.13f);
            var fresh = Button(safe, "NewGame", "Main baru", font, Color.white, ghostSprite);
            AnchorBox((RectTransform)fresh.transform, new Vector2(0.5f, 0f), new Vector2(-190f, 380f), new Vector2(380f, 96f));
            var settings = BuildSettingsOverlay(safe, font);

            // New Game deletes the saved run, so it asks first.
            var confirm = Panel(safe, "NewGameConfirm", font, "Mulai dari awal?", 0.04f, 0.36f, 0.96f, 0.64f, 720f);
            var warning = Text(confirm.transform, "Warning", "", 34, TextAnchor.MiddleCenter, font);
            warning.raycastTarget = false;
            Place(warning.gameObject, confirm.transform, new Vector2(0.5f, 0.535f), new Vector2(880f, 160f));
            var cancel = Button(confirm.transform, "Cancel", "Batal", font, Color.white, greenSprite);
            Place(cancel.gameObject, confirm.transform, new Vector2(0.28f, 0.425f), new Vector2(420f, 126f));
            var confirmNew = Button(confirm.transform, "Confirm", "Mulai baru", font, Color.white, dangerSprite);
            Place(confirmNew.gameObject, confirm.transform, new Vector2(0.72f, 0.425f), new Vector2(420f, 126f));
            foreach (var button in new[] { cancel, confirmNew })
                button.GetComponentInChildren<Text>().fontSize = 38;
            confirm.SetActive(false);
            menu.goldText = gold;
            menu.bestText = best;
            menu.damageButton = damage;
            menu.healthButton = health;
            menu.speedButton = speed;
            menu.damageLabel = damage.GetComponentInChildren<Text>();
            menu.healthLabel = health.GetComponentInChildren<Text>();
            menu.speedLabel = speed.GetComponentInChildren<Text>();
            menu.damageCost = upgradeCosts[0];
            menu.healthCost = upgradeCosts[1];
            menu.speedCost = upgradeCosts[2];
            menu.playButton = play;
            menu.continueButton = cont;
            menu.continueLabel = contLabel;
            menu.newGameButton = fresh;
            menu.newGameConfirm = confirm;
            menu.newGameWarning = warning;
            menu.settings = settings;
            StyleTexts(menuCanvas.transform);
            AttachGraphics(new GameObject("Graphics"));
            UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(cont.onClick, menu.Continue);
            UnityEventTools.AddPersistentListener(fresh.onClick, menu.AskNewGame);
            UnityEventTools.AddPersistentListener(cancel.onClick, menu.CancelNewGame);
            UnityEventTools.AddPersistentListener(confirmNew.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(settingsButton.onClick, menu.OpenSettings);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        /// <summary>Wires every prop, ground material, weather rig and light a generator needs (arena and menu backdrop share it).</summary>
        static void ConfigureGenerator(
            ArenaGenerator generator,
            Dictionary<string, GameObject> env,
            GameObject[] obstaclePrefabs,
            Renderer groundRenderer,
            Light sun,
            Camera camera,
            GameObject rain,
            GameObject snowWx,
            GameObject fireflies,
            GameObject dust,
            GameObject ash,
            GameObject spores,
            GameObject sparks,
            GameObject mist)
        {
            generator.props = new ArenaGenerator.PropSet
            {
                treeA = env["Tree_A"],
                treeB = env["Tree_B"],
                rockA = env["Rock_A"],
                rockB = env["Rock_B"],
                mushroom = env["Mushroom"],
                bush = env["Bush"],
                pillar = env["RuinPillar"],
                grass = env["Grass"],
                flower = env["Flower"],
                boundaryStone = env["BoundaryStone"],
                runeRing = env["RuneRing"],
                cactus = env["Cactus"],
                iceSpike = env["IceSpike"],
                thunderSpire = env["ThunderSpire"],
                swampRoot = env["SwampRoot"],
                swampReed = env["SwampReed"],
                shadowObelisk = env["ShadowObelisk"],
                volcanoRock = env["VolcanoRock"],
                volcanoPillar = env["VolcanoPillar"],
                stormArch = env["StormArch"],
                crystalSpire = env["CrystalSpire"],
                royalColumn = env["RoyalColumn"],
                lantern = env["Lantern"]
            };
            var biomes = (Biome[])Enum.GetValues(typeof(Biome));
            generator.towns = Array.ConvertAll(biomes, biome => new ArenaGenerator.TownKit
            {
                houseA = env["Town" + biome + "HouseA"],
                houseB = env["Town" + biome + "HouseB"],
                landmark = env["Town" + biome + "Landmark"],
                stall = env["Town" + biome + "Stall"],
                paver = env["Town" + biome + "Paver"]
            });
            generator.townCrates = env["TownCrates"];
            generator.townBench = env["TownBench"];
            generator.townSign = env["TownSign"];
            generator.windmillBlades = env["TownStorm_Blades"];
            generator.leaders = Array.ConvertAll(biomes, biome => env["Npc" + biome]);
            generator.folk = Array.ConvertAll((NpcModel[])Enum.GetValues(typeof(NpcModel)), model => model == NpcModel.Leader ? null : env["Npc" + model]);
            generator.obstaclePrefabs = obstaclePrefabs;
            generator.groundRenderer = groundRenderer;
            generator.forestGround = forestGroundMaterial;
            generator.coverMoss = TextureNamed("TEX_Cover_Moss");
            generator.coverSnow = TextureNamed("TEX_Cover_Snow");
            generator.coverSand = TextureNamed("TEX_Cover_Sand");
            generator.coverAsh = TextureNamed("TEX_Cover_Ash");
            generator.snowGround = snowGroundMaterial;
            generator.sandGround = sandGroundMaterial;
            generator.thunderGround = thunderGroundMaterial;
            generator.swampGround = swampGroundMaterial;
            generator.shadowGround = shadowGroundMaterial;
            generator.volcanoGround = volcanoGroundMaterial;
            generator.stormGround = stormGroundMaterial;
            generator.crystalGround = crystalGroundMaterial;
            generator.royalGround = royalGroundMaterial;
            generator.rainRig = rain;
            generator.snowRig = snowWx;
            generator.mistRig = mist;
            generator.firefliesRig = fireflies;
            generator.dustRig = dust;
            generator.ashRig = ash;
            generator.sporesRig = spores;
            generator.sparksRig = sparks;
            generator.sun = sun;
            generator.arenaCamera = camera;
            generator.arenaRadius = RunRules.ArenaRadius;
        }

        static void BuildArena(
            BalanceConfig balance,
            UpgradeDefinition[] upgrades,
            SkillDefinition[] skills,
            GameObject hero,
            GameObject normal,
            GameObject fast,
            GameObject tank,
            GameObject water,
            GameObject fire,
            GameObject bomb,
            GameObject boss,
            EnemyDefinition[] bossDefs,
            GameObject hostileBolt,
            GameObject lightning,
            Dictionary<string, GameObject> env,
            List<VfxPlayer.Entry> vfxEntries,
            GameObject powerUpPrefab,
            GameObject portalPrefab,
            GameObject[] obstaclePrefabs,
            GameObject rain,
            GameObject snowWx,
            GameObject fireflies,
            GameObject dust,
            GameObject ash,
            GameObject spores,
            GameObject sparks,
            GameObject mist)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var groundInstance = (GameObject)PrefabUtility.InstantiatePrefab(env["ground"]);
            groundInstance.transform.position = Vector3.zero;
            foreach (var groundRenderer in groundInstance.GetComponentsInChildren<Renderer>())
                groundRenderer.sharedMaterial = forestGroundMaterial;
            // The steamer wall stands at r = 23 m: stretch the terrain so its edge (and the clear colour) never shows past the wall.
            var groundVisual = groundInstance.transform.Find("Visual");
            if (groundVisual != null)
                groundVisual.localScale = new Vector3(1.6f, 1f, 1.6f);

            var wallInstance = (GameObject)PrefabUtility.InstantiatePrefab(env["SteamerWall"]);
            wallInstance.transform.position = Vector3.zero;
            MarkStatic(wallInstance);
            var exitDoor = PlaceDoor(env["ArenaDoor"], Vector3.zero, true);
            var entryDoor = PlaceDoor(env["ArenaDoor"], Vector3.zero, false);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(hero);
            player.transform.position = Vector3.zero;
            var camera = MakeCamera("Camera", new Color(0.36f, 0.56f, 0.7f));
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 90f;
            var follow = camera.gameObject.AddComponent<FollowCamera>();
            follow.target = player.transform;
            camera.transform.position = follow.offset;
            camera.transform.rotation = Quaternion.LookRotation(Vector3.up * follow.lookHeight - follow.offset, Vector3.up);
            player.GetComponent<PlayerController>().followCamera = follow;
            new GameObject("UrpBootstrap").AddComponent<UrpSceneBootstrap>();
            var sun = Light();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.7f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.5f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.12f);
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.52f, 0.68f, 0.76f);
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 80f;
            EventSystem();

            var systems = new GameObject("Systems");
            var flow = systems.AddComponent<GameFlowController>();
            var run = systems.AddComponent<RunManager>();
            var spawner = systems.AddComponent<EnemySpawner>();
            var xp = systems.AddComponent<XPManager>();
            var upgradeManager = systems.AddComponent<UpgradeManager>();
            var audio = systems.AddComponent<AudioService>();
            var vfx = systems.AddComponent<VfxPlayer>();
            var powerUps = systems.AddComponent<PowerUpSpawner>();
            var generator = systems.AddComponent<ArenaGenerator>();
            var stage = systems.AddComponent<StageManager>();
            AttachGraphics(systems);
            var inventory = systems.AddComponent<Inventory>();
            inventory.pickupPrefab = itemPickupPrefab != null ? itemPickupPrefab.GetComponent<ItemPickup>() : null;
            inventory.slotIcons = ItemIcons();
            inventory.relicIcons = Array.ConvertAll(new[] { "Boots", "Robe", "Hat", "Staff", "Pants" }, name => Icon("ICON_Relic_" + name));
            flow.balance = balance;
            flow.run = run;
            flow.upgrades = upgradeManager;
            flow.audioService = audio;
            flow.powerUps = powerUps;
            run.balance = balance;
            run.spawner = spawner;
            spawner.balance = balance;
            spawner.run = run;
            spawner.normalPrefab = normal;
            spawner.fastPrefab = fast;
            spawner.tankPrefab = tank;
            spawner.waterPrefab = water;
            spawner.firePrefab = fire;
            spawner.bombPrefab = bomb;
            spawner.bossPrefab = boss;
            spawner.arenaRadius = RunRules.ArenaRadius;
            upgradeManager.pool = upgrades;
            powerUps.skills = skills;
            powerUps.pickupPrefab = powerUpPrefab;
            powerUps.everyLevels = RunRules.PowerUpEvery;
            ConfigureGenerator(generator, env, obstaclePrefabs, groundInstance.GetComponentInChildren<Renderer>(), sun, camera, rain, snowWx, fireflies, dust, ash, spores, sparks, mist);
            generator.minObstacles = 10;
            generator.maxObstacles = 16;
            generator.generateOnStart = false;
            stage.generator = generator;
            stage.powerUps = powerUps;
            stage.spawner = spawner;
            stage.bossPrefab = boss;
            stage.bossDefinitions = bossDefs;
            stage.hostileBolt = hostileBolt;
            stage.lightningPrefab = lightning;
            stage.minionPrefab = normal;
            stage.portalPrefab = portalPrefab;
            stage.cameraRig = follow;
            stage.exitDoor = exitDoor;
            stage.entryDoor = entryDoor;
            audio.music = Clip("Assets/Audio/Music/MUS_Forest.ogg");
            audio.musicVolume = 0.5f;
            audio.biomeMusic = BiomeClips("Music", "MUS_");
            audio.bossMusic = Clip("Assets/Audio/Music/MUS_Boss.ogg");
            audio.bossRageMusic = Clip("Assets/Audio/Music/MUS_BossRage.ogg");
            audio.biomeAmbience = BiomeClips("Ambience", "AMB_");
            audio.nightAmbience = Clip("Assets/Audio/Ambience/AMB_Night.ogg");
            audio.ambienceVolume = 0.6f;
            audio.entries = new[]
            {
                Sfx("hit", "SFX_Hit", 0.35f, 0.05f, 0.08f, 0.2f),
                Sfx("bolthit", "SFX_BoltHit", 0.28f, 0.05f, 0.08f, 0.2f),
                Sfx("cast", "SFX_Cast", 0.32f, 0.08f, 0.05f, 0.15f),
                Sfx("enemycast", "SFX_EnemyCast", 0.34f, 0.1f, 0.08f, 0.3f),
                Sfx("enemydeath", "SFX_EnemyDeath", 0.4f, 0.09f, 0.1f, 0.3f),
                Sfx("playerhit", "SFX_PlayerHit", 0.75f, 0.1f),
                Sfx("dash", "SFX_Dash", 0.5f, 0.08f),
                Sfx("pickup", "SFX_Pickup", 0.2f, 0.08f, 0.05f, 0.4f),
                Sfx("levelup", "SFX_LevelUp", 0.5f, 0.2f),
                Sfx("powerupspawn", "SFX_PowerUpSpawn", 0.45f, 0.2f),
                Sfx("powerup", "SFX_PowerUp", 0.6f, 0.2f),
                Sfx("ice", "SFX_Ice", 0.36f, 0.08f, 0.05f, 0.2f),
                Sfx("freeze", "SFX_Freeze", 0.26f, 0.14f, 0.06f, 0.3f),
                Sfx("lightning", "SFX_Lightning", 0.65f, 0.08f, 0.06f, 0.2f),
                Sfx("fire", "SFX_Fire", 0.55f, 0.12f),
                Sfx("arcane", "SFX_Arcane", 0.42f, 0.1f, 0.05f, 0.2f),
                Sfx("arcanehit", "SFX_BoltHit", 0.26f, 0.05f, 0.12f, 0.2f),
                Sfx("bosswarn", "SFX_BossWarn", 0.9f, 0.3f),
                Sfx("slam", "SFX_BossSlam", 0.9f, 0.1f),
                Sfx("ui", "SFX_UI", 0.45f, 0.03f),
                Sfx("victory", "SFX_Victory", 0.65f, 0.5f, 0f),
                Sfx("defeat", "SFX_Defeat", 0.55f, 0.5f, 0f),
                Sfx("portal", "SFX_Portal", 0.6f, 0.2f, 0f),
                Sfx("door", "SFX_DoorOpen", 0.6f, 0.3f, 0.03f),
                Sfx("doorclose", "SFX_DoorClose", 0.55f, 0.3f, 0.03f),
                Sfx("itemselect", "SFX_ItemSelect", 0.5f, 0.03f, 0.01f),
                Sfx("equip", "SFX_Equip", 0.7f, 0.05f, 0.03f),
                Sfx("talk", "SFX_Talk", 0.32f, 0.05f, 0.07f),
                Sfx("sell", "SFX_Sell", 0.6f, 0.1f, 0.03f),
                Sfx("discard", "SFX_Discard", 0.6f, 0.05f, 0.03f),
                Sfx("lifelost", "SFX_LifeLost", 0.8f, 0.3f, 0f),
                Sfx("revive", "SFX_Revive", 0.7f, 0.3f, 0f),
                Sfx("rage", "SFX_Boss_Rage", 1f, 0.5f, 0.02f),
                Sfx("boss_rock", "SFX_Boss_Rock", 0.85f, 0.15f),
                Sfx("boss_flame", "SFX_Boss_Flame", 0.85f, 0.15f, 0.06f, 0.2f),
                Sfx("boss_frost", "SFX_Boss_Frost", 0.8f, 0.15f, 0.02f),
                Sfx("boss_volt", "SFX_Boss_Volt", 0.8f, 0.15f),
                Sfx("boss_toxic", "SFX_Boss_Toxic", 0.85f, 0.15f),
                Sfx("boss_shadow", "SFX_Boss_Shadow", 0.85f, 0.15f),
                Sfx("boss_magma", "SFX_Boss_Magma", 0.85f, 0.15f),
                Sfx("boss_storm", "SFX_Boss_Storm", 0.85f, 0.15f),
                Sfx("boss_crystal", "SFX_Boss_Crystal", 0.8f, 0.15f, 0.02f),
                Sfx("boss_royal", "SFX_Boss_Royal", 0.85f, 0.15f, 0.02f),
                Sfx("rangedhit", "SFX_RangedHit", 0.6f, 0.1f, 0.06f),
                Sfx("splash", "SFX_Splash", 0.45f, 0.08f, 0.08f, 0.3f),
                Sfx("explode", "SFX_Explode", 0.7f, 0.1f, 0.06f, 0.3f),
                Sfx("rain", "SFX_Rain", 0.5f, 0f, 0f),
                Sfx("wind", "SFX_Wind", 0.35f, 0f, 0f)
            };
            vfx.entries = vfxEntries.ToArray();
            vfx.ringMaterial = SpriteMaterial("Shock", false);
            vfx.discMaterial = SpriteMaterial("Disc", false);
            vfx.laneMaterial = SpriteMaterial("Lane", false);
            vfx.runeMaterial = SpriteMaterial("Rune", true);
            vfx.scorchMaterial = SpriteMaterial("Scorch", false);

            var ui = BuildHud(player.GetComponent<DashController>(), flow);
            flow.ui = ui;
            stage.fader = ui.fader;
            var director = ui.GetComponent<StoryDirector>();
            director.fader = ui.fader;
            director.generator = generator;
            director.baoPrefab = env["Bao"];
            director.feastTable = env["TownFeast"];
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameArena.unity");
            AssetDatabase.ImportAsset("Assets/Scenes/GameArena.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Boot.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameArena.unity", true)
            };
            Debug.Log("Arena built. XP manager " + (xp != null));
        }

        static GraphicsService AttachGraphics(GameObject host)
        {
            var graphics = host.GetComponent<GraphicsService>();
            if (graphics == null)
                graphics = host.AddComponent<GraphicsService>();
            graphics.presets = graphicsPresets;
            if (host.GetComponent<AdaptiveResolution>() == null)
                host.AddComponent<AdaptiveResolution>();
            var postFx = host.GetComponent<PostFx>() ?? host.AddComponent<PostFx>();
            postFx.menuCover = TextureNamed("TEX_Cover_Moss");
            return graphics;
        }

        /// <summary>HUD bag button + inventory screen (equipment column, 8×5 bag grid, detail strip).</summary>
        static InventoryPanel BuildInventory(GameObject host, RectTransform safe, Font font)
        {
            var inv = host.AddComponent<InventoryPanel>();
            var bag = Button(safe, "Bag", "", font, Color.white, circleGlassSprite);
            AnchorBox((RectTransform)bag.transform, new Vector2(1f, 1f), new Vector2(-208f, -16f), new Vector2(92f, 92f));
            var bagIcon = Graphic(bag.transform, "Icon", Icon("ICON_Bag"), Color.white);
            bagIcon.preserveAspect = true;
            bagIcon.raycastTarget = false;
            Place(bagIcon.gameObject, bag.transform, new Vector2(0.5f, 0.55f), new Vector2(70f, 70f));
            inv.openButton = bag;

            var panel = Panel(safe, "Inventory", font, "Inventori", 0.03f, 0.14f, 0.97f, 0.91f, 560f);
            var close = CloseButton(panel.transform, font, new Vector2(0.925f, 0.905f));
            inv.closeButton = close;
            inv.panel = panel;

            // Equipment: two columns, the totals fill the sixth place.
            var icons = ItemIcons();
            int slots = ItemCatalog.SlotCount;
            inv.slotButtons = new Button[slots];
            inv.slotFrames = new Image[slots];
            inv.slotIcons = new Image[slots];
            inv.slotTexts = new Text[slots];
            for (int i = 0; i < slots; i++)
            {
                var button = Button(panel.transform, "Slot_" + ItemIconNames[i], "", font, Color.white, ghostSprite);
                Place(button.gameObject, panel.transform, new Vector2(i % 2 == 0 ? 0.275f : 0.725f, 0.835f - i / 2 * 0.062f), new Vector2(460f, 108f));
                var well = Graphic(button.transform, "Well", slotSprite, Color.white);
                Place(well.gameObject, button.transform, new Vector2(0.14f, 0.54f), new Vector2(84f, 84f));
                var frame = Graphic(button.transform, "Rarity", washSprite, Color.white);
                frame.raycastTarget = false;
                Place(frame.gameObject, button.transform, new Vector2(0.14f, 0.54f), new Vector2(66f, 66f));
                var icon = Graphic(button.transform, "Icon", icons[i] ?? whiteSprite, Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.gameObject, button.transform, new Vector2(0.14f, 0.54f), new Vector2(72f, 72f));
                var label = button.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.fontSize = 24;
                label.fontStyle = FontStyle.Normal;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0.28f, 0f);
                rect.anchorMax = new Vector2(0.98f, 1f);
                rect.offsetMin = new Vector2(0f, 8f);
                rect.offsetMax = Vector2.zero;
                inv.slotButtons[i] = button;
                inv.slotFrames[i] = frame;
                inv.slotIcons[i] = icon;
                inv.slotTexts[i] = label;
            }
            var totals = Text(panel.transform, "Totals", "", 24, TextAnchor.UpperCenter, font);
            Place(totals.gameObject, panel.transform, new Vector2(0.725f, 0.711f), new Vector2(440f, 108f));
            inv.totalsText = totals;

            // Bag grid 8 × 5.
            const int columns = 8;
            const int rows = 5;
            int cells = columns * rows;
            inv.cellButtons = new Button[cells];
            inv.cellFrames = new Image[cells];
            inv.cellIcons = new Image[cells];
            inv.cellMarks = new Text[cells];
            for (int i = 0; i < cells; i++)
            {
                int col = i % columns;
                int row = i / columns;
                var cell = Button(panel.transform, "Cell" + i, "", font, Color.white, slotSprite);
                // The panel scales selected cells itself, so no press spring here.
                UnityEngine.Object.DestroyImmediate(cell.GetComponent<UiPress>());
                Place(cell.gameObject, panel.transform, new Vector2(0.5f + (col - 3.5f) * 0.1105f, 0.605f - row * 0.0615f), new Vector2(108f, 108f));
                // Rarity wash inside the slot frame (green / blue / purple / orange).
                var frame = Graphic(cell.transform, "Rarity", washSprite, Color.white);
                frame.raycastTarget = false;
                Place(frame.gameObject, cell.transform, new Vector2(0.5f, 0.5f), new Vector2(84f, 84f));
                frame.transform.SetSiblingIndex(0);
                var icon = Graphic(cell.transform, "Icon", icons[0] ?? whiteSprite, Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.gameObject, cell.transform, new Vector2(0.5f, 0.5f), new Vector2(82f, 82f));
                var mark = cell.GetComponentInChildren<Text>();
                mark.fontSize = 20;
                mark.alignment = TextAnchor.UpperRight;
                var markRect = mark.rectTransform;
                markRect.offsetMin = new Vector2(4f, 4f);
                markRect.offsetMax = new Vector2(-8f, -4f);
                mark.transform.SetAsLastSibling();
                inv.cellButtons[i] = cell;
                inv.cellFrames[i] = frame;
                inv.cellIcons[i] = icon;
                inv.cellMarks[i] = mark;
            }
            var capacity = Text(panel.transform, "Capacity", "0 / 40", 26, TextAnchor.MiddleRight, font);
            capacity.fontStyle = FontStyle.Bold;
            Place(capacity.gameObject, panel.transform, new Vector2(0.84f, 0.658f), new Vector2(200f, 40f));
            inv.capacityText = capacity;
            var best = Button(panel.transform, "Best", "Pakai terbaik", font, Color.white, greenSprite);
            Place(best.gameObject, panel.transform, new Vector2(0.52f, 0.658f), new Vector2(330f, 78f));
            best.GetComponentInChildren<Text>().fontSize = 27;
            inv.bestButton = best;

            // Detail strip under the grid.
            var strip = Graphic(panel.transform, "Detail", cardSprite, Color.white);
            Place(strip.gameObject, panel.transform, new Vector2(0.5f, 0.21f), new Vector2(970f, 160f));

            // Sell row above the detail strip: mode toggle, rarity / level filter, auto select, sell.
            float left = 52f;
            float[] widths = { 180f, 190f, 180f, 180f, 206f };
            var sellButtons = new Button[5];
            string[] sellNames = { "SellMode", "Rarity", "Level", "Auto", "Sell" };
            string[] sellTexts = { "Mode jual", "Normal (1)", "Level: Semua", "Auto pilih", "Jual" };
            Sprite[] sellSprites = { ghostSprite, ghostSprite, ghostSprite, buttonSprite, goldSprite };
            float cursor = left;
            for (int i = 0; i < 5; i++)
            {
                sellButtons[i] = Button(panel.transform, sellNames[i], sellTexts[i], font, Color.white, sellSprites[i]);
                Place(sellButtons[i].gameObject, panel.transform, new Vector2((cursor + widths[i] * 0.5f) / 1080f, 0.292f), new Vector2(widths[i], 84f));
                sellButtons[i].GetComponentInChildren<Text>().fontSize = 25;
                cursor += widths[i] + 10f;
            }
            inv.sellModeButton = sellButtons[0];
            inv.sellModeLabel = sellButtons[0].GetComponentInChildren<Text>();
            inv.rarityButton = sellButtons[1];
            inv.rarityLabel = sellButtons[1].GetComponentInChildren<Text>();
            var chip = Graphic(sellButtons[1].transform, "Chip", pillSprite, Color.white);
            chip.raycastTarget = false;
            Place(chip.gameObject, sellButtons[1].transform, new Vector2(0.5f, 0.24f), new Vector2(100f, 6f));
            inv.rarityChip = chip;
            inv.levelButton = sellButtons[2];
            inv.levelLabel = sellButtons[2].GetComponentInChildren<Text>();
            inv.autoButton = sellButtons[3];
            inv.sellButton = sellButtons[4];
            inv.sellLabel = sellButtons[4].GetComponentInChildren<Text>();
            IconAt(panel.transform, "GoldIcon", Icon("ICON_Coin"), new Vector2(0.09f, 0.658f), 50f);
            var gold = Text(panel.transform, "Gold", "0", 28, TextAnchor.MiddleLeft, font);
            gold.fontStyle = FontStyle.Bold;
            gold.color = Gold;
            Place(gold.gameObject, panel.transform, new Vector2(0.24f, 0.658f), new Vector2(240f, 40f));
            inv.goldText = gold;
            var detailTitle = Text(strip.transform, "Title", "Pilih item", 28, TextAnchor.UpperLeft, font);
            detailTitle.fontStyle = FontStyle.Bold;
            Place(detailTitle.gameObject, strip.transform, new Vector2(0.32f, 0.74f), new Vector2(560f, 44f));
            var detailBody = Text(strip.transform, "Body", "", 24, TextAnchor.UpperLeft, font);
            Place(detailBody.gameObject, strip.transform, new Vector2(0.32f, 0.34f), new Vector2(560f, 84f));
            var equip = Button(strip.transform, "Equip", "Pakai", font, Color.white, greenSprite);
            Place(equip.gameObject, strip.transform, new Vector2(0.71f, 0.5f), new Vector2(180f, 100f));
            var discard = Button(strip.transform, "Discard", "Buang", font, Color.white, dangerSprite);
            Place(discard.gameObject, strip.transform, new Vector2(0.895f, 0.5f), new Vector2(160f, 100f));
            foreach (var button in new[] { equip, discard })
                button.GetComponentInChildren<Text>().fontSize = 26;
            inv.detailTitle = detailTitle;
            inv.detailBody = detailBody;
            inv.equipButton = equip;
            inv.equipLabel = equip.GetComponentInChildren<Text>();
            inv.discardButton = discard;
            panel.SetActive(false);
            return inv;
        }

        static SettingsPanel BuildSettingsOverlay(RectTransform safe, Font font)
        {
            var host = new GameObject("SettingsHost", typeof(RectTransform));
            host.transform.SetParent(safe, false);
            var panel = host.AddComponent<SettingsPanel>();
            var dim = Panel(safe, "Settings", font, "Pengaturan", 0.04f, 0.2f, 0.96f, 0.8f, 600f);
            Caption(dim.transform, "GraphicsLabel", "GRAFIS", font, new Vector2(0.5f, 0.708f), new Vector2(900f, 34f));
            var graphicsState = Caption(dim.transform, "GraphicsState", "Grafis: High", font, new Vector2(0.5f, 0.708f), new Vector2(900f, 34f), TextAnchor.MiddleRight);
            var low = Button(dim.transform, "Low", "Low", font, Color.white, ghostSprite);
            Place(low.gameObject, dim.transform, new Vector2(0.205f, 0.652f), new Vector2(300f, 96f));
            var medium = Button(dim.transform, "Medium", "Medium", font, Color.white, ghostSprite);
            Place(medium.gameObject, dim.transform, new Vector2(0.5f, 0.652f), new Vector2(300f, 96f));
            var high = Button(dim.transform, "High", "High", font, Color.white, ghostSprite);
            Place(high.gameObject, dim.transform, new Vector2(0.795f, 0.652f), new Vector2(300f, 96f));
            Caption(dim.transform, "ControlLabel", "KONTROL & FPS", font, new Vector2(0.5f, 0.59f), new Vector2(900f, 34f));
            var viewToggle = Button(dim.transform, "ViewMode", "Kamera: 3D", font, Color.white, ghostSprite);
            Place(viewToggle.gameObject, dim.transform, new Vector2(0.205f, 0.534f), new Vector2(300f, 96f));
            var cameraToggle = Button(dim.transform, "CameraMode", "Putar: Normal", font, Color.white, ghostSprite);
            Place(cameraToggle.gameObject, dim.transform, new Vector2(0.5f, 0.534f), new Vector2(300f, 96f));
            var fpsToggle = Button(dim.transform, "FpsMode", "FPS: 30", font, Color.white, ghostSprite);
            Place(fpsToggle.gameObject, dim.transform, new Vector2(0.795f, 0.534f), new Vector2(300f, 96f));
            foreach (var toggle in new[] { low, medium, high, viewToggle, cameraToggle, fpsToggle })
                toggle.GetComponentInChildren<Text>().fontSize = 28;
            // Sound: BGM and game-sound volume sliders.
            Caption(dim.transform, "SoundLabel", "SUARA", font, new Vector2(0.5f, 0.47f), new Vector2(900f, 34f));
            var musicSlider = VolumeSlider(dim.transform, "Musik", "Musik (BGM)", font, 0.417f, out var musicValue, Icon("ICON_Music"));
            var sfxSlider = VolumeSlider(dim.transform, "SuaraGame", "Suara game", font, 0.357f, out var sfxValue, Icon("ICON_Sound"));
            var close = CloseButton(dim.transform, font, new Vector2(0.915f, 0.795f));
            var done = Button(dim.transform, "Done", "OK", font, Color.white, greenSprite);
            Place(done.gameObject, dim.transform, new Vector2(0.5f, 0.268f), new Vector2(360f, 110f));
            UnityEventTools.AddPersistentListener(done.onClick, panel.Hide);
            var title = graphicsState;
            panel.selectedSprite = buttonSprite;
            panel.normalSprite = ghostSprite;
            panel.panel = dim;
            panel.lowButton = low;
            panel.mediumButton = medium;
            panel.highButton = high;
            panel.closeButton = close;
            panel.viewButton = viewToggle;
            panel.viewLabel = viewToggle.GetComponentInChildren<Text>();
            panel.cameraButton = cameraToggle;
            panel.cameraLabel = cameraToggle.GetComponentInChildren<Text>();
            panel.fpsButton = fpsToggle;
            panel.fpsLabel = fpsToggle.GetComponentInChildren<Text>();
            panel.title = title;
            panel.musicSlider = musicSlider;
            panel.sfxSlider = sfxSlider;
            panel.musicValue = musicValue;
            panel.sfxValue = sfxValue;
            dim.SetActive(false);
            return panel;
        }

        static AudioService.Entry Sfx(string id, string file, float volume, float minInterval, float jitter = 0.06f, float crowdFalloff = 0f)
        {
            // SFX_Name_2.ogg, SFX_Name_3.ogg, ... are extra takes of SFX_Name.ogg.
            var takes = new List<AudioClip>();
            for (int i = 2; File.Exists("Assets/Audio/SFX/" + file + "_" + i + ".ogg"); i++)
                takes.Add(Clip("Assets/Audio/SFX/" + file + "_" + i + ".ogg"));
            return new AudioService.Entry
            {
                id = id,
                variations = takes.ToArray(),
                clip = Clip("Assets/Audio/SFX/" + file + ".ogg"),
                volume = volume,
                minInterval = minInterval,
                pitchJitter = jitter,
                crowdFalloff = crowdFalloff
            };
        }

        /// <summary>Round map in the top-left corner; see <see cref="Minimap"/>.</summary>
        static void BuildMinimap(RectTransform safe, DashController dash)
        {
            var frame = Graphic(safe, "Minimap", circleSprite, new Color(0.13f, 0.07f, 0.25f, 0.95f));
            AnchorBox(frame.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(268f, 268f));
            var rim = Graphic(frame.transform, "Rim", ringSprite, Gold);
            Stretch(rim.rectTransform);
            var ground = Graphic(frame.transform, "Ground", circleSprite, Color.white);
            Place(ground.gameObject, frame.transform, new Vector2(0.5f, 0.5f), new Vector2(236f, 236f));
            ground.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var terrain = new GameObject("Terrain", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Place(terrain.gameObject, ground.transform, new Vector2(0.5f, 0.5f), new Vector2(236f, 236f));
            terrain.raycastTarget = false;
            // The rim covers the hard edge of the mask.
            rim.transform.SetAsLastSibling();
            var field = new GameObject("Field", typeof(RectTransform));
            Place(field, frame.transform, new Vector2(0.5f, 0.5f), new Vector2(214f, 214f));
            var map = frame.gameObject.AddComponent<Minimap>();
            map.field = (RectTransform)field.transform;
            map.cameraRig = dash.GetComponent<PlayerController>().followCamera;
            Image Mark(string name, Sprite sprite, float size, Color color)
            {
                var mark = Graphic(field.transform, name, sprite, color);
                mark.preserveAspect = true;
                Place(mark.gameObject, field.transform, new Vector2(0.5f, 0.5f), new Vector2(size, size));
                return mark;
            }
            map.pingTemplate = Mark("Ping", ringSprite, 58f, Color.white);
            map.terrain = terrain;
            map.dotTemplate = Mark("Dot", circleSprite, 22f, Color.white);
            // A dark edge, readable on snow as well as on grass.
            var edge = map.dotTemplate.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.08f, 0.04f, 0.16f, 0.9f);
            edge.effectDistance = new Vector2(3f, 3f);
            map.bossMark = Mark("Boss", Icon("ICON_Skull"), 46f, Color.white);
            map.lootTemplate = Mark("Loot", burstSprite, 108f, Color.white);
            var disc = Graphic(map.lootTemplate.transform, "Disc", circleSprite, Color.white);
            Place(disc.gameObject, map.lootTemplate.transform, new Vector2(0.5f, 0.5f), new Vector2(50f, 50f));
            var lootEdge = disc.gameObject.AddComponent<Outline>();
            lootEdge.effectColor = edge.effectColor;
            lootEdge.effectDistance = edge.effectDistance;
            var lootIcon = Graphic(disc.transform, "Icon", null, Color.white);
            lootIcon.preserveAspect = true;
            Place(lootIcon.gameObject, disc.transform, new Vector2(0.5f, 0.5f), new Vector2(42f, 42f));
            map.breakerIcon = Icon("ICON_Skill_Breaker");
            map.door = Mark("Door", Icon("ICON_Door"), 42f, Color.white);
            map.hero = Mark("Hero", pointerSprite, 42f, Color.white).rectTransform;
            foreach (var graphic in frame.GetComponentsInChildren<Image>(true))
                graphic.raycastTarget = false;
        }

        static UIController BuildHud(DashController dash, GameFlowController flow)
        {
            var canvas = Canvas(out var safe);
            var font = Font();
            var uiObject = new GameObject("UI");
            var ui = uiObject.AddComponent<UIController>();
            ui.popupFont = displayFont;
            ui.hud = safe.gameObject.AddComponent<CanvasGroup>();

            // Top-left: minimap. Right of it the hero badge with the level tag, HP and EXP bars and the lives.
            BuildMinimap(safe, dash);
            var hp = GlassBar(safe, "HP", new Color(1f, 0.27f, 0.36f));
            AnchorBox((RectTransform)hp.transform, new Vector2(0f, 1f), new Vector2(424f, -24f), new Vector2(400f, 50f));
            var hpText = Text(hp.transform, "Value", "100 / 100", 26, TextAnchor.MiddleCenter, font);
            hpText.fontStyle = FontStyle.Bold;
            hpText.raycastTarget = false;
            Stretch(hpText.rectTransform);
            var xp = GlassBar(safe, "EXP", new Color(0.3f, 0.78f, 1f), 5f);
            AnchorBox((RectTransform)xp.transform, new Vector2(0f, 1f), new Vector2(424f, -80f), new Vector2(270f, 30f));
            var xpTag = Text(xp.transform, "Tag", "EXP", 17, TextAnchor.MiddleCenter, font);
            xpTag.fontStyle = FontStyle.Bold;
            xpTag.raycastTarget = false;
            Stretch(xpTag.rectTransform);
            var avatar = Graphic(safe, "Avatar", avatarSprite != null ? avatarSprite : circleGlassSprite, Color.white);
            AnchorBox(avatar.rectTransform, new Vector2(0f, 1f), new Vector2(300f, -8f), new Vector2(136f, 136f));
            var heroLevelPill = Tag(safe, "LevelPill", "", AccentViolet, font, 22);
            AnchorBox(heroLevelPill.rectTransform, new Vector2(0f, 1f), new Vector2(316f, -120f), new Vector2(104f, 42f));
            var level = heroLevelPill.GetComponentInChildren<Text>();
            level.text = "Lv 1";
            var damage = Text(safe, "Damage", "ATK 12", 22, TextAnchor.MiddleLeft, font);
            damage.fontStyle = FontStyle.Bold;
            damage.gameObject.SetActive(false);
            // Lives: one heart per life next to the EXP bar; spent lives turn grey.
            var lives = new GameObject("Lives", typeof(RectTransform));
            lives.transform.SetParent(safe, false);
            AnchorBox((RectTransform)lives.transform, new Vector2(0f, 1f), new Vector2(702f, -74f), new Vector2(126f, 42f));
            var lifeIcons = new Image[RunRules.HeroLives];
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                lifeIcons[i] = Graphic(lives.transform, "Life" + i, heartSprite, Color.white);
                lifeIcons[i].preserveAspect = true;
                Place(lifeIcons[i].gameObject, lives.transform, new Vector2((i + 0.5f) / lifeIcons.Length, 0.5f), new Vector2(42f, 42f));
            }
            // Status card (shown on the pause screen): header, 2×5 grid of label/value cells.
            var statusPanel = new GameObject("Status", typeof(RectTransform), typeof(Image));
            ApplyImage(statusPanel.GetComponent<Image>(), cardSprite, Image.Type.Sliced, Color.white);
            statusPanel.GetComponent<Image>().raycastTarget = false;
            var statusAccent = Graphic(statusPanel.transform, "Accent", pillSprite, Gold);
            AnchorBox(statusAccent.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(6f, 20f));
            var statusHeader = Text(statusPanel.transform, "Header", "STATUS", 17, TextAnchor.MiddleLeft, font);
            statusHeader.fontStyle = FontStyle.Bold;
            statusHeader.color = Cream;
            statusHeader.raycastTarget = false;
            AnchorBox(statusHeader.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -15f), new Vector2(200f, 22f));
            var statusValues = new Text[UIController.StatKeys.Length];
            for (int i = 0; i < UIController.StatKeys.Length; i++)
            {
                int column = i % 2;
                int row = i / 2;
                var cell = Graphic(statusPanel.transform, "Stat_" + UIController.StatKeys[i].Replace(' ', '_'), pillSprite, new Color(1f, 1f, 1f, 0.08f));
                AnchorBox(cell.rectTransform, new Vector2(0f, 1f), new Vector2(16f + column * 222f, -46f - row * 30f), new Vector2(216f, 26f));
                var label = Text(cell.transform, "Label", UIController.StatKeys[i], 15, TextAnchor.MiddleLeft, font);
                label.color = TextDim;
                label.raycastTarget = false;
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(12f, 0f);
                var value = Text(cell.transform, "Value", "0", 18, TextAnchor.MiddleRight, font);
                value.fontStyle = FontStyle.Bold;
                value.raycastTarget = false;
                Stretch(value.rectTransform);
                value.rectTransform.offsetMax = new Vector2(-12f, 0f);
                statusValues[i] = value;
            }
            // Under the bars: floor ribbon, then the kill-quota bar between a skull and the exit door.
            var floorRibbon = Graphic(safe, "FloorRibbon", ribbonVioletSprite, Color.white);
            Place(floorRibbon.gameObject, safe, new Vector2(0.5f, 1f), new Vector2(420f, 84f)).anchoredPosition = new Vector2(112f, -176f);
            var floorTag = Text(floorRibbon.transform, "FloorTag", "LANTAI", 24, TextAnchor.MiddleRight, font);
            floorTag.fontStyle = FontStyle.Bold;
            floorTag.color = Cream;
            floorTag.raycastTarget = false;
            Place(floorTag.gameObject, floorRibbon.transform, new Vector2(0.3f, 0.62f), new Vector2(130f, 40f));
            var floor = Text(floorRibbon.transform, "Floor", "1 / 100", 34, TextAnchor.MiddleLeft, font);
            floor.fontStyle = FontStyle.Bold;
            floor.raycastTarget = false;
            Place(floor.gameObject, floorRibbon.transform, new Vector2(0.7f, 0.62f), new Vector2(190f, 44f));
            var floorBar = GlassBar(safe, "FloorProgress", new Color(0.5f, 0.92f, 0.4f), 5f);
            Place(floorBar.gameObject, safe, new Vector2(0.5f, 1f), new Vector2(400f, 36f)).anchoredPosition = new Vector2(112f, -238f);
            var floorProgressLabel = Text(floorBar.transform, "Value", "0 / 10", 20, TextAnchor.MiddleCenter, font);
            floorProgressLabel.fontStyle = FontStyle.Bold;
            floorProgressLabel.raycastTarget = false;
            Stretch(floorProgressLabel.rectTransform);
            IconAt(floorBar.transform, "Skull", Icon("ICON_Skull"), new Vector2(0f, 0.5f), 52f).rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            IconAt(floorBar.transform, "Door", Icon("ICON_Door"), new Vector2(1f, 0.5f), 52f).rectTransform.anchoredPosition = new Vector2(8f, 0f);
            var timerBack = Graphic(safe, "TimerBack", cardSprite, Color.white);
            Place(timerBack.gameObject, safe, new Vector2(0.5f, 1f), new Vector2(176f, 60f)).anchoredPosition = new Vector2(434f, -156f);
            IconAt(timerBack.transform, "Icon", Icon("ICON_Clock"), new Vector2(0.06f, 0.5f), 66f);
            var timer = Text(safe, "Timer", "00:00", 32, TextAnchor.MiddleCenter, font);
            timer.fontStyle = FontStyle.Bold;
            timer.raycastTarget = false;
            Place(timer.gameObject, safe, new Vector2(0.5f, 1f), new Vector2(130f, 48f)).anchoredPosition = new Vector2(452f, -156f);
            var pause = Button(safe, "Pause", "", font, Color.white, circleGlassSprite);
            AnchorBox((RectTransform)pause.transform, new Vector2(1f, 1f), new Vector2(-108f, -16f), new Vector2(92f, 92f));
            var pauseIcon = Graphic(pause.transform, "Icon", pauseIconSprite, Color.white);
            Place(pauseIcon.gameObject, pause.transform, new Vector2(0.5f, 0.54f), new Vector2(54f, 54f));

            // Down the right edge: owned skills.
            var slots = new GameObject[4];
            var slotIcons = new Image[4];
            var slotLevels = new Text[4];
            var slotFrames = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = new GameObject("Skill" + i, typeof(RectTransform), typeof(Image));
                ApplyImage(slot.GetComponent<Image>(), skillSlotSprite, Image.Type.Sliced, Color.white);
                slot.transform.SetParent(safe, false);
                AnchorBox((RectTransform)slot.transform, new Vector2(1f, 1f), new Vector2(-122f, -300f - i * 112f), new Vector2(104f, 104f));
                var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                Place(iconObject, slot.transform, new Vector2(0.5f, 0.56f), new Vector2(68f, 68f));
                ApplyImage(iconObject.GetComponent<Image>(), whiteSprite, Image.Type.Simple, Color.white);
                iconObject.GetComponent<Image>().preserveAspect = true;
                iconObject.GetComponent<Image>().raycastTarget = false;
                var levelText = Text(slot.transform, "Level", "Lv 1", 19, TextAnchor.MiddleCenter, font);
                levelText.fontStyle = FontStyle.Bold;
                levelText.raycastTarget = false;
                Place(levelText.gameObject, slot.transform, new Vector2(0.5f, 0.1f), new Vector2(96f, 24f));
                var hold = slot.AddComponent<SkillSlotHold>();
                hold.ui = ui;
                hold.index = i;
                slots[i] = slot;
                slotIcons[i] = iconObject.GetComponent<Image>();
                slotLevels[i] = levelText;
                slotFrames[i] = slot.GetComponent<Image>();
                slot.SetActive(false);
            }

            // Long-press description card under the skill slots: card, colour accent, icon,
            // title + level pill, description, stat chips, MAX bonus and boss status.
            var info = new GameObject("SkillInfo", typeof(RectTransform), typeof(Image));
            ApplyImage(info.GetComponent<Image>(), cardSprite, Image.Type.Sliced, Color.white);
            info.GetComponent<Image>().raycastTarget = false;
            Place(info, safe, new Vector2(0.5f, 0.62f), new Vector2(740f, 268f)).localScale = Vector3.one * 1.3f;
            var infoAccent = Graphic(info.transform, "Accent", pillSprite, Color.white);
            AnchorBox(infoAccent.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -24f), new Vector2(6f, 220f));
            var infoIconBack = Graphic(info.transform, "IconBack", slotSprite, Color.white);
            AnchorBox(infoIconBack.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -22f), new Vector2(88f, 88f));
            var infoIcon = Graphic(infoIconBack.transform, "Icon", whiteSprite, Color.white);
            infoIcon.preserveAspect = true;
            Stretch(infoIcon.rectTransform);
            infoIcon.rectTransform.offsetMin = new Vector2(10f, 10f);
            infoIcon.rectTransform.offsetMax = new Vector2(-10f, -10f);
            var infoTitle = Text(info.transform, "Title", "", 32, TextAnchor.MiddleLeft, font);
            infoTitle.fontStyle = FontStyle.Bold;
            infoTitle.raycastTarget = false;
            AnchorBox(infoTitle.rectTransform, new Vector2(0f, 1f), new Vector2(138f, -20f), new Vector2(430f, 40f));
            var levelPill = Graphic(info.transform, "LevelPill", tagSprite, Color.white);
            AnchorBox(levelPill.rectTransform, new Vector2(1f, 1f), new Vector2(-26f - 126f, -22f), new Vector2(126f, 42f));
            var infoLevel = Text(levelPill.transform, "Level", "Lv 1/10", 20, TextAnchor.MiddleCenter, font);
            infoLevel.fontStyle = FontStyle.Bold;
            infoLevel.raycastTarget = false;
            Stretch(infoLevel.rectTransform);
            infoLevel.rectTransform.offsetMin = new Vector2(0f, 4f);
            var infoDescription = Text(info.transform, "Description", "", 20, TextAnchor.UpperLeft, font);
            infoDescription.color = new Color(0.9f, 0.88f, 0.98f);
            infoDescription.raycastTarget = false;
            AnchorBox(infoDescription.rectTransform, new Vector2(0f, 1f), new Vector2(138f, -64f), new Vector2(580f, 52f));
            var divider = Graphic(info.transform, "Divider", whiteSprite, new Color(1f, 1f, 1f, 0.12f));
            AnchorBox(divider.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -122f), new Vector2(680f, 2f));
            var chips = new Text[3];
            for (int i = 0; i < chips.Length; i++)
            {
                var chip = Graphic(info.transform, "Chip" + i, pillSprite, new Color(1f, 1f, 1f, 0.1f));
                AnchorBox(chip.rectTransform, new Vector2(0f, 1f), new Vector2(34f + i * 228f, -134f), new Vector2(216f, 40f));
                chips[i] = Text(chip.transform, "Text", "", 19, TextAnchor.MiddleCenter, font);
                chips[i].fontStyle = FontStyle.Bold;
                chips[i].raycastTarget = false;
                Stretch(chips[i].rectTransform);
            }
            var infoBonus = Text(info.transform, "Bonus", "", 19, TextAnchor.MiddleLeft, font);
            infoBonus.raycastTarget = false;
            AnchorBox(infoBonus.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -186f), new Vector2(680f, 28f));
            var bossDot = Graphic(info.transform, "BossDot", circleSprite, Color.white);
            AnchorBox(bossDot.rectTransform, new Vector2(0f, 1f), new Vector2(38f, -226f), new Vector2(14f, 14f));
            var infoBoss = Text(info.transform, "Boss", "", 19, TextAnchor.MiddleLeft, font);
            infoBoss.raycastTarget = false;
            AnchorBox(infoBoss.rectTransform, new Vector2(0f, 1f), new Vector2(62f, -219f), new Vector2(650f, 28f));
            info.SetActive(false);

            // Boss HP: under the floor bar, shown only while a boss is alive.
            var bossBar = new GameObject("BossBar", typeof(RectTransform));
            Place(bossBar, safe, new Vector2(0.5f, 1f), new Vector2(780f, 96f)).anchoredPosition = new Vector2(-50f, -340f);
            var bossTag = Graphic(bossBar.transform, "Tag", tagSprite, new Color(0.9f, 0.2f, 0.26f));
            AnchorBox(bossTag.rectTransform, new Vector2(0f, 1f), new Vector2(40f, 4f), new Vector2(124f, 42f));
            var bossTagText = Text(bossTag.transform, "Text", "BOSS", 21, TextAnchor.MiddleCenter, font);
            bossTagText.fontStyle = FontStyle.Bold;
            bossTagText.raycastTarget = false;
            Stretch(bossTagText.rectTransform);
            bossTagText.rectTransform.offsetMin = new Vector2(0f, 4f);
            var bossName = Text(bossBar.transform, "Name", "ROCK SLIME", 30, TextAnchor.MiddleLeft, font);
            bossName.fontStyle = FontStyle.Bold;
            bossName.raycastTarget = false;
            AnchorBox(bossName.rectTransform, new Vector2(0f, 1f), new Vector2(178f, 4f), new Vector2(520f, 40f));
            var bossTrack = Graphic(bossBar.transform, "Track", trackSprite, Color.white);
            AnchorBox(bossTrack.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -44f), new Vector2(780f, 48f));
            var bossTrail = Graphic(bossTrack.transform, "Trail", fillSprite, new Color(1f, 0.86f, 0.6f, 0.6f));
            bossTrail.type = Image.Type.Filled;
            bossTrail.fillMethod = Image.FillMethod.Horizontal;
            bossTrail.fillOrigin = (int)Image.OriginHorizontal.Left;
            Stretch(bossTrail.rectTransform);
            bossTrail.rectTransform.offsetMin = new Vector2(6f, 6f);
            bossTrail.rectTransform.offsetMax = new Vector2(-6f, -6f);
            var bossFill = Graphic(bossTrack.transform, "Fill", fillSprite, new Color(0.9f, 0.2f, 0.26f));
            bossFill.type = Image.Type.Filled;
            bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            Stretch(bossFill.rectTransform);
            bossFill.rectTransform.offsetMin = new Vector2(6f, 6f);
            bossFill.rectTransform.offsetMax = new Vector2(-6f, -6f);
            var bossValue = Text(bossTrack.transform, "Value", "10.000 / 10.000", 24, TextAnchor.MiddleCenter, font);
            bossValue.fontStyle = FontStyle.Bold;
            bossValue.raycastTarget = false;
            Stretch(bossValue.rectTransform);
            IconAt(bossTrack.transform, "Skull", Icon("ICON_Skull"), new Vector2(0f, 0.5f), 78f).rectTransform.anchoredPosition = new Vector2(-6f, 4f);
            bossBar.SetActive(false);

            // Boss Breaker countdown under the boss bar.
            var breaker = Text(safe, "BossBreaker", "BOSS BREAKER 60s", 30, TextAnchor.MiddleCenter, font);
            breaker.fontStyle = FontStyle.Bold;
            breaker.raycastTarget = false;
            breaker.color = SkillController.BreakerColor;
            Place(breaker.gameObject, safe, new Vector2(0.5f, 1f), new Vector2(520f, 40f)).anchoredPosition = new Vector2(-50f, -424f);
            breaker.gameObject.SetActive(false);

            // The whole screen: drag to orbit the camera. Bottom sibling so every HUD button stays on top.
            var dragZone = new GameObject("CameraDragZone", typeof(RectTransform), typeof(Image), typeof(CameraDragZone));
            dragZone.transform.SetParent(safe, false);
            dragZone.transform.SetAsFirstSibling();
            var dragRect = dragZone.GetComponent<RectTransform>();
            dragRect.anchorMin = Vector2.zero;
            dragRect.anchorMax = Vector2.one;
            dragRect.offsetMin = Vector2.zero;
            dragRect.offsetMax = Vector2.zero;
            dragRect.localScale = Vector3.one;
            ApplyImage(dragZone.GetComponent<Image>(), whiteSprite, Image.Type.Simple, new Color(1f, 1f, 1f, 0f));
            dragZone.GetComponent<Image>().raycastTarget = true;

            // The direction pad: drag to walk, swipe to dash. Its rect is the grab area, a little wider than the drawn base.
            var stick = new GameObject("Joystick", typeof(RectTransform), typeof(Image), typeof(VirtualJoystick));
            stick.transform.SetParent(safe, false);
            Place(stick, safe, new Vector2(0.5f, 0.16f), new Vector2(420f, 420f));
            ApplyImage(stick.GetComponent<Image>(), whiteSprite, Image.Type.Simple, new Color(1f, 1f, 1f, 0f));
            stick.GetComponent<Image>().raycastTarget = true;
            var stickBase = new GameObject("Base", typeof(RectTransform), typeof(Image));
            ApplyImage(stickBase.GetComponent<Image>(), joystickBaseSprite, Image.Type.Simple, new Color(1f, 1f, 1f, 0.92f));
            stickBase.GetComponent<Image>().raycastTarget = false;
            var baseRect = Place(stickBase, stick.transform, new Vector2(0.5f, 0.5f), new Vector2(300f, 300f));
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(stickBase.transform, false);
            ApplyImage(handle.GetComponent<Image>(), joystickKnobSprite, Image.Type.Simple, Color.white);
            handle.GetComponent<Image>().raycastTarget = false;
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(112f, 112f);
            handleRect.anchoredPosition = Vector2.zero;
            var joystick = stick.GetComponent<VirtualJoystick>();
            joystick.background = baseRect;
            joystick.handle = handleRect;
            joystick.radius = 88f;

            // Dash cooldown: a ring hugging the joystick base, so the eye finds it where the thumb already is.
            var dashTrack = Graphic(stickBase.transform, "DashTrack", ringSprite, new Color(0.08f, 0.1f, 0.35f, 0.45f));
            Place(dashTrack.gameObject, stickBase.transform, new Vector2(0.5f, 0.5f), new Vector2(352f, 352f));
            var dashFill = Graphic(stickBase.transform, "DashFill", ringSprite, Color.white);
            ApplyImage(dashFill, ringSprite, Image.Type.Filled, Color.white);
            dashFill.fillMethod = Image.FillMethod.Radial360;
            dashFill.fillOrigin = (int)Image.Origin360.Top;
            dashFill.fillClockwise = true;
            Place(dashFill.gameObject, stickBase.transform, new Vector2(0.5f, 0.5f), new Vector2(352f, 352f));
            dashTrack.raycastTarget = dashFill.raycastTarget = false;
            dashTrack.transform.SetAsFirstSibling();
            var dashHint = Graphic(safe, "DashHint", cardSprite, Color.white);
            dashHint.raycastTarget = false;
            Place(dashHint.gameObject, safe, new Vector2(0.5f, 0.045f), new Vector2(620f, 66f));
            var dashHintText = Text(dashHint.transform, "Text", "Tahan & geser = jalan   ·   Usap cepat = DASH", 28, TextAnchor.MiddleCenter, font);
            dashHintText.fontStyle = FontStyle.Bold;
            dashHintText.raycastTarget = false;
            Stretch(dashHintText.rectTransform);

            // Toast for power-ups and skill grants.
            var toast = new GameObject("Toast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var toastImage = toast.GetComponent<Image>();
            ApplyImage(toastImage, cardSprite, Image.Type.Sliced, Color.white);
            toastImage.raycastTarget = false;
            Place(toast, safe, new Vector2(0.5f, 0.645f), new Vector2(860f, 84f));
            var toastText = Text(toast.transform, "Text", "", 34, TextAnchor.MiddleCenter, font);
            toastText.fontStyle = FontStyle.Bold;
            toastText.raycastTarget = false;
            Stretch(toastText.rectTransform);
            var toastGroup = toast.GetComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;

            var warning = new GameObject("BossWarning", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var warningImage = warning.GetComponent<Image>();
            ApplyImage(warningImage, cardSprite, Image.Type.Sliced, new Color(1f, 0.62f, 0.66f, 1f));
            warningImage.raycastTarget = false;
            Place(warning, safe, new Vector2(0.5f, 0.55f), new Vector2(860f, 210f));
            IconAt(warning.transform, "SkullL", Icon("ICON_Skull"), new Vector2(0f, 0.5f), 130f);
            IconAt(warning.transform, "SkullR", Icon("ICON_Skull"), new Vector2(1f, 0.5f), 130f);
            var warningTitle = Text(warning.transform, "Title", "STAGE BOSS", 52, TextAnchor.MiddleCenter, font);
            warningTitle.fontStyle = FontStyle.Bold;
            warningTitle.color = Gold;
            warningTitle.raycastTarget = false;
            Place(warningTitle.gameObject, warning.transform, new Vector2(0.5f, 0.7f), new Vector2(760f, 66f));
            var warningName = Text(warning.transform, "Name", "", 40, TextAnchor.MiddleCenter, font);
            warningName.fontStyle = FontStyle.Bold;
            warningName.raycastTarget = false;
            Place(warningName.gameObject, warning.transform, new Vector2(0.5f, 0.27f), new Vector2(760f, 56f));
            var warningGroup = warning.GetComponent<CanvasGroup>();
            warningGroup.alpha = 0f;
            warningGroup.blocksRaycasts = false;
            warningGroup.interactable = false;

            // Level-up: no window, just the shade, a sunburst title and three rarity-coloured cards.
            var levelPanel = Panel(safe, "LevelUp", font, "LEVEL UP!", 0.02f, 0.25f, 0.98f, 0.76f, 0f, false);
            var levelHint = Text(levelPanel.transform, "Hint", "Pilih satu peningkatan", 32, TextAnchor.MiddleCenter, font);
            levelHint.fontStyle = FontStyle.Bold;
            levelHint.color = Cream;
            levelHint.raycastTarget = false;
            Place(levelHint.gameObject, levelPanel.transform, new Vector2(0.5f, 0.69f), new Vector2(900f, 44f));
            var choices = new Button[3];
            var labels = new Text[3];
            var icons = new Image[3];
            var rarityTags = new Text[3];
            var bands = new Image[3];
            var fills = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                choices[i] = Button(levelPanel.transform, "Choice" + i, "Upgrade", font, Color.white, cardTintSprite);
                Place(choices[i].gameObject, levelPanel.transform, new Vector2(0.18f + i * 0.32f, 0.5f), new Vector2(330f, 480f));
                labels[i] = choices[i].GetComponentInChildren<Text>();
                labels[i].alignment = TextAnchor.UpperCenter;
                labels[i].fontSize = 36;
                var labelRect = labels[i].rectTransform;
                labelRect.anchorMin = new Vector2(0.06f, 0.08f);
                labelRect.anchorMax = new Vector2(0.94f, 0.44f);
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                // The whole card takes the rarity colour (green / blue / purple / orange).
                var fill = Graphic(choices[i].transform, "RarityFill", cardTintSprite, Color.white);
                fill.raycastTarget = false;
                Stretch(fill.rectTransform);
                fill.rectTransform.SetSiblingIndex(0);
                fills[i] = fill;
                var well = Graphic(choices[i].transform, "IconWell", circleSprite, new Color(0.1f, 0.05f, 0.22f, 0.38f));
                Place(well.gameObject, choices[i].transform, new Vector2(0.5f, 0.68f), new Vector2(210f, 210f));
                well.rectTransform.SetSiblingIndex(1);
                var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                Place(iconObject, choices[i].transform, new Vector2(0.5f, 0.68f), new Vector2(176f, 176f));
                icons[i] = iconObject.GetComponent<Image>();
                ApplyImage(icons[i], whiteSprite, Image.Type.Simple, Color.white);
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;
                // Rarity tag riding the top edge of the card.
                var band = Graphic(choices[i].transform, "RarityBand", tagSprite, Color.white);
                band.raycastTarget = false;
                Place(band.gameObject, choices[i].transform, new Vector2(0.5f, 1.0f), new Vector2(230f, 56f));
                rarityTags[i] = Text(band.transform, "Rarity", "NORMAL", 26, TextAnchor.MiddleCenter, font);
                rarityTags[i].fontStyle = FontStyle.Bold;
                rarityTags[i].raycastTarget = false;
                Stretch(rarityTags[i].rectTransform);
                rarityTags[i].rectTransform.offsetMin = new Vector2(0f, 5f);
                bands[i] = band;
            }
            levelPanel.SetActive(false);

            var pausePanel = Panel(safe, "Pause", font, "Jeda", 0.12f, 0.23f, 0.88f, 0.77f, 460f);
            var resume = Button(pausePanel.transform, "Resume", "Lanjut", font, Color.white, goldSprite);
            Place(resume.gameObject, pausePanel.transform, new Vector2(0.5f, 0.485f), new Vector2(560f, 130f));
            ButtonIcon(resume, playIconSprite, 58f);
            var settingsButton = Button(pausePanel.transform, "Settings", "Pengaturan", font, Color.white, buttonSprite);
            Place(settingsButton.gameObject, pausePanel.transform, new Vector2(0.5f, 0.395f), new Vector2(560f, 130f));
            ButtonIcon(settingsButton, gearSprite, 62f);
            var menu = Button(pausePanel.transform, "Menu", "Menu", font, Color.white, dangerSprite);
            Place(menu.gameObject, pausePanel.transform, new Vector2(0.5f, 0.305f), new Vector2(560f, 130f));
            ButtonIcon(menu, Icon("ICON_Home"), 64f);
            foreach (var button in new[] { resume, settingsButton, menu })
                button.GetComponentInChildren<Text>().fontSize = 40;
            // The run's stats are readable here, where there is room (and time) to look at them.
            statusPanel.transform.SetParent(pausePanel.transform, false);
            Place(statusPanel, pausePanel.transform, new Vector2(0.5f, 0.64f), new Vector2(470f, 204f)).localScale = Vector3.one * 1.6f;
            pausePanel.SetActive(false);
            var settings = BuildSettingsOverlay(safe, font);
            BuildInventory(uiObject, safe, font);

            var resultPanel = Panel(safe, "Result", font, "Hasil", 0.06f, 0.3f, 0.94f, 0.7f, 700f);
            var resultTitle = resultPanel.transform.Find("Title").GetComponent<Text>();
            var resultBody = Text(resultPanel.transform, "Body", "", 36, TextAnchor.MiddleCenter, font);
            resultBody.fontStyle = FontStyle.Bold;
            Place(resultBody.gameObject, resultPanel.transform, new Vector2(0.5f, 0.54f), new Vector2(820f, 300f));
            var retry = Button(resultPanel.transform, "Retry", "Ulangi", font, Color.white, goldSprite);
            Place(retry.gameObject, resultPanel.transform, new Vector2(0.29f, 0.37f), new Vector2(400f, 124f));
            ButtonIcon(retry, Icon("ICON_Retry"), 60f);
            var exit = Button(resultPanel.transform, "Exit", "Menu", font, Color.white, dangerSprite);
            Place(exit.gameObject, resultPanel.transform, new Vector2(0.71f, 0.37f), new Vector2(400f, 124f));
            ButtonIcon(exit, Icon("ICON_Home"), 62f);
            foreach (var button in new[] { retry, exit })
                button.GetComponentInChildren<Text>().fontSize = 38;
            resultPanel.SetActive(false);

            // Out of lives: 5-second countdown ring, New Game or Continue (after a full-screen ad).
            var continuePanel = Panel(safe, "Continue", font, "Nyawa Habis", 0.04f, 0.29f, 0.96f, 0.73f, 620f);
            var continueTrack = Graphic(continuePanel.transform, "RingTrack", ringSprite, new Color(0.06f, 0.03f, 0.16f, 0.7f));
            Place(continueTrack.gameObject, continuePanel.transform, new Vector2(0.5f, 0.585f), new Vector2(250f, 250f));
            var continueRing = Graphic(continuePanel.transform, "Ring", ringSprite, Gold);
            continueRing.type = Image.Type.Filled;
            continueRing.fillMethod = Image.FillMethod.Radial360;
            continueRing.fillOrigin = (int)Image.Origin360.Top;
            continueRing.fillClockwise = false;
            continueRing.fillAmount = 1f;
            Place(continueRing.gameObject, continuePanel.transform, new Vector2(0.5f, 0.585f), new Vector2(250f, 250f));
            var continueCount = Text(continuePanel.transform, "Countdown", "5", 120, TextAnchor.MiddleCenter, font);
            continueCount.fontStyle = FontStyle.Bold;
            continueCount.raycastTarget = false;
            Place(continueCount.gameObject, continuePanel.transform, new Vector2(0.5f, 0.592f), new Vector2(210f, 160f));
            var continueHint = Text(continuePanel.transform, "Hint", UIController.ContinueHintDefault, 27, TextAnchor.MiddleCenter, font);
            continueHint.color = new Color(0.9f, 0.88f, 0.98f);
            continueHint.raycastTarget = false;
            Place(continueHint.gameObject, continuePanel.transform, new Vector2(0.5f, 0.465f), new Vector2(900f, 110f));
            var newGame = Button(continuePanel.transform, "NewGame", "Game Baru", font, Color.white, dangerSprite);
            Place(newGame.gameObject, continuePanel.transform, new Vector2(0.28f, 0.365f), new Vector2(420f, 126f));
            var continueButton = Button(continuePanel.transform, "ContinueAd", "Lanjutkan", font, Color.white, greenSprite);
            Place(continueButton.gameObject, continuePanel.transform, new Vector2(0.72f, 0.365f), new Vector2(420f, 126f));
            continueButton.GetComponentInChildren<Text>().rectTransform.offsetMin = new Vector2(84f, 9f);
            ButtonIcon(continueButton, Icon("ICON_Ad"), 70f, 0.15f);
            foreach (var button in new[] { newGame, continueButton })
                button.GetComponentInChildren<Text>().fontSize = 38;
            var adBadge = Tag(continueButton.transform, "AdBadge", "IKLAN", AccentViolet, font, 18);
            Place(adBadge.gameObject, continueButton.transform, new Vector2(0.86f, 1f), new Vector2(104f, 40f));
            continuePanel.SetActive(false);
            var ads = BuildAdOverlay(uiObject, font);

            var finder = uiObject.AddComponent<Wayfinder>();
            var portalArrow = WayArrow(safe, font, "PortalArrow", new Color(0.45f, 0.95f, 1f));
            var powerArrow = WayArrow(safe, font, "PowerArrow", new Color(1f, 0.82f, 0.3f));
            finder.portalArrow = portalArrow;
            finder.powerArrow = powerArrow;
            finder.portalLabel = portalArrow.Find("Label") != null ? portalArrow.Find("Label").GetComponent<Text>() : null;
            finder.powerLabel = powerArrow.Find("Label") != null ? powerArrow.Find("Label").GetComponent<Text>() : null;

            BuildDialogue(uiObject, safe, font, dash.GetComponent<PlayerController>().followCamera);
            BuildTracker(uiObject, safe, font);
            BuildQuests(uiObject, safe, font);

            var player = dash.GetComponent<PlayerController>();
            player.joystick = joystick;
            // The hero is a prefab instance: record the override explicitly so the scene keeps the reference.
            EditorUtility.SetDirty(player);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            ui.hpSlider = hp;
            ui.hpText = hpText;
            ui.lifeIcons = lifeIcons;
            ui.continuePanel = continuePanel;
            ui.continueCountdown = continueCount;
            ui.continueRing = continueRing;
            ui.continueHint = continueHint;
            flow.ads = ads;
            ui.xpSlider = xp;
            ui.levelText = level;
            ui.floorText = floor;
            ui.floorProgress = floorBar;
            ui.floorProgressText = floorProgressLabel;
            ui.damageText = damage;
            ui.statValues = statusValues;
            ui.timerText = timer;
            ui.dashFill = dashFill;
            ui.dashHint = dashHint.gameObject;
            ui.levelUpPanel = levelPanel;
            ui.choiceButtons = choices;
            ui.choiceLabels = labels;
            ui.choiceIcons = icons;
            ui.choiceRarityLabels = rarityTags;
            ui.choiceRarityBands = bands;
            ui.choiceRarityFills = fills;
            ui.pausePanel = pausePanel;
            ui.resultPanel = resultPanel;
            ui.resultTitle = resultTitle;
            ui.resultBody = resultBody;
            ui.pauseButton = pause;
            ui.settings = settings;
            ui.skillSlots = slots;
            ui.skillIcons = slotIcons;
            ui.skillLevels = slotLevels;
            ui.skillFrames = slotFrames;
            ui.skillInfoPanel = info;
            ui.skillInfoAccent = infoAccent;
            ui.skillInfoIcon = infoIcon;
            ui.skillInfoTitle = infoTitle;
            ui.skillInfoLevelPill = levelPill;
            ui.skillInfoLevel = infoLevel;
            ui.skillInfoDescription = infoDescription;
            ui.skillInfoChips = chips;
            ui.skillInfoBonus = infoBonus;
            ui.skillInfoBossDot = bossDot;
            ui.skillInfoBoss = infoBoss;
            ui.bossBar = bossBar;
            ui.bossBarName = bossName;
            ui.bossBarTag = bossTag;
            ui.bossBarTagText = bossTagText;
            ui.bossBarFill = bossFill;
            ui.bossBarTrail = bossTrail;
            ui.bossBarValue = bossValue;
            ui.breakerText = breaker;
            ui.toastGroup = toastGroup;
            ui.toastText = toastText;
            ui.toastBackground = toastImage;
            ui.bossWarningGroup = warningGroup;
            ui.bossWarningTitle = warningTitle;
            ui.bossWarningName = warningName;
            var fade = new GameObject("Fade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(ScreenFader));
            fade.transform.SetParent(safe, false);
            var fadeImage = fade.GetComponent<Image>();
            ApplyImage(fadeImage, whiteSprite, Image.Type.Simple, Color.black);
            fadeImage.raycastTarget = false;
            Stretch(fade.GetComponent<RectTransform>());
            var fadeGroup = fade.GetComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            var fader = fade.GetComponent<ScreenFader>();
            fader.group = fadeGroup;
            ui.fader = fader;
            UnityEventTools.AddPersistentListener(pause.onClick, flow.TogglePause);
            UnityEventTools.AddPersistentListener(resume.onClick, flow.TogglePause);
            UnityEventTools.AddPersistentListener(settingsButton.onClick, ui.OpenSettings);
            UnityEventTools.AddPersistentListener(menu.onClick, flow.QuitToMenu);
            UnityEventTools.AddPersistentListener(retry.onClick, flow.Restart);
            UnityEventTools.AddPersistentListener(exit.onClick, flow.QuitToMenu);
            UnityEventTools.AddPersistentListener(newGame.onClick, flow.NewGame);
            UnityEventTools.AddPersistentListener(continueButton.onClick, flow.ContinueWithAd);
            StyleTexts(canvas.transform);
            canvas.sortingOrder = 0;
            return ui;
        }

        /// <summary>
        /// Full-screen interstitial on its own top canvas (covers the notch area too). When no ad SDK ad is ready it
        /// shows a house ad (key art + logo); the countdown ring turns into a close (X) button after <see cref="AdService.adSeconds"/>.
        /// </summary>
        static AdService BuildAdOverlay(GameObject host, Font font)
        {
            var canvas = Canvas(out var safe);
            canvas.name = "AdCanvas";
            canvas.sortingOrder = 100;
            var root = new GameObject("Ad", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            root.transform.SetParent(canvas.transform, false);
            Stretch(root.GetComponent<RectTransform>());
            ApplyImage(root.GetComponent<Image>(), whiteSprite, Image.Type.Simple, new Color(0.07f, 0.04f, 0.16f, 1f));
            if (keyArtSprite != null)
            {
                var back = Graphic(root.transform, "KeyArt", keyArtSprite, Color.white);
                Stretch(back.rectTransform);
                var fitter = back.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 16f / 9f;
            }
            var topFade = Graphic(root.transform, "TopFade", fadeSprite, new Color(0.07f, 0.03f, 0.18f, 0.75f));
            topFade.rectTransform.anchorMin = new Vector2(0f, 1f);
            topFade.rectTransform.anchorMax = new Vector2(1f, 1f);
            topFade.rectTransform.pivot = new Vector2(0.5f, 1f);
            topFade.rectTransform.sizeDelta = new Vector2(0f, 420f);
            var bottomFade = Graphic(root.transform, "BottomFade", fadeSprite, new Color(0.07f, 0.03f, 0.18f, 0.9f));
            bottomFade.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomFade.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomFade.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bottomFade.rectTransform.sizeDelta = new Vector2(0f, 420f);
            bottomFade.rectTransform.anchoredPosition = new Vector2(0f, 210f);
            bottomFade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            safe.SetParent(root.transform, false);
            Stretch(safe);
            var art = new GameObject("Art", typeof(RectTransform));
            Place(art, safe, new Vector2(0.5f, 0.8f), new Vector2(700f, 360f));
            if (logoSprite != null)
            {
                var logo = Graphic(art.transform, "Logo", logoSprite, Color.white);
                logo.preserveAspect = true;
                Stretch(logo.rectTransform);
            }
            else
            {
                var title = Text(art.transform, "Title", "DUMPLING WITCH", 96, TextAnchor.MiddleCenter, font);
                title.fontStyle = FontStyle.Bold;
                title.color = Gold;
                Stretch(title.rectTransform);
            }
            var line = Text(safe, "Line", "Kumpulkan staff Legend & Ultra, kalahkan 10 Boss Dumpling sampai lantai 100!", 36, TextAnchor.MiddleCenter, font);
            line.fontStyle = FontStyle.Bold;
            Place(line.gameObject, safe, new Vector2(0.5f, 0.21f), new Vector2(960f, 120f));
            var cta = Graphic(safe, "Cta", goldSprite, Color.white);
            Place(cta.gameObject, safe, new Vector2(0.5f, 0.1f), new Vector2(420f, 112f));
            cta.gameObject.AddComponent<UiPulse>().scaleAmount = 0.04f;
            var ctaText = Text(cta.transform, "Text", "MAIN TERUS", 44, TextAnchor.MiddleCenter, font);
            ctaText.fontStyle = FontStyle.Bold;
            ctaText.raycastTarget = false;
            Stretch(ctaText.rectTransform);
            ctaText.rectTransform.offsetMin = new Vector2(0f, 10f);
            var label = Tag(safe, "AdLabel", "IKLAN", new Color(0.45f, 0.38f, 0.7f), font, 20);
            Place(label.gameObject, safe, new Vector2(0.1f, 0.955f), new Vector2(116f, 44f));

            var countdown = new GameObject("Countdown", typeof(RectTransform));
            Place(countdown, safe, new Vector2(0.91f, 0.945f), new Vector2(100f, 100f));
            var ringBack = Graphic(countdown.transform, "Back", circleGlassSprite, Color.white);
            Stretch(ringBack.rectTransform);
            var ring = Graphic(countdown.transform, "Ring", ringSprite, new Color(1f, 0.97f, 0.75f, 0.95f));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            Stretch(ring.rectTransform);
            ring.rectTransform.offsetMin = new Vector2(9f, 13f);
            ring.rectTransform.offsetMax = new Vector2(-9f, -5f);
            var count = Text(countdown.transform, "Value", "5", 44, TextAnchor.MiddleCenter, font);
            count.fontStyle = FontStyle.Bold;
            count.raycastTarget = false;
            Stretch(count.rectTransform);
            count.rectTransform.offsetMin = new Vector2(0f, 8f);
            var close = Button(safe, "Close", "", font, Color.white, circleRedSprite);
            Place(close.gameObject, safe, new Vector2(0.91f, 0.945f), new Vector2(100f, 100f));
            var closeIcon = Graphic(close.transform, "Icon", closeSprite, Color.white);
            Place(closeIcon.gameObject, close.transform, new Vector2(0.5f, 0.54f), new Vector2(56f, 56f));

            var ads = host.AddComponent<AdService>();
            ads.group = root.GetComponent<CanvasGroup>();
            ads.closeButton = close;
            ads.countdown = countdown;
            ads.countdownText = count;
            ads.countdownRing = ring;
            ads.art = art.GetComponent<RectTransform>();
            ads.adSeconds = 5f;

            // Interstitial blocked (AdGuard, offline): the run waits here until AdMob loads one.
            var blocked = Panel(canvas.transform, "AdBlocked", font, "Iklan Diblokir", 0.05f, 0.33f, 0.95f, 0.68f, 620f);
            var blockedBody = Text(blocked.transform, "Body", "Game tidak bisa lanjut tanpa iklan.\nMatikan pemblokir iklan (AdGuard dll.) atau periksa koneksi internet.", 34, TextAnchor.MiddleCenter, font);
            blockedBody.color = Cream;
            blockedBody.raycastTarget = false;
            Place(blockedBody.gameObject, blocked.transform, new Vector2(0.5f, 0.535f), new Vector2(880f, 240f));
            var blockedStatus = Text(blocked.transform, "Status", "", 26, TextAnchor.MiddleCenter, font);
            blockedStatus.raycastTarget = false;
            Place(blockedStatus.gameObject, blocked.transform, new Vector2(0.5f, 0.462f), new Vector2(880f, 40f));
            ads.blockedStatus = blockedStatus;
            var retry = Button(blocked.transform, "Retry", "Coba Lagi", font, Color.white, greenSprite);
            Place(retry.gameObject, blocked.transform, new Vector2(0.5f, 0.4f), new Vector2(440f, 126f));
            ButtonIcon(retry, Icon("ICON_Retry"), 60f);
            retry.GetComponentInChildren<Text>().fontSize = 38;
            blocked.SetActive(false);
            ads.blockedGroup = blocked.GetComponent<CanvasGroup>();
            ads.retryButton = retry;

            StyleTexts(canvas.transform);
            root.SetActive(false);
            return ads;
        }

        static RectTransform WayArrow(RectTransform parent, Font font, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(88f, 88f);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            var glyph = Graphic(go.transform, "Glyph", pointerSprite, color);
            glyph.preserveAspect = true;
            Stretch(glyph.rectTransform);
            var caption = Text(go.transform, "Label", "", 22, TextAnchor.MiddleCenter, font);
            caption.fontStyle = FontStyle.Bold;
            caption.color = color;
            caption.raycastTarget = false;
            Place(caption.gameObject, go.transform, new Vector2(0.5f, -0.18f), new Vector2(180f, 30f));
            go.SetActive(false);
            return rect;
        }

        static void Ring(GameObject prefab, int count, float radius, bool faceCenter, System.Random rng, float jitter = 0f, float scale = 1f)
        {
            if (prefab == null)
                return;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / count + (float)(rng.NextDouble() - 0.5) * jitter;
                float r = radius + (float)(rng.NextDouble() - 0.5) * jitter * 2f;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                float yaw = faceCenter ? -angle * Mathf.Rad2Deg - 90f : (float)rng.NextDouble() * 360f;
                instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation;
                float s = scale * (1f + (float)(rng.NextDouble() - 0.5) * 0.2f);
                instance.transform.localScale = prefab.transform.localScale * s;
                MarkStatic(instance);
            }
        }

        static void Scatter(GameObject prefab, int count, float minRadius, float maxRadius, System.Random rng, Vector3 center)
        {
            if (prefab == null)
                return;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = Mathf.Lerp(minRadius, maxRadius, Mathf.Sqrt((float)rng.NextDouble()));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                instance.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * prefab.transform.rotation;
                instance.transform.localScale = prefab.transform.localScale * (0.8f + (float)rng.NextDouble() * 0.5f);
                MarkStatic(instance);
            }
        }

        static void MarkStatic(GameObject instance)
        {
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Gitgitmiko";
            PlayerSettings.productName = "Dumpling Witch";
            PlayerSettings.bundleVersion = AppVersion;
            PlayerSettings.Android.bundleVersionCode = 66;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gitgitmiko.dumplingwitch");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            // Google Play requires new apps and updates to target a recent API level (Android 16 = API 36).
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.androidTVCompatibility = false;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            ConfigureAppIcons();
            ConfigureAdMob();
        }

        const string AdMobAndroidAppId = "ca-app-pub-6808667639334235~3733831999";

        /// <summary>Writes the AdMob app id into the Google Mobile Ads settings asset (its build step refuses to build without it).</summary>
        static void ConfigureAdMob()
        {
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            var load = type?.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (load == null)
            {
                Debug.LogWarning("Google Mobile Ads belum terpasang; iklan memakai house ad.");
                return;
            }
            var settings = load.Invoke(null, null) as ScriptableObject;
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("adMobAndroidAppId").stringValue = AdMobAndroidAppId;
            serialized.FindProperty("userLanguage").stringValue = "en";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Launcher icons from build_store_art.py: adaptive (background + foreground), round and legacy.</summary>
        static void ConfigureAppIcons()
        {
            const string folder = "Assets/Art/UI/AppIcon/";
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "APP_Icon.png");
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "APP_Icon_Background.png");
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "APP_Icon_Foreground.png");
            if (full == null || background == null || foreground == null)
            {
                Debug.LogWarning("Ikon aplikasi belum ada di " + folder + " (jalankan build_store_art.py).");
                return;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Application);
            var target = NamedBuildTarget.Android;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var icon in icons)
                {
                    if (icon.maxLayerCount >= 2)
                        icon.SetTextures(background, foreground);
                    else
                        icon.SetTexture(full);
                }
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
        }

        static readonly string[] BiomeAudioNames = { "Forest", "Snow", "Desert", "Thunder", "Swamp", "Shadow", "Volcano", "Storm", "Crystal", "Royal" };

        /// <summary>Music streams from disk (long tracks), ambience beds decompress on load, short effects stay in memory.</summary>
        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                    continue;
                bool musicTrack = path.Contains("/Music/");
                bool bed = path.Contains("/Ambience/") || path.EndsWith("SFX_Rain.ogg") || path.EndsWith("SFX_Wind.ogg");
                var settings = importer.defaultSampleSettings;
                var loadType = musicTrack ? AudioClipLoadType.Streaming : bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                float quality = musicTrack ? 0.6f : bed ? 0.5f : 0.7f;
                bool mono = bed && !path.Contains("/Ambience/");
                if (settings.compressionFormat == AudioCompressionFormat.Vorbis && settings.loadType == loadType && Mathf.Approximately(settings.quality, quality)
                    && settings.preloadAudioData == !musicTrack && importer.loadInBackground == musicTrack && importer.forceToMono == mono)
                    continue;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.loadType = loadType;
                settings.quality = quality;
                settings.preloadAudioData = !musicTrack;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = musicTrack;
                importer.forceToMono = mono;
                importer.SaveAndReimport();
            }
        }

        static AudioClip[] BiomeClips(string folder, string prefix)
        {
            var clips = new AudioClip[BiomeAudioNames.Length];
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Clip("Assets/Audio/" + folder + "/" + prefix + BiomeAudioNames[i] + ".ogg");
            return clips;
        }

        static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                Debug.LogWarning("Audio hilang: " + path);
            return clip;
        }

        static Camera MakeCamera(string name, Color background)
        {
            var go = new GameObject(name);
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.GetUniversalAdditionalCameraData();
            go.AddComponent<UrpCameraRig>();
            go.AddComponent<AudioListener>();
            return camera;
        }

        static Light Light()
        {
            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            lightObject.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            light.GetUniversalAdditionalLightData();
            return light;
        }

        static void EventSystem()
        {
            var systems = new GameObject("EventSystem");
            systems.AddComponent<EventSystem>();
            systems.AddComponent<InputSystemUIInputModule>();
        }

        static Canvas Canvas(out RectTransform safe)
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(EnsureUiSprites));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // Portrait. Expand keeps the whole 1080 x 1920 layout visible on tablets as well as on tall phones.
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var safeObject = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea));
            safeObject.transform.SetParent(canvasObject.transform, false);
            safe = safeObject.GetComponent<RectTransform>();
            Stretch(safe);
            return canvas;
        }

        /// <summary>
        /// Modal window: a dim shade, the violet frame and a gold title ribbon on its top edge. Content is parented to the
        /// returned root with full-screen anchors. <paramref name="framed"/> = false leaves only the shade and a big
        /// title over a sunburst (level-up).
        /// </summary>
        static GameObject Panel(Transform parent, string name, Font font, string title, float xMin = 0.14f, float yMin = 0.1f, float xMax = 0.86f, float yMax = 0.9f, float ribbonWidth = 640f, bool framed = true)
        {
            var dim = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(UiPop));
            dim.transform.SetParent(parent, false);
            // The root only blocks input; the shade is an oversized child so it still covers the screen while the root pops in.
            ApplyImage(dim.GetComponent<Image>(), whiteSprite, Image.Type.Simple, new Color(0f, 0f, 0f, 0f));
            Stretch(dim.GetComponent<RectTransform>());
            var shade = Graphic(dim.transform, "Shade", whiteSprite, new Color(0.05f, 0.02f, 0.13f, 0.74f));
            Stretch(shade.rectTransform);
            shade.rectTransform.offsetMin = new Vector2(-700f, -700f);
            shade.rectTransform.offsetMax = new Vector2(700f, 700f);
            var panel = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(dim.transform, false);
            ApplyImage(panel.GetComponent<Image>(), panelSprite, Image.Type.Sliced, Color.white);
            panel.GetComponent<Image>().enabled = framed;
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (framed)
            {
                var ribbon = Graphic(dim.transform, "TitleAccent", ribbonSprite, Color.white);
                Place(ribbon.gameObject, dim.transform, new Vector2(0.5f, yMax), new Vector2(ribbonWidth, 104f)).anchoredPosition = new Vector2(0f, -2f);
                var label = Text(dim.transform, "Title", title, 50, TextAnchor.MiddleCenter, font);
                label.fontStyle = FontStyle.Bold;
                label.color = Cream;
                label.raycastTarget = false;
                Place(label.gameObject, dim.transform, new Vector2(0.5f, yMax), new Vector2(ribbonWidth - 150f, 76f)).anchoredPosition = new Vector2(0f, 12f);
            }
            else
            {
                var burst = Graphic(dim.transform, "TitleAccent", burstSprite, new Color(1f, 0.86f, 0.42f, 0.5f));
                Place(burst.gameObject, dim.transform, new Vector2(0.5f, yMax), new Vector2(1100f, 1100f));
                burst.gameObject.AddComponent<UiPulse>().spin = 14f;
                burst.GetComponent<UiPulse>().scaleAmount = 0f;
                var label = Text(dim.transform, "Title", title, 112, TextAnchor.MiddleCenter, font);
                label.fontStyle = FontStyle.Bold;
                label.color = Gold;
                label.raycastTarget = false;
                Place(label.gameObject, dim.transform, new Vector2(0.5f, yMax), new Vector2(1400f, 140f));
            }
            return dim;
        }

        static Text Text(Transform parent, string name, string value, int size, TextAnchor anchor, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>
        /// Final pass over a canvas: headings, buttons and numbers (bold or large text) take the display font with the
        /// chunky outline; everything else takes the body font with a soft shadow.
        /// </summary>
        static void StyleTexts(Transform root)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                bool display = text.fontStyle == FontStyle.Bold || text.fontSize >= 30;
                foreach (var shadow in text.GetComponents<Shadow>())
                    UnityEngine.Object.DestroyImmediate(shadow);
                text.fontStyle = FontStyle.Normal;
                text.font = display ? displayFont : bodyFont;
                if (display)
                {
                    var outline = text.gameObject.AddComponent<UiOutline>();
                    outline.color = Ink;
                    outline.width = Mathf.Clamp(text.fontSize * 0.065f, 1.3f, 4.5f);
                    outline.drop = outline.width * 0.9f;
                }
                else
                {
                    var shadow = text.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
                    shadow.effectDistance = new Vector2(0f, -1.6f);
                }
            }
        }

        static Button Button(Transform parent, string name, string label, Font font, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UiPress));
            go.transform.SetParent(parent, false);
            var face = sprite != null ? sprite : buttonSprite;
            bool sliced = face.border != Vector4.zero;
            ApplyImage(go.GetComponent<Image>(), face, sliced ? Image.Type.Sliced : Image.Type.Simple, color);
            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.86f, 1f);
            colors.disabledColor = new Color(0.62f, 0.6f, 0.7f, 0.8f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            var text = Text(go.transform, "Label", label, 32, TextAnchor.MiddleCenter, font);
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            // Rectangular buttons have a lip under the face: keep the label on the face.
            if (sliced)
            {
                text.rectTransform.offsetMin = new Vector2(10f, 9f);
                text.rectTransform.offsetMax = new Vector2(-10f, -1f);
            }
            return button;
        }

        /// <summary>Icon on the left of a button label (the label keeps its centre).</summary>
        static Image ButtonIcon(Button button, Sprite sprite, float size = 56f, float x = 0.16f)
        {
            var icon = Graphic(button.transform, "Icon", sprite, Color.white);
            icon.preserveAspect = true;
            Place(icon.gameObject, button.transform, new Vector2(x, 0.54f), new Vector2(size, size));
            return icon;
        }

        /// <summary>Round red close (X) button, meant for the top-right corner of a window.</summary>
        static Button CloseButton(Transform parent, Font font, Vector2 anchor)
        {
            var close = Button(parent, "Close", "", font, Color.white, circleRedSprite);
            Place(close.gameObject, parent, anchor, new Vector2(88f, 88f));
            var icon = Graphic(close.transform, "Icon", closeSprite, Color.white);
            Place(icon.gameObject, close.transform, new Vector2(0.5f, 0.54f), new Vector2(50f, 50f));
            return close;
        }

        /// <summary>Small caps section caption inside windows.</summary>
        static Text Caption(Transform parent, string name, string value, Font font, Vector2 anchor, Vector2 size, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var caption = Text(parent, name, value, 28, align, font);
            caption.fontStyle = FontStyle.Bold;
            caption.color = TextDim;
            caption.raycastTarget = false;
            Place(caption.gameObject, parent, anchor, size);
            return caption;
        }

        /// <summary>Settings row: label, draggable slider (large handle for touch) and a percentage readout.</summary>
        static Slider VolumeSlider(Transform parent, string name, string label, Font font, float y, out Text value, Sprite iconSprite = null)
        {
            if (iconSprite != null)
            {
                var icon = Graphic(parent, name + "Icon", iconSprite, Color.white);
                icon.preserveAspect = true;
                Place(icon.gameObject, parent, new Vector2(0.10f, y), new Vector2(52f, 52f));
            }
            var caption = Text(parent, name + "Label", label, 28, TextAnchor.MiddleLeft, font);
            caption.fontStyle = FontStyle.Bold;
            Place(caption.gameObject, parent, new Vector2(0.28f, y), new Vector2(300f, 56f));
            var root = new GameObject(name + "Slider", typeof(RectTransform));
            Place(root, parent, new Vector2(0.62f, y), new Vector2(420f, 60f));
            var track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(root.transform, false);
            ApplyImage(track.GetComponent<Image>(), trackSprite, Image.Type.Sliced, Color.white);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.sizeDelta = new Vector2(0f, 30f);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var areaRect = fillArea.GetComponent<RectTransform>();
            areaRect.anchorMin = new Vector2(0f, 0.5f);
            areaRect.anchorMax = new Vector2(1f, 0.5f);
            areaRect.sizeDelta = new Vector2(-12f, 18f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            ApplyImage(fill.GetComponent<Image>(), fillSprite, Image.Type.Sliced, Gold);
            var fillRect = fill.GetComponent<RectTransform>();
            Stretch(fillRect);
            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            // Zero-height strip: the Slider stretches the handle across the area's height, so the handle's own
            // sizeDelta becomes its real height and it stays a circle.
            var handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = new Vector2(0f, 0.5f);
            handleAreaRect.anchorMax = new Vector2(1f, 0.5f);
            handleAreaRect.sizeDelta = new Vector2(-36f, 0f);
            handleAreaRect.anchoredPosition = Vector2.zero;
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            ApplyImage(handle.GetComponent<Image>(), joystickKnobSprite != null ? joystickKnobSprite : whiteSprite, Image.Type.Simple, Color.white);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(60f, 60f);
            var slider = root.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;
            value = Text(parent, name + "Value", "100%", 28, TextAnchor.MiddleRight, font);
            value.fontStyle = FontStyle.Bold;
            Place(value.gameObject, parent, new Vector2(0.885f, y), new Vector2(110f, 56f));
            return slider;
        }

        static Slider Slider(Transform parent, string name, Color color, Sprite background)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var back = new GameObject("Background", typeof(RectTransform), typeof(Image));
            back.transform.SetParent(root.transform, false);
            ApplyImage(back.GetComponent<Image>(), background != null ? background : whiteSprite, background != null ? Image.Type.Sliced : Image.Type.Simple, background != null ? Color.white : new Color(0f, 0f, 0f, 0.45f));
            Stretch(back.GetComponent<RectTransform>());
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var areaRect = fillArea.GetComponent<RectTransform>();
            Stretch(areaRect);
            areaRect.offsetMin = new Vector2(6f, 6f);
            areaRect.offsetMax = new Vector2(-6f, -6f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            Stretch(fillRect);
            ApplyImage(fill.GetComponent<Image>(), whiteSprite, Image.Type.Simple, color);
            var slider = root.AddComponent<Slider>();
            slider.targetGraphic = fill.GetComponent<Image>();
            slider.fillRect = fillRect;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            return slider;
        }

        /// <summary>
        /// Loads both UI fonts and returns the body one (Nunito Black). Headings use <see cref="displayFont"/>
        /// (Lilita One); <see cref="StyleTexts"/> decides per label. Roboto stays as the fallback for missing glyphs.
        /// </summary>
        static Font Font()
        {
            var roboto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Roboto-Regular.ttf");
            foreach (var path in new[] { "Assets/Fonts/LilitaOne-Regular.ttf", "Assets/Fonts/Nunito-Black.ttf" })
            {
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (importer == null)
                    continue;
                bool changed = false;
                if (importer.fontTextureCase != FontTextureCase.Dynamic)
                {
                    importer.fontTextureCase = FontTextureCase.Dynamic;
                    changed = true;
                }
                if (roboto != null && (importer.fontReferences == null || importer.fontReferences.Length != 1 || importer.fontReferences[0] != roboto))
                {
                    importer.fontReferences = new[] { roboto };
                    changed = true;
                }
                if (changed)
                    importer.SaveAndReimport();
            }
            displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/LilitaOne-Regular.ttf");
            bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Black.ttf");
            var fallback = roboto ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (displayFont == null)
                displayFont = fallback;
            if (bodyFont == null)
                bodyFont = fallback;
            if (bodyFont == null)
                throw new InvalidOperationException("Font UI tidak ditemukan.");
            return bodyFont;
        }

        static Sprite UiSprite(string name, Sprite fallback)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Panels/" + name + ".png") ?? fallback;
        }

        static Sprite Icon(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/" + name + ".png");
            if (sprite == null)
                Debug.LogWarning("Ikon UI hilang: " + name);
            return sprite ?? whiteSprite;
        }

        static Sprite Art(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Art/" + name + ".png");
        }

        static void LoadUiArt()
        {
            whiteSprite = EnsureWhiteSprite();
            panelSprite = UiSprite("UI_Panel", whiteSprite);
            buttonSprite = UiSprite("UI_Button", whiteSprite);
            dangerSprite = UiSprite("UI_Button_Danger", buttonSprite);
            goldSprite = UiSprite("UI_Button_Gold", buttonSprite);
            greenSprite = UiSprite("UI_Button_Green", buttonSprite);
            blueSprite = UiSprite("UI_Button_Blue", buttonSprite);
            slotSprite = UiSprite("UI_Slot", panelSprite);
            skillSlotSprite = UiSprite("UI_Slot_Skill", slotSprite);
            barSprite = UiSprite("UI_Bar_Back", null);
            joystickBaseSprite = UiSprite("UI_Joystick_Base", panelSprite);
            joystickKnobSprite = UiSprite("UI_Joystick_Knob", whiteSprite);
            circleSprite = UiSprite("UI_Circle", buttonSprite);
            cardSprite = UiSprite("UI_Card_Glass", panelSprite);
            cardTintSprite = UiSprite("UI_Card_Tint", cardSprite);
            pillSprite = UiSprite("UI_Pill", whiteSprite);
            tagSprite = UiSprite("UI_Tag", pillSprite);
            washSprite = UiSprite("UI_Wash", pillSprite);
            trackSprite = UiSprite("UI_Bar_Track", barSprite);
            fillSprite = UiSprite("UI_Bar_Fill", whiteSprite);
            ghostSprite = UiSprite("UI_Button_Ghost", buttonSprite);
            circleGlassSprite = UiSprite("UI_Circle_Glass", circleSprite);
            circleGoldSprite = UiSprite("UI_Circle_Gold", circleGlassSprite);
            circleRedSprite = UiSprite("UI_Circle_Red", circleGlassSprite);
            ringSprite = UiSprite("UI_Ring", circleSprite);
            ribbonSprite = UiSprite("UI_Ribbon", pillSprite);
            ribbonVioletSprite = UiSprite("UI_Ribbon_Violet", ribbonSprite);
            burstSprite = UiSprite("UI_Burst", circleSprite);
            fadeSprite = UiSprite("UI_Fade", whiteSprite);
            gearSprite = UiSprite("UI_Icon_Gear", whiteSprite);
            pauseIconSprite = UiSprite("UI_Icon_Pause", whiteSprite);
            heartSprite = UiSprite("UI_Icon_Heart", whiteSprite);
            closeSprite = UiSprite("UI_Icon_Close", whiteSprite);
            pointerSprite = UiSprite("UI_Icon_Pointer", whiteSprite);
            playIconSprite = UiSprite("UI_Icon_Play", whiteSprite);
            logoSprite = Art("ART_Logo");
            avatarSprite = Art("ART_Avatar");
            keyArtSprite = Art("ART_KeyArt");
            if (panelSprite == null || buttonSprite == null || whiteSprite == null)
                throw new InvalidOperationException("Sprite UI tidak ter-load.");
        }

        static Sprite EnsureWhiteSprite()
        {
            const string path = "Assets/Art/UI/Panels/UI_White.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var pixels = new Color[64];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets/Art/UI/Panels");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void ApplyImage(Image image, Sprite sprite, Image.Type type, Color color)
        {
            image.sprite = sprite != null ? sprite : whiteSprite;
            image.type = type;
            image.color = color;
        }

        static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 size)
        {
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>Marks a label as a heading; <see cref="StyleTexts"/> gives it the display font and outline.</summary>
        static void Shade(Text text)
        {
            text.fontStyle = FontStyle.Bold;
        }

        /// <summary>Chunky bar: dark outlined track, glossy tinted fill.</summary>
        static Slider GlassBar(Transform parent, string name, Color color, float inset = 6f)
        {
            var slider = Slider(parent, name, color, trackSprite);
            var area = slider.fillRect.parent as RectTransform;
            area.offsetMin = new Vector2(inset, inset);
            area.offsetMax = new Vector2(-inset, -inset);
            var fill = slider.fillRect.GetComponent<Image>();
            fill.sprite = fillSprite;
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;
            slider.transform.Find("Background").GetComponent<Image>().raycastTarget = false;
            return slider;
        }

        /// <summary>Outlined coloured capsule with bold centred text (level, BOSS, rarity, ad badge).</summary>
        static Image Tag(Transform parent, string name, string label, Color color, Font font, int size)
        {
            var tag = Graphic(parent, name, tagSprite, color);
            var text = Text(tag.transform, "Text", label, size, TextAnchor.MiddleCenter, font);
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(0f, 4f);
            return tag;
        }

        /// <summary>Main quest line under the minimap, and the director that keeps it.</summary>
        static void BuildTracker(GameObject host, Transform safe, Font font)
        {
            var card = Graphic(safe, "MainQuest", cardSprite, new Color(1f, 1f, 1f, 0.92f));
            AnchorBox(card.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -304f), new Vector2(610f, 62f));
            var dot = Graphic(card.transform, "Dot", circleSprite, Gold);
            Place(dot.gameObject, card.transform, new Vector2(0.05f, 0.5f), new Vector2(18f, 18f));
            var label = Text(card.transform, "Text", "", 30, TextAnchor.MiddleLeft, font);
            label.color = Cream;
            label.raycastTarget = false;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(56f, 0f);
            card.transform.SetAsFirstSibling();
            var director = host.AddComponent<StoryDirector>();
            director.box = host.GetComponent<DialogueBox>();
            director.cameraRig = director.box.cameraRig;
            director.tracker = card.gameObject;
            director.trackerText = label;
        }

        /// <summary>Two smaller cards under the main quest: the errand of the last town and a secret quest.</summary>
        static void BuildQuests(GameObject host, Transform safe, Font font)
        {
            QuestDirector.Card QuestCard(string name, float y, Color color)
            {
                var card = Graphic(safe, name, cardSprite, color);
                AnchorBox(card.rectTransform, new Vector2(0f, 1f), new Vector2(16f, y), new Vector2(660f, 58f));
                var icon = Graphic(card.transform, "Icon", null, Color.white);
                icon.preserveAspect = true;
                Place(icon.gameObject, card.transform, new Vector2(0.05f, 0.5f), new Vector2(46f, 46f));
                var label = Text(card.transform, "Text", "", 25, TextAnchor.MiddleLeft, font);
                label.color = Cream;
                label.raycastTarget = icon.raycastTarget = card.raycastTarget = false;
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(66f, 0f);
                card.transform.SetAsFirstSibling();
                card.gameObject.SetActive(false);
                return new QuestDirector.Card { root = card.gameObject, icon = icon, text = label };
            }
            var director = host.AddComponent<QuestDirector>();
            host.AddComponent<RelicPowers>();
            director.box = host.GetComponent<DialogueBox>();
            director.errandCard = QuestCard("Errand", -372f, new Color(1f, 1f, 1f, 0.88f));
            director.secretCard = QuestCard("SecretQuest", -434f, new Color(0.86f, 0.72f, 1f, 0.92f));
            director.things = Array.ConvertAll(Enum.GetNames(typeof(QuestThingKind)), name => Icon("ICON_Quest_" + name));

            var root = new GameObject("PCK_Quest_Thing");
            var sprite = new GameObject("Icon").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(root.transform, false);
            sprite.sortingOrder = 5;
            AddRadiance(root.transform);
            root.AddComponent<QuestThing>().icon = sprite;
            director.thingPrefab = SavePrefab(root, "Assets/Prefabs/Pickups/PCK_Quest_Thing.prefab");
        }

        /// <summary>"Bicara" button above the joystick and the speech box over the bottom of the screen.</summary>
        static void BuildDialogue(GameObject host, Transform safe, Font font, FollowCamera camera)
        {
            var dialogue = host.AddComponent<DialogueBox>();
            dialogue.cameraRig = camera;
            dialogue.talkButton = Button(safe, "Talk", "Bicara", font, Color.white, greenSprite);
            Place(dialogue.talkButton.gameObject, safe, new Vector2(0.5f, 0.335f), new Vector2(620f, 112f));
            dialogue.talkLabel = dialogue.talkButton.GetComponentInChildren<Text>();
            dialogue.talkLabel.fontSize = 38;

            // The whole screen is one button: a tap anywhere goes on. Outside the safe area too, for the full-screen pictures.
            var panel = new GameObject("Dialogue", typeof(RectTransform), typeof(Image), typeof(Button));
            panel.transform.SetParent(safe.parent, false);
            Stretch(panel.GetComponent<RectTransform>());
            ApplyImage(panel.GetComponent<Image>(), whiteSprite, Image.Type.Simple, new Color(1f, 1f, 1f, 0f));
            dialogue.panel = panel;
            dialogue.advance = panel.GetComponent<Button>();
            dialogue.advance.transition = Selectable.Transition.None;
            // Memories: a painted picture (9:16) that always covers the screen.
            var picture = Graphic(panel.transform, "Picture", null, Color.white);
            Stretch(picture.rectTransform);
            var cover = picture.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 720f / 1280f;
            dialogue.picture = picture;
            var ribbon = Graphic(panel.transform, "Title", cardSprite, Color.white);
            Place(ribbon.gameObject, panel.transform, new Vector2(0.5f, 0.815f), new Vector2(940f, 96f));
            dialogue.titleRibbon = ribbon.gameObject;
            dialogue.titleText = Text(ribbon.transform, "Text", "", 40, TextAnchor.MiddleCenter, font);
            dialogue.titleText.fontStyle = FontStyle.Bold;
            dialogue.titleText.color = Gold;
            dialogue.titleText.raycastTarget = false;
            Stretch(dialogue.titleText.rectTransform);
            var pictureNames = new[] { "Opening", "Memory1", "Memory2", "Memory3", "Memory4", "Memory5", "Memory6", "Memory7", "Memory8", "Memory9", "Sorry", "Feast" };
            dialogue.pictures = Array.ConvertAll(pictureNames, name => new DialogueBox.Picture { name = name, sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Story/STORY_" + name + ".png") });
            var box = Graphic(panel.transform, "Box", panelSprite, Color.white);
            Place(box.gameObject, panel.transform, new Vector2(0.5f, 0.15f), new Vector2(1020f, 430f));
            var body = Text(box.transform, "Body", "", 42, TextAnchor.UpperLeft, font);
            body.color = Cream;
            body.raycastTarget = false;
            body.lineSpacing = 1.1f;
            Place(body.gameObject, box.transform, new Vector2(0.5f, 0.46f), new Vector2(900f, 270f));
            dialogue.bodyText = body;
            var plate = Graphic(box.transform, "NamePlate", tagSprite, Color.white);
            plate.color = AccentViolet;
            Place(plate.gameObject, box.transform, new Vector2(0.27f, 1f), new Vector2(440f, 84f));
            dialogue.namePlate = plate.gameObject;
            dialogue.nameText = Text(plate.transform, "Name", "", 40, TextAnchor.MiddleCenter, font);
            dialogue.nameText.fontStyle = FontStyle.Bold;
            dialogue.nameText.color = Gold;
            dialogue.nameText.raycastTarget = false;
            Stretch(dialogue.nameText.rectTransform);
            var next = Text(box.transform, "Next", "Ketuk  >", 32, TextAnchor.MiddleRight, font);
            next.fontStyle = FontStyle.Bold;
            next.color = Gold;
            next.raycastTarget = false;
            Place(next.gameObject, box.transform, new Vector2(0.84f, 0.13f), new Vector2(240f, 50f));
            next.gameObject.AddComponent<UiPulse>();
            dialogue.nextMark = next.gameObject;
            dialogue.skip = Button(box.transform, "Skip", "Lewati", font, Color.white, ghostSprite);
            Place(dialogue.skip.gameObject, box.transform, new Vector2(0.86f, 1.02f), new Vector2(230f, 84f));
            dialogue.skip.GetComponentInChildren<Text>().fontSize = 32;
            panel.SetActive(false);
            dialogue.talkButton.gameObject.SetActive(false);
        }

        /// <summary>Square icon image (keeps its aspect) centred on an anchor of its parent.</summary>
        static Image IconAt(Transform parent, string name, Sprite sprite, Vector2 anchor, float size)
        {
            var icon = Graphic(parent, name, sprite, Color.white);
            icon.preserveAspect = true;
            Place(icon.gameObject, parent, anchor, new Vector2(size, size));
            return icon;
        }

        /// <summary>Raycast-free sliced image (or simple, for the white sprite) used for HUD decoration.</summary>
        static Image Graphic(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            ApplyImage(image, sprite, sprite != null && sprite != whiteSprite && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple, color);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Anchors a rect to one corner of its parent with a pixel offset (to the rect's top-left) and size.</summary>
        static void AnchorBox(RectTransform rect, Vector2 corner, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = corner;
            rect.anchorMax = corner;
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            rect.localScale = Vector3.one;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}
