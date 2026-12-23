using UnityEngine;

namespace LxHdCode
{
    // JapaneseSun.OnEnable uses a linear, incremental, speed-based local Z rotation.
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomSunRays")]
public sealed class ChamberSolarBeams : MonoBehaviour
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
