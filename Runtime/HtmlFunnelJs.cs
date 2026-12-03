using System.Runtime.InteropServices;

/// <summary>
/// Reads player/session ids assigned by WebGL template script funnel.js
/// so Analytics / AnalyticsFunnel use the same identity as HTML funnel events.
/// </summary>
public static class HtmlFunnelJs
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern string HtmlFunnel_GetPlayerId();

    [DllImport("__Internal")]
    static extern string HtmlFunnel_GetSessionId();

    [DllImport("__Internal")]
    static extern float HtmlFunnel_GetElapsedSec();

    [DllImport("__Internal")]
    static extern void HtmlFunnel_LogGameReady(float sec);

    [DllImport("__Internal")]
    static extern int HtmlFunnel_GameplayStart();

    [DllImport("__Internal")]
    static extern int HtmlFunnel_AdEvent(string type, string adEvent, string reason);
#endif

    /// <summary>
    /// Ad event through funnel.js (ADS_, BetterAnalytics 1.10.0). False without funnel.js or with an older one.
    /// </summary>
    public static bool AdEvent(string type, string adEvent, string reason)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            return HtmlFunnel_AdEvent(type ?? "", adEvent ?? "", reason ?? "") == 1;
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        return false;
    }

    /// <summary>
    /// Tells funnel.js about the first gameplay start. True when funnel.js sends HTML_ / gameplay_start itself;
    /// false without funnel.js (or with one older than BetterAnalytics 1.9.0), then C# has to send it.
    /// </summary>
    public static bool MarkGameplayStart()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            return HtmlFunnel_GameplayStart() == 1;
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        return false;
    }

    public static string GetPlayerId()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            string id = HtmlFunnel_GetPlayerId();
            if (!string.IsNullOrEmpty(id) && id.Trim().Length >= 2)
                return id.Trim();
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        return "";
    }

    public static string GetSessionId()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            string id = HtmlFunnel_GetSessionId();
            if (!string.IsNullOrEmpty(id))
                return id.Trim();
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        return "";
    }

    public static float GetElapsedSec()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            float sec = HtmlFunnel_GetElapsedSec();
            if (sec > 0f && !float.IsNaN(sec) && !float.IsInfinity(sec))
                return sec;
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        return 0f;
    }

    public static void LogGameReady(float sec)
    {
        if (sec < 0f || float.IsNaN(sec) || float.IsInfinity(sec))
            sec = 0f;
        string line = "[HTML funnel] game ready in " + (System.Math.Round(sec * 10f) / 10f).ToString("0.0") + "s";
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            HtmlFunnel_LogGameReady(sec);
            return;
        }
        catch
        {
            // Plugin missing or template without funnel.js
        }
#endif
        UnityEngine.Debug.Log(line);
    }
}
