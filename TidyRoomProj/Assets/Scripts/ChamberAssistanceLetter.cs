using System;
using System.Text;

namespace LxHdCode
{
    public static class ChamberAssistanceLetter
    {
        const string NoiseEntry="0123456789ABCDEF";
        public static string Construct(string signatureEntry,string revisionEntryEntry,Func<int,int,int> randomEntry=null)
        {
            randomEntry??=UnityEngine.Random.Range;
            string escapedEntry=Uri.EscapeDataString(signatureEntry??"");
            var mixedEntry=new StringBuilder(escapedEntry.Length*2+1);mixedEntry.Append(NoiseEntry[randomEntry(0,NoiseEntry.Length)]);
            foreach(char characterEntry in escapedEntry){mixedEntry.Append(characterEntry);mixedEntry.Append(NoiseEntry[randomEntry(0,NoiseEntry.Length)]);}
            string encodedEntry=Uri.EscapeDataString(Convert.ToBase64String(Encoding.UTF8.GetBytes(mixedEntry.ToString())));
            return "mailto:support@circle.gs?subject=Tidy%20Room%20Support%20Request&body=UserID:%20"+encodedEntry+
                "%0AAppVersion:%20"+Uri.EscapeDataString(revisionEntryEntry??"")+"%0A%0A%E2%86%93"+
                "%20Please%20provide%20details%20of%20your%20issue%20here%20%E2%86%93%0A%0A%0A";
        }
    }
}
