export function currentUser() {
  const t = localStorage.getItem('autonex_token');
  if (!t) return null;
  try { return JSON.parse(atob(t.split('.')[1])); } catch { return null; }
}
export function requireRole(role) {
  const u = currentUser();
  const r = u && (u.role || u['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']);
  if (!u || r !== role) location.href = '/login.html';
}
export function logout() { localStorage.removeItem('autonex_token'); location.href = '/login.html'; }
