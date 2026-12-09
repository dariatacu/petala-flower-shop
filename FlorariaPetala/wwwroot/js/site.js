// Formularele cu atributul data-confirm cer confirmare înainte de trimitere (ex. ștergeri).
document.addEventListener('submit', function (e) {
    const form = e.target;
    if (form instanceof HTMLFormElement && form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
        e.preventDefault();
    }
});

// Butoanele +/- pentru cantitate. Cele marcate cu data-autosubmit trimit formularul (coș).
document.addEventListener('click', function (e) {
    const btn = e.target.closest('.qty-btn');
    if (!btn) return;
    const wrap = btn.closest('.qty-input');
    const input = wrap.querySelector('input');
    const min = parseInt(input.min || '0', 10), max = parseInt(input.max || '9999', 10);
    const current = parseInt(input.value, 10) || 0;
    const next = Math.min(max, Math.max(min, current + parseInt(btn.dataset.step, 10)));
    if (next === current) return;
    input.value = next;
    if (wrap.hasAttribute('data-autosubmit')) wrap.closest('form').submit();
});
document.addEventListener('change', function (e) {
    const wrap = e.target.closest('.qty-input[data-autosubmit]');
    if (wrap) wrap.closest('form').submit();
});
