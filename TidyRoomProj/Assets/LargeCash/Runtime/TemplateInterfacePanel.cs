using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode {
// Authored references survive prefab instantiation. No hierarchy traversal for repeated UI updates.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "PrefabUiView")]
public sealed class TemplateInterfacePanel : MonoBehaviour {
    public Transform[] nodes;
    readonly Dictionary<string,List<Transform>> offsetEntry=new Dictionary<string,List<Transform>>();
    public Transform Locate(Transform scopeEntry,string codeEntry){
        if(offsetEntry.Count==0&&nodes!=null)foreach(var elementEntryEntryEntry in nodes){
            if(!elementEntryEntryEntry)continue;
            if(!offsetEntry.TryGetValue(elementEntryEntryEntry.name,out var valuesEntry))offsetEntry[elementEntryEntryEntry.name]=valuesEntry=new List<Transform>();
            valuesEntry.Add(elementEntryEntryEntry);
        }
        if(offsetEntry.TryGetValue(codeEntry,out var matchesEntry))foreach(var elementEntryEntryEntry in matchesEntry)
            if(elementEntryEntryEntry&&(elementEntryEntryEntry==scopeEntry||elementEntryEntryEntry.IsChildOf(scopeEntry)))return elementEntryEntryEntry;
        return null;
    }
}
}
