using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimeBreaker
{
    /// <summary>
    /// Direction pad at the bottom of the screen: hold and drag to walk, swipe it to dash that way. Only touches that
    /// start on the pad count (its own rect is the grab area); the rest of the screen belongs to <see cref="CameraDragZone"/>.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>A drag let go within this time is a swipe, not a walk.</summary>
        public const float FlickSeconds = 0.25f;

        public RectTransform background;
        public RectTransform handle;
        public float radius = 90f;
        /// <summary>Thumb travel (canvas units) a swipe needs.</summary>
        public float flickDistance = 30f;
        public Vector2 Direction { get; private set; }
        public bool Held { get; private set; }
        /// <summary>Quick swipe, with its direction on the screen.</summary>
        public event Action<Vector2> Flicked;

        int steering;
        Vector2 pressedAt;
        float pressedTime;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Held)
                return;
            pressedAt = eventData.position;
            pressedTime = Time.unscaledTime;
            steering = eventData.pointerId;
            Held = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!Held || steering != eventData.pointerId)
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out var local))
                return;
            // Local point is relative to the base's pivot, so the base centre is the stick's origin.
            var clamped = Vector2.ClampMagnitude(local - background.rect.center, radius);
            handle.anchoredPosition = clamped;
            Direction = clamped / Mathf.Max(1f, radius);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!Held || steering != eventData.pointerId)
                return;
            Held = false;
            Direction = Vector2.zero;
            handle.anchoredPosition = Vector2.zero;
            if (Time.unscaledTime - pressedTime > FlickSeconds)
                return;
            Vector2 travel = (eventData.position - pressedAt) / Mathf.Max(0.01f, transform.lossyScale.x);
            if (travel.magnitude >= flickDistance)
                Flicked?.Invoke(travel.normalized);
        }
    }
}
