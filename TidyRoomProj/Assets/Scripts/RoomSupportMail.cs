using System;
using System.Text;

namespace TidyRoom
{
    public static class RoomSupportMail
    {
        const string Noise="0123456789ABCDEF";
        public static string Create(string identity,string version,Func<int,int,int> random=null)
        {
            random??=UnityEngine.Random.Range;
            string escaped=Uri.EscapeDataString(identity??"");
            var mixed=new StringBuilder(escaped.Length*2+1);mixed.Append(Noise[random(0,Noise.Length)]);
            foreach(char character in escaped){mixed.Append(character);mixed.Append(Noise[random(0,Noise.Length)]);}
            string encoded=Uri.EscapeDataString(Convert.ToBase64String(Encoding.UTF8.GetBytes(mixed.ToString())));
            return "mailto:support@circle.gs?subject=Tidy%20Room%20Support%20Request&body=UserID:%20"+encoded+
                "%0AAppVersion:%20"+Uri.EscapeDataString(version??"")+"%0A%0A%E2%86%93"+
                "%20Please%20provide%20details%20of%20your%20issue%20here%20%E2%86%93%0A%0A%0A";
        }
    }
}
