// Budget Tracker WebUI Etkileşimleri
document.addEventListener("DOMContentLoaded", () => {
    // 1. Şifre "Göster / Gizle" bağlantısı (Bölüm 8.2.1)
    document.querySelectorAll("[data-toggle-password]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const targetId = btn.getAttribute("data-toggle-password");
            const input = document.getElementById(targetId);
            if (!input) return;
            const isHidden = input.type === "password";
            input.type = isHidden ? "text" : "password";
            btn.textContent = isHidden ? "Gizle" : "Göster";
        });
    });

    // 2. İşlem Düzenleme Sağ Paneli (Bölüm 8.2.4)
    const drawer = document.getElementById("editDrawer");
    const backdrop = document.getElementById("editPanelBackdrop");
    const closeBtn = document.getElementById("closeEditDrawer");
    const cancelBtn = document.getElementById("cancelEditDrawer");

    if (drawer && backdrop) {
        const openDrawer = (row) => {
            document.getElementById("editTxId").value = row.dataset.id || "";
            document.getElementById("deleteTxId").value = row.dataset.id || "";
            document.getElementById("editAmountText").value = row.dataset.amount || "";
            document.getElementById("editCategory").value = row.dataset.category || "";
            document.getElementById("editDate").value = row.dataset.date || "";
            document.getElementById("editDescription").value = row.dataset.description || "";
            document.getElementById("editIsRecurring").checked = row.dataset.recurring === "true";

            const isGelir = row.dataset.type === "1";
            document.getElementById("editTypeGelir").checked = isGelir;
            document.getElementById("editTypeGider").checked = !isGelir;

            backdrop.hidden = false;
            drawer.classList.add("open");
            drawer.setAttribute("aria-hidden", "false");
        };

        const closeDrawer = () => {
            drawer.classList.remove("open");
            drawer.setAttribute("aria-hidden", "true");
            backdrop.hidden = true;
        };

        document.querySelectorAll("tr.tx-row").forEach((row) => {
            row.addEventListener("click", () => openDrawer(row));
        });

        if (closeBtn) closeBtn.addEventListener("click", closeDrawer);
        if (cancelBtn) cancelBtn.addEventListener("click", closeDrawer);
        backdrop.addEventListener("click", closeDrawer);

        document.addEventListener("keydown", (e) => {
            if (e.key === "Escape" && drawer.classList.contains("open")) {
                closeDrawer();
            }
        });
    }
});
