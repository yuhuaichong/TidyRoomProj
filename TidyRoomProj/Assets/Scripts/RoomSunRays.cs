using UnityEngine;

namespace TidyRoom
{
    // JapaneseSun.OnEnable uses a linear, incremental, speed-based local Z rotation.
    public sealed class RoomSunRays : MonoBehaviour
    {
        public Transform japaneseSunTransform;
        public float speed=15;
        void OnEnable()
        {
            if(japaneseSunTransform)japaneseSunTransform.localEulerAngles=Vector3.zero;
        }
        void Update()
        {
            if(japaneseSunTransform)japaneseSunTransform.Rotate(0,0,-speed*Time.deltaTime,Space.Self);
        }
    }
}
