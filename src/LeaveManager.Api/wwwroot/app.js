const api = {
  token: localStorage.getItem('token'),
  async call(path, options = {}) {
    const headers = { 'Content-Type': 'application/json' };
    if (this.token) headers.Authorization = 'Bearer ' + this.token;
    const res = await fetch(path, { ...options, headers });
    if (res.status === 401 && this.token) {
      logout();
      throw new Error('Your session expired. Please sign in again.');
    }
    const text = await res.text();
    const data = text ? JSON.parse(text) : null;
    if (!res.ok) {
      const message = (data && (data.detail || data.title)) || 'Something went wrong.';
      throw new Error(message);
    }
    return data;
  }
};

const $ = (id) => document.getElementById(id);
let currentUser = JSON.parse(localStorage.getItem('user') || 'null');

function toast(message) {
  const el = $('toast');
  el.textContent = message;
  el.classList.remove('hidden');
  setTimeout(() => el.classList.add('hidden'), 2600);
}

function escapeHtml(value) {
  const div = document.createElement('div');
  div.textContent = value ?? '';
  return div.innerHTML;
}

function fmtDate(iso) {
  const [y, m, d] = iso.split('-').map(Number);
  return new Date(y, m - 1, d).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
}

function todayIso() {
  const d = new Date();
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

function workingDays(startStr, endStr) {
  if (!startStr || !endStr) return 0;
  const start = new Date(startStr + 'T00:00:00');
  const end = new Date(endStr + 'T00:00:00');
  let count = 0;
  for (let d = new Date(start); d <= end; d.setDate(d.getDate() + 1)) {
    const day = d.getDay();
    if (day !== 0 && day !== 6) count++;
  }
  return count;
}

function showView() {
  const loggedIn = !!api.token && !!currentUser;
  $('login-view').classList.toggle('hidden', loggedIn);
  $('app-view').classList.toggle('hidden', !loggedIn);
  $('userbox').classList.toggle('hidden', !loggedIn);
  if (loggedIn) {
    $('whoami').textContent = currentUser.name + ' (' + currentUser.role + ')';
    $('manager-card').classList.toggle('hidden', currentUser.role !== 'Manager');
    loadAll();
  }
}

function logout() {
  api.token = null;
  currentUser = null;
  localStorage.removeItem('token');
  localStorage.removeItem('user');
  showView();
}

async function loadAll() {
  try {
    await Promise.all([loadSummary(), loadMine(), currentUser.role === 'Manager' ? loadTeam() : null]);
  } catch (err) {
    toast(err.message);
  }
}

async function loadSummary() {
  const s = await api.call('/api/leaves/summary');
  $('stats').innerHTML = [
    ['Annual leave left', s.annualBalance],
    ['Pending', s.pending],
    ['Approved', s.approved],
    ['Days taken this year', s.daysTakenThisYear]
  ].map(([label, value]) => `<div class="stat"><div class="num">${value}</div><div class="lbl">${label}</div></div>`).join('');
}

function statusBadge(status) {
  return `<span class="badge ${status}">${status}</span>`;
}

async function loadMine() {
  const rows = await api.call('/api/leaves/mine');
  const body = rows.map((r) => `
    <tr>
      <td>${r.type}</td>
      <td>${fmtDate(r.startDate)} to ${fmtDate(r.endDate)}</td>
      <td>${r.days}</td>
      <td>${escapeHtml(r.reason)}${r.reviewNote ? `<div class="note">Manager: ${escapeHtml(r.reviewNote)}</div>` : ''}</td>
      <td>${statusBadge(r.status)}</td>
      <td class="actions">${r.status === 'Pending' || (r.status === 'Approved' && r.startDate > todayIso())
        ? `<button class="small ghost" data-cancel="${r.id}">Cancel</button>` : ''}</td>
    </tr>`).join('');
  $('mine-table').innerHTML = `<thead><tr><th>Type</th><th>Dates</th><th>Days</th><th>Reason</th><th>Status</th><th></th></tr></thead>
    <tbody>${body || '<tr><td colspan="6" class="muted">No requests yet.</td></tr>'}</tbody>`;
}

async function loadTeam() {
  const status = $('status-filter').value;
  const rows = await api.call('/api/leaves' + (status ? '?status=' + status : ''));
  const body = rows.map((r) => `
    <tr>
      <td>${escapeHtml(r.employeeName)}</td>
      <td>${r.type}</td>
      <td>${fmtDate(r.startDate)} to ${fmtDate(r.endDate)}</td>
      <td>${r.days}</td>
      <td>${escapeHtml(r.reason)}</td>
      <td>${statusBadge(r.status)}</td>
      <td class="actions">${r.status === 'Pending' && r.userId !== currentUser.id ? `
        <input type="text" placeholder="Note (optional)" id="note-${r.id}" maxlength="300">
        <button class="small ok" data-review="${r.id}" data-approve="true">Approve</button>
        <button class="small danger" data-review="${r.id}" data-approve="false">Reject</button>` : ''}</td>
    </tr>`).join('');
  $('team-table').innerHTML = `<thead><tr><th>Employee</th><th>Type</th><th>Dates</th><th>Days</th><th>Reason</th><th>Status</th><th></th></tr></thead>
    <tbody>${body || '<tr><td colspan="7" class="muted">Nothing to show.</td></tr>'}</tbody>`;
}

$('login-form').addEventListener('submit', async (e) => {
  e.preventDefault();
  $('login-error').textContent = '';
  try {
    const res = await api.call('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email: $('email').value, password: $('password').value })
    });
    api.token = res.token;
    currentUser = { id: res.id, name: res.name, email: res.email, role: res.role };
    localStorage.setItem('token', res.token);
    localStorage.setItem('user', JSON.stringify(currentUser));
    $('password').value = '';
    showView();
  } catch (err) {
    $('login-error').textContent = err.message;
  }
});

