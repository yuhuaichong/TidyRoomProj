// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace XrCode
{
    // A complete validated snapshot. Parse first; publish only after the whole
    // envelope is readable. Missing/invalid fields retain these local defaults.
    internal sealed class CommercialConfig
    {
        internal string Version = "";
        internal bool LevelDiffMode = true;
        internal float DiffVal = 168.8f;
        internal bool OpenScreenAd;
        internal int[] ClockLvArr = { 4, 7, 14, 26, 1000 };
        internal int[] ClockTimeArr = { 30, 30, 30, 30, 30 };
        internal int LimitLinkCount = 7;
        internal int[] PassiveAdLvArr = { 7, 12, 25, 1000 };
        internal int[] PassiveAdWeightArr = { 1, 20, 30, 40 };
        internal int[] ActiveAdLvArr = { 7, 13, 18, 1000 };
        internal int[] ActiveAdWeightArr = { 1, 20, 50, 60 };
        internal int[] PassiveCountArr = { 2, 3, 4 };
        internal int[] PassiveCountLvArr = { 7, 12, 20, 30 };
        internal string[] PsvCountWeight = { "031", "151", "352", "361", "461" };
        internal bool ActAdResetPsv = true;
        internal int AfInitLevel = 1;
        internal bool? AFJustState;

        internal static CommercialConfig Parse(string payload)
        {
            try
            {
                JToken root = JToken.Parse(payload);
                if (root is JArray array && array.Count == 1)
                    root = array[0];
                if (!(root is JObject envelope))
                    throw new FormatException("Expected a config object.");

                var config = new CommercialConfig();
                JToken ext = envelope["ext"];
                if (ext == null || ext.Type == JTokenType.Null)
                    return config;
                if (ext.Type == JTokenType.String)
                    ext = JToken.Parse((string)ext);
                if (!(ext is JObject fields))
                    throw new FormatException("Expected an ext object.");

                if (fields["Version_A"]?.Type == JTokenType.String)
                    config.Version = (string)fields["Version_A"];
                ReadBool(fields, "LevelDiffMode", ref config.LevelDiffMode);
                ReadBool(fields, "OpenScreenAd", ref config.OpenScreenAd);
                ReadBool(fields, "ActAdResetPsv", ref config.ActAdResetPsv);
                if (bool.TryParse(Text(fields["AFJustState"]), out bool af))
                    config.AFJustState = af;
                if (float.TryParse(Text(fields["DiffVal"]), NumberStyles.Float, CultureInfo.InvariantCulture, out float diff)
                    && !float.IsNaN(diff) && !float.IsInfinity(diff) && diff >= 0)
                    config.DiffVal = diff;
                ReadPositiveInt(fields, "LimitLinkCount", ref config.LimitLinkCount);
                ReadPositiveInt(fields, "AfInitLevel", ref config.AfInitLevel);

                ReadInts(fields, "ClockLvArr", ref config.ClockLvArr, 1, int.MaxValue, true);
                ReadInts(fields, "ClockTimeArr", ref config.ClockTimeArr, 10, int.MaxValue);
                ReadInts(fields, "PassiveAdLvArr", ref config.PassiveAdLvArr, 1, int.MaxValue, true);
                ReadInts(fields, "PassiveAdWeightArr", ref config.PassiveAdWeightArr, 0, 100);
                ReadInts(fields, "ActiveAdLvArr", ref config.ActiveAdLvArr, 1, int.MaxValue, true);
                ReadInts(fields, "ActiveAdWeightArr", ref config.ActiveAdWeightArr, 0, 100);
                ReadInts(fields, "PassiveCountArr", ref config.PassiveCountArr, 1, int.MaxValue);
                ReadInts(fields, "PassiveCountLvArr", ref config.PassiveCountLvArr, 1, int.MaxValue, true);
                string weights = Text(fields["PsvCountWeight"]);
                if (weights != null)
                {
                    string[] parts = weights.Split(',').Select(x => x.Trim()).ToArray();
                    if (parts.All(x => x.Length > 0 && x.All(c => c >= '0' && c <= '9')))
                        config.PsvCountWeight = parts;
                }
                return config;
            }
            catch (JsonException error)
            {
                throw new FormatException("Unreadable backend config.", error);
            }
            catch (ArgumentNullException error)
            {
                throw new FormatException("Empty backend config.", error);
            }
        }

        internal bool Apply(bool allowDiffVal)
        {
            bool luckyChanged = !ClockLvArr.SequenceEqual(GameDefines.ClockLvArr)
                || !ClockTimeArr.SequenceEqual(GameDefines.ClockTimeArr)
                || LimitLinkCount != GameDefines.LimitLinkCount;
            GameDefines.ifIAA = false;
            GameDefines.Version_A = Version;
            GameDefines.LevelDiffMode = LevelDiffMode;
            if (allowDiffVal)
                GameDefines.DiffVal = DiffVal;
            GameDefines.OpenScreenAd = OpenScreenAd;
            GameDefines.ClockLvArr = ClockLvArr;
            GameDefines.ClockTimeArr = ClockTimeArr;
            GameDefines.LimitLinkCount = LimitLinkCount;
            GameDefines.PassiveAdLvArr = PassiveAdLvArr;
            GameDefines.PassiveAdWeightArr = PassiveAdWeightArr;
            GameDefines.ActiveAdLvArr = ActiveAdLvArr;
            GameDefines.ActiveAdWeightArr = ActiveAdWeightArr;
            GameDefines.PassiveCountArr = PassiveCountArr;
            GameDefines.PassiveCountLvArr = PassiveCountLvArr;
            GameDefines.PsvCountWeight = PsvCountWeight;
            GameDefines.ActAdResetPsv = ActAdResetPsv;
            GameDefines.AfInitLevel = AfInitLevel;
            return luckyChanged;
        }

        internal static void ResetDefaults()
        {
            new CommercialConfig().Apply(true);
            GameDefines.AFJustState = true;
        }

        private static string Text(JToken token)
        {
            return token is JValue value && value.Value != null
                ? Convert.ToString(value.Value, CultureInfo.InvariantCulture) : null;
        }

        private static void ReadBool(JObject fields, string key, ref bool value)
        {
            if (bool.TryParse(Text(fields[key]), out bool parsed))
                value = parsed;
        }

        private static void ReadPositiveInt(JObject fields, string key, ref int value)
        {
            if (int.TryParse(Text(fields[key]), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) && parsed > 0)
                value = parsed;
        }

        private static void ReadInts(JObject fields, string key, ref int[] values, int min, int max, bool ascending = false)
        {
            string text = Text(fields[key]);
            if (text == null)
                return;
            string[] parts = text.Split(',');
            int[] parsed = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed[i])
                    || parsed[i] < min || parsed[i] > max || (ascending && i > 0 && parsed[i] <= parsed[i - 1]))
                    return;
            }
            values = parsed;
        }
    }
}

}
