using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// «Play here!» banner (BetterAnalytics 1.11.0). The server answers every request from a site its owner listed
/// with 403 and JSON <c>{"peeps_blocked":1,"url":"https://...","title":"Play here!","text":"","button":"PLAY"}</c>.
/// Analytics, funnel and remote config pass their responses here; the first such answer covers the whole page with
/// a banner that cannot be closed and opens <c>url</c>. funnel.js does the same before Unity starts.
/// An answer without an http(s) url only stops the requests, no banner.
/// </summary>
public static class PeepsPlayHere
{
    [Serializable]
    public class Info
    {
        public int peeps_blocked;
        public string url = "";
        public string title = "";
        public string text = "";
        public string button = "";
    }

    /// <summary>The server blocked this site: analytics stops sending.</summary>
    public static bool IsBlocked { get; private set; }

    /// <summary>The banner is up (WebGL page or the fallback overlay).</summary>
    public static bool IsShown { get; private set; }

    /// <summary>Raised once, when the server blocked this site (also with an empty url).</summary>
    public static event Action<Info> Blocked;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern int PeepsPlayHere_Show(string json);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // Enter Play Mode without domain reload keeps statics between sessions
        IsBlocked = false;
        IsShown = false;
        Blocked = null;
    }

    /// <summary>
    /// Checks a finished request. True when the server answered peeps_blocked (banner shown if it has a url).
    /// </summary>
    public static bool Check(UnityWebRequest request)
    {
        if (request == null || request.responseCode != 403)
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
        if (string.IsNullOrEmpty(body) || body.IndexOf("peeps_blocked", StringComparison.Ordinal) < 0)
            return false;
        Info info = null;
        try
        {
            info = JsonUtility.FromJson<Info>(body);
        }
        catch
        {
            // not JSON
        }
        if (info == null || info.peeps_blocked == 0)
            return false;

        if (!IsBlocked)
        {
            IsBlocked = true;
            Debug.LogWarning("[Play here] The server blocked this site. " + (HasUrl(info) ? info.url : "(no url, no banner)"));
            try
            {
                Blocked?.Invoke(info);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        Show(info);
        return true;
    }

    /// <summary>Shows the banner (no-op without an http(s) url). Also a way to preview it.</summary>
    public static void Show(Info info)
    {
        if (IsShown || !HasUrl(info))
            return;
        if (string.IsNullOrEmpty(info.title)) info.title = "Play here!";
        if (string.IsNullOrEmpty(info.button)) info.button = "PLAY";
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IsShown = PeepsPlayHere_Show(JsonUtility.ToJson(info)) == 1;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Play here] " + e.Message);
        }
        if (IsShown)
            return;
#endif
        IsShown = true;
        var go = new GameObject("PeepsPlayHere");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.DontSave;
        go.AddComponent<PeepsPlayHereOverlay>().info = info;
    }

    static bool HasUrl(Info info)
    {
        if (info == null || string.IsNullOrEmpty(info.url))
            return false;
        string u = info.url.Trim();
        return u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Fallback banner outside a WebGL page (Editor preview, other platforms): IMGUI over everything, cannot be closed.
/// </summary>
[AddComponentMenu("")]
public class PeepsPlayHereOverlay : MonoBehaviour
{
    public PeepsPlayHere.Info info;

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
        GUI.Label(new Rect(cardRect.x, cardRect.y + h * 0.06f, w, h * 0.36f), info.title, titleStyle);
        if (!string.IsNullOrEmpty(info.text))
            GUI.Label(new Rect(cardRect.x + w * 0.05f, cardRect.y + h * 0.42f, w * 0.9f, h * 0.18f), info.text, textStyle);
        var buttonRect = new Rect(cardRect.x + w * 0.2f, cardRect.y + h * 0.64f, w * 0.6f, h * 0.26f);
        GUI.DrawTexture(buttonRect, button);
        GUI.Label(buttonRect, (char)0x25B6 + " " + info.button, buttonStyle);

        // the whole screen is the button; nothing reaches the game's IMGUI
        if (GUI.Button(full, GUIContent.none, GUIStyle.none))
            Application.OpenURL(info.url.Trim());
    }
}
