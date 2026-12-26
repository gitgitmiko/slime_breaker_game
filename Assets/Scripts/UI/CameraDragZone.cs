using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimeBreaker
{
    /// <summary>Invisible touch zone behind the whole HUD: dragging anywhere but on the joystick or a button orbits the camera around the hero.</summary>
    public class CameraDragZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public FollowCamera cameraRig;
        /// <summary>Degrees of orbit per pixel dragged on a 1080 pixel wide screen; other sizes are scaled to it.</summary>
        public float degreesPerPixel = 0.16f;
        public float tiltDegreesPerPixel = 0.12f;

        public bool Dragging { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            Dragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!Dragging || Time.timeScale <= 0f)
                return;
            var rig = cameraRig != null ? cameraRig : (Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null);
            if (rig == null || rig.IsFocusing || ControlSettings.FixedCamera)
                return;
            // Normal: drag right turns the view right, drag up looks up (camera drops toward the ground).
            // Inverted (Settings): the world follows the finger, so both signs flip.
            float sign = ControlSettings.InvertCamera ? -1f : 1f;
            Vector2 drag = eventData.delta * (sign * 1080f / Mathf.Max(1, Screen.width));
            rig.Rotate(drag.x * degreesPerPixel);
            rig.Tilt(-drag.y * tiltDegreesPerPixel);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Dragging = false;
        }
    }
}
