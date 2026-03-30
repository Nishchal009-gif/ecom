// AgroMart Site JS

// Auto-dismiss alerts
document.querySelectorAll('.alert').forEach(el => {
    setTimeout(() => {
        const bsAlert = bootstrap.Alert.getOrCreateInstance(el);
        if (bsAlert) bsAlert.close();
    }, 4000);
});

// Quantity input stepper
document.querySelectorAll('.qty-stepper').forEach(wrapper => {
    const input = wrapper.querySelector('input[type="number"]');
    wrapper.querySelector('.qty-minus')?.addEventListener('click', () => {
        const v = parseFloat(input.value) || 0;
        if (v > parseFloat(input.min || 0.5)) input.value = Math.max(parseFloat(input.min || 0.5), v - 0.5);
    });
    wrapper.querySelector('.qty-plus')?.addEventListener('click', () => {
        const v = parseFloat(input.value) || 0;
        input.value = (v + 0.5).toFixed(1);
    });
});

// Payment method toggle
document.querySelectorAll('.payment-method-card').forEach(card => {
    card.addEventListener('click', () => {
        document.querySelectorAll('.payment-method-card').forEach(c => c.classList.remove('active'));
        card.classList.add('active');
        const radio = card.querySelector('input[type="radio"]');
        if (radio) radio.checked = true;
        const method = radio?.value;
        document.querySelectorAll('.payment-fields').forEach(f => f.classList.add('d-none'));
        const target = document.getElementById('fields-' + method);
        if (target) target.classList.remove('d-none');
    });
});

// Image preview
document.querySelectorAll('input[type="file"][data-preview]').forEach(input => {
    input.addEventListener('change', e => {
        const file = e.target.files[0];
        if (!file) return;
        const preview = document.getElementById(input.dataset.preview);
        if (preview) {
            const reader = new FileReader();
            reader.onload = ev => { preview.src = ev.target.result; preview.classList.remove('d-none'); };
            reader.readAsDataURL(file);
        }
    });
});
