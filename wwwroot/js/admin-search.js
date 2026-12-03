/* Thanh tìm kiếm dùng chung cho mọi trang Admin.
   Tự gắn vào ô nhập có placeholder bắt đầu bằng "Tìm kiếm" trong layout. */
(function () {
    'use strict';

    var SUGGEST_URL = '/Admin/GlobalSearch/Suggest';
    var RESULT_URL = '/Admin/GlobalSearch';
    var MIN_LENGTH = 2;
    var DELAY_MS = 250;

    var input = document.querySelector('input[placeholder^="Tìm kiếm"]');
    if (!input || input.dataset.agsReady) return;
    input.dataset.agsReady = '1';
    input.setAttribute('autocomplete', 'off');

    // ---- Giao diện gợi ý ----
    var style = document.createElement('style');
    style.textContent =
        '.ags-panel{position:fixed;z-index:2000;max-height:70vh;overflow:auto;padding:6px 0;' +
        'border:1px solid rgba(128,128,128,.35);border-radius:8px;box-shadow:0 8px 24px rgba(0,0,0,.25);font-size:.9rem}' +
        '.ags-panel[hidden]{display:none}' +
        '.ags-group{padding:8px 14px 2px;font-size:.75rem;font-weight:700;opacity:.7}' +
        '.ags-item{display:block;padding:8px 14px;color:inherit;text-decoration:none}' +
        '.ags-item:hover,.ags-item:focus{background:rgba(128,128,128,.18);outline:none}' +
        '.ags-title{display:block;font-weight:600;overflow-wrap:anywhere}' +
        '.ags-detail{display:block;opacity:.7;font-size:.8rem;overflow-wrap:anywhere}' +
        '.ags-empty{padding:12px 14px;opacity:.7}' +
        '.ags-all{display:block;margin-top:6px;padding:10px 14px;border-top:1px solid rgba(128,128,128,.3);' +
        'color:inherit;font-weight:600;text-decoration:none}' +
        '.ags-all:hover,.ags-all:focus{background:rgba(128,128,128,.18);outline:none}';
    document.head.appendChild(style);

    var panel = document.createElement('div');
    panel.className = 'ags-panel';
    panel.setAttribute('aria-label', 'Gợi ý tìm kiếm');
    panel.hidden = true;
    document.body.appendChild(panel);

    function el(tag, cls, text) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (text !== undefined) n.textContent = text;   // textContent: không bị chèn HTML
        return n;
    }

    function themeColors() {
        // Lấy màu nền/chữ của trang để ô gợi ý hợp với giao diện sáng hoặc tối
        var cs = getComputedStyle(document.body);
        var bg = cs.backgroundColor;
        if (!bg || bg === 'transparent' || bg === 'rgba(0, 0, 0, 0)') bg = '#ffffff';
        panel.style.background = bg;
        panel.style.color = cs.color || '#111111';
    }

    function place() {
        var r = input.getBoundingClientRect();
        var width = Math.min(Math.max(r.width, 360), window.innerWidth - 16);
        var left = Math.max(8, Math.min(r.left, window.innerWidth - width - 8));
        panel.style.left = left + 'px';
        panel.style.top = (r.bottom + 4) + 'px';
        panel.style.width = width + 'px';
    }

    function show() { themeColors(); place(); panel.hidden = false; }
    function hide() { panel.hidden = true; }

    function resultUrl(q) { return RESULT_URL + '?q=' + encodeURIComponent(q); }

    function render(groups, q) {
        panel.innerHTML = '';

        if (!groups.length) {
            panel.appendChild(el('div', 'ags-empty', 'Không tìm thấy kết quả cho “' + q + '”'));
            return;
        }

        groups.forEach(function (g) {
            panel.appendChild(el('div', 'ags-group', g.label));
            g.items.forEach(function (it) {
                var a = el('a', 'ags-item');
                a.href = resultUrl(it.title);
                a.appendChild(el('span', 'ags-title', it.title));
                if (it.detail) a.appendChild(el('span', 'ags-detail', it.detail));
                panel.appendChild(a);
            });
        });

        var all = el('a', 'ags-all', 'Xem tất cả kết quả');
        all.href = resultUrl(q);
        panel.appendChild(all);
    }

    // ---- Gọi máy chủ ----
    var timer = null;
    var controller = null;

    function load(q) {
        if (controller) controller.abort();
        controller = new AbortController();

        fetch(SUGGEST_URL + '?q=' + encodeURIComponent(q), {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' },
            signal: controller.signal
        })
            .then(function (r) {
                if (!r.ok) throw new Error('HTTP ' + r.status);
                return r.json();
            })
            .then(function (groups) {
                if (input.value.trim() !== q) return;   // người dùng đã gõ tiếp, bỏ kết quả cũ
                render(groups, q);
                show();
            })
            .catch(function (e) {
                if (e.name !== 'AbortError') hide();
            });
    }

    function go() {
        var q = input.value.trim();
        if (q) window.location.href = resultUrl(q);
    }

    // ---- Sự kiện ----
    input.addEventListener('input', function () {
        clearTimeout(timer);
        var q = input.value.trim();
        if (q.length < MIN_LENGTH) { hide(); return; }
        timer = setTimeout(function () { load(q); }, DELAY_MS);
    });

    input.addEventListener('focus', function () {
        if (panel.childNodes.length && input.value.trim().length >= MIN_LENGTH) show();
    });

    // Bắt ở giai đoạn capture để ghi đè xử lý cũ của layout (nếu có)
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') {
            if (input.value.trim()) {
                e.preventDefault();
                e.stopImmediatePropagation();
                go();
            }
        } else if (e.key === 'Escape') {
            hide();
        } else if (e.key === 'ArrowDown' && !panel.hidden) {
            var first = panel.querySelector('a');
            if (first) { e.preventDefault(); first.focus(); }
        }
    }, true);

    var form = input.closest('form');
    if (form) {
        form.addEventListener('submit', function (e) {
            e.preventDefault();
            e.stopImmediatePropagation();
            go();
        }, true);
    }

    // Di chuyển trong danh sách bằng phím mũi tên
    panel.addEventListener('keydown', function (e) {
        var links = Array.prototype.slice.call(panel.querySelectorAll('a'));
        var i = links.indexOf(document.activeElement);
        if (e.key === 'ArrowDown') {
            e.preventDefault();
            if (i < links.length - 1) links[i + 1].focus();
        } else if (e.key === 'ArrowUp') {
            e.preventDefault();
            if (i > 0) links[i - 1].focus(); else input.focus();
        } else if (e.key === 'Escape') {
            hide();
            input.focus();
        }
    });

    document.addEventListener('mousedown', function (e) {
        if (e.target !== input && !panel.contains(e.target)) hide();
    });
    window.addEventListener('resize', function () { if (!panel.hidden) place(); });
    window.addEventListener('scroll', function () { if (!panel.hidden) place(); }, true);

    // Nhấn "/" ở bất kỳ đâu (khi không đang gõ) để nhảy vào ô tìm kiếm
    document.addEventListener('keydown', function (e) {
        if (e.key !== '/' || e.ctrlKey || e.metaKey || e.altKey) return;
        var t = e.target;
        var tag = (t.tagName || '').toLowerCase();
        if (tag === 'input' || tag === 'textarea' || tag === 'select' || t.isContentEditable) return;
        e.preventDefault();
        input.focus();
        input.select();
    });

    // Trên trang kết quả, điền sẵn từ khóa đang tìm vào ô
    if (window.location.pathname.toLowerCase().indexOf(RESULT_URL.toLowerCase()) === 0) {
        var current = new URLSearchParams(window.location.search).get('q');
        if (current) input.value = current;
    }
})();