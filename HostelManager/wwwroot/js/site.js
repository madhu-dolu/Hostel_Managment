// Small helpers for the UI. Plain JavaScript only.

document.addEventListener("DOMContentLoaded", function () {

    // 1. Success alerts hide by themselves after 5 seconds
    document.querySelectorAll(".alert.auto-hide").forEach(function (alertBox) {
        setTimeout(function () {
            alertBox.classList.remove("show");
            setTimeout(function () { alertBox.remove(); }, 300);
        }, 5000);
    });

    // 2. Copy button. Usage: <button data-copy-text="owner@upi">Copy</button>
    document.querySelectorAll("[data-copy-text]").forEach(function (button) {
        button.addEventListener("click", function () {
            var original = button.innerHTML;
            navigator.clipboard.writeText(button.dataset.copyText).then(function () {
                button.innerHTML = '<i class="bi bi-check2" aria-hidden="true"></i> Copied';
                setTimeout(function () { button.innerHTML = original; }, 2000);
            });
        });
    });

    // 3. Image preview before upload.
    //    Usage: <input type="file" data-image-preview="#previewImg"> <img id="previewImg" class="image-preview d-none">
    document.querySelectorAll("input[data-image-preview]").forEach(function (input) {
        input.addEventListener("change", function () {
            var preview = document.querySelector(input.dataset.imagePreview);
            if (!preview) return;
            if (input.files && input.files[0]) {
                preview.src = URL.createObjectURL(input.files[0]);
                preview.classList.remove("d-none");
            } else {
                preview.classList.add("d-none");
            }
        });
    });

    // 4. Live total on the payment page (display only; the server calculates the real amount).
    //    Usage: <select data-monthly-fee="3000" data-total-target="#totalAmount">
    document.querySelectorAll("select[data-monthly-fee]").forEach(function (select) {
        function update() {
            var total = Number(select.dataset.monthlyFee) * Number(select.value);
            var target = document.querySelector(select.dataset.totalTarget);
            if (target) {
                target.textContent = "\u20B9" + total.toLocaleString("en-IN");
            }
        }
        select.addEventListener("change", update);
        update();
    });

    // 5. Stop double clicks: disable the submit button after a valid submit.
    //    Usage: <form data-disable-on-submit>
    document.querySelectorAll("form[data-disable-on-submit]").forEach(function (form) {
        form.addEventListener("submit", function () {
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) { return; }
            var button = form.querySelector("button[type=submit]");
            if (button) {
                button.disabled = true;
                button.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Please wait...';
            }
        });
    });

    // 6. Delete confirmation modal gets its text and URL from the button that opened it
    var deleteModal = document.getElementById("confirmDeleteModal");
    if (deleteModal) {
        deleteModal.addEventListener("show.bs.modal", function (event) {
            var button = event.relatedTarget;
            document.getElementById("confirmDeleteName").textContent = button.dataset.deleteName;
            document.getElementById("confirmDeleteForm").action = button.dataset.deleteUrl;
        });
    }

    // 7. Reject payment modal gets its student name and POST URL from the button that opened it
    var rejectModal = document.getElementById("rejectPaymentModal");
    if (rejectModal) {
        rejectModal.addEventListener("show.bs.modal", function (event) {
            var button = event.relatedTarget;
            document.getElementById("rejectPaymentStudent").textContent = button.dataset.studentName;
            document.getElementById("rejectPaymentForm").action = button.dataset.rejectUrl;
        });
    }

    // 8. Screenshot preview modal gets its image URL from the button that opened it
    var imageModal = document.getElementById("screenshotModal");
    if (imageModal) {
        imageModal.addEventListener("show.bs.modal", function (event) {
            var button = event.relatedTarget;
            document.getElementById("screenshotModalImg").src = button.dataset.imageUrl;
        });
    }

    // 9. Show / Hide password toggle inside input groups
    document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
        button.addEventListener("click", function () {
            var input = document.querySelector(button.dataset.passwordToggle);
            var icon = button.querySelector("i");
            if (!input || !icon) return;

            if (input.type === "password") {
                input.type = "text";
                icon.classList.remove("bi-eye");
                icon.classList.add("bi-eye-slash");
                button.setAttribute("aria-label", "Hide password");
            } else {
                input.type = "password";
                icon.classList.remove("bi-eye-slash");
                icon.classList.add("bi-eye");
                button.setAttribute("aria-label", "Show password");
            }
        });
    });
});
