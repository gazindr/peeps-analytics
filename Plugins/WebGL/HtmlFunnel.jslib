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

    // «Play here!» banner (BetterAnalytics 1.11.0): json {url, title, text, button}. funnel.js 6+ draws it (and may have
    // drawn it before Unity started); without funnel.js the copy below does. 1 = shown, 0 = no valid url.
    PeepsPlayHere_Show: function (json) {
        var info = null;
        try { info = JSON.parse(UTF8ToString(json)); } catch (e) { return 0; }
        try {
            if (window.funnel && typeof window.funnel.playHere === 'function')
                return window.funnel.playHere(info) ? 1 : 0;
        } catch (e1) { /* ignore */ }

        // <play-here> BetterAnalytics 1.11.0. The same block is in Plugins/WebGL/HtmlFunnel.jslib (build without funnel.js): keep both equal.
        // The server answers every request from a site its owner listed (nginx $pirate_site) with 403 and
        // {"peeps_blocked":1,"url":"https://...","title":"Play here!","text":"","button":"PLAY"}. The page then gets a
        // full-screen banner that cannot be closed; a click opens url. No http(s) url = no banner.
        function peepsPlayHereInfo(text) {
            if (!text || String(text).indexOf('peeps_blocked') < 0) return null;
            try {
                var o = JSON.parse(String(text));
                if (o && o.peeps_blocked) return o;
            } catch (e) { /* ignore */ }
            return null;
        }

        function peepsPlayHereShow(info) {
            if (typeof window.__peepsPlayHere === 'function' && window.__peepsPlayHere !== peepsPlayHereShow)
                return window.__peepsPlayHere(info);
            window.__peepsPlayHere = peepsPlayHereShow;
            info = info || {};
            var url = String(info.url || '').trim();
            if (!/^https?:\/\//i.test(url)) return false;
            if (window.__peepsPlayHereShown) return true;
            window.__peepsPlayHereShown = true;

            var title = String(info.title || 'Play here!');
            var text = String(info.text || '');
            var button = String(info.button || 'PLAY');
            var styled = [];

            function css(el, rules) {
                styled.push([el, rules]);
                for (var k in rules)
                    if (Object.prototype.hasOwnProperty.call(rules, k)) el.style.setProperty(k, rules[k], 'important');
                return el;
            }
            function box(tag, content, rules) {
                var el = document.createElement(tag);
                if (content) el.textContent = content;
                return css(el, rules);
            }
            function open(e) {
                if (e) {
                    try { e.preventDefault(); e.stopPropagation(); } catch (e0) { /* ignore */ }
                }
                var w = null;
                try { w = window.open(url, '_blank'); } catch (e1) { /* ignore */ }
                if (w) {
                    try { w.opener = null; } catch (e2) { /* ignore */ }
                    return;
                }
                // popups blocked (sandboxed iframe): leave the page itself
                try { window.top.location.href = url; return; } catch (e3) { /* ignore */ }
                try { window.location.href = url; } catch (e4) { /* ignore */ }
            }

            var anim = document.createElement('style');
            anim.textContent = '@keyframes peepsPlayHerePulse{0%,100%{transform:scale(1)}50%{transform:scale(1.045)}}';

            var root = box('div', '', {
                position: 'fixed', left: '0', top: '0', right: '0', bottom: '0', width: '100vw', height: '100vh',
                margin: '0', padding: '4vmin', 'box-sizing': 'border-box', 'z-index': '2147483647',
                display: 'flex', 'align-items': 'center', 'justify-content': 'center',
                background: 'rgba(8,10,28,0.88)', opacity: '1', visibility: 'visible', 'pointer-events': 'auto',
                transform: 'none', filter: 'none', 'clip-path': 'none', cursor: 'pointer',
                'font-family': '"Arial Black", Arial, Helvetica, sans-serif', 'user-select': 'none',
                'touch-action': 'manipulation'
            });
            root.id = 'peeps-play-here';
            var card = box('a', '', {
                display: 'flex', 'flex-direction': 'column', 'align-items': 'center', gap: '3.5vmin',
                width: 'min(94vw, 1100px)', 'max-height': '92vh', padding: '6vmin 5vmin', 'box-sizing': 'border-box',
                'border-radius': '32px', background: 'linear-gradient(160deg, #ffd23f 0%, #ff7b1c 100%)',
                'box-shadow': '0 0 0 8px #ffffff, 0 24px 70px rgba(0,0,0,0.65)', color: '#ffffff',
                'text-decoration': 'none', 'text-align': 'center', animation: 'peepsPlayHerePulse 1.4s ease-in-out infinite'
            });
            card.href = url;
            card.target = '_blank';
            card.rel = 'noopener';
            card.appendChild(box('div', title, {
                'font-size': 'clamp(48px, 15vmin, 160px)', 'font-weight': '900', 'line-height': '1.05',
                color: '#ffffff', 'text-shadow': '0 6px 0 rgba(120,40,0,0.35)', 'word-break': 'break-word'
            }));
            if (text) {
                card.appendChild(box('div', text, {
                    'font-size': 'clamp(18px, 4.2vmin, 40px)', 'font-weight': '700', 'line-height': '1.25',
                    color: '#4a1d00', 'font-family': 'Arial, Helvetica, sans-serif'
                }));
            }
            card.appendChild(box('div', String.fromCharCode(0x25B6) + ' ' + button, {
                display: 'inline-block', padding: '2.6vmin 9vmin', 'border-radius': '999px',
                background: 'linear-gradient(180deg, #5cf06a 0%, #1fae35 100%)', color: '#ffffff',
                'box-shadow': '0 7px 0 #137a24, 0 12px 28px rgba(0,0,0,0.35)',
                'font-size': 'clamp(32px, 9vmin, 96px)', 'font-weight': '900', 'line-height': '1.1',
                'text-shadow': '0 3px 0 rgba(0,0,0,0.25)'
            }));
            root.appendChild(card);
            root.addEventListener('click', open, true);

            function leaveFullscreenAndLock() {
                try { if (document.pointerLockElement && document.exitPointerLock) document.exitPointerLock(); } catch (e) { /* ignore */ }
                try {
                    if (document.fullscreenElement && document.exitFullscreen) document.exitFullscreen().catch(function () { /* ignore */ });
                    else if (document.webkitFullscreenElement && document.webkitExitFullscreen) document.webkitExitFullscreen();
                } catch (e2) { /* ignore */ }
            }
            // the game behind gets no keys (the banner already covers every pointer and touch)
            function swallowKey(e) {
                try { e.stopImmediatePropagation(); e.preventDefault(); } catch (e0) { /* ignore */ }
            }
            ['keydown', 'keyup', 'keypress'].forEach(function (t) { window.addEventListener(t, swallowKey, true); });
            document.addEventListener('pointerlockchange', leaveFullscreenAndLock, true);
            document.addEventListener('fullscreenchange', leaveFullscreenAndLock, true);
            document.addEventListener('webkitfullscreenchange', leaveFullscreenAndLock, true);

            // removed, hidden or covered by something added later → back on top
            function keep() {
                var host = document.body || document.documentElement;
                if (!host) return;
                if (root.parentNode !== host || host.lastElementChild !== root) host.appendChild(root);
                var head = document.head || document.documentElement;
                if (anim.parentNode !== head) head.appendChild(anim);
                for (var i = 0; i < styled.length; i++) {
                    var el = styled[i][0], rules = styled[i][1];
                    for (var k in rules)
                        if (Object.prototype.hasOwnProperty.call(rules, k) &&
                            (el.style.getPropertyValue(k) !== rules[k] || el.style.getPropertyPriority(k) !== 'important'))
                            el.style.setProperty(k, rules[k], 'important');
                }
                if (root.hidden) root.hidden = false;
            }
            keep();
            leaveFullscreenAndLock();
            if (document.readyState === 'loading')
                document.addEventListener('DOMContentLoaded', keep);
            var keepQueued = false;
            try {
                new MutationObserver(function () {
                    if (keepQueued) return;
                    keepQueued = true;
                    setTimeout(function () { keepQueued = false; keep(); }, 30);
                }).observe(document.documentElement, { childList: true, subtree: true });
            } catch (e5) { /* ignore */ }
            setInterval(keep, 1000);
            try { console.log('[Play here] ' + url); } catch (e6) { /* ignore */ }
            return true;
        }
        // </play-here>

        try { return peepsPlayHereShow(info) ? 1 : 0; } catch (e2) { return 0; }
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
