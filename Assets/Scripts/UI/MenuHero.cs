using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Matches the menu witch's face to her animation: a calm smile, and a beaming one while she waves.</summary>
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
            bool greeting = state.IsName("Wave") && state.normalizedTime > 0.2f && state.normalizedTime < 0.8f;
            if (!greeting)
                face.Show(EyeShape.Open, MouthShape.Smile);
            else
                face.Show(state.normalizedTime > 0.35f && state.normalizedTime < 0.6f ? EyeShape.Happy : EyeShape.Open, MouthShape.Happy);
        }
    }
}
