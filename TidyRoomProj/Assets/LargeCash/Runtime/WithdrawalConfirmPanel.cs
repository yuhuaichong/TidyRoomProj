using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// Source: ringsCashArrowCheckView.js. Sensitive fields use the original mask rule.
public sealed class WithdrawalConfirmPanel : MonoBehaviour {
    LargeCashApp app;JObject binding;Func<bool> current;Action revise,confirm;RectTransform panel,root,info;ChannelImages images;float top,bottom,contentTop;bool initialized,closing;
    readonly List<Text> labels=new List<Text>(),values=new List<Text>();readonly List<GameObject> lines=new List<GameObject>();
    public IReadOnlyList<Text> DisplayValues=>values;
    public bool RemoteImageLoaded {get;private set;}
    Transform Node(string name)=>LargeCashApp.Find(transform,name);RectTransform Rect(string name)=>(RectTransform)Node(name);
    bool Current=>this&&!closing&&app.ContainsPopup(gameObject)&&(current==null||current());
    public void Initialize(LargeCashApp owner,JObject channelData,JObject account,Func<bool> isCurrent,Action onRevise,Action onConfirm){
        app=owner;current=isCurrent;revise=onRevise;confirm=onConfirm;PopupPanelLayout.DisableWidgets(transform);root=(RectTransform)transform;panel=Rect("block_panel");PopupPanelLayout.BlockPanelInput(panel);info=Rect("info");top=panel.rect.yMax;var title=Rect("img_title_bg");contentTop=Mathf.Max(top,title.anchoredPosition.y+title.rect.height*(1-title.pivot.y));var channel=WithdrawalBinding.FindChannel(account,WithdrawalBinding.ExtractChannelList(channelData));binding=channel==null?(JObject)account.DeepClone():WithdrawalBinding.MergeChannel(account,channel);
        LargeCashApp.TextAt(transform,"txt_enter_account_details",GameText.Get("key_cash_check_title"));LargeCashApp.TextAt(transform,"txt_withdraw_btn",GameText.Get("key_cash_check_withdraw_btn"));PopupPanelLayout.FitCaption(Node("txt_enter_account_details").GetComponent<Text>());PopupPanelLayout.FitCaption(Node("txt_withdraw_btn").GetComponent<Text>(),26);LargeCashApp.TextAt(transform,"lbl_revise",GameText.Get("key_cash_check_edit"));Node("btn_revise").gameObject.SetActive(revise!=null);LargeCashApp.Bind(transform,"btn_close",Close);LargeCashApp.Bind(transform,"btn_revise",Revise);LargeCashApp.Bind(transform,"btn_withdraw",Confirm);
        labels.Add(Node("txt_input_account").GetComponent<Text>());labels.Add(Node("txt_input_username").GetComponent<Text>());values.Add(Node("txt_account_value").GetComponent<Text>());values.Add(Node("txt_username_value").GetComponent<Text>());
        var fields=WithdrawalBinding.NormalizeFields(binding);if(fields.Count==0)fields=new JArray(new JObject{{"field_value","account"}},new JObject{{"field_value","payee_name"}});while(labels.Count<fields.Count){var label=Instantiate(labels[0],info);label.name="WithdrawalConfirmLabel"+labels.Count;labels.Add(label);var value=Instantiate(values[0],info);value.name="WithdrawalConfirmValue"+values.Count;values.Add(value);}
        var primary=fields.OfType<JObject>().FirstOrDefault(field=>Regex.IsMatch(field["field_value"].Value<string>(),"^account$",RegexOptions.IgnoreCase))??fields.OfType<JObject>().FirstOrDefault(field=>Regex.IsMatch(field["field_value"].Value<string>(),"^(email|phone|phone_num)$",RegexOptions.IgnoreCase));float y=0;
        for(int i=0;i<labels.Count;i++){bool visible=i<fields.Count;labels[i].gameObject.SetActive(visible);values[i].gameObject.SetActive(visible);if(!visible)continue;var field=(JObject)fields[i];string key=field["field_value"].Value<string>(),caption=field==primary?GameText.Get("key_cash_field_account"):Regex.IsMatch(key,"^(name|user_name|payee_name)$",RegexOptions.IgnoreCase)?GameText.Get("key_cash_field_name"):key.ToLowerInvariant()=="cpf"?"CPF":field["field_value_translate"]?.ToString()??field["field_desc"]?.ToString()??key;string value=WithdrawalBinding.FieldValue(binding,key);if(Regex.IsMatch(key,"^(account|cpf|phone|phone_num|email)$",RegexOptions.IgnoreCase))value=WithdrawalBinding.MaskAccount(value);Place(labels[i],caption,-290,y,206,false);Place(values[i],value==""?"—":value,290,y,350,true);y-=Mathf.Max(68,Mathf.Max(labels[i].rectTransform.rect.height,values[i].rectTransform.rect.height)+24);if(i+1<fields.Count){var line=new GameObject("FieldDivider"+i,typeof(RectTransform),typeof(Image));line.transform.SetParent(info,false);line.GetComponent<RectTransform>().sizeDelta=new Vector2(580,2);line.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,y+12);line.GetComponent<Image>().color=new Color32(224,235,234,255);line.GetComponent<Image>().raycastTarget=false;lines.Add(line);}}
        var button=Rect("btn_withdraw");button.anchoredPosition=new Vector2(button.anchoredPosition.x,info.anchoredPosition.y+y-button.rect.height/2-6);bottom=button.anchoredPosition.y-button.rect.height/2-30;
        var preview=Node("img_channel_preview").GetComponent<Image>();var previewSize=preview.rectTransform.sizeDelta;preview.sprite=null;preview.enabled=false;var name=Node("lbl_channel_name").GetComponent<Text>();name.text=binding["show_channel"]?.ToString()??binding["channel_name"]?.ToString()??binding["channel"]?.ToString()??"—";name.gameObject.SetActive(true);images=new ChannelImages(this);images.Load(WithdrawalBinding.ChannelPicture(binding),sprite=>{if(!this||!sprite)return;preview.sprite=sprite;preview.enabled=true;RemoteImageLoaded=true;float scale=Mathf.Min(previewSize.x/sprite.rect.width,previewSize.y/sprite.rect.height);preview.rectTransform.sizeDelta=sprite.rect.size*scale;name.gameObject.SetActive(false);});initialized=true;Fit();
    }
    static void Place(Text text,string value,float x,float y,float width,bool right){text.text=value;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.alignment=right?TextAnchor.UpperRight:TextAnchor.UpperLeft;var rect=text.rectTransform;rect.pivot=new Vector2(right?1:0,1);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(width,Mathf.Max(48,text.preferredHeight));text.raycastTarget=false;}
    void Fit()=>PopupPanelLayout.Fit(panel,top,bottom,contentTop,root.rect);
    void LateUpdate(){if(initialized){if(!Current){Close();return;}Fit();}}
    public void Revise(){if(!Current||revise==null)return;var action=revise;Close();action();}
    public void Confirm(){if(!Current||confirm==null)return;var action=confirm;Close();action();}
    public void Close(){if(closing)return;closing=true;app.ClosePopup(gameObject);}
    void OnDestroy(){closing=true;images?.Dispose();}
}
}
