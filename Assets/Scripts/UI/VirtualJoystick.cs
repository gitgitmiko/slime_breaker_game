using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimeBreaker
{
    /// <summary>
    /// One-thumb control over the lower part of the screen: hold and drag to walk, a quick tap or flick to dash.
    /// Floating (default): the base jumps to wherever the thumb lands, follows it past the rim and returns on release.
    /// Fixed (Settings): only a touch on the base steers; taps and flicks work everywhere.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>A touch shorter than this is a tap or flick, not a walk.</summary>
        public const float FlickSeconds = 0.2f;

        public RectTransform background;
        public RectTransform handle;
        public float radius = 90f;
        /// <summary>Thumb travel (canvas units) that turns a tap into a flick with its own direction.</summary>
        public float flickDistance = 30f;
        public Vector2 Direction { get; private set; }
        public bool Held { get; private set; }
        /// <summary>Quick tap (zero) or flick (its direction on the screen).</summary>
        public event Action<Vector2> Flicked;

        /// <summary>Extra grab margin around the base in fixed mode, in canvas units.</summary>
        public float fixedGrabMargin = 40f;

        const int NoPointer = int.MinValue;

        // Anchored (not local) so the rest spot survives canvas scaling and safe-area layout.
        Vector2 restPosition;
        bool hasRest;
        int steering = NoPointer;
        Vector2 pressedAt;
        float pressedTime;

        bool Free => ControlSettings.FreeJoystick;

        void Awake()
        {
            StoreRest();
        }

        void StoreRest()
        {
            if (hasRest)
                return;
            restPosition = background.anchoredPosition;
            hasRest = true;
        }

        RectTransform Zone => (RectTransform)transform;

        public void OnPointerDown(PointerEventData eventData)
        {
            StoreRest();
            // A second finger while the thumb is steering: dash the way the hero is walking.
            if (steering != NoPointer)
            {
                Flicked?.Invoke(Vector2.zero);
                return;
            }
            pressedAt = eventData.position;
            pressedTime = Time.unscaledTime;
            if (Free)
            {
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(Zone, eventData.position, eventData.pressEventCamera, out var world))
                    background.position = world;
            }
            else
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out var onBase))
                    return;
                float grab = Mathf.Max(background.rect.width, background.rect.height) * 0.5f + fixedGrabMargin;
                if ((onBase - background.rect.center).magnitude > grab)
                    return;
            }
            steering = eventData.pointerId;
            Held = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (steering != eventData.pointerId)
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out var local))
                return;
            // Local point is relative to the base's pivot, so the base centre is the stick's origin.
            Vector2 offset = local - background.rect.center;
            if (Free && offset.magnitude > radius)
            {
                // Drag the base along so the stick never "sticks" at the rim.
                Vector2 excess = offset - offset.normalized * radius;
                background.localPosition += (Vector3)excess;
                offset -= excess;
            }
            var clamped = Vector2.ClampMagnitude(offset, radius);
            handle.anchoredPosition = clamped;
            Direction = clamped / Mathf.Max(1f, radius);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // Second fingers have already dashed on touch-down.
            if (steering != NoPointer && steering != eventData.pointerId)
                return;
            steering = NoPointer;
            Held = false;
            Direction = Vector2.zero;
            handle.anchoredPosition = Vector2.zero;
            background.anchoredPosition = restPosition;
            if (Time.unscaledTime - pressedTime > FlickSeconds)
                return;
            Vector2 travel = (eventData.position - pressedAt) / Mathf.Max(0.01f, Zone.lossyScale.x);
            Flicked?.Invoke(travel.magnitude >= flickDistance ? travel.normalized : Vector2.zero);
        }
    }
}
