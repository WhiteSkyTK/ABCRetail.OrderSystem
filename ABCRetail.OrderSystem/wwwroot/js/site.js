// ============================================================
//  ABC Retail Cloud Portal — site.js
// ============================================================

document.addEventListener('DOMContentLoaded', function () {
    initActiveNav();
    initCounters();
    initTooltips();
    checkForAlerts();
});

// ============================================================
//  ACTIVE NAV — highlights current page link
// ============================================================
function initActiveNav() {
    const path = window.location.pathname.toLowerCase().replace(/\/$/, '');
    document.querySelectorAll('.nav-link[href]').forEach(link => {
        const href = (link.getAttribute('href') || '').toLowerCase().replace(/\/$/, '');
        if (!href || href === '#') return;
        // Exact match OR path starts with href + '/' (not just startsWith)
        if (path === href || path.startsWith(href + '/')) {
            link.classList.add('active-nav');
        }
    });
}

document.addEventListener('click', function (e) {
    const btn = e.target.closest('[data-confirm-form]');
    if (!btn) return;
    e.preventDefault();
    const formId = btn.getAttribute('data-confirm-form');
    const message = btn.getAttribute('data-confirm-message');
    document.getElementById('confirmMessage').textContent = message;
    const oldBtn = document.getElementById('confirmBtn');
    const newBtn = oldBtn.cloneNode(true);
    oldBtn.parentNode.replaceChild(newBtn, oldBtn);
    newBtn.addEventListener('click', function () {
        bootstrap.Modal.getInstance(document.getElementById('confirmModal'))?.hide();
        document.getElementById(formId).submit();
    });
    new bootstrap.Modal(document.getElementById('confirmModal')).show();
});

document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('table[data-sortable]').forEach(initSortableTable);
});

function initSortableTable(table) {
    table.querySelectorAll('thead th[data-sort]').forEach((th, colIndex) => {
        th.style.cursor = 'pointer';
        th.innerHTML += ' <i class="bi bi-arrow-down-up text-muted" style="font-size:.7em"></i>';
        th.addEventListener('click', () => sortTableByColumn(table, th, colIndex));
    });
}

function sortTableByColumn(table, th, colIndex) {
    const type = th.getAttribute('data-sort') || 'text';
    const tbody = table.querySelector('tbody');
    const rows = Array.from(tbody.querySelectorAll('tr')).filter(r => r.children.length > colIndex);
    const asc = th.getAttribute('data-sort-dir') !== 'asc';
    table.querySelectorAll('thead th[data-sort]').forEach(h => h.removeAttribute('data-sort-dir'));
    th.setAttribute('data-sort-dir', asc ? 'asc' : 'desc');

    rows.sort((a, b) => {
        let x = a.children[colIndex].textContent.trim();
        let y = b.children[colIndex].textContent.trim();
        if (type === 'number') { x = parseFloat(x.replace(/[^0-9.\-]/g, '')) || 0; y = parseFloat(y.replace(/[^0-9.\-]/g, '')) || 0; return asc ? x - y : y - x; }
        if (type === 'date') { x = new Date(x).getTime() || 0; y = new Date(y).getTime() || 0; return asc ? x - y : y - x; }
        return asc ? x.localeCompare(y) : y.localeCompare(x);
    });
    rows.forEach(r => tbody.appendChild(r));
}

// ============================================================
//  COUNTER ANIMATION — animates [data-count] stat numbers
//  Usage: <span class="stat-number" data-count="142">0</span>
// ============================================================
function initCounters() {
    const counters = document.querySelectorAll('[data-count]');
    if (!counters.length) return;

    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                animateCounter(entry.target);
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.3 });

    counters.forEach(el => observer.observe(el));
}

function animateCounter(el) {
    const target = parseInt(el.dataset.count, 10);
    const duration = 1000; // ms
    const start = performance.now();

    function update(now) {
        const elapsed = now - start;
        const progress = Math.min(elapsed / duration, 1);
        // Ease-out cubic
        const eased = 1 - Math.pow(1 - progress, 3);
        el.textContent = Math.floor(eased * target).toLocaleString();
        if (progress < 1) requestAnimationFrame(update);
        else el.textContent = target.toLocaleString();
    }
    requestAnimationFrame(update);
}