document.querySelectorAll('[data-demo]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const [email, password] = btn.dataset.demo.split('|');
    $('email').value = email;
    $('password').value = password;
  });
});

function updatePreview() {
  const days = workingDays($('start').value, $('end').value);
  $('days-preview').textContent = days ? `${days} working day(s)` : '';
}
$('start').addEventListener('change', () => {
  if (!$('end').value || $('end').value < $('start').value) $('end').value = $('start').value;
  updatePreview();
});
$('end').addEventListener('change', updatePreview);

$('leave-form').addEventListener('submit', async (e) => {
  e.preventDefault();
  $('leave-error').textContent = '';
  try {
    await api.call('/api/leaves', {
      method: 'POST',
      body: JSON.stringify({
        type: $('type').value,
        startDate: $('start').value,
        endDate: $('end').value,
        reason: $('reason').value
      })
    });
    e.target.reset();
    updatePreview();
    toast('Request submitted');
    loadAll();
  } catch (err) {
    $('leave-error').textContent = err.message;
  }
});

document.addEventListener('click', async (e) => {
  const cancelId = e.target.dataset.cancel;
  const reviewId = e.target.dataset.review;
  try {
    if (cancelId) {
      await api.call(`/api/leaves/${cancelId}/cancel`, { method: 'POST' });
      toast('Request cancelled');
      loadAll();
    } else if (reviewId) {
      const note = $('note-' + reviewId).value;
      await api.call(`/api/leaves/${reviewId}/review`, {
        method: 'POST',
        body: JSON.stringify({ approve: e.target.dataset.approve === 'true', note })
      });
      toast('Request updated');
      loadAll();
    }
  } catch (err) {
    toast(err.message);
  }
});

$('status-filter').addEventListener('change', () => loadTeam().catch((err) => toast(err.message)));
$('logout').addEventListener('click', logout);

showView();
