using UnityEngine;
using UnityEngine.UI;

namespace SlimeBreaker
{
    /// <summary>
    /// "Bicara" button next to a townsperson and the speech box: the camera moves in, the text types itself with moving lips and
    /// a soft voice. A tap completes the line, the next one goes on.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        const float LettersPerSecond = 38f;
        static readonly Vector3 CameraOffset = new Vector3(0f, 2.2f, -5.2f);
        /// <summary>Camera angles to try, away from the line hero to townsperson.</summary>
        static readonly float[] SideAngles = { 58f, -58f, 40f, -40f, 80f, -80f };

        Transform subject;

        public Button talkButton;
        public Text talkLabel;
        public GameObject panel;
        /// <summary>Covers the screen while talking; any tap advances.</summary>
        public Button advance;
        public Text nameText;
        public Text bodyText;
        public GameObject nextMark;
        public FollowCamera cameraRig;

        public Npc Speaker { get; private set; }
        public bool Open => Speaker != null;
        public bool LineDone => Speaker != null && shown >= Line.Length;

        string Line => Speaker.Person.lines[line];
        int line;
        float typed;
        int shown;
        float voice;
        float nextVoice;

        void Start()
        {
            talkButton.onClick.AddListener(TalkToNearest);
            advance.onClick.AddListener(Advance);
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

        public void Begin(Npc npc)
        {
            var flow = GameFlowController.Instance;
            if (Open || flow == null || !flow.BeginDialogue())
                return;
            Speaker = npc;
            line = 0;
            // Everyone has a voice of their own: children high, the big ones low.
            voice = npc.Person.model switch
            {
                NpcModel.Boy => 1.45f,
                NpcModel.Girl => 1.55f,
                NpcModel.Guard => 0.85f,
                NpcModel.Worker => 0.8f,
                NpcModel.Grandma => 1.15f,
                _ => 0.9f + (npc.Person.name.Length % 5) * 0.08f
            };
            AudioService.Instance?.Play("ui");
            panel.SetActive(true);
            nameText.text = npc.Person.name;
            npc.SetTalking(true);
            Frame(npc);
            ShowLine();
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
            if (line < Speaker.Person.lines.Length)
                ShowLine();
            else
                End();
        }

        public void End()
        {
            if (!Open)
                return;
            Speaker.SetTalking(false);
            Speaker = null;
            panel.SetActive(false);
            cameraRig.EndFocus();
            GameFlowController.Instance?.EndDialogue();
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
            if (Speaker.Person == null || LineDone)
                return;
            typed += LettersPerSecond * Time.unscaledDeltaTime;
            int count = Mathf.Min(Line.Length, Mathf.FloorToInt(typed));
            if (count == shown)
                return;
            shown = count;
            bodyText.text = Line.Substring(0, shown);
            char letter = Line[shown - 1];
            if (Time.unscaledTime >= nextVoice)
            {
                // The lips and the voice follow about nine syllables a second, not every letter.
                nextVoice = Time.unscaledTime + 0.11f;
                Speaker.Say(letter);
                if (char.IsLetter(letter))
                    AudioService.Instance?.Play("talk", 1f, voice);
            }
            if (LineDone)
            {
                Speaker.Say(' ');
                nextMark.SetActive(true);
            }
        }
    }
}
