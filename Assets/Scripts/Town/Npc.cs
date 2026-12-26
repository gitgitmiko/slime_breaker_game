using System.Collections.Generic;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>A townsperson: greets the witch with a wave, turns to her when she is near and speaks through <see cref="DialogueBox"/>.</summary>
    public class Npc : MonoBehaviour
    {
        public static readonly List<Npc> Active = new List<Npc>();

        /// <summary>Close enough to talk.</summary>
        public const float TalkRange = 2.6f;
        const float GreetRange = 6f;

        public Animator animator;
        public HeroFace face;
        /// <summary>Cloth that takes the town's colour; its material name ends with this.</summary>
        public const string TintMaterial = "npc_tint";

        public TownPerson Person { get; private set; }
        public bool IsLeader => Person != null && Person.model == NpcModel.Leader;
        public bool Talking { get; private set; }
        /// <summary>At the feast: keeps its place and direction.</summary>
        public bool Seated { get; set; }
        /// <summary>Gold mark over a leader who has something to say, blue over somebody with an errand.</summary>
        public GameObject questMark;

        Quaternion home;
        bool greeted;

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public void Setup(TownPerson person, Color cloth)
        {
            Person = person;
            home = transform.rotation;
            var renderer = GetComponentInChildren<SkinnedMeshRenderer>();
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (!materials[i].name.ToLowerInvariant().Contains(TintMaterial))
                    continue;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", cloth);
                block.SetColor("_EmissionColor", cloth * 0.12f);
                renderer.SetPropertyBlock(block, i);
            }
        }

        void Update()
        {
            var hero = PlayerHealth.Instance;
            if (hero == null)
                return;
            Vector3 to = hero.transform.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (questMark != null)
            {
                bool waits = !Seated && !Talking && Person != null && StageManager.Instance != null && (IsLeader
                    ? StoryDirector.Instance != null && StoryDirector.Instance.LeaderWaits(StageManager.Instance.Floor)
                    : QuestDirector.Instance != null && QuestDirector.Instance.Offers(this));
                questMark.SetActive(waits);
                questMark.transform.localPosition = new Vector3(0f, 2.05f + 0.08f * Mathf.Sin(Time.time * 4f), 0f);
                questMark.transform.Rotate(0f, 90f * Time.deltaTime, 0f);
            }
            if (Seated)
                return;
            var facing = home;
            if (Talking && Camera.main != null)
            {
                // Between the witch and the camera, so the player sees the face.
                Vector3 toCamera = Camera.main.transform.position - transform.position;
                toCamera.y = 0f;
                facing = Quaternion.LookRotation(to.normalized * 0.35f + toCamera.normalized, Vector3.up);
            }
            else if (distance < GreetRange && distance > 0.1f)
                facing = Quaternion.LookRotation(to, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-6f * Time.deltaTime));
            if (!greeted && distance < GreetRange)
            {
                greeted = true;
                animator.SetTrigger("Wave");
                face.Show(EyeShape.Happy, MouthShape.Happy);
                Invoke(nameof(Relax), 1.6f);
            }
            else if (distance > GreetRange * 2f)
                greeted = false;
        }

        void Relax()
        {
            if (!Talking)
                face.Show(EyeShape.Open, MouthShape.Smile);
        }

        public void SetTalking(bool on)
        {
            Talking = on;
            animator.SetBool("Talking", on);
            face.Show(EyeShape.Open, MouthShape.Smile);
        }

        /// <summary>Mouth for the letter being typed; anything but a vowel closes it.</summary>
        public void Say(char letter) => face.Show(EyeShape.Open, MouthFor(letter));

        public static MouthShape MouthFor(char letter) => char.ToLowerInvariant(letter) switch
        {
            'a' => MouthShape.A,
            'i' => MouthShape.I,
            'u' => MouthShape.U,
            'e' => MouthShape.E,
            'o' => MouthShape.O,
            _ => MouthShape.Smile
        };

        /// <summary>The nearest person the hero can talk to, or null.</summary>
        public static Npc Near(Vector3 position)
        {
            Npc best = null;
            float reach = TalkRange * TalkRange;
            foreach (var npc in Active)
            {
                float distance = (npc.transform.position - position).sqrMagnitude;
                if (distance >= reach)
                    continue;
                reach = distance;
                best = npc;
            }
            return best;
        }
    }
}
