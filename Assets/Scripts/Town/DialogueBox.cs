using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeBreaker
{
    /// <summary>
    /// Plays a <see cref="StoryScene"/>: the text types itself with moving lips and a soft voice per speaker, over the world or over
    /// a full-screen picture. A tap completes the line, the next one goes on. Also shows the "Bicara" button beside townspeople.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        const float LettersPerSecond = 38f;
        static readonly Vector3 CameraOffset = new Vector3(0f, 2.2f, -5.2f);
        /// <summary>Camera angles to try, away from the line hero to townsperson.</summary>
        static readonly float[] SideAngles = { 58f, -58f, 40f, -40f, 80f, -80f };

        [Serializable]
        public class Picture
        {
            public string name;
            public Sprite sprite;
        }

        public Button talkButton;
        public Text talkLabel;
        public GameObject panel;
        /// <summary>Covers the screen while talking; any tap advances.</summary>
        public Button advance;
        public Button skip;
        public GameObject namePlate;
        public Text nameText;
        public Text bodyText;
        public GameObject nextMark;
        public Image picture;
        public GameObject titleRibbon;
        public Text titleText;
        public Picture[] pictures;
        public FollowCamera cameraRig;

        /// <summary>A line begins; the story moves the camera with it.</summary>
        public event Action<string> LineStarted;

        public StoryScene Scene { get; private set; }
        /// <summary>The townsperson of the current talk, null in story scenes without one.</summary>
        public Npc Speaker { get; private set; }
        public bool Open => Scene != null;
        public bool LineDone => Open && shown >= Line.Length;
        /// <summary>People who speak under their own name in the current scene.</summary>
        public readonly List<Npc> cast = new List<Npc>();

        string Line => Scene.lines[line].text;
        string Who => Scene.lines[line].who;

        Action done;
        Transform subject;
        HeroFace heroFace;
        Npc voiceOf;
        int line;
        float typed;
        int shown;
        float voice;
        float nextVoice;
        float opened;

        void Start()
        {
            talkButton.onClick.AddListener(TalkToNearest);
            advance.onClick.AddListener(Advance);
            skip.onClick.AddListener(End);
            panel.SetActive(false);
            talkButton.gameObject.SetActive(false);
        }

        void TalkToNearest()
        {
            var hero = PlayerHealth.Instance;
            var npc = hero != null ? Npc.Near(hero.transform.position) : null;
            if (npc != null)
                Begin(npc);
        }

        /// <summary>Talk to a townsperson: the story decides what a leader says, everybody else chats.</summary>
        public void Begin(Npc npc)
        {
            Action after = null;
            var director = StoryDirector.Instance;
            var scene = director != null ? director.SceneFor(npc, out after) : npc.Person.Chat();
            Play(scene, npc, after);
        }

        /// <summary>Starts a scene; false when the game is in no state to listen. <paramref name="after"/> runs when it ends or is skipped.</summary>
        public bool Play(StoryScene scene, Npc npc = null, Action after = null)
        {
            var flow = GameFlowController.Instance;
            if (Open || flow == null || !flow.BeginDialogue())
                return false;
            Scene = scene;
            Speaker = npc;
            done = after;
            line = 0;
            opened = Time.unscaledTime;
            if (npc != null)
                cast.Add(npc);
            if (heroFace == null)
                heroFace = PlayerHealth.Instance.GetComponentInChildren<HeroFace>();
            AudioService.Instance?.Play("ui");
            panel.SetActive(true);
            var art = scene.picture != null ? Array.Find(pictures, p => p.name == scene.picture) : null;
            picture.gameObject.SetActive(art != null);
            if (art != null)
                picture.sprite = art.sprite;
            titleRibbon.SetActive(scene.title != null);
            titleText.text = scene.title;
            // Over a picture the title sits at the very top; in the world it stays below the bars.
            var ribbon = (RectTransform)titleRibbon.transform;
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, art != null ? 0.925f : 0.815f);
            // A chat of a line or two needs no way out.
            skip.gameObject.SetActive(scene.lines.Length > 3);
            if (npc != null)
                Frame(npc);
            ShowLine();
            return true;
        }

        /// <summary>Seen from the side, so neither hides the other: the angle nearest to the player's own view that no wall blocks.</summary>
        void Frame(Npc npc)
        {
            var hero = PlayerHealth.Instance.transform;
            Vector3 to = npc.transform.position - hero.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f)
                to = Vector3.forward;
            hero.rotation = Quaternion.LookRotation(to, Vector3.up);
            if (subject == null)
                subject = new GameObject("DialogueSubject").transform;
            subject.position = Vector3.Lerp(npc.transform.position, hero.position, 0.32f);
            float along = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float best = along + SideAngles[0];
            float cost = float.MaxValue;
            foreach (float side in SideAngles)
            {
                float yaw = along + side;
                Vector3 eye = subject.position + Quaternion.Euler(0f, yaw, 0f) * CameraOffset;
                bool blocked = Physics.CheckSphere(eye, 0.5f, Obstacles.Mask) || Obstacles.Blocked(npc.transform.position + Vector3.up * 1.6f, eye);
                float turn = Mathf.Abs(Mathf.DeltaAngle(cameraRig.Yaw, yaw)) + (blocked ? 1000f : 0f);
                if (turn >= cost)
                    continue;
                cost = turn;
                best = yaw;
            }
            cameraRig.Focus(subject, float.MaxValue, CameraOffset, 0.25f, best);
        }

        void ShowLine()
        {
            typed = 0f;
            shown = 0;
            bodyText.text = string.Empty;
            nextMark.SetActive(false);
            string name = NameOf(Who);
            namePlate.SetActive(name != null);
            nameText.text = name;
            bodyText.fontStyle = Who == Story.Narrator ? FontStyle.Italic : FontStyle.Normal;
            Hush();
            voiceOf = Who == Story.Leader ? Speaker : cast.Find(npc => npc.Person.name == name);
            if (voiceOf != null)
                voiceOf.SetTalking(true);
            voice = VoiceOf(Who);
            LineStarted?.Invoke(Who);
        }

        void Hush()
        {
            if (voiceOf != null)
                voiceOf.SetTalking(false);
            voiceOf = null;
            if (heroFace != null)
                heroFace.Show(EyeShape.Open, MouthShape.Smile);
        }

        /// <summary>Name on the plate, null for the narrator.</summary>
        string NameOf(string who) => who switch
        {
            Story.Witch => StoryDirector.WitchName,
            Story.Leader => Speaker.Person.name,
            Story.Bao => "Bao",
            Story.King => "Raja Pangsit",
            Story.Voice => "???",
            Story.Narrator => null,
            _ => who
        };

        /// <summary>Pitch of a speaker, 0 for silence: children high, the big ones low.</summary>
        float VoiceOf(string who)
        {
            if (who == Story.Narrator)
                return 0f;
            if (who == Story.Witch)
                return 1.25f;
            if (who == Story.Bao)
                return 1.75f;
            if (who == Story.Voice)
                return 1.45f;
            if (voiceOf == null)
                return 0.8f;
            return voiceOf.Person.model switch
            {
                NpcModel.Boy => 1.45f,
                NpcModel.Girl => 1.55f,
                NpcModel.Guard => 0.85f,
                NpcModel.Worker => 0.8f,
                NpcModel.Grandma => 1.15f,
                _ => 0.82f + voiceOf.Person.name.Length % 5 * 0.08f
            };
        }

        public void Advance()
        {
            if (!Open)
                return;
            if (!LineDone)
            {
                typed = Line.Length;
                return;
            }
            AudioService.Instance?.Play("ui");
            line++;
            if (line < Scene.lines.Length)
                ShowLine();
            else
                End();
        }

        public void End()
        {
            if (!Open)
                return;
            Hush();
            Scene = null;
            Speaker = null;
            cast.Clear();
            panel.SetActive(false);
            cameraRig.EndFocus();
            GameFlowController.Instance?.EndDialogue();
            var after = done;
            done = null;
            after?.Invoke();
        }

        void Update()
        {
            var hero = PlayerHealth.Instance;
            var near = !Open && GameFlowController.IsPlaying && hero != null ? Npc.Near(hero.transform.position) : null;
            if (talkButton.gameObject.activeSelf != (near != null))
                talkButton.gameObject.SetActive(near != null);
            if (near != null)
                talkLabel.text = "Bicara: " + near.Person.name;
            if (!Open)
                return;
            if (picture.gameObject.activeSelf)
            {
                // A slow push into the picture keeps it alive.
                float age = Time.unscaledTime - opened;
                picture.color = new Color(1f, 1f, 1f, Mathf.Clamp01(age / 0.6f));
                picture.rectTransform.localScale = Vector3.one * (1f + 0.08f * (1f - Mathf.Exp(-age / 25f)));
            }
            if (Speaker != null)
                TurnHero(hero.transform);
            if (LineDone)
                return;
            typed += LettersPerSecond * Time.unscaledDeltaTime;
            int count = Mathf.Min(Line.Length, Mathf.FloorToInt(typed));
            if (count == shown)
                return;
            shown = count;
            bodyText.text = Line.Substring(0, shown);
            if (Time.unscaledTime >= nextVoice && voice > 0f)
            {
                // The lips and the voice follow about nine syllables a second, not every letter.
                nextVoice = Time.unscaledTime + 0.11f;
                char letter = Line[shown - 1];
                Say(letter);
                if (char.IsLetter(letter))
                    AudioService.Instance?.Play("talk", 1f, voice);
            }
            if (LineDone)
            {
                Say(' ');
                nextMark.SetActive(true);
            }
        }

        void Say(char letter)
        {
            if (voiceOf != null)
                voiceOf.Say(letter);
            else if (Who == Story.Witch && heroFace != null)
                heroFace.Show(EyeShape.Open, Npc.MouthFor(letter));
        }

        /// <summary>She looks at who she talks to, and half toward the camera while she speaks herself.</summary>
        void TurnHero(Transform hero)
        {
            Vector3 to = Speaker.transform.position - hero.position;
            if (Who == Story.Witch)
                to = to.normalized * 0.45f + (cameraRig.transform.position - hero.position).normalized;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                hero.rotation = Quaternion.Slerp(hero.rotation, Quaternion.LookRotation(to, Vector3.up), 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
        }
    }
}
