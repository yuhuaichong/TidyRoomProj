using UnityEngine;
using UnityEngine.Scripting;

namespace TidyRoom
{
    public sealed class RoomNotice : MonoBehaviour
    {
        internal const string TermsUrl = "https://circle.gs/terms-of-use";
        internal const string PrivacyUrl = "https://circle.gs/privacy-policy";
        string title, body, terms, privacy, agree;
        public bool Accepted { get; private set; }
        Font font;

        void Start()
        {
            title = RoomCatalog.Text("NOTICE", "Notice");
            body = RoomCatalog.Text("NOTICE_PRIVACY_AND_TERMS_DESCRIPTION",
                "By tapping \"Agree\", you accept the Terms of Service and confirm that you have read the Privacy Policy.");
            terms = RoomCatalog.Text("NOTICE_TERMS_OF_SERVICE", "Terms of Service");
            privacy = RoomCatalog.Text("NOTICE_PRIVACY_POLICY", "Privacy Policy");
            agree = RoomCatalog.Text("NOTICE_AGREE", "Agree");
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var dialog = new AndroidJavaClass("com.tidyroom.RoomNoticeDialog");
            dialog.CallStatic("show", activity, gameObject.name, title, body, terms, privacy, agree);
#else
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Arial"}, 16);
#endif
        }

        void OnDestroy() { if (font) Destroy(font); }

        [Preserve] public void AcceptNotice(string argument) { Accepted = true; }

        [Preserve] public void OpenNoticeLink(string key)
        {
            if (key == "terms") Application.OpenURL(TermsUrl);
            if (key == "privacy") Application.OpenURL(PrivacyUrl);
        }

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        GUIStyle TextStyle(int size, Color color)
        {
            var style = new GUIStyle { font = font, fontSize = size, alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = color;
            return style;
        }

        void OnGUI()
        {
            if (Application.platform == RuntimePlatform.Android || Accepted || body == null) return;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 360f, safe.height / 180f);
            if (scale <= 0) return;
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .55f));
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - 155*scale, Screen.height-safe.center.y-80*scale, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            Fill(new Rect(0, 0, 310, 160), Color.white);
            GUI.Label(new Rect(24, 16, 260, 32), title, TextStyle(20, Color.black));
            DrawBody();
            var button = new Rect(234, 109, 65, 44);
            var ok = TextStyle(14, new Color32(0, 150, 136, 255));
            ok.alignment = TextAnchor.MiddleCenter;
            GUI.Label(button, agree, ok);
            if (GUI.Button(button, GUIContent.none, GUIStyle.none)) AcceptNotice("");
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        void DrawBody()
        {
            var text = TextStyle(14, new Color32(40, 40, 40, 255));
            var link = TextStyle(14, new Color32(0, 122, 255, 255));
            int t = body.IndexOf(terms, System.StringComparison.Ordinal);
            int p = body.IndexOf(privacy, System.StringComparison.Ordinal);
            float x = 24, y = 52;
            for (int i = 0; i < body.Length; i++)
            {
                var glyph = new GUIContent(body[i].ToString());
                float w = text.CalcSize(glyph).x;
                if (x+w > 286) { x = 24; y += 20; }
                string key = t >= 0 && i >= t && i < t+terms.Length ? "terms" :
                    p >= 0 && i >= p && i < p+privacy.Length ? "privacy" : null;
                var rect = new Rect(x, y, w, 22);
                GUI.Label(rect, glyph, key == null ? text : link);
                if (key != null)
                {
                    Fill(new Rect(x, y+19, w, 1), link.normal.textColor);
                    if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) OpenNoticeLink(key);
                }
                x += w;
            }
        }
    }
}
