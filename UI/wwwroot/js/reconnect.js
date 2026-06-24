/**
 * سامان نوین سلامت — مدیریت اتصال مجدد Blazor Server
 * 
 * مشکل: وقتی تب مرورگر idle می‌شود یا اینترنت قطع می‌شود،
 *        SignalR Circuit بسته می‌شود و کاربر باید Reload کند.
 * 
 * راه‌حل: Reconnect خودکار با حفظ state صفحه
 */

(function () {
    'use strict';

    // ───── تنظیمات ─────
    const CONFIG = {
        maxRetries:       10,        // حداکثر تلاش مجدد
        baseDelay:        1000,      // تاخیر اولیه (ms)
        maxDelay:         30000,     // حداکثر تاخیر (ms)
        keepAliveInterval: 20000,    // فاصله ping برای زنده نگه داشتن
        idleCheckInterval: 500,      // بررسی وضعیت اتصال
    };

    // ───── State ─────
    let retryCount    = 0;
    let keepAliveTimer = null;
    let isReconnecting = false;

    // ───── انتظار برای lod شدن Blazor ─────
    function waitForBlazor(callback, attempts = 0) {
        if (typeof Blazor !== 'undefined' && Blazor.defaultReconnectionHandler) {
            callback();
        } else if (attempts < 50) {
            setTimeout(() => waitForBlazor(callback, attempts + 1), 200);
        }
    }

    // ───── ساخت UI اعلان اتصال ─────
    function createReconnectUI() {
        // اگر قبلاً ساخته شده حذف کن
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
                    min-width:320px;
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
                    <div id="saman-reconnect-msg" style="font-size:13px;color:#64748b;margin-bottom:16px;">
                        لطفاً صبر کنید
                    </div>
                    <div id="saman-reconnect-counter" style="
                        font-size:12px;color:#94a3b8;margin-bottom:16px;
                    "></div>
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

        // CSS animation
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
        const msgEl   = document.getElementById('saman-reconnect-msg');
        const btn     = document.getElementById('saman-reconnect-btn');
        const counter = document.getElementById('saman-reconnect-counter');

        if (!overlay) return;

        overlay.style.display = 'block';
        if (msgEl)   msgEl.textContent   = msg;
        if (counter) counter.textContent = retryCount > 0
            ? `تلاش ${retryCount} از ${CONFIG.maxRetries}`
            : '';
        if (btn) btn.style.display = showBtn ? 'inline-block' : 'none';
    }

    function hideOverlay() {
        const overlay = document.getElementById('saman-reconnect-overlay');
        if (overlay) overlay.style.display = 'none';
        retryCount   = 0;
        isReconnecting = false;
    }

    // ───── Keep-Alive ping ─────
    function startKeepAlive() {
        stopKeepAlive();
        keepAliveTimer = setInterval(async () => {
            try {
                // یک fetch ساده برای زنده نگه داشتن اتصال
                await fetch(window.location.href, {
                    method: 'HEAD',
                    cache: 'no-store'
                });
            } catch {
                // سکوت — Reconnect خودش handle می‌کند
            }
        }, CONFIG.keepAliveInterval);
    }

    function stopKeepAlive() {
        if (keepAliveTimer) {
            clearInterval(keepAliveTimer);
            keepAliveTimer = null;
        }
    }

    // ───── محاسبه تاخیر با Exponential Backoff ─────
    function calcDelay(retry) {
        const delay = Math.min(
            CONFIG.baseDelay * Math.pow(1.5, retry),
            CONFIG.maxDelay
        );
        // کمی jitter برای جلوگیری از thundering herd
        return delay + Math.random() * 1000;
    }

    // ───── Override کردن Reconnect Handler ─────
    function setupReconnectHandler() {
        if (!Blazor.defaultReconnectionHandler) return;

        const handler = Blazor.defaultReconnectionHandler;

        // ── وقتی اتصال قطع شد ──
        handler.onConnectionDown = function (options, error) {
            if (isReconnecting) return;
            isReconnecting = true;
            retryCount = 0;

            console.warn('[Saman] اتصال قطع شد:', error?.message ?? 'نامشخص');
            showOverlay('ارتباط با سرور قطع شد. در حال تلاش مجدد...', false);
            stopKeepAlive();
        };

        // ── در هر تلاش مجدد ──
        handler.onConnectionRetry = function (retryInfo) {
            retryCount = retryInfo.retryCount ?? (retryCount + 1);
            const delay = Math.round(calcDelay(retryCount) / 1000);

            console.log(`[Saman] تلاش ${retryCount}/${CONFIG.maxRetries} — ${delay}s`);

            showOverlay(
                `در حال اتصال مجدد... (${delay} ثانیه)`,
                retryCount >= CONFIG.maxRetries - 2  // دکمه Reload نزدیک آخر
            );

            if (retryCount >= CONFIG.maxRetries) {
                showOverlay(
                    'امکان اتصال مجدد وجود ندارد. لطفاً صفحه را مجدداً بارگذاری کنید.',
                    true
                );
            }
        };

        // ── وقتی اتصال برقرار شد ──
        handler.onConnectionUp = function () {
            console.log('[Saman] اتصال برقرار شد ✅');
            hideOverlay();
            startKeepAlive();
        };
    }

    // ───── بررسی Visibility تب ─────
    // وقتی کاربر به تب برمی‌گردد، یک ping می‌زنیم
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') {
            console.log('[Saman] تب فعال شد — بررسی اتصال...');
            // اگر Blazor disconnect شده، باید خودش reconnect کند
            // ما فقط یک ping می‌زنیم که Circuit زنده بماند
            setTimeout(() => {
                try {
                    if (window.Blazor) {
                        // trigger یک render
                        const phantom = new MouseEvent('click', { bubbles: false });
                        document.dispatchEvent(phantom);
                    }
                } catch { /* ignore */ }
            }, 300);
        }
    });

    // ───── بررسی وضعیت اینترنت ─────
    window.addEventListener('online', () => {
        console.log('[Saman] اینترنت وصل شد');
        // Blazor خودش reconnect می‌کند، ما فقط نمایش می‌دهیم
    });

    window.addEventListener('offline', () => {
        console.warn('[Saman] اینترنت قطع شد');
        showOverlay('اتصال اینترنت قطع شده است...', false);
    });

    // ───── API عمومی ─────
    window.samanReconnect = {
        forceReload: function () {
            // Reload با حفظ URL
            window.location.reload();
        },
        hide: hideOverlay,
        show: showOverlay
    };

    // ───── شروع ─────
    createReconnectUI();
    waitForBlazor(() => {
        setupReconnectHandler();
        startKeepAlive();
        console.log('[Saman] سیستم مدیریت اتصال فعال شد');
    });

})();
