using System;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LargeCash {
public static partial class GameText {
    public static string Locale {get;private set;}="en-US";
    public static string Get(string key,params object[] args)=>Translate(key,null,args);
}
}
