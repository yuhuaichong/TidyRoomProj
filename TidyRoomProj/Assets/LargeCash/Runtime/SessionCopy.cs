using System;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LxHdCode {
public static partial class SessionCopy {
    public static string LocaleEntry {get;private set;}="en-US";
    public static string ReadEntry(string codeEntry,params object[] argsEntry)=>TranslateEntry(codeEntry,null,argsEntry);
}
}
