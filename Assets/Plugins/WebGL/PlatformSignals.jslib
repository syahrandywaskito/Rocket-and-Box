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
        if (typeof navigator !== 'undefined' && navigator.userAgent) {
            var ua = navigator.userAgent;
            var isMobile = /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(ua);
            if (!isMobile && /Macintosh/i.test(ua) && (navigator.maxTouchPoints && navigator.maxTouchPoints > 1)) {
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
            document.addEventListener('visibilitychange', function() {
                if (document.hidden) {
                    SendMessage(gameObjectName, methodName, 1);
                } else {
                    SendMessage(gameObjectName, methodName, 0);
                }
            });
        }
    }
});
