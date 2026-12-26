using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Matches the menu witch's face to her animation: a calm smile, a beaming one while she waves or laughs.</summary>
    [RequireComponent(typeof(HeroFace))]
    public class MenuHero : MonoBehaviour
    {
        HeroFace face;
        Animator animator;

        void Awake()
        {
            face = GetComponent<HeroFace>();
            animator = GetComponentInChildren<Animator>();
        }

        void Update()
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            float t = state.normalizedTime;
            if (state.IsName("Wave") && t > 0.2f && t < 0.8f)
                face.Show(t > 0.35f && t < 0.6f ? EyeShape.Happy : EyeShape.Open, MouthShape.Happy);
            else if (state.IsName("Laugh") && t > 0.12f && t < 0.88f)
                face.Show(EyeShape.Happy, MouthShape.Happy);
            else if (state.IsName("Look") && t > 0.15f && t < 0.7f)
                face.Show(EyeShape.Surprised, MouthShape.O);
            else
                face.Show(EyeShape.Open, MouthShape.Smile);
        }
    }
}
