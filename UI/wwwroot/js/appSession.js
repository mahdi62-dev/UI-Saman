window.samanAppSession = window.samanAppSession || {
    key: 'SamanAppSessionID',
    contextKey: 'SamanAppContext',
    set: function (sessionId) {
        if (!sessionId) return;
        localStorage.setItem(this.key, sessionId);
    },
    get: function () {
        return localStorage.getItem(this.key) || '';
    },
    clear: function () {
        localStorage.removeItem(this.key);
        localStorage.removeItem(this.contextKey);
    },
    setContext: function (modId, depId, route, encId) {
        const ctx = {
            modId: Number(modId || 0),
            depId: Number(depId || 0),
            encId: Number(encId || 0),
            route: route || window.location.href,
            at: new Date().toISOString()
        };
        localStorage.setItem(this.contextKey, JSON.stringify(ctx));
    },
    getContext: function () {
        try {
            const raw = localStorage.getItem(this.contextKey);
            return raw ? JSON.parse(raw) : { modId: 0, depId: 0, encId: 0, route: '' };
        } catch {
            return { modId: 0, depId: 0, encId: 0, route: '' };
        }
    }
};
