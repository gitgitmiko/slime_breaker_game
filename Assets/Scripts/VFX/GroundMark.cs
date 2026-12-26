using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Flat sign on the ground: attack warnings that fill up until the hit lands, the rune where a slime is about to
    /// appear, and burning or wet patches. Sprites come from VfxPlayer (Kenney particle pack).
    /// </summary>
    public class GroundMark : MonoBehaviour
    {
        const float Height = 0.05f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock block;

        Renderer edge;
        Renderer fill;
        Color color;
        float duration;
        float age;
        float spin;
        bool line;
        bool patch;

        /// <summary>Warning circle: the rim shows the area, the inside fills until the hit.</summary>
        public static GroundMark Circle(Vector3 centre, float radius, float seconds, Color color)
        {
            var sprites = VfxPlayer.Instance;
            var mark = Create("Mark", centre, seconds, color);
            mark.edge = Quad(mark.transform, sprites?.ringMaterial, radius * 2.2f, radius * 2.2f);
            mark.fill = Quad(mark.transform, sprites?.discMaterial, radius * 2f, radius * 2f);
            return mark;
        }

        /// <summary>Warning lane from <paramref name="start"/> along <paramref name="direction"/>.</summary>
        public static GroundMark Line(Vector3 start, Vector3 direction, float length, float width, float seconds, Color color)
        {
            var sprites = VfxPlayer.Instance;
            var mark = Create("Lane", start, seconds, color);
            mark.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            mark.line = true;
            mark.edge = Quad(mark.transform, sprites?.laneMaterial, width, length);
            mark.edge.transform.localPosition = new Vector3(0f, 0f, length * 0.5f);
            mark.fill = Quad(mark.transform, sprites?.laneMaterial, width, length);
            mark.length = length;
            return mark;
        }

        /// <summary>Turning rune where an enemy is about to appear.</summary>
        public static GroundMark Rune(Vector3 centre, float radius, float seconds, Color color)
        {
            var mark = Create("SpawnSign", centre, seconds, color);
            mark.edge = Quad(mark.transform, VfxPlayer.Instance?.runeMaterial, radius * 2.6f, radius * 2.6f);
            mark.fill = Quad(mark.transform, VfxPlayer.Instance?.discMaterial, radius * 1.6f, radius * 1.6f);
            mark.spin = 160f;
            return mark;
        }

        /// <summary>Scorched or wet patch that fades out over its life.</summary>
        public static GroundMark Patch(Vector3 centre, float radius, float seconds, Color color)
        {
            var mark = Create("Patch", centre, seconds, color);
            mark.edge = Quad(mark.transform, VfxPlayer.Instance?.scorchMaterial, radius * 2.6f, radius * 2.6f);
            mark.edge.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            mark.patch = true;
            return mark;
        }

        float length;

        static GroundMark Create(string name, Vector3 centre, float seconds, Color color)
        {
            var mark = new GameObject(name).AddComponent<GroundMark>();
            mark.transform.position = new Vector3(centre.x, Height, centre.z);
            mark.duration = Mathf.Max(0.05f, seconds);
            mark.color = color;
            return mark;
        }

        static Renderer Quad(Transform parent, Material material, float width, float depth)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(width, depth, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.enabled = material != null;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, Color.clear);
            return renderer;
        }

        void Update()
        {
            if (!GameFlowController.IsPlaying)
                return;
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            if (patch)
            {
                Tint(edge, Alpha(Mathf.Min(1f, age * 6f) * Mathf.Min(1f, (1f - t) * 3f) * 0.85f));
            }
            else
            {
                Tint(edge, Alpha(Mathf.Min(1f, age * 8f) * (0.65f + 0.25f * Mathf.Sin(age * 16f))));
                Tint(fill, Alpha(0.12f + 0.33f * t));
                if (line)
                {
                    fill.transform.localScale = new Vector3(fill.transform.localScale.x, length * t, 1f);
                    fill.transform.localPosition = new Vector3(0f, 0f, length * t * 0.5f);
                }
                else
                {
                    fill.transform.localScale = new Vector3(1f, 1f, 1f) * (edge.transform.localScale.x * 0.9f * t);
                }
                if (spin != 0f)
                    edge.transform.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
            }
            if (age >= duration)
                Destroy(gameObject);
        }

        Color Alpha(float a) => new Color(color.r, color.g, color.b, a);

        static void Tint(Renderer renderer, Color value)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(BaseColor, value);
            renderer.SetPropertyBlock(block);
        }
    }
}
