mergeInto(LibraryManager.library, {
    HtmlFunnel_GetPlayerId: function () {
        var str = '';
        try {
            if (window.funnel && typeof window.funnel.getPlayerId === 'function')
                str = String(window.funnel.getPlayerId() || '');
        } catch (e) { /* ignore */ }
        var len = lengthBytesUTF8(str) + 1;
        var buffer = _malloc(len);
        stringToUTF8(str, buffer, len);
        return buffer;
    },

    HtmlFunnel_GetSessionId: function () {
        var str = '';
        try {
            if (window.funnel && typeof window.funnel.getSessionId === 'function')
                str = String(window.funnel.getSessionId() || '');
        } catch (e) { /* ignore */ }
        var len = lengthBytesUTF8(str) + 1;
        var buffer = _malloc(len);
        stringToUTF8(str, buffer, len);
        return buffer;
    },

    HtmlFunnel_GetElapsedSec: function () {
        try {
            if (window.funnel && typeof window.funnel.getElapsedSec === 'function')
                return window.funnel.getElapsedSec();
        } catch (e) { /* ignore */ }
        return 0;
    },

    // 1 = funnel.js took it (it sends HTML_ / gameplay_start once per page), 0 = old funnel.js or none
    HtmlFunnel_GameplayStart: function () {
        try {
            if (window.funnel && typeof window.funnel.gameplayStart === 'function') {
                window.funnel.gameplayStart('unity');
                return 1;
            }
        } catch (e) { /* ignore */ }
        return 0;
    },

    // 1 = funnel.js sent the ad event (ADS_, BetterAnalytics 1.10.0), 0 = funnel.js older than that or none
    HtmlFunnel_AdEvent: function (type, adEvent, reason) {
        try {
            if (window.funnel && typeof window.funnel.ad === 'function')
                return window.funnel.ad(UTF8ToString(type), UTF8ToString(adEvent), UTF8ToString(reason)) ? 1 : 0;
        } catch (e) { /* ignore */ }
        return 0;
    },

    HtmlFunnel_LogGameReady: function (sec) {
        try {
            if (window.funnel && typeof window.funnel.logGameReady === 'function') {
                window.funnel.logGameReady(sec);
                return;
            }
        } catch (e) { /* ignore */ }
        try {
            var n = Number(sec);
            if (!isFinite(n) || n < 0) n = 0;
            console.log('[HTML funnel] game ready in ' + (Math.round(n * 10) / 10).toFixed(1) + 's');
        } catch (e2) { /* ignore */ }
    }
});
