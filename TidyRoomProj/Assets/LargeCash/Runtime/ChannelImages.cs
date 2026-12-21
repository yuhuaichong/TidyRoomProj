using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace LargeCash {
// Known withdrawal logos ship with the app. Opening ringsCashArrowSetView used to wait on
// us-ct-md-common.yeoai.com (about 0.8-3.7s per icon) and then drop the sprites with the panel.
public sealed class ChannelImages : IDisposable {
    static readonly Dictionary<string,string> bundled=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"paypal.png","LargeCash/ChannelIcons/paypal"},{"us-cashapp.png","LargeCash/ChannelIcons/us-cashapp"},{"Venmo.png","LargeCash/ChannelIcons/Venmo"},{"Zelle.png","LargeCash/ChannelIcons/Zelle"}};
    static readonly Dictionary<string,Sprite> memory=new Dictionary<string,Sprite>();
    readonly MonoBehaviour owner;bool disposed;
    public ChannelImages(MonoBehaviour target){owner=target;}
    public void Load(string url,Action<Sprite> completed){
        if(disposed||completed==null)return;
        if(string.IsNullOrWhiteSpace(url)){completed(null);return;}
        url=url.Trim();
        if(Ready(url,out var sprite)||Store(url,Bundled(url),out sprite)){completed(sprite);return;}
        var disk=ReadDisk(url);
        if(disk!=null){if(Store(url,disk,out sprite)){completed(sprite);return;}DeleteDisk(url);}
        if(!owner||!Uri.TryCreate(url,UriKind.Absolute,out var uri)||(uri.Scheme!="https"&&uri.Scheme!="http")){completed(null);return;}
        owner.StartCoroutine(Read(url,completed));
    }
    static bool Ready(string url,out Sprite sprite){if(!memory.TryGetValue(url,out sprite)||!sprite){sprite=null;return false;}return true;}
    static byte[] Bundled(string url){
        if(!Uri.TryCreate(url,UriKind.Absolute,out var uri))return null;
        string file=Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
        if(string.IsNullOrEmpty(file)||!bundled.TryGetValue(file,out var path))return null;
        var asset=Resources.Load<TextAsset>(path);if(!asset)return null;return asset.bytes;
    }
    static bool Store(string url,byte[] bytes,out Sprite sprite){
        if(Ready(url,out sprite))return true;sprite=null;if(bytes==null||bytes.Length==0)return false;
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!texture.LoadImage(bytes)){UnityEngine.Object.Destroy(texture);return false;}
        texture.name="WithdrawalChannelTexture";texture.wrapMode=TextureWrapMode.Clamp;
        sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);sprite.name="WithdrawalChannelSprite";memory[url]=sprite;return true;
    }
    static string DiskPath(string url)=>Path.Combine(Application.persistentDataPath,"channel-icons",ServiceCrypto.Hash(url)+".png");
    static byte[] ReadDisk(string url){try{var path=DiskPath(url);if(!File.Exists(path))return null;var bytes=File.ReadAllBytes(path);return bytes.Length>0&&bytes.Length<=1024*1024?bytes:null;}catch(Exception){return null;}}
    static void WriteDisk(string url,byte[] bytes){if(bytes==null||bytes.Length==0||bytes.Length>1024*1024)return;try{var path=DiskPath(url);Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,bytes);}catch(Exception){}}
    static void DeleteDisk(string url){try{var path=DiskPath(url);if(File.Exists(path))File.Delete(path);}catch(Exception){}}
    System.Collections.IEnumerator Read(string url,Action<Sprite> completed){using(var request=UnityWebRequest.Get(url)){request.timeout=15;yield return request.SendWebRequest();if(request.result!=UnityWebRequest.Result.Success){if(!disposed)completed(null);yield break;}var bytes=request.downloadHandler.data;if(!Store(url,bytes,out var sprite)){if(!disposed)completed(null);yield break;}WriteDisk(url,bytes);if(!disposed)completed(sprite);}}
    public void Dispose(){disposed=true;}
}
}
