using System.Collections.Generic;
using UnityEngine;
namespace LxHdCode {
// Dynamic instances use authored templates. Fixed elements are embedded in their owning view.
public static class TemplateInterfaceBuilder {
    static readonly Dictionary<string,GameObject> templatesEntry=new Dictionary<string,GameObject>();
    public static GameObject Construct(string templateEntryEntry,Transform ownerEntryEntry){
        if(!templatesEntry.TryGetValue(templateEntryEntry,out var templateEntry))templatesEntry[templateEntryEntry]=templateEntry=Resources.Load<GameObject>("LargeCash/Elements/"+templateEntryEntry);
        if(!templateEntry)throw new System.InvalidOperationException("Missing authored UI template "+templateEntryEntry);
        return Object.Instantiate(templateEntry,ownerEntryEntry,false);
    }
}
}
