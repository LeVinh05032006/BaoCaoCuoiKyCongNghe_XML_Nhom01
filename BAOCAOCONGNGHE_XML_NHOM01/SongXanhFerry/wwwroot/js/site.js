/* Sóng Xanh Ferry - script dùng chung */
(function () {
  'use strict';

  // ----- Ô tìm chuyến: đổi bến đi thì cập nhật danh sách bến đến -----
  document.querySelectorAll('form.search-form').forEach(function (form) {
    var routes = {};
    try { routes = JSON.parse(form.getAttribute('data-routes') || '{}'); } catch (e) { routes = {}; }
    var di = form.querySelector('#sf-di'), den = form.querySelector('#sf-den');
    if (!di || !den) return;
    di.addEventListener('change', function () {
      var list = routes[di.value] || [];
      den.innerHTML = '';
      list.forEach(function (b) {
        var o = document.createElement('option');
        o.value = b.id; o.textContent = b.name; den.appendChild(o);
      });
    });
  });

  // ----- Tab -----
  document.querySelectorAll('.tabs').forEach(function (tabs) {
    var scope = tabs.parentElement;
    tabs.querySelectorAll('button[data-pane]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        tabs.querySelectorAll('button').forEach(function (b) { b.classList.remove('on'); });
        scope.querySelectorAll(':scope > .pane').forEach(function (p) { p.classList.remove('on'); });
        btn.classList.add('on');
        var pane = scope.querySelector('#' + btn.getAttribute('data-pane'));
        if (pane) pane.classList.add('on');
      });
    });
  });

  // ----- Hỏi xác nhận trước khi làm việc nguy hiểm: <button data-confirm="..."> -----
  document.addEventListener('click', function (e) {
    var el = e.target.closest('[data-confirm]');
    if (el && !window.confirm(el.getAttribute('data-confirm'))) { e.preventDefault(); e.stopPropagation(); }
  }, true);

  // ----- Chống bấm hai lần: nút submit tự khóa sau khi gửi form -----
  document.querySelectorAll('form').forEach(function (f) {
    f.addEventListener('submit', function (ev) {
      if (ev.defaultPrevented) return;
      f.querySelectorAll('button[type=submit][data-once]').forEach(function (b) {
        setTimeout(function () { b.disabled = true; b.textContent = 'Đang xử lý...'; }, 0);
      });
    });
  });
})();
