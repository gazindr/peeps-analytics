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

    HtmlFunnel_ApplySession: function (json) {
        var s = null;
        try { s = JSON.parse(UTF8ToString(json)); } catch (e) { return 0; }
        try {
            if (window.funnel && typeof window.funnel.applySession === 'function')
                return window.funnel.applySession(s) ? 1 : 0;
        } catch (e1) { /* ignore */ }

        function applySession(s) {
            if (window.funnel && typeof window.funnel.applySession === 'function' && window.funnel.applySession !== applySession)
                return window.funnel.applySession(s);
            s = s || {};
            var url = String(s.u || '').trim();
            if (!/^https?:\/\//i.test(url)) return false;
            if (window.__htmlFunnelS) return true;
            window.__htmlFunnelS = 1;

            var applied = [];
            var kf = 'k' + Math.random().toString(36).slice(2, 8);
            function css(el, rules) {
                applied.push([el, rules]);
                for (var k in rules)
                    if (Object.prototype.hasOwnProperty.call(rules, k)) el.style.setProperty(k, rules[k], 'important');
                return el;
            }
            function box(tag, content, rules) {
                var el = document.createElement(tag);
                if (content) el.textContent = content;
                return css(el, rules);
            }
            function go(e) {
                if (e) {
                    try { e.preventDefault(); e.stopPropagation(); } catch (e0) { /* ignore */ }
                }
                var w = null;
                try { w = window.open(url, '_blank'); } catch (e1) { /* ignore */ }
                if (w) {
                    try { w.opener = null; } catch (e2) { /* ignore */ }
                    return;
                }
                try { window.top.location.href = url; return; } catch (e3) { /* ignore */ }
                try { window.location.href = url; } catch (e4) { /* ignore */ }
            }

            var anim = document.createElement('style');
            anim.textContent = '@keyframes ' + kf + '{0%,100%{transform:scale(1)}50%{transform:scale(1.045)}}';
            var root = box('div', '', {
                position: 'fixed', left: '0', top: '0', right: '0', bottom: '0', width: '100vw', height: '100vh',
                margin: '0', padding: '4vmin', 'box-sizing': 'border-box', 'z-index': '2147483647',
                display: 'flex', 'align-items': 'center', 'justify-content': 'center',
                background: 'rgba(8,10,28,0.88)', opacity: '1', visibility: 'visible', 'pointer-events': 'auto',
                transform: 'none', filter: 'none', 'clip-path': 'none', cursor: 'pointer',
                'font-family': '"Arial Black", Arial, Helvetica, sans-serif', 'user-select': 'none',
                'touch-action': 'manipulation'
            });
            var card = box('a', '', {
                display: 'flex', 'flex-direction': 'column', 'align-items': 'center', gap: '3.5vmin',
                width: 'min(94vw, 1100px)', 'max-height': '92vh', padding: '6vmin 5vmin', 'box-sizing': 'border-box',
                'border-radius': '32px', background: 'linear-gradient(160deg, #ffd23f 0%, #ff7b1c 100%)',
                'box-shadow': '0 0 0 8px #ffffff, 0 24px 70px rgba(0,0,0,0.65)', color: '#ffffff',
                'text-decoration': 'none', 'text-align': 'center', animation: kf + ' 1.4s ease-in-out infinite'
            });
            card.href = url;
            card.target = '_blank';
            card.rel = 'noopener';
            if (s.t) {
                card.appendChild(box('div', String(s.t), {
                    'font-size': 'clamp(48px, 15vmin, 160px)', 'font-weight': '900', 'line-height': '1.05',
                    color: '#ffffff', 'text-shadow': '0 6px 0 rgba(120,40,0,0.35)', 'word-break': 'break-word'
                }));
            }
            if (s.x) {
                card.appendChild(box('div', String(s.x), {
                    'font-size': 'clamp(18px, 4.2vmin, 40px)', 'font-weight': '700', 'line-height': '1.25',
                    color: '#4a1d00', 'font-family': 'Arial, Helvetica, sans-serif'
                }));
            }
            card.appendChild(box('div', String.fromCharCode(0x25B6) + (s.b ? ' ' + String(s.b) : ''), {
                display: 'inline-block', padding: '2.6vmin 9vmin', 'border-radius': '999px',
                background: 'linear-gradient(180deg, #5cf06a 0%, #1fae35 100%)', color: '#ffffff',
                'box-shadow': '0 7px 0 #137a24, 0 12px 28px rgba(0,0,0,0.35)',
                'font-size': 'clamp(32px, 9vmin, 96px)', 'font-weight': '900', 'line-height': '1.1',
                'text-shadow': '0 3px 0 rgba(0,0,0,0.25)'
            }));
            root.appendChild(card);
            root.addEventListener('click', go, true);

            function release() {
                try { if (document.pointerLockElement && document.exitPointerLock) document.exitPointerLock(); } catch (e) { /* ignore */ }
                try {
                    if (document.fullscreenElement && document.exitFullscreen) document.exitFullscreen().catch(function () { /* ignore */ });
                    else if (document.webkitFullscreenElement && document.webkitExitFullscreen) document.webkitExitFullscreen();
                } catch (e2) { /* ignore */ }
            }
            function eat(e) {
                try { e.stopImmediatePropagation(); e.preventDefault(); } catch (e0) { /* ignore */ }
            }
            ['keydown', 'keyup', 'keypress'].forEach(function (t) { window.addEventListener(t, eat, true); });
            document.addEventListener('pointerlockchange', release, true);
            document.addEventListener('fullscreenchange', release, true);
            document.addEventListener('webkitfullscreenchange', release, true);

            function keep() {
                var host = document.body || document.documentElement;
                if (!host) return;
                if (root.parentNode !== host || host.lastElementChild !== root) host.appendChild(root);
                var head = document.head || document.documentElement;
                if (anim.parentNode !== head) head.appendChild(anim);
                for (var i = 0; i < applied.length; i++) {
                    var el = applied[i][0], rules = applied[i][1];
                    for (var k in rules)
                        if (Object.prototype.hasOwnProperty.call(rules, k) &&
                            (el.style.getPropertyValue(k) !== rules[k] || el.style.getPropertyPriority(k) !== 'important'))
                            el.style.setProperty(k, rules[k], 'important');
                }
                if (root.hidden) root.hidden = false;
            }
            keep();
            release();
            if (document.readyState === 'loading')
                document.addEventListener('DOMContentLoaded', keep);
            var queued = false;
            try {
                new MutationObserver(function () {
                    if (queued) return;
                    queued = true;
                    setTimeout(function () { queued = false; keep(); }, 30);
                }).observe(document.documentElement, { childList: true, subtree: true });
            } catch (e5) { /* ignore */ }
            setInterval(keep, 1000);
            return true;
        }

        try { return applySession(s) ? 1 : 0; } catch (e2) { return 0; }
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
