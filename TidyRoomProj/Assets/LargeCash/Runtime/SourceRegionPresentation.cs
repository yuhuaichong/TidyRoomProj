using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Source LanguageService / CurrencyFormatService / CountryAssetService.
public static partial class GameText {
    public static string Country {get;private set;}="US";
    static JObject rules;static readonly Dictionary<string,JObject> tables=new Dictionary<string,JObject>();
    static readonly Dictionary<string,JArray> bindings=new Dictionary<string,JArray>();static Font systemFont;
    public static JObject Rules=>rules??(rules=JObject.Parse(Resources.Load<TextAsset>("LargeCash/GameData/SourceRegionRules").text));
    static JObject Table(string locale){if(!tables.TryGetValue(locale,out var value)){var asset=Resources.Load<TextAsset>("LargeCash/GameData/config/json/i18n_"+locale.Replace('-','_'));value=asset?JObject.Parse(asset.text):new JObject();tables[locale]=value;}return value;}
    static JToken Resolve(JObject table,string key){if(table.TryGetValue(key,out var value))return value;JToken row=table;foreach(var part in key.Split('.'))row=(row as JObject)?[part];return row;}
    public static string Translate(string key,string fallback,params object[] args){string text=(Resolve(Table(Locale),key)??Resolve(Table("zh-CN"),key))?.Value<string>()??fallback??key;for(int i=0;i<args.Length;i++)text=text.Replace("%{"+i+"}",Convert.ToString(args[i],CultureInfo.InvariantCulture));return text;}
    public static string Literal(string text){if(Locale=="en-US"||string.IsNullOrEmpty(text))return text;var key=Table("en-US").Properties().FirstOrDefault(p=>p.Value.Type==JTokenType.String&&p.Value.Value<string>()==text)?.Name;return key==null?text:Translate(key,text);}
    public static void Configure(string country){country=(country??"").Trim().ToUpperInvariant();if(country.Length==0)country="ID";Country=country;Locale=Rules["countryLanguages"]?[country]?.Value<string>()??"id-ID";foreach(var identity in UnityEngine.Object.FindObjectsByType<SourceIdentity>(FindObjectsInactive.Include,FindObjectsSortMode.None))Apply(identity);}
    public static double Unit=>CurrencyRule["unit"]?.Value<double>()??100;
    // Explicit display-only device fixture; production (non-debuggable) packages ignore it.
    public static string DisplayCountry(string serviceCountry){
#if UNITY_ANDROID && !UNITY_EDITOR
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))using(var info=activity.Call<AndroidJavaObject>("getApplicationInfo")){
            if((info.Get<int>("flags")&2)!=0)using(var intent=activity.Call<AndroidJavaObject>("getIntent")){string preview=intent.Call<string>("getStringExtra","reaudit_display_country");if(!string.IsNullOrEmpty(preview)&&Rules["currency"]?[preview]!=null){Debug.Log("[Reaudit] display-only country="+preview+"; service country="+serviceCountry);return preview;}}
        }
