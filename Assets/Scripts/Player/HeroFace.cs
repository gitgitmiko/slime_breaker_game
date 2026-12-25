using System;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Cells of TEX_Hero_Eyes, in the order of EYES in build_hero_face.py.</summary>
    public enum EyeShape { Open, Half, Closed, Happy, Surprised, Angry, Sad, Wink }

    /// <summary>Cells of TEX_Hero_Mouth, in the order of MOUTHS in build_hero_face.py (A-I-U-E-O are for speech).</summary>
    public enum MouthShape { Smile, Happy, A, I, U, E, O, Sad }

    /// <summary>The witch's painted face: picks an expression from the two 4 x 2 atlases and blinks by itself.</summary>
    public class HeroFace : MonoBehaviour
    {
        const float LidTime = 0.045f;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public EyeShape Eyes { get; private set; }
        public MouthShape Mouth { get; private set; }
        /// <summary>What the eyes show right now, blink included.</summary>
        public EyeShape VisibleEyes { get; private set; }

        Material[] materials;
        Material eyes;
        Material mouth;
        float blinkAt;

        void Awake()
        {
            var body = GetComponentInChildren<SkinnedMeshRenderer>();
            materials = body.materials;     // own copies, so other witches keep their own expression
            eyes = Array.Find(materials, m => m.name.StartsWith("MAT_hero_face_a", StringComparison.OrdinalIgnoreCase));
            mouth = Array.Find(materials, m => m.name.StartsWith("MAT_hero_face_b", StringComparison.OrdinalIgnoreCase));
            blinkAt = Time.time + UnityEngine.Random.Range(1f, 3f);
        }

        void OnDestroy()
        {
            foreach (var material in materials)
                Destroy(material);
        }

        public void Show(EyeShape eyeShape, MouthShape mouthShape)
        {
            Eyes = eyeShape;
            Mouth = mouthShape;
            SetCell(mouth, (int)mouthShape);
        }

        void Update()
        {
            VisibleEyes = Eyes;
            float t = Time.time - blinkAt;
            if (t >= 0f)
            {
                if (t > LidTime * 4f)
                    blinkAt = Time.time + UnityEngine.Random.Range(1.8f, 4.5f);
                else if (Eyes != EyeShape.Closed && Eyes != EyeShape.Happy && Eyes != EyeShape.Wink)
                    VisibleEyes = t < LidTime || t > LidTime * 3f ? EyeShape.Half : EyeShape.Closed;
            }
            SetCell(eyes, (int)VisibleEyes);
        }

        static void SetCell(Material material, int cell)
        {
            material.SetTextureOffset(BaseMap, new Vector2(cell % 4 * 0.25f, cell / 4 * -0.5f));
        }
    }
}
