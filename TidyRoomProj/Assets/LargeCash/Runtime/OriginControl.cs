using UnityEngine;

namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SourceButton")]
public sealed class OriginControl : MonoBehaviour {
    public string[] handlers;
    public void DispatchEntry() {
        var application=FindFirstObjectByType<GrandPayoutApplication>();
        if(application) foreach(var handlerEntryEntry in handlers) application.HandleEntry(handlerEntryEntry,gameObject);
    }
}
}
