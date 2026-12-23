using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static class AssistanceSignatureValidation
{
    public static string BodyEntry(string addressEntry)
    {return Uri.UnescapeDataString(new Uri(addressEntry).Query.Split(new[]{"&body="},StringSplitOptions.None)[1]);}
    public static string DecodeEntry(string bodyEntry)
    {
        string encodedEntry=bodyEntry.Split('\n')[0].Substring("UserID: ".Length);
        string mixedEntry=Encoding.UTF8.GetString(Convert.FromBase64String(encodedEntry));
        return Uri.UnescapeDataString(string.Concat(Enumerable.Range(0,(mixedEntry.Length-1)/2).Select(offsetEntry=>mixedEntry[1+offsetEntry*2])));
    }
    [MenuItem("Tidy Room/Verify Support Identity")]
    static void RunEntryEntry()
    {
        var summaryEntryEntry=new List<string>();int tagEntry=0;var randomEntry=UnityEngine.Random.state;
        try
        {
            string addressEntry=ChamberAssistanceLetter.Construct("123456789","86",(minimumEntry,maximumEntry)=>maximumEntry-1),bodyEntry=BodyEntry(addressEntry);
            string mixedEntry=Encoding.UTF8.GetString(Convert.FromBase64String(bodyEntry.Split('\n')[0].Substring(8)));
            if(mixedEntry!="F1F2F3F4F5F6F7F8F9F" || DecodeEntry(bodyEntry)!="123456789")throw new InvalidOperationException("Native numeric identity interleaving mismatch.");
            summaryEntryEntry.Add("The original sixteen-character noise alphabet interleaves one prefix and one character after every escaped identity character.");
            string signatureEntry="device&value=1#part /\u623f\u95f4";
            addressEntry=ChamberSession.AssistanceLetterAddress(signatureEntry,"86");bodyEntry=BodyEntry(addressEntry);
            if(DecodeEntry(bodyEntry)!=signatureEntry || new Uri(addressEntry).Fragment!="")throw new InvalidOperationException("Reserved or Unicode identity encoding mismatch.");
            summaryEntryEntry.Add("The runtime settings helper round-trips reserved and Unicode device identifiers without injecting URL parameters or a fragment.");
            if(!addressEntry.StartsWith("mailto:support@circle.gs?subject=Tidy%20Room%20Support%20Request&body=UserID:%20",StringComparison.Ordinal) ||
                !bodyEntry.EndsWith("\nAppVersion: 86\n\n\u2193 Please provide details of your issue here \u2193\n\n\n",StringComparison.Ordinal))
                throw new InvalidOperationException("Native support draft envelope mismatch.");
            summaryEntryEntry.Add("Recipient, subject, version line, arrows, issue prompt and trailing blank lines preserve the native draft format.");
            summaryEntryEntry.Add("Scope: pure URL generation and decoding fixtures in the current Unity editor. No mail application opened, message sent, device operation or APK build.");
        }
        catch(Exception issue){tagEntry=1;summaryEntryEntry.Add("FAILED "+issue);}
        finally{UnityEngine.Random.state=randomEntry;}
        string exit=Path.GetFullPath("../Analysis/Validation");
        File.WriteAllLines(Path.Combine(exit,"support-identity.txt"),summaryEntryEntry);
        File.WriteAllText(Path.Combine(exit,"support-identity-exit.txt"),tagEntry.ToString());
        ChamberAuthoringCondition.EnterRegardingInspection();
    }
}

}
