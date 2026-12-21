using UnityEngine;

namespace LargeCash {
public sealed class SourceButton : MonoBehaviour {
    public string[] handlers;
    public void Dispatch() {
        var app=FindFirstObjectByType<LargeCashApp>();
        if(app) foreach(var handler in handlers) app.Handle(handler,gameObject);
    }
}
}
