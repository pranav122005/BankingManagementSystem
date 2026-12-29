const toggle = document.getElementById('menuToggle');
const sidebar = document.getElementById('sidebar');
toggle?.addEventListener('click', () => sidebar?.classList.toggle('sidebar-open'));
document.addEventListener('click', (event) => {
  if (window.innerWidth <= 900 && sidebar?.classList.contains('sidebar-open') &&
      !sidebar.contains(event.target) && !toggle?.contains(event.target)) {
    sidebar.classList.remove('sidebar-open');
  }
});