// ============================================================
//  TOAST NOTIFICATION SYSTEM
//  Usage: showToast('Customer saved!', 'success')
//         showToast('Failed to upload.', 'error')
//         showToast('Processing...', 'info')
// ============================================================
function showToast(message, type = 'success') {
    let container = document.getElementById('toast-container');
    if (!container) {
        container = document.createElement('div');
        container.id = 'toast-container';
        document.body.appendChild(container);
    }

    const icons = { success: '✅', error: '❌', info: 'ℹ️' };
    const toast = document.createElement('div');
    toast.className = `abc-toast ${type === 'error' ? 'toast-error' : type === 'info' ? 'toast-info' : ''}`;
    toast.innerHTML = `<span>${icons[type] || '✅'}</span><span>${message}</span>`;
    container.appendChild(toast);

    // Auto-dismiss after 3.5 seconds
    setTimeout(() => {
        toast.style.transition = 'opacity .3s ease, transform .3s ease';
        toast.style.opacity = '0';
        toast.style.transform = 'translateX(20px)';
        setTimeout(() => toast.remove(), 300);
    }, 3500);
}

// ============================================================
//  TOOLTIPS — Bootstrap 5 tooltip init
// ============================================================
function initTooltips() {
    const tooltipTriggers = document.querySelectorAll('[data-bs-toggle="tooltip"]');
    tooltipTriggers.forEach(el => new bootstrap.Tooltip(el));
}

// ============================================================
//  ALERTS — show toast if URL has ?success or ?error params
//  e.g. RedirectToAction("Index", new { success = "Customer saved" })
// ============================================================
function checkForAlerts() {
    const params = new URLSearchParams(window.location.search);
    if (params.get('success')) showToast(decodeURIComponent(params.get('success')), 'success');
    if (params.get('error')) showToast(decodeURIComponent(params.get('error')), 'error');
}

// ============================================================
//  QUICK-ADD ORDER MESSAGE PRESETS
//  Used on Orders/Index page — fills the textarea with a preset
// ============================================================
const HOLIDAY_PRESETS = [
    { emoji: '🎮', label: 'Xbox Series X', msg: 'Processing order: Xbox Series X | Qty: 2 | Customer: John Smith | Total: R19,998 | Season: Christmas Peak' },
    { emoji: '🎮', label: 'PlayStation 5', msg: 'Processing order: PlayStation 5 | Qty: 1 | Customer: Sarah Johnson | Total: R11,499 | Season: Christmas Peak' },
    { emoji: '📱', label: 'iPhone 16 Pro', msg: 'Processing order: iPhone 16 Pro 256GB | Qty: 1 | Customer: Priya Patel | Total: R24,999 | Priority: Express' },
    { emoji: '📱', label: 'Samsung S25', msg: 'Processing order: Samsung Galaxy S25 Ultra | Qty: 2 | Customer: Michael Chen | Total: R37,998 | Season: Black Friday' },
    { emoji: '🎮', label: 'Nintendo Switch', msg: 'Inventory check: Nintendo Switch OLED | Stock: 8 units remaining | Reorder threshold: 5 | Action: Monitor' },
    { emoji: '🎧', label: 'Sony Headphones', msg: 'Processing order: Sony WH-1000XM5 Headphones | Qty: 3 | Customer: Emma Thompson | Total: R14,997' },
    { emoji: '💻', label: 'MacBook Air', msg: 'Processing order: MacBook Air M3 15" 256GB | Qty: 1 | Customer: David Williams | Total: R29,999 | Courier: FedEx' },
    { emoji: '📦', label: 'Inventory Alert', msg: 'Inventory alert: PlayStation 5 DualSense Controller | Stock critical: 2 units remaining | Reorder: URGENT' },
];

function initQuickAdd(textareaId) {
    const grid = document.getElementById('quick-add-grid');
    const textarea = document.getElementById(textareaId);
    if (!grid || !textarea) return;

    HOLIDAY_PRESETS.forEach(preset => {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'quick-btn';
        btn.innerHTML = `<span class="q-emoji">${preset.emoji}</span>${preset.label}`;
        btn.title = preset.msg;
        btn.addEventListener('click', () => {
            textarea.value = preset.msg;
            textarea.focus();
            textarea.style.borderColor = 'var(--azure-blue)';
            setTimeout(() => textarea.style.borderColor = '', 600);
        });
        grid.appendChild(btn);
    });
}

// ============================================================
//  CONFIRM BEFORE DELETE
//  Usage: <button onclick="confirmDelete(this)" data-form="deleteForm123">Delete</button>
// ============================================================
function confirmDelete(btn) {
    if (!confirm('Are you sure you want to delete this record? This cannot be undone.')) return;
    const formId = btn.dataset.form;
    if (formId) document.getElementById(formId).submit();
}

// ============================================================
//  CHARACTER COUNTER for textareas
//  Usage: <textarea data-max-chars="1000" oninput="updateCharCount(this)">
// ============================================================
function updateCharCount(el) {
    const max = parseInt(el.dataset.maxChars || 1000);
    const counter = el.nextElementSibling;
    if (!counter || !counter.classList.contains('char-counter')) return;
    const remaining = max - el.value.length;
    counter.textContent = `${remaining} characters remaining`;
    counter.style.color = remaining < 50 ? 'var(--accent-red)' : 'var(--text-muted)';
}