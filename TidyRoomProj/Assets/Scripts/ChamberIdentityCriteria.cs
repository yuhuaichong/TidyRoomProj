using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class ChamberIdentitySettings
    {
        public int nameMinLength=3,nameMaxLength=15;
        public int[] nameChangeCosts={900,1900,2900};
        public int CostEntry(long changesEntry)
        {return changesEntry<1 || nameChangeCosts==null || nameChangeCosts.Length==0?0:nameChangeCosts[(int)Math.Min(changesEntry-1,nameChangeCosts.Length-1)];}
    }
    public static class ChamberIdentityCriteria
    {
        [Serializable] sealed class FilterRecord {public string[] words,patterns;}
        static HashSet<string> wordsEntry;
        static string[] patternsEntry;
        public static bool CheckSound(string titleEntry,ChamberIdentitySettings settingsEntry,out string issue)
        {
            issue=null;
            if(string.IsNullOrEmpty(titleEntry) || titleEntry.Length<settingsEntry.nameMinLength)
                issue=string.Format(ChamberDirectory.CopyEntry("NAME_TOO_SHORT","Name must have at least {0} characters."),settingsEntry.nameMinLength);
            else if(titleEntry.Length>settingsEntry.nameMaxLength)
                issue=string.Format(ChamberDirectory.CopyEntry("NAME_TOO_LONG","Name must have at most {0} characters."),settingsEntry.nameMaxLength);
            else
            {
                if(wordsEntry==null)
                {
                    var recordEntry=JsonUtility.FromJson<FilterRecord>(Resources.Load<TextAsset>("NameFilters").text);
                    wordsEntry=new HashSet<string>(recordEntry.words,StringComparer.Ordinal);patternsEntry=recordEntry.patterns;
                }
                string lowerEntryEntry=titleEntry.ToLower();bool malformed=wordsEntry.Contains(lowerEntryEntry);
                if(!malformed)foreach(string patternEntry in patternsEntry)if(Regex.IsMatch(lowerEntryEntry,patternEntry)){malformed=true;break;}
                if(!malformed)foreach(char characterEntry in titleEntry)if(!char.IsLetterOrDigit(characterEntry)){malformed=true;break;}
                if(malformed)issue=ChamberDirectory.CopyEntry("ENTER_A_VALID_NAME","Enter a valid name.");
            }
            return issue==null;
        }
    }
}
