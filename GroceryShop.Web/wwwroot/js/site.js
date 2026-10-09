/* ============================================================
   GroceryShop — Main JavaScript
   Dark mode, Sidebar, Notifications, Barcode Scanner, DataTables
   ============================================================ */

document.addEventListener('DOMContentLoaded', function () {

  // ============================================================
  // THEME (Light / Dark Mode)
  // Persisted in localStorage; applied to html[data-bs-theme]
  // ============================================================
  const html      = document.documentElement;
  const themeIcon = document.getElementById('themeIcon');
  const themeBtn  = document.getElementById('themeToggle');

  function applyTheme(theme) {
    html.setAttribute('data-bs-theme', theme);
    if (themeIcon) {
      themeIcon.className = theme === 'dark' ? 'bi bi-sun-fill fs-5' : 'bi bi-moon-stars-fill fs-5';
    }
  }

  const savedTheme = localStorage.getItem('gs-theme') || 'light';
  applyTheme(savedTheme);

  if (themeBtn) {
    themeBtn.addEventListener('click', () => {
      const next = html.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
      localStorage.setItem('gs-theme', next);
      applyTheme(next);
    });
  }

  // ============================================================
  // SIDEBAR COLLAPSE (Desktop)
  // ============================================================
  const sidebar     = document.getElementById('sidebar');
  const mainContent = document.getElementById('mainContent');
  const sidebarToggle = document.getElementById('sidebarToggle');

  function applySidebarState(collapsed) {
    if (!sidebar) return;
    sidebar.classList.toggle('collapsed', collapsed);
    localStorage.setItem('gs-sidebar-collapsed', collapsed);
  }

  const savedCollapsed = localStorage.getItem('gs-sidebar-collapsed') === 'true';
  applySidebarState(savedCollapsed);

  if (sidebarToggle) {
    sidebarToggle.addEventListener('click', () => {
      const isCollapsed = sidebar.classList.contains('collapsed');
      applySidebarState(!isCollapsed);
    });
  }

  // Mobile sidebar
  const mobileToggle = document.getElementById('mobileSidebarToggle');
  if (mobileToggle) {
    mobileToggle.addEventListener('click', () => {
      sidebar.classList.toggle('mobile-open');
    });
    // Close on outside click
    document.addEventListener('click', e => {
      if (window.innerWidth <= 991 && sidebar &&
          !sidebar.contains(e.target) && !mobileToggle.contains(e.target)) {
        sidebar.classList.remove('mobile-open');
      }
    });
  }

  // ============================================================
  // NOTIFICATIONS
  // ============================================================
  async function loadNotifications() {
    try {
      const res  = await fetch('/api/notifications?unreadOnly=false&pageSize=10');
      if (!res.ok) return;
      const data = await res.json();
      if (!data.success) return;

      const items    = data.data?.items || [];
      const unread   = items.filter(n => !n.isRead).length;
      const badge    = document.getElementById('notifCount');
      const list     = document.getElementById('notifList');

      if (badge) {
        badge.textContent = unread > 9 ? '9+' : unread;
        badge.style.display = unread > 0 ? 'flex' : 'none';
      }

      if (list) {
        if (items.length === 0) {
          list.innerHTML = '<div class="text-center py-3 text-muted small">No notifications</div>';
        } else {
          list.innerHTML = items.map(n => `
            <div class="notif-item ${n.isRead ? '' : 'unread'}" data-id="${n.notificationId}"
                 onclick="markRead(${n.notificationId}, '${n.actionUrl || ''}')">
              <div class="d-flex gap-2 align-items-start">
                <i class="bi ${n.type === 'Warning' ? 'bi-exclamation-triangle text-warning' :
                               n.type === 'Error'   ? 'bi-x-circle text-danger' :
                               n.type === 'Success' ? 'bi-check-circle text-success' :
                               'bi-info-circle text-primary'} mt-1"></i>
                <div>
                  <div class="small fw-medium">${n.title}</div>
                  <div class="small text-muted">${n.message}</div>
                  <div style="font-size:.7rem" class="text-muted">${timeAgo(n.createdAt)}</div>
                </div>
              </div>
            </div>`).join('');
        }
      }
    } catch (e) { /* silently ignore */ }
  }

  window.markRead = async function(id, url) {
    await fetch(`/api/notifications/${id}/read`, { method: 'PUT' });
    if (url) window.location.href = url;
    else loadNotifications();
  };

  const markAllBtn = document.getElementById('markAllRead');
  if (markAllBtn) {
    markAllBtn.addEventListener('click', async e => {
      e.preventDefault();
      await fetch('/api/notifications/read', { method: 'PUT' });
      loadNotifications();
    });
  }

  // Load notifications on page ready; refresh every 60s
  loadNotifications();
  setInterval(loadNotifications, 60000);

  // ============================================================
  // DATATABLES AUTO-INIT
  // Any table with class .dt-table gets DataTables applied
  // ============================================================
  if (typeof $.fn.DataTable !== 'undefined') {
    $('.dt-table').DataTable({
      pageLength: 20,
      lengthMenu: [[10, 20, 50, 100], [10, 20, 50, 100]],
      language: { search: 'Filter:', paginate: { previous: '‹', next: '›' } },
      responsive: true
    });
  }

  // ============================================================
  // BARCODE SCANNER
  // Attach to any input with data-barcode-input="true"
  // On scan (Enter key), fires a custom event 'barcodeScanned'
  // ============================================================
  document.querySelectorAll('[data-barcode-input="true"]').forEach(input => {
    let buffer = '';
    let timer;
    input.addEventListener('keydown', e => {
      if (e.key === 'Enter') {
        const barcode = buffer.trim();
        if (barcode.length > 3) {
          input.dispatchEvent(new CustomEvent('barcodeScanned', { detail: { barcode }, bubbles: true }));
        }
        buffer = ''; clearTimeout(timer);
        e.preventDefault();
      } else {
        buffer += e.key;
        clearTimeout(timer);
        timer = setTimeout(() => { buffer = ''; }, 300);
      }
    });
  });

  // ============================================================
  // TOAST UTILITY
  // ============================================================
  window.showToast = function(message, type = 'success') {
    const container = document.querySelector('.toast-container') ||
      (() => { const c = document.createElement('div'); c.className = 'toast-container position-fixed top-0 end-0 p-3'; c.style.zIndex = '9999'; document.body.appendChild(c); return c; })();

    const toast = document.createElement('div');
    toast.className = `toast show align-items-center text-bg-${type} border-0`;
    toast.innerHTML = `
      <div class="d-flex">
        <div class="toast-body">${message}</div>
        <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
      </div>`;
    container.appendChild(toast);
    setTimeout(() => toast.remove(), 4500);
  };

  // ============================================================
  // CONFIRM DELETE MODALS
  // Any [data-confirm-delete] button shows a confirm dialog
  // ============================================================
  document.querySelectorAll('[data-confirm-delete]').forEach(btn => {
    btn.addEventListener('click', e => {
      const msg = btn.dataset.confirmDelete || 'Are you sure you want to delete this?';
      if (!confirm(msg)) e.preventDefault();
    });
  });

  // ============================================================
  // IMAGE PREVIEW
  // <input type="file" data-preview="#previewId">
  // ============================================================
  document.querySelectorAll('input[type="file"][data-preview]').forEach(input => {
    input.addEventListener('change', () => {
      const previewEl = document.querySelector(input.dataset.preview);
      if (!previewEl || !input.files[0]) return;
      previewEl.src = URL.createObjectURL(input.files[0]);
    });
  });

});

// ============================================================
// UTILITY — Time Ago
// ============================================================
function timeAgo(dateStr) {
  const diff = (Date.now() - new Date(dateStr).getTime()) / 1000;
  if (diff < 60)    return 'Just now';
  if (diff < 3600)  return `${Math.floor(diff/60)}m ago`;
  if (diff < 86400) return `${Math.floor(diff/3600)}h ago`;
  return `${Math.floor(diff/86400)}d ago`;
}

// ============================================================
// PWA Service Worker Registration
// ============================================================
if ('serviceWorker' in navigator) {
  window.addEventListener('load', () => {
    navigator.serviceWorker.register('/sw.js').catch(() => {});
  });
}
