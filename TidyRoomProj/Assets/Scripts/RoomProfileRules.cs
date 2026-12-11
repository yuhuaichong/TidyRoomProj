using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class RoomProfileConfig
    {
        public int nameMinLength=3,nameMaxLength=15;
        public int[] nameChangeCosts={900,1900,2900};
        public int Cost(long changes)
        {return changes<1 || nameChangeCosts==null || nameChangeCosts.Length==0?0:nameChangeCosts[(int)Math.Min(changes-1,nameChangeCosts.Length-1)];}
    }
    public static class RoomProfileRules
    {
        [Serializable] sealed class FilterData {public string[] words,patterns;}
        static HashSet<string> words;
        static string[] patterns;
        public static bool IsValid(string name,RoomProfileConfig config,out string error)
        {
            error=null;
            if(string.IsNullOrEmpty(name) || name.Length<config.nameMinLength)
                error=string.Format(RoomCatalog.Text("NAME_TOO_SHORT","Name must have at least {0} characters."),config.nameMinLength);
            else if(name.Length>config.nameMaxLength)
                error=string.Format(RoomCatalog.Text("NAME_TOO_LONG","Name must have at most {0} characters."),config.nameMaxLength);
            else
            {
                if(words==null)
                {
                    var data=JsonUtility.FromJson<FilterData>(Resources.Load<TextAsset>("NameFilters").text);
                    words=new HashSet<string>(data.words,StringComparer.Ordinal);patterns=data.patterns;
                }
                string lower=name.ToLower();bool invalid=words.Contains(lower);
                if(!invalid)foreach(string pattern in patterns)if(Regex.IsMatch(lower,pattern)){invalid=true;break;}
                if(!invalid)foreach(char character in name)if(!char.IsLetterOrDigit(character)){invalid=true;break;}
                if(invalid)error=RoomCatalog.Text("ENTER_A_VALID_NAME","Enter a valid name.");
            }
            return error==null;
        }
    }
}
