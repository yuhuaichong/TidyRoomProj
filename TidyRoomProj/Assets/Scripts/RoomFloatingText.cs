using TMPro;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomFloatingText : MonoBehaviour
    {
        public WorldLabel TextField;
        TextMeshPro mesh;
        Vector3 origin;
        Color color;
        float started,duration;
        bool configured;
        public float Elapsed=>Time.time-started;
        static float Quad(float value){value=Mathf.Clamp01(value);return 1-(1-value)*(1-value);}
        public void Show(string message,Vector3 position,int layer,int order,float seconds=2)
        {
            TextField.Set(message);mesh=TextField.GetComponent<TextMeshPro>();mesh.sortingLayerID=layer;mesh.sortingOrder=order;
            color=mesh.color;origin=position;transform.position=position;duration=Mathf.Max(.0001f,seconds);started=Time.time;configured=true;Apply(0);
        }
        void Apply(float progress)
        {
            // The native SetEase<Sequence> is OutQuad; the inner scale/fade tweens also use OutQuad.
            float timeline=Quad(progress);
            transform.position=origin+Vector3.up*(.75f*timeline);
            transform.localScale=Vector3.one*Mathf.Lerp(.7f,1,Quad(timeline/.15f));
            float alpha=timeline<.15f?Quad(timeline/.15f):timeline<.6f?1:1-Quad((timeline-.6f)/.4f);
            mesh.color=new Color(color.r,color.g,color.b,alpha);
        }
        void Update()
        {
            if(!configured)return;
            float progress=Elapsed/duration;Apply(progress);if(progress>=1)Destroy(gameObject);
        }
    }
}
