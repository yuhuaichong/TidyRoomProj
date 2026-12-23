using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace LxHdCode {
// Known withdrawal logos ship with the app. Opening ringsCashArrowSetView used to wait on
// us-ct-md-common.yeoai.com (about 0.8-3.7s per icon) and then drop the sprites with the panel.
public sealed class StreamPictures : IDisposable {
    static readonly Dictionary<string,string> bundledEntry=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"paypal.png","LargeCash/ChannelIcons/paypal"},{"us-cashapp.png","LargeCash/ChannelIcons/us-cashapp"},{"Venmo.png","LargeCash/ChannelIcons/Venmo"},{"Zelle.png","LargeCash/ChannelIcons/Zelle"}};
    static readonly Dictionary<string,Sprite> memoryEntry=new Dictionary<string,Sprite>();
    readonly MonoBehaviour ownerEntry;bool disposedEntry;
    public StreamPictures(MonoBehaviour destinationEntryEntry){ownerEntry=destinationEntryEntry;}
    public void Fetch(string addressEntry,Action<Sprite> doneEntry){
        if(disposedEntry||doneEntry==null)return;
        if(string.IsNullOrWhiteSpace(addressEntry)){doneEntry(null);return;}
        addressEntry=addressEntry.Trim();
        if(Prepared(addressEntry,out var imageEntry)||Repository(addressEntry,BundledEntry(addressEntry),out imageEntry)){doneEntry(imageEntry);return;}
        var diskEntry=DecodeDisk(addressEntry);
        if(diskEntry!=null){if(Repository(addressEntry,diskEntry,out imageEntry)){doneEntry(imageEntry);return;}DeleteDiskEntry(addressEntry);}
        if(!ownerEntry||!Uri.TryCreate(addressEntry,UriKind.Absolute,out var resourceEntryEntry)||(resourceEntryEntry.Scheme!="https"&&resourceEntryEntry.Scheme!="http")){doneEntry(null);return;}
        ownerEntry.StartCoroutine(DecodeEntryEntry(addressEntry,doneEntry));
    }
    static bool Prepared(string addressEntry,out Sprite imageEntry){if(!memoryEntry.TryGetValue(addressEntry,out imageEntry)||!imageEntry){imageEntry=null;return false;}return true;}
    static byte[] BundledEntry(string addressEntry){
        if(!Uri.TryCreate(addressEntry,UriKind.Absolute,out var resourceEntryEntry))return null;
        string fileEntry=Path.GetFileName(Uri.UnescapeDataString(resourceEntryEntry.AbsolutePath));
        if(string.IsNullOrEmpty(fileEntry)||!bundledEntry.TryGetValue(fileEntry,out var routeEntry))return null;
        var assetEntry=Resources.Load<TextAsset>(routeEntry);if(!assetEntry)return null;return assetEntry.bytes;
    }
    static bool Repository(string addressEntry,byte[] octets,out Sprite imageEntry){
        if(Prepared(addressEntry,out imageEntry))return true;imageEntry=null;if(octets==null||octets.Length==0)return false;
        var bitmap=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!bitmap.LoadImage(octets)){UnityEngine.Object.Destroy(bitmap);return false;}
        bitmap.name="WithdrawalChannelTexture";bitmap.wrapMode=TextureWrapMode.Clamp;
        imageEntry=Sprite.Create(bitmap,new Rect(0,0,bitmap.width,bitmap.height),new Vector2(.5f,.5f),100);imageEntry.name="WithdrawalChannelSprite";memoryEntry[addressEntry]=imageEntry;return true;
    }
    static string DiskRoute(string addressEntry)=>Path.Combine(Application.persistentDataPath,"channel-icons",ServiceCryptoEntry.Digest(addressEntry)+".png");
    static byte[] DecodeDisk(string addressEntry){try{var routeEntry=DiskRoute(addressEntry);if(!File.Exists(routeEntry))return null;var octets=File.ReadAllBytes(routeEntry);return octets.Length>0&&octets.Length<=1024*1024?octets:null;}catch(Exception){return null;}}
    static void EncodeDisk(string addressEntry,byte[] octets){if(octets==null||octets.Length==0||octets.Length>1024*1024)return;try{var routeEntry=DiskRoute(addressEntry);Directory.CreateDirectory(Path.GetDirectoryName(routeEntry));File.WriteAllBytes(routeEntry,octets);}catch(Exception){}}
    static void DeleteDiskEntry(string addressEntry){try{var routeEntry=DiskRoute(addressEntry);if(File.Exists(routeEntry))File.Delete(routeEntry);}catch(Exception){}}
    System.Collections.IEnumerator DecodeEntryEntry(string addressEntry,Action<Sprite> doneEntry){using(var query=UnityWebRequest.Get(addressEntry)){query.timeout=15;yield return query.SendWebRequest();if(query.result!=UnityWebRequest.Result.Success){if(!disposedEntry)doneEntry(null);yield break;}var octets=query.downloadHandler.data;if(!Repository(addressEntry,octets,out var imageEntry)){if(!disposedEntry)doneEntry(null);yield break;}EncodeDisk(addressEntry,octets);if(!disposedEntry)doneEntry(imageEntry);}}
    public void Dispose(){disposedEntry=true;}
}
}
