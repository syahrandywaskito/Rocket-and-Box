mergeInto(LibraryManager.library, {
    WebGL_HasCoarsePointer: function() {
        if (typeof window !== 'undefined' && window.matchMedia) {
            return window.matchMedia('(pointer: coarse)').matches ? 1 : 0;
        }
        return 0;
    },

    WebGL_GetMaxTouchPoints: function() {
        if (typeof navigator !== 'undefined' && navigator.maxTouchPoints) {
            return navigator.maxTouchPoints;
        }
        return 0;
    },

    WebGL_IsMobileUserAgent: function() {
        if (typeof navigator !== 'undefined') {
            var ua = navigator.userAgent || '';
            var isMobile = /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(ua);
            if (!isMobile && (/Macintosh/i.test(ua) || navigator.platform === 'MacIntel') && (navigator.maxTouchPoints && navigator.maxTouchPoints > 1)) {
                isMobile = true;
            }
            return isMobile ? 1 : 0;
        }
        return 0;
    },

    WebGL_RegisterVisibilityListener: function(gameObjectNamePtr, methodNamePtr) {
        var gameObjectName = UTF8ToString(gameObjectNamePtr);
        var methodName = UTF8ToString(methodNamePtr);
        if (typeof document !== 'undefined') {
            if (typeof Module !== 'undefined' && Module._prVisibilityHandler) {
                document.removeEventListener('visibilitychange', Module._prVisibilityHandler);
            }
            var handler = function() {
                if (document.hidden) {
                    SendMessage(gameObjectName, methodName, 1);
                } else {
                    SendMessage(gameObjectName, methodName, 0);
                }
            };
            if (typeof Module !== 'undefined') {
                Module._prVisibilityHandler = handler;
            }
            document.addEventListener('visibilitychange', handler);
        }
    },

    WebGL_UnregisterVisibilityListener: function() {
        if (typeof document !== 'undefined' && typeof Module !== 'undefined' && Module._prVisibilityHandler) {
            document.removeEventListener('visibilitychange', Module._prVisibilityHandler);
            Module._prVisibilityHandler = null;
        }
    },

    WebGL_TriggerExplosionHaptic: function() {
        try {
            if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
                navigator.vibrate([45, 30, 80]);
                return;
            }
            if (typeof document !== 'undefined' && typeof navigator !== 'undefined') {
                var ua = navigator.userAgent || '';
                var isIOS = /iPhone|iPad|iPod/i.test(ua) || (/Macintosh/i.test(ua) && navigator.maxTouchPoints > 1);
                if (isIOS) {
                    var sw = document.getElementById('pr-ios-haptic-switch');
                    if (!sw) {
                        sw = document.createElement('input');
                        sw.type = 'checkbox';
                        sw.setAttribute('switch', '');
                        sw.id = 'pr-ios-haptic-switch';
                        sw.style.position = 'fixed';
                        sw.style.opacity = '0';
                        sw.style.pointerEvents = 'none';
                        sw.style.left = '-9999px';
                        document.body.appendChild(sw);
                    }
                    sw.click();
                    setTimeout(function() {
                        try { sw.click(); } catch (e) {}
                    }, 65);
                }
            }
        } catch (e) {}
    }
});
