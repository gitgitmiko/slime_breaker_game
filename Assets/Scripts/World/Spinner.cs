using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>Turns its object at a steady pace (windmill sails).</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 0f, 24f);

        void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
