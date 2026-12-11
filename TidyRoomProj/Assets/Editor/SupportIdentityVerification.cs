using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static class SupportIdentityVerification
{
    public static string Body(string url)
    {return Uri.UnescapeDataString(new Uri(url).Query.Split(new[]{"&body="},StringSplitOptions.None)[1]);}
    public static string Decode(string body)
    {
        string encoded=body.Split('\n')[0].Substring("UserID: ".Length);
        string mixed=Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
        return Uri.UnescapeDataString(string.Concat(Enumerable.Range(0,(mixed.Length-1)/2).Select(index=>mixed[1+index*2])));
    }
    [MenuItem("Tidy Room/Verify Support Identity")]
    static void Run()
    {
        var report=new List<string>();int code=0;var random=UnityEngine.Random.state;
        try
        {
            string url=RoomSupportMail.Create("123456789","86",(min,max)=>max-1),body=Body(url);
            string mixed=Encoding.UTF8.GetString(Convert.FromBase64String(body.Split('\n')[0].Substring(8)));
            if(mixed!="F1F2F3F4F5F6F7F8F9F" || Decode(body)!="123456789")throw new InvalidOperationException("Native numeric identity interleaving mismatch.");
            report.Add("The original sixteen-character noise alphabet interleaves one prefix and one character after every escaped identity character.");
            string identity="device&value=1#part /\u623f\u95f4";
            url=RoomGame.SupportMailUrl(identity,"86");body=Body(url);
            if(Decode(body)!=identity || new Uri(url).Fragment!="")throw new InvalidOperationException("Reserved or Unicode identity encoding mismatch.");
            report.Add("The runtime settings helper round-trips reserved and Unicode device identifiers without injecting URL parameters or a fragment.");
            if(!url.StartsWith("mailto:support@circle.gs?subject=Tidy%20Room%20Support%20Request&body=UserID:%20",StringComparison.Ordinal) ||
                !body.EndsWith("\nAppVersion: 86\n\n\u2193 Please provide details of your issue here \u2193\n\n\n",StringComparison.Ordinal))
                throw new InvalidOperationException("Native support draft envelope mismatch.");
            report.Add("Recipient, subject, version line, arrows, issue prompt and trailing blank lines preserve the native draft format.");
            report.Add("Scope: pure URL generation and decoding fixtures in the current Unity editor. No mail application opened, message sent, device operation or APK build.");
        }
        catch(Exception error){code=1;report.Add("FAILED "+error);}
        finally{UnityEngine.Random.state=random;}
        string output=Path.GetFullPath("../Analysis/Validation");
        File.WriteAllLines(Path.Combine(output,"support-identity.txt"),report);
        File.WriteAllText(Path.Combine(output,"support-identity-exit.txt"),code.ToString());
        RoomEditorStatus.OpenForReview();
    }
}
