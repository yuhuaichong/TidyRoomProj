using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomDialogPresentation:MonoBehaviour
    {
        [Serializable] sealed class Catalog {public Entry[] entries;}
        [Serializable] sealed class Entry {public string name,root,shade;public int kind;}
        static Dictionary<string,Entry> catalog;
        Transform body;
        SpriteRenderer shade;
        Color shadeColor;
        Vector3 baseScale;
        float started;
        int kind;
        public float Elapsed=>Time.time-started;
        public Vector3 BaseScale=>baseScale;
        public static RoomDialogPresentation Attach(Transform dialog)
        {
            if(catalog==null)
            {
                catalog=new Dictionary<string,Entry>();
                foreach(var entry in JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("DialogPresentation").text).entries)catalog.Add(entry.name,entry);
            }
            if(!catalog.TryGetValue(dialog.name,out var config))return null;
            var view=dialog.gameObject.AddComponent<RoomDialogPresentation>();
            view.kind=config.kind;view.body=string.IsNullOrEmpty(config.root)?null:dialog.Find(config.root);
            if(view.body)view.baseScale=view.body.localScale;
            if(!string.IsNullOrEmpty(config.shade))view.shade=dialog.Find(config.shade).GetComponent<SpriteRenderer>();
            if(view.shade)view.shadeColor=view.shade.color;
            view.started=Time.time;view.Apply(0);return view;
        }
        public void SetLayoutScale(Vector3 value){baseScale=value;Apply(Elapsed,false);}
        static float OutQuad(float value){value=Mathf.Clamp01(value);return 1-(1-value)*(1-value);}
        void Apply(float elapsed,bool updateShade=true)
        {
            float scale=1;
            if(kind!=2)
            {
                if(elapsed<.05f)scale=Mathf.Lerp(1.01f,1.02f,OutQuad(elapsed/.05f));
                else if(kind==1)scale=1.02f;
                else if(elapsed<.15f)scale=Mathf.Lerp(1.02f,.99f,OutQuad((elapsed-.05f)/.1f));
                else if(elapsed<.2f)scale=Mathf.Lerp(.99f,1,OutQuad((elapsed-.15f)/.05f));
            }
            if(body)body.localScale=baseScale*scale;
            if(shade && updateShade){var color=shadeColor;color.a*=OutQuad(elapsed/.1f);shade.color=color;}
        }
        void Update(){Apply(Elapsed);if(Elapsed>=.2f)enabled=false;}
    }
}