#endif
        return serviceCountry;
    }
    public static string VoiceLanguage=>Country=="US"||Country=="PH"||Country=="MY"?"en":Country=="JP"?"ja":Country=="ID"?"id":Country=="BR"?"pt":Country=="FR"?"fr":Country=="BD"?"bn":Locale=="bn-BD"?"bn":Locale=="fr-FR"?"fr":Locale.StartsWith("ja")?"ja":Locale.StartsWith("id")?"id":Locale.StartsWith("pt")?"pt":Locale.StartsWith("en")?"en":"";
    public static AudioClip Cue(string name){string path="LargeCash/Audio/resources/ring_sfx/";if(!name.StartsWith("lk_cheer_"))return Resources.Load<AudioClip>(path+name);string code=VoiceLanguage;if(code=="bn")return Resources.Load<AudioClip>(path+"vo/bn/arrow_bd_voice_"+name.Substring("lk_cheer_".Length));if(code.Length>0&&code!="en"){var localized=Resources.Load<AudioClip>(path+"vo/"+code+"/"+name);if(localized)return localized;}return code=="fr"?null:Resources.Load<AudioClip>(path+name);}
    static JObject CurrencyRule=>(JObject)(Rules["currency"]?[Country]??Rules["currency"]?["ID"]);
    public static string Money(double amount){var rule=CurrencyRule;if(double.IsNaN(amount))amount=0;double real=amount/(rule["unit"]?.Value<double>()??100);int decimals=rule["decimals"].Value<int>();var parts=Math.Round(real,decimals,MidpointRounding.AwayFromZero).ToString("F"+decimals,CultureInfo.InvariantCulture).Split('.');string whole=parts[0],separator=rule["group"].Value<string>();bool negative=whole.StartsWith("-");if(negative)whole=whole.Substring(1);int size=3;var groups=new List<string>();bool indian=rule["indianGrouping"]?.Value<bool>()??false;while(whole.Length>size){groups.Insert(0,whole.Substring(whole.Length-size));whole=whole.Substring(0,whole.Length-size);if(indian)size=2;}groups.Insert(0,whole);string number=(negative?"-":"")+string.Join(separator,groups)+(decimals>0?rule["decimal"].Value<string>()+parts[1]:"");string symbol=rule["symbol"]?.Value<string>()??"",space=rule["noSpace"]?.Value<bool>()==true?"":rule["space"]?.Value<string>()??" ";return symbol.Length==0?number:rule["symbolAfter"]?.Value<bool>()==true?number+space+symbol:symbol+space+number;}
    static readonly HashSet<string> artCountries=new HashSet<string>("AR BD BR CO DE ES ID IN IT JP KE MX MY NG PE PH PT RU US VN ZA".Split(' '));
    static string ArtCountry(string name,string country){bool cash=name=="balance_wallet"||name=="money_arrow_icon"||name=="money_new_arrow_icon",channel=name.StartsWith("with_arrow_");if(channel&&(country=="FR"||country=="UK"||country=="GB"||country=="AU"))return country=="GB"?"UK":country;if(cash){if(country=="FR")country="DE";else if(country=="UK"||country=="GB"||country=="AU")country="US";}if((cash||channel)&&!artCountries.Contains(country))country="ID";return country;}
    public static string CountryArtPath(string name,string country=null)=>"LargeCash/Artwork/game/texture/gameing/country/"+ArtCountry(name,country??Country).ToLowerInvariant()+"/"+name;
    public static Sprite CountrySprite(string name){var image=Resources.Load<Sprite>(CountryArtPath(name));if(image)return image;bool shared=Country=="FR"||Country=="UK"||Country=="GB"||Country=="AU";if(name.StartsWith("with_arrow_")&&shared)return null;string fallback=shared&&(name=="balance_wallet"||name=="money_arrow_icon"||name=="money_new_arrow_icon")?(Country=="FR"?"US":"DE"):"ID";return Resources.Load<Sprite>(CountryArtPath(name,fallback));}
    public static void Apply(SourceIdentity identity){if(!identity||string.IsNullOrEmpty(identity.components))return;if(!bindings.TryGetValue(identity.components,out var components)){components=JArray.Parse(identity.components);bindings[identity.components]=components;}
        if(identity.TryGetComponent<Text>(out var original)){if(!identity.CapturedFont){identity.CapturedFont=true;identity.OriginalFont=original.font;}if(Locale=="bn-BD")ApplySystemFont(original);else if(!identity.Emphasis&&identity.OriginalFont)original.font=identity.OriginalFont;}
        foreach(var component in components){string key=component["i18nKey"]?.Value<string>()??"";if(identity.TryGetComponent<Text>(out var label)){
            if(key.Length>0){string raw=component["paramsText"]?.Value<string>()??"";object[] args=Array.Empty<object>();if(raw.TrimStart().StartsWith("[")){try{args=JArray.Parse(raw).Select(x=>(object)x.ToString()).ToArray();}catch(Newtonsoft.Json.JsonReaderException){}}else if(raw.Length>0)args=raw.Split('|').Cast<object>().ToArray();label.text=Translate(key,component["fallback"]?.Value<string>(),args);}
            if(component["useEmphasisFont"]?.Value<bool>()==true){identity.Emphasis=true;identity.HasFallback=(component["fallbackFont"] as JObject)?["__uuid__"]!=null;ApplyFont(label,identity.HasFallback);}
        }else if(key.Length>0&&identity.TryGetComponent<Image>(out var image)&&component["bundleName"]!=null){string path=Translate(key,component["fallbackPath"]?.Value<string>());var sprite=Resources.Load<Sprite>("LargeCash/Artwork/"+component["bundleName"]+"/"+path);if(sprite)image.sprite=sprite;}}
    }
    static bool Supported(string text,JArray ranges){foreach(int code in text.Select(c=>(int)c)){if(code==10||code==13)continue;if(!ranges.Any(range=>code>=range[0].Value<int>()&&code<=range[1].Value<int>()))return false;}return true;}
    public static void FitSingleLine(Text label){label.resizeTextForBestFit=false;label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Truncate;float width=label.rectTransform.rect.width,preferred=Mathf.Max(1,label.preferredWidth);label.fontSize=Mathf.Max(12,Mathf.Min(label.fontSize,Mathf.FloorToInt(label.fontSize*Mathf.Max(1,width-4)/preferred)));}
    static void ApplySystemFont(Text label){if(!systemFont)systemFont=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Noto Sans","Noto Sans Bengali","Noto Sans CJK JP","Nirmala UI","Vrinda","Microsoft YaHei","Segoe UI"},32);label.font=systemFont?systemFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");}
    public static void ApplyFont(Text label,bool hasFallback=true){if(!label)return;string plain=System.Text.RegularExpressions.Regex.Replace(label.text??"","<[^>]+>","");if(Supported(plain,(JArray)Rules["emphasisRanges"]))label.font=Resources.Load<Font>("LargeCash/Fonts/resources/font/Fraunces-ExtraBold");else if(hasFallback&&Supported(plain,(JArray)Rules["fallbackRanges"]))label.font=Resources.Load<Font>("LargeCash/Fonts/resources/font/YuantiScBold");else{if(!systemFont)systemFont=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Noto Sans","Noto Sans Bengali","Noto Sans CJK JP","Nirmala UI","Vrinda","Microsoft YaHei","Segoe UI"},32);label.font=systemFont?systemFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");}}
}
}
