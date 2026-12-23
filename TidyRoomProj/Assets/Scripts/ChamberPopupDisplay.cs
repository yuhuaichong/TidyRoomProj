using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomDialogPresentation")]
public sealed class ChamberPopupDisplay:MonoBehaviour
    {
        [Serializable] sealed class Directory {public Element[] entries;}
        [Serializable] sealed class Element {public string name,root,shade;public int kind;}
        static Dictionary<string,Element> directory;
        Transform bodyEntry;
        SpriteRenderer shadeEntry;
        Color shadeTint;
        Vector3 baseSize;
        float startedEntry;
        int kindEntry;
        public float Passed=>Time.time-startedEntry;
        public Vector3 BaseSize=>baseSize;
        public static ChamberPopupDisplay AttachEntry(Transform popupEntry)
        {
            if(directory==null)
            {
                directory=new Dictionary<string,Element>();
                foreach(var elementEntryEntry in JsonUtility.FromJson<Directory>(Resources.Load<TextAsset>("DialogPresentation").text).entries)directory.Add(elementEntryEntry.name,elementEntryEntry);
            }
            if(!directory.TryGetValue(popupEntry.name,out var settingsEntry))return null;
            var panelEntry=popupEntry.gameObject.AddComponent<ChamberPopupDisplay>();
            panelEntry.kindEntry=settingsEntry.kind;panelEntry.bodyEntry=string.IsNullOrEmpty(settingsEntry.root)?null:popupEntry.Find(settingsEntry.root);
            if(panelEntry.bodyEntry)panelEntry.baseSize=panelEntry.bodyEntry.localScale;
            if(!string.IsNullOrEmpty(settingsEntry.shade))panelEntry.shadeEntry=popupEntry.Find(settingsEntry.shade).GetComponent<SpriteRenderer>();
            if(panelEntry.shadeEntry)panelEntry.shadeTint=panelEntry.shadeEntry.color;
            panelEntry.startedEntry=Time.time;panelEntry.Use(0);return panelEntry;
        }
        public void AssignArrangementSize(Vector3 entryEntryEntry){baseSize=entryEntryEntry;Use(Passed,false);}
        static float OutsideQuad(float entryEntryEntry){entryEntryEntry=Mathf.Clamp01(entryEntryEntry);return 1-(1-entryEntryEntry)*(1-entryEntryEntry);}
        void Use(float passedEntry,bool refreshShade=true)
        {
            float sizeEntry=1;
            if(kindEntry!=2)
            {
                if(passedEntry<.05f)sizeEntry=Mathf.Lerp(1.01f,1.02f,OutsideQuad(passedEntry/.05f));
                else if(kindEntry==1)sizeEntry=1.02f;
                else if(passedEntry<.15f)sizeEntry=Mathf.Lerp(1.02f,.99f,OutsideQuad((passedEntry-.05f)/.1f));
                else if(passedEntry<.2f)sizeEntry=Mathf.Lerp(.99f,1,OutsideQuad((passedEntry-.15f)/.05f));
            }
            if(bodyEntry)bodyEntry.localScale=baseSize*sizeEntry;
            if(shadeEntry && refreshShade){var tintEntry=shadeTint;tintEntry.a*=OutsideQuad(passedEntry/.1f);shadeEntry.color=tintEntry;}
        }
        void Update(){Use(Passed);if(Passed>=.2f)enabled=false;}
    }
}
