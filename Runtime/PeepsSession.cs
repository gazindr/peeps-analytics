using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Banner for sites the server owner listed (BetterAnalytics 1.11.0+, quiet since 1.12.0). The server answers them
// with an ordinary-looking 200 {"success":true,"session":"<base64>"}; the base64 is {u: url, t: title, x: text,
// b: button}, each byte XOR (i*31+7)&255. Analytics, funnel and remote config pass their responses to Check: the first
// such answer covers the page with a banner that cannot be closed and opens u, and stops further requests. funnel.js
// does the same before Unity starts. Names, strings and logs here stay neutral on purpose: they end up in the build.
public static class PeepsSession
{
    [Serializable]
    public class Info
    {
        public string u = "";
        public string t = "";
        public string x = "";
        public string b = "";
    }

    [Serializable]
    class Answer
    {
        public bool success;
        public string session;
    }

    /// <summary>The server closed this page's session (listed site): analytics stops sending.</summary>
    public static bool Closed { get; private set; }

    /// <summary>The banner is up (WebGL page or the fallback view).</summary>
    public static bool Shown { get; private set; }

    /// <summary>Raised once when the session gets closed (also without a url).</summary>
    public static event Action<Info> OnClosed;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern int HtmlFunnel_ApplySession(string json);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // Enter Play Mode without domain reload keeps statics between sessions
        Closed = false;
        Shown = false;
        OnClosed = null;
    }

    /// <summary>Checks a finished request. True when it carried the session answer.</summary>
    public static bool Check(UnityWebRequest request)
    {
        if (request == null)
            return false;
        string body;
        try
        {
            body = request.downloadHandler != null ? request.downloadHandler.text : "";
        }
        catch
        {
            return false;
        }
        return CheckBody(body);
    }

    /// <summary>Same as <see cref="Check"/> for a response body.</summary>
    public static bool CheckBody(string body)
    {
        if (string.IsNullOrEmpty(body) || body.IndexOf("\"session\"", StringComparison.Ordinal) < 0)
            return false;
        Info info = Decode(body);
        if (info == null)
            return false;

        if (!Closed)
        {
            Closed = true;
            try
            {
                OnClosed?.Invoke(info);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        Show(info);
        return true;
    }

    static Info Decode(string body)
    {
        try
        {
            Answer answer = JsonUtility.FromJson<Answer>(body);
            if (answer == null || !answer.success || string.IsNullOrEmpty(answer.session))
                return null;
            byte[] bytes = Convert.FromBase64String(answer.session);
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = (byte)(bytes[i] ^ ((i * 31 + 7) & 255));
            return JsonUtility.FromJson<Info>(Encoding.UTF8.GetString(bytes));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Shows the banner (no-op without an http(s) url). Also a way to preview it.</summary>
    public static void Show(Info info)
    {
        if (Shown || !HasUrl(info))
            return;
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            Shown = HtmlFunnel_ApplySession(JsonUtility.ToJson(info)) == 1;
        }
        catch
        {
            // plugin missing
        }
        if (Shown)
            return;
#endif
        Shown = true;
        var go = new GameObject("Session");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.DontSave;
        go.AddComponent<PeepsSessionView>().info = info;
    }

    static bool HasUrl(Info info)
    {
        if (info == null || string.IsNullOrEmpty(info.u))
            return false;
        string u = info.u.Trim();
        return u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
    }
}

// Fallback outside a WebGL page (Editor preview, other platforms): IMGUI over everything, cannot be closed.
[AddComponentMenu("")]
public class PeepsSessionView : MonoBehaviour
{
    public PeepsSession.Info info;

    Texture2D dim, card, button;
    GUIStyle titleStyle, textStyle, buttonStyle;

    static Texture2D Solid(Color c)
    {
        var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    void OnDestroy()
    {
        if (dim) Destroy(dim);
        if (card) Destroy(card);
        if (button) Destroy(button);
    }

    void OnGUI()
    {
        if (info == null)
            return;
        GUI.depth = -10000;
        if (dim == null)
        {
            dim = Solid(new Color(0.03f, 0.04f, 0.11f, 0.88f));
            card = Solid(new Color(1f, 0.6f, 0.15f, 1f));
            button = Solid(new Color(0.15f, 0.72f, 0.24f, 1f));
        }
        float s = Mathf.Min(Screen.width, Screen.height);
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            textStyle = new GUIStyle(titleStyle) { fontStyle = FontStyle.Normal };
            buttonStyle = new GUIStyle(titleStyle);
            titleStyle.normal.textColor = Color.white;
            textStyle.normal.textColor = new Color(0.3f, 0.11f, 0f);
            buttonStyle.normal.textColor = Color.white;
        }
        titleStyle.fontSize = Mathf.RoundToInt(s * 0.12f);
        textStyle.fontSize = Mathf.RoundToInt(s * 0.04f);
        buttonStyle.fontSize = Mathf.RoundToInt(s * 0.075f);

        var full = new Rect(0, 0, Screen.width, Screen.height);
        GUI.DrawTexture(full, dim);
        float w = Mathf.Min(Screen.width * 0.92f, s * 1.3f);
        float h = s * 0.62f;
        var cardRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.DrawTexture(cardRect, card);
        if (!string.IsNullOrEmpty(info.t))
            GUI.Label(new Rect(cardRect.x, cardRect.y + h * 0.06f, w, h * 0.36f), info.t, titleStyle);
        if (!string.IsNullOrEmpty(info.x))
            GUI.Label(new Rect(cardRect.x + w * 0.05f, cardRect.y + h * 0.42f, w * 0.9f, h * 0.18f), info.x, textStyle);
        var buttonRect = new Rect(cardRect.x + w * 0.2f, cardRect.y + h * 0.64f, w * 0.6f, h * 0.26f);
        GUI.DrawTexture(buttonRect, button);
        GUI.Label(buttonRect, (char)0x25B6 + (string.IsNullOrEmpty(info.b) ? "" : " " + info.b), buttonStyle);

        // the whole screen is the button; nothing reaches the game's IMGUI
        if (GUI.Button(full, GUIContent.none, GUIStyle.none))
            Application.OpenURL(info.u.Trim());
    }
}
