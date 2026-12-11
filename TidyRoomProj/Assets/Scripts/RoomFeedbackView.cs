using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomFeedbackView : MonoBehaviour
    {
        public readonly List<Material> materials=new List<Material>();
        readonly Dictionary<SpriteRenderer,Color> spriteColors=new Dictionary<SpriteRenderer,Color>();
        readonly Dictionary<TMP_Text,Color> textColors=new Dictionary<TMP_Text,Color>();
        public void CaptureColors()
        {
            foreach(var sprite in GetComponentsInChildren<SpriteRenderer>())spriteColors[sprite]=sprite.color;
            foreach(var text in GetComponentsInChildren<TMP_Text>())textColors[text]=text.color;
        }
        public void Alpha(float value)
        {
            foreach(var pair in spriteColors)if(pair.Key){var color=pair.Value;color.a*=value;pair.Key.color=color;}
            foreach(var pair in textColors)if(pair.Key){var color=pair.Value;color.a*=value;pair.Key.color=color;}
        }
        void OnDestroy(){foreach(var material in materials)if(material)Destroy(material);}
    }
}
