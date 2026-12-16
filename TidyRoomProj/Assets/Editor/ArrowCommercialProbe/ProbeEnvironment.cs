#if UNITY_EDITOR
namespace ArrowCommercialProbe {
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XrCode;
public static class SPlayerPrefs {
    public static readonly Dictionary<string,object> Data = new Dictionary<string,object>();
    public static void Save() {}
    public static int GetInt(string k,int d=0)=>Data.TryGetValue(k,out var x)?Convert.ToInt32(x):d;
    public static void SetInt(string k,int v)=>Data[k]=v;
    public static float GetFloat(string k,float d=0)=>Data.TryGetValue(k,out var x)?Convert.ToSingle(x):d;
    public static void SetFloat(string k,float v)=>Data[k]=v;
    public static bool GetBool(string k,bool d=false)=>Data.TryGetValue(k,out var x)?Convert.ToBoolean(x):d;
    public static void SetBool(string k,bool v)=>Data[k]=v;
    public static string GetString(string k,string d="")=>Data.TryGetValue(k,out var x)?(string)x:d;
    public static void SetString(string k,string v)=>Data[k]=v;
    public static List<T> GetList<T>(string k,List<T> d)=>Data.TryGetValue(k,out var x)?new List<T>((List<T>)x):d;
    public static void SetList<T>(string k,List<T> v)=>Data[k]=new List<T>(v);
}
public static class FacadePlayer {
    public static double Money;
    public static int Level=1;
    public static double GetMoney()=>Money;
    public static Func<int> GetLevel=()=>Level;
}
public static class FacadePayType {
    public static Func<float,float> ToDisplayNumber=x=>(float)Math.Round(x,2,MidpointRounding.AwayFromZero);
    public static Func<double,string> RegionalChange=x=>x.ToString("0.##");
    public static List<PayNode> GetPayItems()=>new List<PayNode>();
}
public static class FacadeGamePlay { public static Action SetLevelShow,SetWPMsg; }
public static class FacadeGuide { public static Action ShowStageFinger; public static Func<bool> GetIfTutorial=()=>false; }
public static class FacadeLanguage { public static Func<string,string> GetText; }
public static class LanguageUtils { public static ELanguageType GetLanguage()=>ELanguageType.English; }
public class LanguageText:Text {public string languageId;}
public enum EAdType { EReward,EInterstitial,EBanner,EAppOpen }
namespace cfg {
    [Serializable] public class ConfMoneyInterval {
        public int Sn; public float MoneyMin,MoneyMax,LSMin,LSMax,LRMin,LRMax,SEMin,SEMax,LSReward;
    }
}
namespace XrCode {
    public class BaseModule { public void Load()=>OnLoad(); public void Dispose()=>OnDispose();
        protected virtual void OnLoad(){} protected virtual void OnUpdate(){} protected virtual void OnDispose(){}
        protected void RegisetUpdateObj(){} }
    public class ConfigModule {
        public static readonly ConfigModule Instance=new ConfigModule(); public readonly TableSet Tables=new TableSet();
    }
    public class TableSet {public MoneyTable TBMoneyInterval=new MoneyTable();}
    public class MoneyTable {public List<cfg.ConfMoneyInterval> DataList=new List<cfg.ConfMoneyInterval>();}
    public class ModuleMgr {public static readonly ModuleMgr Instance=new ModuleMgr(); public readonly Analytics TDAnalyticsManager=new Analytics();}
    public class Analytics { public void CurTargetsCoins(float value){} }
    public enum UIOpenType {None}
    public class UILuckyReward {} public class UILuckySpin {}
    public class UIManager {
        public static readonly UIManager Instance=new UIManager(); public readonly List<string> Opened=new List<string>();
        public bool PopupOpen;
        public bool IsCommercialPopupOpen()=>PopupOpen;
        public void OpenSync<T>(EUIType id,UIOpenType type=UIOpenType.None,object callback=null,params object[] args){Opened.Add(typeof(T).Name);}
    }
    public class STimerManager {
        public static readonly STimerManager Instance=new STimerManager(); public readonly Queue<Action> Pending=new Queue<Action>();
        public void CreateSDelay(float delay,Action action)=>Pending.Enqueue(action);
        public void Flush(){int n=Pending.Count;while(n-->0)Pending.Dequeue()();}
    }
}
}
#endif
