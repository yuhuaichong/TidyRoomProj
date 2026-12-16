using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TidyRoom;
using UnityEngine;
using UnityEngine.UI;

namespace TidyCommercial
{
    // Production adapters: source rules use the real host, wallet, persisted state and UI router.
    public sealed class CommercialStore
    {
        readonly Action<string> commit;
        readonly JObject values;
        int batch;
        bool dirty;
        public bool InTransaction=>batch>0;
        public CommercialStore(string json,Action<string> commit)
        {
            this.commit=commit;
            try{values=string.IsNullOrEmpty(json)?new JObject():JObject.Parse(json);}
            catch(JsonException){values=new JObject();}
            if(values["schema"]==null)values["schema"]=1;
        }
        public T Get<T>(string key,T fallback=default)
        {
            try{return values.TryGetValue(key,out var token)&&token.Type!=JTokenType.Null?token.ToObject<T>():fallback;}
            catch(Exception e) when(e is JsonException || e is FormatException || e is InvalidCastException){return fallback;}
        }
        public void Set<T>(string key,T value){values[key]=value==null?JValue.CreateNull():JToken.FromObject(value);dirty=true;}
        public void Save(){if(batch==0&&dirty){dirty=false;commit(values.ToString(Formatting.None));}}
        public IDisposable Transaction(){batch++;return new CommitScope(this);}
        sealed class CommitScope:IDisposable
        {
            CommercialStore store;
            public CommitScope(CommercialStore store){this.store=store;}
            public void Dispose(){if(store==null)return;store.batch--;store.Save();store=null;}
        }
        public string Serialize()=>values.ToString(Formatting.None);
    }
    public static class SPlayerPrefs
    {
        public static CommercialStore Store=>CommercialController.Current.Store;
        public static void Save()=>Store.Save();
        public static int GetInt(string key,int fallback=0)=>Store.Get(key,fallback);
        public static void SetInt(string key,int value)=>Store.Set(key,value);
        public static float GetFloat(string key,float fallback=0)=>Store.Get(key,fallback);
        public static void SetFloat(string key,float value)=>Store.Set(key,value);
        public static bool GetBool(string key,bool fallback=false)=>Store.Get(key,fallback);
        public static void SetBool(string key,bool value)=>Store.Set(key,value);
        public static string GetString(string key,string fallback="")=>Store.Get(key,fallback);
        public static void SetString(string key,string value)=>Store.Set(key,value);
        public static List<T> GetList<T>(string key,List<T> fallback)=>Store.Get(key,fallback);
        public static void SetList<T>(string key,List<T> value)=>Store.Set(key,value);
    }
    public static class FacadePlayer
    {
        public static Func<int> GetLevel=()=>CommercialController.Current.GameplayLevel;
        public static double GetMoney()=>SPlayerPrefs.Store.Get("wallet",0d);
        public static void AddMoney(double amount)
        {
            if(double.IsNaN(amount)||double.IsInfinity(amount)||amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            var owner=CommercialController.Current;
            SPlayerPrefs.Store.Set("wallet",GetMoney()+amount);SPlayerPrefs.Save();
            owner.Record("wallet_credit",amount.ToString("0.###",CultureInfo.InvariantCulture));
            FacadeWithdraw.OnBalanceChanged?.Invoke();
        }
    }
    public static class FacadePayType
    {
        public static Func<float,float> ToDisplayNumber=value=>CommercialController.Current.Region.Round(value);
        public static Func<double,string> RegionalChange=value=>CommercialController.Current.Region.Format(value);
        public static List<PayNode> GetPayItems()=>CommercialController.Current.Region.Nodes;
    }
    public static class FacadeGamePlay
    {
        public static Action SetLevelShow=()=>CommercialController.Current?.RefreshHud();
        public static Action SetWPMsg=()=>CommercialController.Current?.RefreshHud();
    }
    public static class FacadeGuide
    {
        public static Action ShowStageFinger=()=>CommercialController.Current?.ShowStageGuide();
        public static Func<bool> GetIfTutorial=()=>CommercialController.Current==null || CommercialController.Current.Host.CommercialTutorialActive;
    }
    public static class FacadeLanguage
    {
        public static Func<string,string> GetText=id=>CommercialController.Current?.Region.Text(id)??"";
    }
    public static class LanguageUtils
    {
        public static ELanguageType GetLanguage()=>CommercialController.Current?.Region.Language??ELanguageType.English;
    }
    public class LanguageText:Text {public string languageId;}
    public enum EAdType {EReward,EInterstitial,EBanner,EAppOpen}
    public sealed class CommercialRegion
    {
        readonly Dictionary<string,JObject> language;
        readonly Dictionary<string,JObject> staticText;
        readonly Dictionary<string,JObject> extra;
        readonly CommercialCatalog catalog;
        public readonly List<PayNode> Nodes=new List<PayNode>();
        public string Symbol="$",Country="US";
        public int Decimals=2,PhoneCode=1;
        public float Rate=1;
        public ELanguageType Language=ELanguageType.English;
        string languageField="English";
        public CommercialRegion(CommercialCatalog catalog,CommercialSettings settings)
        {
            this.catalog=catalog;
            language=Rows("Language").Cast<JObject>().ToDictionary(row=>(string)row["Id"]);
            staticText=language.Values.Where(row=>!string.IsNullOrEmpty((string)row["English"])).GroupBy(row=>Normalize((string)row["English"])).ToDictionary(group=>group.Key,group=>group.First());
            extra=Rows("UIStrings").Cast<JObject>().ToDictionary(row=>Normalize((string)row["English"]));
            try{Country=string.IsNullOrEmpty(settings.countryOverride)?new RegionInfo(CultureInfo.CurrentCulture.Name).TwoLetterISORegionName:settings.countryOverride;}
            catch(ArgumentException){Country="US";}
            var region=Rows("PayRegion").FirstOrDefault(row=>(string)row["Code"]==Country);
            string channels="0";
            if(region!=null)
            {
                Symbol=(string)region["Mark"]??"$";Decimals=(int)region["Decimal"];Rate=(float)region["ExchangeRate"];
                PhoneCode=(int)region["NANP"];channels=(string)region["Channels"];
                Enum.TryParse((string)region["Lang"],out Language);
            }
            if(!string.IsNullOrEmpty(settings.languageOverride))Enum.TryParse(settings.languageOverride,out Language);
            languageField=Language==ELanguageType.Chinese_s||Language==ELanguageType.Chinese_t?"ChineseS":
                Language==ELanguageType.Brazilian_Portuguese?"BrazilianPortuguese":Language.ToString();
            foreach(string id in channels.Split(','))
            {
                var item=Rows("PayChannel").FirstOrDefault(row=>row["Sn"].ToString()==id.Trim());if(item==null)continue;
                Nodes.Add(new PayNode{payType=(EPayType)(int)item["Sn"],infoType=(EPOEType)(int)item["InfoType"],
                    icon=catalog.Sprite((string)item["IconPath"]),picture=catalog.Sprite((string)item["PicPath"])});
            }
            if(Nodes.Count==0)Nodes.Add(new PayNode{payType=EPayType.PayPal,infoType=EPOEType.Email,picture=catalog.Sprite("Sprites/UI/PayType/TogglePic/paypal.png"),icon=catalog.Sprite("Sprites/UI/PayType/Icon/paypal_s.png")});
        }
        public static JArray Rows(string name)=>JObject.Parse(Resources.Load<TextAsset>("Commercial/"+name).text)["rows"] as JArray;
        public float Round(float value)=>(float)Math.Round(value*Rate,Mathf.Max(0,Decimals),MidpointRounding.AwayFromZero);
        public string Format(double value)
        {
            string raw=Math.Round(value*Rate,Mathf.Max(0,Decimals),MidpointRounding.AwayFromZero).ToString("N"+Mathf.Max(0,Decimals),CultureInfo.InvariantCulture);
            if(Decimals>0)raw=raw.TrimEnd('0').TrimEnd('.');return Symbol+raw;
        }
        public string Text(string id)
        {
            if(!language.TryGetValue(id,out var row))return "";
            return (string)row[languageField]??(string)row["English"]??"";
        }
        static string Normalize(string value)=>System.Text.RegularExpressions.Regex.Replace(value??"",@"\s+"," ").Trim().ToLowerInvariant();
        public string TranslateStatic(string value)
        {
            string key=Normalize(value);if(!staticText.TryGetValue(key,out var row)&&!extra.TryGetValue(key,out row))return value;
            return (string)row[languageField]??(string)row["English"]??value;
        }
        public string Ui(string english)
        {
            string key=Normalize(english);if(!extra.TryGetValue(key,out var row))return TranslateStatic(english);
            string value=(string)row[languageField]??(string)row["English"]??english;
            int start=english.Length-english.TrimStart().Length;int end=english.Length-english.TrimEnd().Length;
            return new string(' ',start)+value+new string(' ',end);
        }
    }
    namespace cfg
    {
        [Serializable] public class ConfMoneyInterval
        {public int Sn;public float MoneyMin,MoneyMax,LSMin,LSMax,LRMin,LRMax,SEMin,SEMax,LSReward;}
    }
    namespace XrCode
    {
        public class BaseModule
        {
            public void Load()=>OnLoad();public void Tick()=>OnUpdate();public void Dispose()=>OnDispose();
            protected virtual void OnLoad(){}protected virtual void OnUpdate(){}protected virtual void OnDispose(){}
            protected void RegisetUpdateObj(){} // Controller owns this module's real per-frame Tick.
        }
        public sealed class ConfigModule
        {
            public static readonly ConfigModule Instance=new ConfigModule();public readonly TableSet Tables=new TableSet();
            public void Load()=>Tables.TBMoneyInterval.DataList=CommercialRegion.Rows("MoneyInterval").ToObject<List<cfg.ConfMoneyInterval>>();
        }
        public sealed class TableSet {public MoneyTable TBMoneyInterval=new MoneyTable();}
        public sealed class MoneyTable {public List<cfg.ConfMoneyInterval> DataList=new List<cfg.ConfMoneyInterval>();}
        public sealed class ModuleMgr
        {public static readonly ModuleMgr Instance=new ModuleMgr();public readonly Analytics TDAnalyticsManager=new Analytics();}
        public sealed class Analytics {public void CurTargetsCoins(float value)=>CommercialController.Current?.Record("target",value.ToString(CultureInfo.InvariantCulture));}
        public enum UIOpenType {None}
        // Routing keys preserve the source module API; these are dispatched to real UGUI screens.
        public sealed class UILuckyReward {} public sealed class UILuckySpin {}
        public sealed class UIManager
        {
            public static readonly UIManager Instance=new UIManager();
            public bool IsCommercialPopupOpen()=>CommercialController.Current==null||!CommercialController.Current.CanOpenPopup;
            public void OpenSync<T>(EUIType id,UIOpenType type=UIOpenType.None,object callback=null,params object[] args)
            {
                var owner=CommercialController.Current;
                if(typeof(T)==typeof(UILuckyReward))owner.OpenLuckyReward();
                else if(typeof(T)==typeof(UILuckySpin))owner.OpenChest(args.Length>0&&args[0] is bool first&&first);
            }
        }
        public sealed class STimerManager
        {
            public static readonly STimerManager Instance=new STimerManager();
            public void CreateSDelay(float delay,Action callback)=>CommercialController.Current?.Delay(delay,callback);
        }
    }
}
