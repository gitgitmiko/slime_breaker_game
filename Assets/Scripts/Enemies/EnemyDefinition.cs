using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>How a slime attacks. Every style announces itself (body wind-up + mark on the ground) before it can hurt.</summary>
    public enum AttackStyle
    {
        /// <summary>Crouches, then jumps onto the spot where the hero stood.</summary>
        Leap,
        /// <summary>Takes aim, then rushes in a straight line.</summary>
        Charge,
        /// <summary>Heaves itself up and hits everything around it.</summary>
        Slam,
        /// <summary>Wanders at random, stops to shoot at the hero, wanders on.</summary>
        Shoot,
        /// <summary>Runs up to the hero, swells and blows itself up.</summary>
        Bomb
    }

    [CreateAssetMenu(fileName = "Enemy", menuName = "Slime Breaker/Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        public string displayName;
        public int maxHealth = 20;
        public float moveSpeed = 2.2f;
        public int contactDamage = 8;
        public float contactRange = 1.15f;
        public float contactCooldown = 0.7f;
        public int xp = 3;
        public bool isBoss;
        public AttackStyle style;
        public float incomingDamageScale = 1f;
        public BossKind bossKind;
        public Color tint = Color.white;
        /// <summary>Colour of the spawn sign, the attack marks and the minimap dot.</summary>
        public Color signColor = new Color(1f, 0.35f, 0.3f);
    }
}
