using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// In the arena the camera looks down from behind, where the wide brim would hide the whole witch: the hat sits a little
    /// smaller and tipped forward there. The lobby shows it at full size.
    /// </summary>
    public class HatFit : MonoBehaviour
    {
        public float scale = 0.74f;
        public float tipForward = 24f;

        Transform hat;
        Quaternion written;

        void Awake()
        {
            hat = SkillController.FindDeep(transform, "Hat");
        }

        void LateUpdate()
        {
            // While the game is paused the Animator leaves the bone alone; tipping it again would add up.
            if (hat.localRotation == written)
                return;
            hat.localScale = Vector3.one * scale;
            hat.rotation = Quaternion.AngleAxis(tipForward, transform.right) * hat.rotation;
            written = hat.localRotation;
        }
    }
}
