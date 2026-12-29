const toggle = document.getElementById('menuToggle');
const sidebar = document.getElementById('sidebar');

function setSidebarOpen(isOpen) {
  if (!sidebar) return;
  sidebar.classList.toggle('sidebar-open', isOpen);
  toggle?.setAttribute('aria-expanded', String(isOpen));
}

toggle?.setAttribute('aria-expanded', 'false');
toggle?.setAttribute('aria-controls', 'sidebar');
toggle?.addEventListener('click', () => {
  setSidebarOpen(!sidebar?.classList.contains('sidebar-open'));
});

// Close mobile drawer on outside click (matches 930px CSS breakpoint)
document.addEventListener('click', (event) => {
  if (window.innerWidth <= 930 && sidebar?.classList.contains('sidebar-open') &&
      !sidebar.contains(event.target) && !toggle?.contains(event.target)) {
    setSidebarOpen(false);
  }
});

// Close mobile drawer and open inline edit popovers on Escape
document.addEventListener('keydown', (event) => {
  if (event.key !== 'Escape') return;
  if (sidebar?.classList.contains('sidebar-open')) {
    setSidebarOpen(false);
    toggle?.focus();
  }
  document.querySelectorAll('details.row-edit[open]').forEach((el) => {
    el.removeAttribute('open');
  });
});

// Toggle required attribute for transfer destination field
(() => {
  const type = document.getElementById('transactionType');
  const target = document.getElementById('destinationField');
  const select = target?.querySelector('select');
  if (!type || !target) return;
  const sync = () => {
    const isTransfer = type.value === 'Transfer';
    target.classList.toggle('field-hidden', !isTransfer);
    if (select) select.required = isTransfer;
  };
  type.addEventListener('change', sync);
  sync();
})();

// Restore submit buttons if page is restored from bfcache (browser Back/Forward)
window.addEventListener('pageshow', () => {
  document.querySelectorAll('button[type="submit"][data-submitting="true"]').forEach((btn) => {
    btn.disabled = false;
    delete btn.dataset.submitting;
  });
});
