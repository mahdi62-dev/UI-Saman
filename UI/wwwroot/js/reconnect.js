/**
 * سامان نوین سلامت — مدیریت اتصال مجدد Blazor Server
 *
 * هدف:
 * 1) نمایش پیام مناسب هنگام قطع شبکه/SignalR
 * 2) ادامه تلاش برای reconnect در قطعی‌های چند دقیقه‌ای
 * 3) تلاش مجدد هنگام برگشت شبکه (online)
 * 4) عدم Reload خودکار؛ اگر Circuit واقعاً از بین رفت، کاربر خودش Reload می‌کند
 */

(function () {
    'use strict';

    const CONFIG = {
        maxRetries: 2147483647,
        keepAliveInterval: 20000,
        manualReconnectDelay: 800
    };

    let retryCount = 0;
    let keepAliveTimer = null;
    let isReconnecting = false;
    let manualReconnectInProgress = false;
    let lastConnectionUpAt = Date.now();

    function waitForBlazor(callback, attempts = 0) {
        if (typeof Blazor !== 'undefined' && Blazor.defaultReconnectionHandler) {
            callback();
        } else if (attempts < 80) {
            setTimeout(() => waitForBlazor(callback, attempts + 1), 250);
        }
    }

    function createReconnectUI() {
        const existing = document.getElementById('saman-reconnect-ui');
        if (existing) existing.remove();

        const el = document.createElement('div');
        el.id = 'saman-reconnect-ui';
        el.innerHTML = `
            <div id="saman-reconnect-overlay" style="
                display:none;
                position:fixed; top:0; left:0; right:0; bottom:0;
                background:rgba(0,0,0,0.5);
                z-index:99999;
                direction:rtl;
            ">
                <div style="
                    position:absolute; top:50%; left:50%;
                    transform:translate(-50%,-50%);
                    background:#fff;
                    border-radius:16px;
                    padding:32px 40px;
                    text-align:center;
                    box-shadow:0 20px 60px rgba(0,0,0,0.3);
                    min-width:340px;
                    font-family:Tahoma,sans-serif;
                ">
                    <div id="saman-reconnect-spinner" style="
                        width:48px; height:48px;
                        border:4px solid #e2e8f0;
                        border-top-color:#3b82f6;
                        border-radius:50%;
                        animation:saman-spin 0.8s linear infinite;
                        margin:0 auto 16px;
                    "></div>
                    <div style="font-size:16px;font-weight:700;color:#1e293b;margin-bottom:8px;">
                        در حال برقراری مجدد اتصال...
                    </div>
                    <div id="saman-reconnect-msg" style="font-size:13px;color:#64748b;margin-bottom:16px;line-height:1.9;">
                        لطفاً صبر کنید
                    </div>
                    <div id="saman-reconnect-counter" style="font-size:12px;color:#94a3b8;margin-bottom:16px;"></div>
                    <button id="saman-reconnect-btn" onclick="window.samanReconnect.forceReload()" style="
                        display:none;
                        background:#ef4444;color:#fff;
                        border:none;border-radius:8px;
                        padding:8px 20px;font-size:13px;
                        cursor:pointer;font-family:Tahoma,sans-serif;
                        font-weight:600;
                    ">
                        بارگذاری مجدد صفحه
                    </button>
                </div>
            </div>
        `;

        const style = document.createElement('style');
        style.textContent = `
            @keyframes saman-spin {
                from { transform: rotate(0deg); }
                to   { transform: rotate(360deg); }
            }
        `;
        document.head.appendChild(style);
        document.body.appendChild(el);
    }

    function showOverlay(msg, showBtn) {
        const overlay = document.getElementById('saman-reconnect-overlay');
        const msgEl = document.getElementById('saman-reconnect-msg');
        const btn = document.getElementById('saman-reconnect-btn');
        const counter = document.getElementById('saman-reconnect-counter');

        if (!overlay) return;
        overlay.style.display = 'block';
        if (msgEl) msgEl.textContent = msg || 'در حال اتصال مجدد...';
        if (counter) counter.textContent = retryCount > 0 ? `تلاش ${retryCount} از ${CONFIG.maxRetries}` : '';
        if (btn) btn.style.display = showBtn ? 'inline-block' : 'none';
    }

    function hideOverlay() {
        const overlay = document.getElementById('saman-reconnect-overlay');
        if (overlay) overlay.style.display = 'none';
        retryCount = 0;
        isReconnecting = false;
        manualReconnectInProgress = false;
        lastConnectionUpAt = Date.now();
    }

    function isOverlayVisible() {
        const overlay = document.getElementById('saman-reconnect-overlay');
        return !!overlay && overlay.style.display !== 'none';
    }

    function startKeepAlive() {
        stopKeepAlive();
        keepAliveTimer = setInterval(async () => {
            try {
                await fetch(window.location.origin + '/healthz', {
                    method: 'GET',
                    cache: 'no-store'
                });
            } catch {
                // SignalR reconnect flow handles disconnection.
            }
        }, CONFIG.keepAliveInterval);
    }

    function stopKeepAlive() {
        if (keepAliveTimer) {
            clearInterval(keepAliveTimer);
            keepAliveTimer = null;
        }
    }

    async function tryManualReconnect(reason) {
        if (manualReconnectInProgress) return;
        if (!window.Blazor || typeof window.Blazor.reconnect !== 'function') return;

        manualReconnectInProgress = true;
        showOverlay(reason || 'در حال تلاش برای اتصال مجدد...', false);

        try {
            const reconnected = await window.Blazor.reconnect();
            if (reconnected) {
                console.log('[Saman] manual reconnect succeeded');
                hideOverlay();
                startKeepAlive();
            } else {
                console.warn('[Saman] manual reconnect failed; circuit may be gone');
                showOverlay('اتصال قبلی پیدا نشد. اگر اتصال برقرار نشد، صفحه را مجدداً بارگذاری کنید.', true);
            }
        } catch (e) {
            console.warn('[Saman] manual reconnect error:', e?.message || e);
            showOverlay('اتصال مجدد انجام نشد. در حال تلاش خودکار...', retryCount >= CONFIG.maxRetries - 5);
        } finally {
            manualReconnectInProgress = false;
        }
    }

    function setupReconnectHandler() {
        const handler = Blazor.defaultReconnectionHandler;
        if (!handler) return;

        handler.onConnectionDown = function (options, error) {
            isReconnecting = true;
            retryCount = 0;
            stopKeepAlive();

            console.warn('[Saman] Blazor connection down:', error?.message || 'unknown');
            showOverlay('ارتباط با سرور قطع شد. در حال تلاش مجدد...', false);
        };

        handler.onConnectionRetry = function (retryInfo) {
            retryCount = retryInfo?.retryCount ?? (retryCount + 1);
            const showReload = false;

            showOverlay(
                retryCount >= CONFIG.maxRetries
                    ? 'امکان اتصال مجدد وجود ندارد. لطفاً صفحه را مجدداً بارگذاری کنید.'
                    : 'در حال اتصال مجدد...',
                showReload
            );
        };

        handler.onConnectionUp = function () {
            console.log('[Saman] Blazor connection up');
            hideOverlay();
            startKeepAlive();
        };
    }

    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && isOverlayVisible()) {
            setTimeout(() => tryManualReconnect('در حال بررسی اتصال مجدد...'), CONFIG.manualReconnectDelay);
        }
    });

    window.addEventListener('online', () => {
        console.log('[Saman] browser online');
        if (isOverlayVisible() || isReconnecting) {
            setTimeout(() => tryManualReconnect('شبکه وصل شد؛ در حال اتصال مجدد...'), CONFIG.manualReconnectDelay);
        }
    });

    window.addEventListener('offline', () => {
        console.warn('[Saman] browser offline');
        isReconnecting = true;
        stopKeepAlive();
        showOverlay('اتصال شبکه قطع شده است...', false);
    });

    window.samanReconnect = {
        forceReload: function () {
            window.location.reload();
        },
        hide: hideOverlay,
        show: showOverlay,
        tryReconnect: tryManualReconnect
    };

    createReconnectUI();
    waitForBlazor(() => {
        setupReconnectHandler();
        startKeepAlive();
        console.log('[Saman] reconnect manager is active');
    });
})();
