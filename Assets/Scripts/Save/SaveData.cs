using System;

namespace SlimeBreaker
{
    [Serializable]
    public class SaveData
    {
        public int schemaVersion = 1;
        public int gold;
        public int damageRank;
        public int healthRank;
        public int speedRank;
        public float bestRunTime;
        /// <summary>0 = Low, 1 = Medium, 2 = High. Default Medium for new installs.</summary>
        public int graphicsLevel = 1;
        /// <summary>False = 30 FPS (default, kinder to the battery); true = 60 FPS. Independent of the graphics level.</summary>
        public bool fps60;
        /// <summary>False = floating joystick (default since the portrait layout); true = fixed in place.</summary>
        public bool fixedJoystick;
        /// <summary>Dashes done so far, up to the number that makes the control hint disappear.</summary>
        public int dashHints;
        /// <summary>False = normal camera drag (default); true = inverted (the world follows the finger).</summary>
        public bool invertCamera;
        /// <summary>Music volume 0..1 (BGM). Default full; the mix itself is already balanced.</summary>
        public float musicLevel = 1f;
        /// <summary>Game sound volume 0..1 (effects and ambience).</summary>
        public float sfxLevel = 1f;
        /// <summary>Highest number of stage bosses (floors 10, 20, ...) beaten on any run; they stand behind the hero in the menu.</summary>
        public int bossesDefeated;
        /// <summary>Furthest floor reached on any run; the menu arena shows that floor's biome.</summary>
        public int highestFloor = 1;
    }
}
