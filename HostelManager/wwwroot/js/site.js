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

    // 5. Stop double clicks: disable the submit button only after ALL submit/validation checks pass,
    //    and auto-restore it if navigation does not happen (e.g. network timeout or bfcache).
    document.querySelectorAll("form[data-disable-on-submit]").forEach(function (form) {
        var button = form.querySelector("button[type=submit]");
        if (button && !button.dataset.originalHtml) {
            button.dataset.originalHtml = button.innerHTML;
        }

        form.addEventListener("submit", function (event) {
            if (!button) { return; }

            // Wait one tick so all other submit listeners (image count check, jQuery validate, etc.)
            // finish setting event.defaultPrevented first.
            setTimeout(function () {
                if (event.defaultPrevented) { return; }
                if (typeof form.checkValidity === "function" && !form.checkValidity()) { return; }
                if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) { return; }

                button.disabled = true;
                button.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Please wait...';

                // Safety fallback: if the server takes too long or connection drops, re-enable so user can retry.
                setTimeout(function () {
                    if (button.disabled) {
                        button.disabled = false;
                        button.innerHTML = button.dataset.originalHtml || "Save";
                    }
                }, 20000);
            }, 0);
        });
    });

    window.addEventListener("pageshow", function (event) {
        if (event.persisted) {
            document.querySelectorAll("form[data-disable-on-submit] button[type=submit]").forEach(function (button) {
                button.disabled = false;
                if (button.dataset.originalHtml) {
                    button.innerHTML = button.dataset.originalHtml;
                }
            });
        }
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

    // 7. Reject payment modal gets its resident name and POST URL from the button that opened it
    var rejectModal = document.getElementById("rejectPaymentModal");
    if (rejectModal) {
        rejectModal.addEventListener("show.bs.modal", function (event) {
            var button = event.relatedTarget;
            document.getElementById("rejectPaymentResident").textContent = button.dataset.residentName;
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

    // 10. Safe fallback image handler (avoids broken image icons if a physical file is missing)
    document.querySelectorAll("img[data-fallback-src]").forEach(function (img) {
        img.addEventListener("error", function () {
            if (img.dataset.fallbackApplied) { return; }
            img.dataset.fallbackApplied = "1";
            img.src = img.dataset.fallbackSrc;
        });
    });

    // 11. Hostel multi-image upload: client-side optimization, preview, remove (x), Main Photo selection, and Edit marks
    document.querySelectorAll("[data-hostel-upload-root]").forEach(function (root) {
        var form = root.closest("form");
        var mode = root.dataset.mode || "create";
        var input = root.querySelector("[data-hostel-file-input]");
        var dropzone = root.querySelector("[data-hostel-dropzone]");
        var previewGrid = root.querySelector("[data-hostel-preview-grid]");
        var countBadge = root.querySelector("[data-hostel-image-count]");
        var errorBox = root.querySelector("[data-hostel-image-error]");
        var deletedContainer = root.querySelector("[data-hostel-deleted-inputs]");
        var mainIndexInput = root.querySelector("[data-hostel-main-index]");
        var mainTargetInput = root.querySelector("[data-hostel-main-target]");
        var maxImages = Number(root.dataset.maxImages || "6");
        var maxBytes = 5 * 1024 * 1024;
        var maxDimension = 1600;
        var allowedExt = [".jpg", ".jpeg", ".png", ".webp"];
        var selectedFiles = new DataTransfer();
        var mainNewIndex = 0;

        if (!input || !previewGrid) { return; }

        function markFormDirty() {
            if (form) {
                form.dispatchEvent(new CustomEvent("hostel:dirty"));
            }
        }

        function getActiveExistingCards() {
            return Array.from(root.querySelectorAll("[data-existing-image-card]:not(.hostel-preview-item--marked)"));
        }

        function getActiveExistingCount() {
            return getActiveExistingCards().length;
        }

        function showError(msg) {
            if (!errorBox) { return; }
            if (msg) {
                errorBox.textContent = msg;
                errorBox.classList.remove("d-none");
            } else {
                errorBox.textContent = "";
                errorBox.classList.add("d-none");
            }
        }

        function updateCount() {
            var total = getActiveExistingCount() + selectedFiles.files.length;
            if (countBadge) {
                countBadge.textContent = total + " / " + maxImages;
                countBadge.className = "status-badge " + (total > 0 ? "status-badge--success" : "status-badge--warning");
            }
        }

        function syncMainSelectionUi() {
            if (mode === "create") {
                if (mainNewIndex >= selectedFiles.files.length) {
                    mainNewIndex = 0;
                }
                if (mainIndexInput) {
                    mainIndexInput.value = String(mainNewIndex);
                }
                return;
            }

            // Edit mode: ensure mainTargetInput points to a valid non-deleted existing or new image
            var currentTarget = mainTargetInput ? mainTargetInput.value : "";
            var activeExisting = getActiveExistingCards();
            var targetStillValid = false;

            if (currentTarget.indexOf("existing:") === 0) {
                var targetId = currentTarget.slice("existing:".length);
                targetStillValid = activeExisting.some(function (c) { return c.dataset.imageId === targetId; });
            } else if (currentTarget.indexOf("new:") === 0) {
                var targetIdx = Number(currentTarget.slice("new:".length));
                targetStillValid = targetIdx >= 0 && targetIdx < selectedFiles.files.length;
            }

            if (!targetStillValid) {
                if (activeExisting.length > 0) {
                    currentTarget = "existing:" + activeExisting[0].dataset.imageId;
                } else if (selectedFiles.files.length > 0) {
                    currentTarget = "new:0";
                } else {
                    currentTarget = "";
                }
                if (mainTargetInput) {
                    mainTargetInput.value = currentTarget;
                }
            }

            root.querySelectorAll("[data-existing-image-card]").forEach(function (card) {
                var isMain = currentTarget === ("existing:" + card.dataset.imageId) && !card.classList.contains("hostel-preview-item--marked");
                card.classList.toggle("hostel-preview-item--main", isMain);
                var badge = card.querySelector("[data-main-badge]");
                var setBtn = card.querySelector("[data-set-main-existing]");
                if (badge) { badge.classList.toggle("d-none", !isMain); }
                if (setBtn) { setBtn.classList.toggle("d-none", isMain || card.classList.contains("hostel-preview-item--marked")); }
            });
        }

        function renderNewPreviews() {
            syncMainSelectionUi();
            previewGrid.innerHTML = "";
            var currentTarget = mainTargetInput ? mainTargetInput.value : "";

            Array.from(selectedFiles.files).forEach(function (file, index) {
                var isMain = mode === "create"
                    ? (index === mainNewIndex)
                    : (currentTarget === ("new:" + index));

                var item = document.createElement("div");
                item.className = "hostel-preview-item" + (isMain ? " hostel-preview-item--main" : "");

                var img = document.createElement("img");
                img.alt = "Selected hostel photo " + (index + 1);
                img.src = URL.createObjectURL(file);
                img.onload = function () { URL.revokeObjectURL(img.src); };

                var removeBtn = document.createElement("button");
                removeBtn.type = "button";
                removeBtn.className = "hostel-preview-remove";
                removeBtn.setAttribute("aria-label", "Remove photo " + file.name);
                removeBtn.innerHTML = '<i class="bi bi-x" aria-hidden="true"></i>';
                removeBtn.addEventListener("click", function () {
                    var nextTransfer = new DataTransfer();
                    Array.from(selectedFiles.files).forEach(function (f, i) {
                        if (i !== index) {
                            nextTransfer.items.add(f);
                        }
                    });
                    selectedFiles = nextTransfer;
                    input.files = selectedFiles.files;
                    if (mode === "create" && mainNewIndex === index) {
                        mainNewIndex = 0;
                    } else if (mode === "create" && mainNewIndex > index) {
                        mainNewIndex--;
                    }
                    if (mode === "edit" && mainTargetInput && mainTargetInput.value === ("new:" + index)) {
                        mainTargetInput.value = "";
                    }
                    markFormDirty();
                    showError("");
                    renderNewPreviews();
                    updateCount();
                });

                item.appendChild(img);
                item.appendChild(removeBtn);

                if (isMain) {
                    var badge = document.createElement("span");
                    badge.className = "hostel-preview-badge";
                    badge.textContent = "Main Photo";
                    item.appendChild(badge);
                } else {
                    var setMainBtn = document.createElement("button");
                    setMainBtn.type = "button";
                    setMainBtn.className = "hostel-set-main-btn";
                    setMainBtn.textContent = "Set as Main";
                    setMainBtn.addEventListener("click", function () {
                        if (mode === "create") {
                            mainNewIndex = index;
                        } else if (mainTargetInput) {
                            mainTargetInput.value = "new:" + index;
                        }
                        markFormDirty();
                        renderNewPreviews();
                    });
                    item.appendChild(setMainBtn);
                }

                previewGrid.appendChild(item);
            });

            // Render remaining empty upload slots up to maxImages
            var remainingSlots = maxImages - (getActiveExistingCount() + selectedFiles.files.length);
            for (var s = 0; s < remainingSlots; s++) {
                var slot = document.createElement("label");
                slot.className = "hostel-empty-slot";
                slot.setAttribute("for", input.id);
                slot.innerHTML = '<i class="bi bi-plus-circle fs-5" aria-hidden="true"></i><span>Add Photo</span>';
                previewGrid.appendChild(slot);
            }
        }

        // Client-side image optimization: resize > 1600px keeping aspect ratio (never upscales)
        function optimizeImageFile(file) {
            return new Promise(function (resolve) {
                var nameLower = file.name.toLowerCase();
                var dotIdx = nameLower.lastIndexOf(".");
                var ext = dotIdx >= 0 ? nameLower.slice(dotIdx) : "";
                var img = new Image();
                var objectUrl = URL.createObjectURL(file);

                img.onload = function () {
                    URL.revokeObjectURL(objectUrl);
                    var w = img.naturalWidth;
                    var h = img.naturalHeight;
                    var needsResize = w > maxDimension || h > maxDimension;

                    if (!needsResize && file.size <= 1.5 * 1024 * 1024) {
                        resolve(file);
                        return;
                    }

                    var scale = needsResize ? Math.min(maxDimension / w, maxDimension / h) : 1;
                    var targetW = Math.round(w * scale);
                    var targetH = Math.round(h * scale);

                    var canvas = document.createElement("canvas");
                    canvas.width = targetW;
                    canvas.height = targetH;
                    var ctx = canvas.getContext("2d");
                    if (!ctx) {
                        resolve(file);
                        return;
                    }
                    ctx.drawImage(img, 0, 0, targetW, targetH);

                    var outputMime = ext === ".png" ? "image/png" : (ext === ".webp" ? "image/webp" : "image/jpeg");
                    canvas.toBlob(function (blob) {
                        if (!blob || blob.size >= file.size) {
                            resolve(file);
                            return;
                        }
                        resolve(new File([blob], file.name, { type: outputMime, lastModified: Date.now() }));
                    }, outputMime, 0.85);
                };

                img.onerror = function () {
                    URL.revokeObjectURL(objectUrl);
                    resolve(file);
                };

                img.src = objectUrl;
            });
        }

        function addFiles(fileList) {
            showError("");
            var errors = [];
            var candidates = [];

            Array.from(fileList).forEach(function (file) {
                var nameLower = file.name.toLowerCase();
                var dotIdx = nameLower.lastIndexOf(".");
                var ext = dotIdx >= 0 ? nameLower.slice(dotIdx) : "";

                if (allowedExt.indexOf(ext) === -1) {
                    errors.push('"' + file.name + '" skipped: only JPG, JPEG, PNG, and WEBP are allowed.');
                    return;
                }
                if (file.size > maxBytes) {
                    errors.push('"' + file.name + '" skipped: file exceeds 5 MB.');
                    return;
                }
                candidates.push(file);
            });

            var availableSlots = maxImages - (getActiveExistingCount() + selectedFiles.files.length);
            if (candidates.length > availableSlots) {
                errors.push("Maximum of " + maxImages + " hostel images allowed.");
                candidates = candidates.slice(0, Math.max(0, availableSlots));
            }

            if (candidates.length === 0) {
                if (errors.length > 0) { showError(errors[0]); }
                return;
            }

            Promise.all(candidates.map(optimizeImageFile)).then(function (optimizedFiles) {
                optimizedFiles.forEach(function (optFile) {
                    if (getActiveExistingCount() + selectedFiles.files.length < maxImages) {
                        selectedFiles.items.add(optFile);
                    }
                });
                input.files = selectedFiles.files;
                markFormDirty();
                renderNewPreviews();
                updateCount();
                if (errors.length > 0) {
                    showError(errors[0]);
                }
            });
        }

        input.addEventListener("change", function () {
            if (input.files && input.files.length > 0) {
                addFiles(input.files);
            }
        });

        if (dropzone) {
            dropzone.addEventListener("dragover", function (e) {
                e.preventDefault();
                dropzone.classList.add("is-dragover");
            });
            dropzone.addEventListener("dragleave", function () {
                dropzone.classList.remove("is-dragover");
            });
            dropzone.addEventListener("drop", function (e) {
                e.preventDefault();
                dropzone.classList.remove("is-dragover");
                if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files.length > 0) {
                    addFiles(e.dataTransfer.files);
                }
            });
        }

        // Edit page: mark/unmark existing saved images for deletion & Set as Main
        root.querySelectorAll("[data-existing-image-card]").forEach(function (card) {
            var removeBtn = card.querySelector("[data-mark-existing-remove]");
            var undoBtn = card.querySelector("[data-undo-existing-remove]");
            var setMainBtn = card.querySelector("[data-set-main-existing]");
            var undoWrap = card.querySelector(".hostel-preview-undo");

            function syncDeletedInputs() {
                if (!deletedContainer) { return; }
                deletedContainer.innerHTML = "";
                root.querySelectorAll("[data-existing-image-card].hostel-preview-item--marked").forEach(function (markedCard) {
                    var hidden = document.createElement("input");
                    hidden.type = "hidden";
                    hidden.name = "deleteImageIds";
                    hidden.value = markedCard.dataset.imageId;
                    deletedContainer.appendChild(hidden);
                });
            }

            if (setMainBtn) {
                setMainBtn.addEventListener("click", function () {
                    if (mainTargetInput) {
                        mainTargetInput.value = "existing:" + card.dataset.imageId;
                    }
                    markFormDirty();
                    renderNewPreviews();
                });
            }

            if (removeBtn) {
                removeBtn.addEventListener("click", function () {
                    card.classList.add("hostel-preview-item--marked");
                    if (undoWrap) { undoWrap.classList.remove("d-none"); }
                    removeBtn.classList.add("d-none");
                    syncDeletedInputs();
                    markFormDirty();
                    showError("");
                    renderNewPreviews();
                    updateCount();
                });
            }

            if (undoBtn) {
                undoBtn.addEventListener("click", function () {
                    if (getActiveExistingCount() + selectedFiles.files.length >= maxImages) {
                        showError("Remove one of your newly selected photos first to restore this image (max " + maxImages + ").");
                        return;
                    }
                    card.classList.remove("hostel-preview-item--marked");
                    if (undoWrap) { undoWrap.classList.add("d-none"); }
                    if (removeBtn) { removeBtn.classList.remove("d-none"); }
                    syncDeletedInputs();
                    markFormDirty();
                    showError("");
                    renderNewPreviews();
                    updateCount();
                });
            }
        });

        if (form) {
            form.addEventListener("submit", function (event) {
                var total = getActiveExistingCount() + selectedFiles.files.length;
                if (total < 1) {
                    event.preventDefault();
                    showError("Please upload at least 1 hostel photo before saving.");
                    if (dropzone) {
                        dropzone.scrollIntoView({ behavior: "smooth", block: "center" });
                    }
                }
            });
        }

        renderNewPreviews();
        updateCount();
    });

    // 12. Unsaved changes warning on Create / Edit Hostel forms
    document.querySelectorAll("form[data-warn-unsaved]").forEach(function (form) {
        var isDirty = false;
        var isSubmitting = false;

        form.addEventListener("input", function () { isDirty = true; });
        form.addEventListener("change", function () { isDirty = true; });
        form.addEventListener("hostel:dirty", function () { isDirty = true; });

        form.addEventListener("submit", function (event) {
            if (event.defaultPrevented) { return; }
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) { return; }
            isSubmitting = true;
        });

        window.addEventListener("beforeunload", function (event) {
            if (isDirty && !isSubmitting) {
                event.preventDefault();
                event.returnValue = "";
            }
        });
    });
});
