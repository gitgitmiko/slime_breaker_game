using System;
using System.Collections;
using UnityEngine;

namespace SlimeBreaker
{
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }

        public int Current { get; private set; }
        public int Max { get; private set; }
        public bool IsDead { get; private set; }
        /// <summary>Lives left this run (<see cref="RunRules.HeroLives"/> at the start).</summary>
        public int Lives { get; private set; } = RunRules.HeroLives;
        public event Action Changed;
        /// <summary>Light bubble shown while the respawn immunity lasts.</summary>
        public Renderer shield;
        /// <summary>Raised when HP hits zero but a life was left: the hero falls, then gets back up with full HP.</summary>
        public event Action LifeLost;

        /// <summary>A hit got through.</summary>
        public event Action Hurt;

        /// <summary>Lifesteal shown so far as green numbers over the hero.</summary>
        public int ShownLifesteal { get; private set; }

        float invulnerableFor;
        float shieldFor;
        Renderer[] look;
        int pendingSteal;
        float stealFlush;
        float chillUntil;
        float chillFactor = 1f;
        Animator animator;

        void Awake()
        {
            Instance = this;
            animator = GetComponentInChildren<Animator>();
            var stats = GameFlowController.Instance != null ? GameFlowController.Instance.Stats : null;
            Max = stats != null ? stats.TotalMaxHealth : 100;
            Current = Max;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (invulnerableFor > 0f)
                invulnerableFor -= Time.deltaTime;
            if (shieldFor > 0f)
                TickShield();
            if (pendingSteal > 0)
            {
                stealFlush -= Time.unscaledDeltaTime;
                if (stealFlush <= 0f)
                    FlushLifesteal();
            }
        }

        /// <summary>Heals from lifesteal and batches the amount into one green number over the hero's head.</summary>
        /// <summary>Plays a one-shot hero animation (Cast, Victory) if the controller has that trigger.</summary>
        public bool Emote(string trigger)
        {
            if (animator == null || IsDead || animator.runtimeAnimatorController == null)
                return false;
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == trigger && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(trigger);
                    LastEmote = trigger;
                    return true;
                }
            }
            return false;
        }

        public string LastEmote { get; private set; }

        public void Lifesteal(int amount)
        {
            int before = Current;
            Heal(amount);
            int healed = Current - before;
            if (healed <= 0)
                return;
            if (pendingSteal == 0)
                stealFlush = 0.25f;
            pendingSteal += healed;
        }

        void FlushLifesteal()
        {
            if (pendingSteal <= 0)
                return;
            DamagePopup.Show(transform.position + Vector3.up * 1.75f, pendingSteal, DamagePopup.Kind.Heal);
            ShownLifesteal += pendingSteal;
            pendingSteal = 0;
        }

        public bool IsInvulnerable => invulnerableFor > 0f || IsDead;
        public float MoveScale => Time.time < chillUntil ? chillFactor : 1f;

        public void GiveInvulnerability(float seconds)
        {
            if (seconds > invulnerableFor)
                invulnerableFor = seconds;
        }

        public void SetMaxHealth(int max, int heal)
        {
            Max = Mathf.Max(1, max);
            Current = Mathf.Min(Max, Current + Mathf.Max(0, heal));
            Changed?.Invoke();
        }

        public void Restore(int hp)
        {
            Max = GameFlowController.Instance != null && GameFlowController.Instance.Stats != null
                ? Mathf.Max(1, GameFlowController.Instance.Stats.TotalMaxHealth)
                : Mathf.Max(1, Max);
            Current = Mathf.Clamp(hp, 1, Max);
            IsDead = false;
            Changed?.Invoke();
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0 || Current >= Max)
                return;
            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke();
        }

        public void Chill(float factor, float seconds)
        {
            if (IsDead || seconds <= 0f)
                return;
            factor = Mathf.Clamp(factor, 0.2f, 1f);
            if (Time.time >= chillUntil || factor < chillFactor)
                chillFactor = factor;
            chillUntil = Mathf.Max(chillUntil, Time.time + seconds);
        }

        public void TakeDamage(int amount, string hitSound = "playerhit")
        {
            if (IsInvulnerable || amount <= 0)
                return;
            if (RelicPowers.Instance != null && RelicPowers.Instance.Block())
            {
                GiveInvulnerability(0.6f);
                return;
            }
            Hurt?.Invoke();
            var stats = GameFlowController.Instance != null ? GameFlowController.Instance.Stats : null;
            if (stats != null && stats.TotalDamageReduction > 0f)
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * (1f - stats.TotalDamageReduction)));
            Current = Mathf.Max(0, Current - amount);
            DamagePopup.Show(transform.position + Vector3.up * 1.35f, amount, DamagePopup.Kind.Hero);
            Changed?.Invoke();
            if (animator != null)
                animator.SetTrigger("Hit");
            AudioService.Instance?.Play(hitSound);
            VfxPlayer.Instance?.Play("playerhit", transform.position + Vector3.up * 0.8f);
            var camera = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            if (camera != null)
                camera.Shake(0.18f);
            GiveInvulnerability(0.35f);
            if (Current <= 0)
                LoseLife();
        }

        void LoseLife()
        {
            bool caught = RelicPowers.Instance != null && RelicPowers.Instance.Catch();
            if (!caught)
                Lives = Mathf.Max(0, Lives - 1);
            IsDead = true;
            Changed?.Invoke();
            Fall();
            if (Lives > 0)
            {
                if (!caught)
                    LifeLost?.Invoke();
                StartCoroutine(GetUp());
                return;
            }
            GameFlowController.Instance?.OutOfLives();
        }

        /// <summary>She turns to the player and drops down while the camera moves in.</summary>
        void Fall()
        {
            var rig = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            if (rig != null)
            {
                Vector3 toCamera = rig.transform.position - transform.position;
                toCamera.y = 0f;
                transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
                if (!rig.IsFocusing)
                    rig.Focus(transform, RunRules.DownSeconds, FollowCamera.CloseUpOffset, 0.6f);
            }
            if (animator != null)
            {
                // Losing the last life freezes the game; the fall still plays behind the choice that opens.
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.SetTrigger("Death");
            }
            AudioService.Instance?.Play("lifelost");
            VfxPlayer.Instance?.Play("death", transform.position + Vector3.up * 0.8f, new Color(1f, 0.4f, 0.5f));
        }

        /// <summary>Back on its feet after a continue: full HP, every life back, a moment of invulnerability.</summary>
        public void Revive()
        {
            Lives = RunRules.HeroLives;
            Respawn();
        }

        IEnumerator GetUp()
        {
            yield return new WaitForSeconds(RunRules.DownSeconds);
            Respawn();
        }

        void Respawn()
        {
            IsDead = false;
            Current = Max;
            chillUntil = 0f;
            invulnerableFor = shieldFor = RunRules.ReviveInvulnerability;
            if (animator != null)
            {
                animator.updateMode = AnimatorUpdateMode.Normal;
                animator.Rebind();
                animator.Update(0f);
            }
            look = GetComponentsInChildren<Renderer>(true);
            AudioService.Instance?.Play("revive");
            VfxPlayer.Instance?.Play("levelup", transform.position + Vector3.up * 0.6f);
            Changed?.Invoke();
        }

        /// <summary>The hero blinks inside a column of light until she can be hurt again.</summary>
        void TickShield()
        {
            shieldFor -= Time.deltaTime;
            bool on = shieldFor > 0f;
            bool hidden = on && Mathf.Repeat(shieldFor, 0.24f) < 0.08f;
            foreach (var part in look)
            {
                if (part != null && part != shield && !(part is ParticleSystemRenderer))
                    part.forceRenderingOff = hidden;
            }
            if (shield != null)
                shield.enabled = on;
        }

        public void RestoreLives(int lives)
        {
            Lives = lives > 0 ? Mathf.Min(lives, RunRules.HeroLives) : RunRules.HeroLives;
            Changed?.Invoke();
        }
    }
}
