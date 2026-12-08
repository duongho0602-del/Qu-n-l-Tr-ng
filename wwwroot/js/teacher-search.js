/* Gợi ý tìm kiếm trên đầu trang giáo viên.
   Gắn vào ô tìm kiếm có sẵn: ưu tiên thẻ có thuộc tính data-teacher-search,
   nếu không có thì tự tìm input kiểu search hoặc input trong header. */
(function () {
  'use strict';

  // ====== CẤU HÌNH: sửa đường dẫn cho khớp các trang của bạn ======
  var CONFIG = {
    endpoint: '/api/teacher-search',
    // {id} = mã lớp, {classId} = mã lớp của học sinh, {studentId} = mã học sinh
    classUrl: '/Teacher/Score?classId={id}',
    studentUrl: '/Teacher/Score?classId={classId}&studentId={studentId}',
    minChars: 2,
    delay: 300
  };

  function findInput() {
    return document.querySelector('[data-teacher-search]') ||
           document.querySelector('input[type="search"]') ||
           document.querySelector('header input:not([type="hidden"]):not([type="checkbox"])') ||
           document.querySelector('input[placeholder*="ìm" i], input[placeholder*="earch" i]');
  }

  function fill(tpl, o) {
    return tpl.replace('{id}', o.id).replace('{classId}', o.classId).replace('{studentId}', o.studentId);
  }

  function init() {
    var input = findInput();
    if (!input) return;

    input.setAttribute('autocomplete', 'off');

    // ----- khung gợi ý -----
    var dd = document.createElement('div');
    dd.setAttribute('role', 'listbox');
    dd.style.cssText = 'position:fixed;z-index:99999;display:none;max-height:70vh;overflow:auto;' +
      'border:1px solid rgba(128,128,128,.35);border-radius:10px;box-shadow:0 10px 30px rgba(0,0,0,.35);' +
      'padding:6px;font-size:14px;line-height:1.35;';
    document.body.appendChild(dd);

    var items = [];        // các mục có thể bấm: { url }
    var active = -1;
    var timer = null;
    var controller = null;
    var lastQuery = '';

    function applyTheme() {
      var cs = window.getComputedStyle(input);
      var bg = cs.backgroundColor;
      if (!bg || bg === 'transparent' || bg === 'rgba(0, 0, 0, 0)') bg = '#161b22';
      dd.style.background = bg;
      dd.style.color = cs.color || '#e6edf3';
    }

    function place() {
      var r = input.getBoundingClientRect();
      dd.style.left = r.left + 'px';
      dd.style.top = (r.bottom + 6) + 'px';
      dd.style.width = Math.max(r.width, 340) + 'px';
    }

    function show() { applyTheme(); place(); dd.style.display = 'block'; }
    function hide() { dd.style.display = 'none'; active = -1; }

    function setActive(i) {
      active = i;
      var rows = dd.querySelectorAll('[data-item]');
      for (var k = 0; k < rows.length; k++) {
        rows[k].style.background = (k === active) ? 'rgba(120,120,255,.22)' : 'transparent';
      }
      if (rows[active]) rows[active].scrollIntoView({ block: 'nearest' });
    }

    function heading(text) {
      var h = document.createElement('div');
      h.textContent = text;
      h.style.cssText = 'padding:6px 10px 2px;font-size:11px;text-transform:uppercase;letter-spacing:.04em;opacity:.65;';
      dd.appendChild(h);
    }

    function row(title, sub, url) {
      var d = document.createElement('div');
      d.setAttribute('data-item', '1');
      d.setAttribute('role', 'option');
      d.style.cssText = 'padding:8px 10px;border-radius:8px;cursor:pointer;';
      var t = document.createElement('div');
      t.textContent = title;
      t.style.fontWeight = '600';
      d.appendChild(t);
      if (sub) {
        var s = document.createElement('div');
        s.textContent = sub;
        s.style.cssText = 'font-size:12px;opacity:.7;';
        d.appendChild(s);
      }
      var idx = items.length;
      items.push({ url: url });
      d.addEventListener('mouseenter', function () { setActive(idx); });
      d.addEventListener('mousedown', function (e) { e.preventDefault(); go(idx); });
      dd.appendChild(d);
    }

    function note(text) {
      var n = document.createElement('div');
      n.textContent = text;
      n.style.cssText = 'padding:10px;opacity:.8;';
      dd.appendChild(n);
    }

    function go(i) {
      if (items[i] && items[i].url) window.location.href = items[i].url;
    }

    function render(data) {
      dd.innerHTML = '';
      items = [];
      active = -1;

      if (!data.ok) {
        note(data.message || 'Không tìm kiếm được.');
        show();
        return;
      }

      var classes = data.classes || [];
      var students = data.students || [];

      if (classes.length) {
        heading('Lớp học');
        classes.forEach(function (c) {
          row('Lớp ' + c.name, c.year ? 'Năm học ' + c.year : '',
              fill(CONFIG.classUrl, { id: c.id, classId: c.id, studentId: '' }));
        });
      }
      if (students.length) {
        heading('Học sinh');
        students.forEach(function (s) {
          row(s.name, [s.code, s.className ? 'Lớp ' + s.className : ''].filter(Boolean).join(' · '),
              fill(CONFIG.studentUrl, { id: s.id, classId: s.classId, studentId: s.id }));
        });
      }
      if (!classes.length && !students.length) {
        note(data.message || 'Không tìm thấy kết quả.');
      }
      if (data.teacher) {
        var f = document.createElement('div');
        f.textContent = 'Tìm trong lớp của: ' + data.teacher;
        f.style.cssText = 'padding:8px 10px 4px;font-size:11px;opacity:.55;border-top:1px solid rgba(128,128,128,.25);margin-top:4px;';
        dd.appendChild(f);
      }
      show();
      if (items.length) setActive(0);
    }

    function search(q) {
      if (controller) controller.abort();
      controller = ('AbortController' in window) ? new AbortController() : null;

      fetch(CONFIG.endpoint + '?q=' + encodeURIComponent(q), {
        credentials: 'same-origin',
        headers: { 'Accept': 'application/json' },
        signal: controller ? controller.signal : undefined
      })
        .then(function (res) {
          if (!res.ok) throw new Error('HTTP ' + res.status);
          return res.json();
        })
        .then(function (data) { if (q === lastQuery) render(data); })
        .catch(function (err) {
          if (err && err.name === 'AbortError') return;
          dd.innerHTML = '';
          items = [];
          note('Lỗi khi tìm kiếm (' + (err && err.message ? err.message : 'không rõ') + ').');
          show();
        });
    }

    input.addEventListener('input', function () {
      var q = input.value.trim();
      lastQuery = q;
      clearTimeout(timer);
      if (q.length < CONFIG.minChars) { hide(); return; }
      timer = setTimeout(function () { search(q); }, CONFIG.delay);
    });

    input.addEventListener('keydown', function (e) {
      var open = dd.style.display !== 'none';
      if (e.key === 'ArrowDown' && open && items.length) {
        e.preventDefault(); setActive((active + 1) % items.length);
      } else if (e.key === 'ArrowUp' && open && items.length) {
        e.preventDefault(); setActive((active - 1 + items.length) % items.length);
      } else if (e.key === 'Enter') {
        if (open && items.length) { e.preventDefault(); go(active >= 0 ? active : 0); }
      } else if (e.key === 'Escape') {
        hide();
      }
    });

    input.addEventListener('focus', function () {
      if (input.value.trim().length >= CONFIG.minChars && dd.childNodes.length) show();
    });

    document.addEventListener('mousedown', function (e) {
      if (e.target !== input && !dd.contains(e.target)) hide();
    });
    window.addEventListener('resize', function () { if (dd.style.display !== 'none') place(); });
    window.addEventListener('scroll', function () { if (dd.style.display !== 'none') place(); }, true);
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();
})();