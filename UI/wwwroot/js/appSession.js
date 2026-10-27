window.samanAppSession = window.samanAppSession || {
    key: 'SamanAppSessionID',
    contextKey: 'SamanAppContext',
    pageSelectionKey: 'SamanAppPageSelection',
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
        localStorage.removeItem(this.pageSelectionKey);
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
    setPageSelection: function (operId, encId, pageId) {
        const operatorId = Number(operId || 0);
        const encounterId = Number(encId || 0);
        if (operatorId <= 0 || encounterId <= 0) return;

        let selections = {};
        try {
            selections = JSON.parse(localStorage.getItem(this.pageSelectionKey) || '{}');
        } catch { }
        if (!selections || typeof selections !== 'object' || Array.isArray(selections))
            selections = {};

        const key = `${operatorId}:${encounterId}`;
        const selectedPageId = Number(pageId || 0);
        if (selectedPageId > 0)
            selections[key] = selectedPageId;
        else
            delete selections[key];

        localStorage.setItem(this.pageSelectionKey, JSON.stringify(selections));
    },
    getPageSelection: function (operId, encId) {
        const operatorId = Number(operId || 0);
        const encounterId = Number(encId || 0);
        if (operatorId <= 0 || encounterId <= 0) return 0;

        try {
            const selections = JSON.parse(localStorage.getItem(this.pageSelectionKey) || '{}');
            return Number(selections[`${operatorId}:${encounterId}`] || 0);
        } catch {
            return 0;
        }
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
