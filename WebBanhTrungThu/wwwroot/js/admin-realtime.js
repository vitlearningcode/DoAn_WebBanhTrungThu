(function () {
    "use strict";
    if (typeof signalR === "undefined") return;

    function dinhDangTien(so) {
        const n = Number(so) || 0;
        return Math.round(n).toLocaleString("en-US");
    }

    function hienToastDonPosMoi(payload) {
        if (!payload) return;
        let container = document.getElementById("ncRealtimeToastContainer");
        if (!container) {
            container = document.createElement("div");
            container.id = "ncRealtimeToastContainer";
            container.style.cssText = [
                "position: fixed",
                "right: 20px",
                "bottom: 20px",
                "z-index: 1090",
                "display: flex",
                "flex-direction: column",
                "gap: 10px",
                "max-width: 340px",
                "width: calc(100vw - 40px)"
            ].join(";");
            document.body.appendChild(container);
        }

        const toast = document.createElement("div");
        toast.style.cssText = [
            "background: #FFFFFF",
            "border: 1px solid #E8ECF0",
            "border-left: 4px solid #0070F4",
            "border-radius: 10px",
            "box-shadow: 0 10px 28px rgba(24, 32, 38, 0.12)",
            "padding: 12px 14px",
            "color: #182026",
            "font-family: Inter, system-ui, -apple-system, sans-serif",
            "font-size: 13px",
            "display: flex",
            "align-items: flex-start",
            "gap: 10px"
        ].join(";");

        const iconWrap = document.createElement("div");
        iconWrap.style.cssText = "width:34px;height:34px;border-radius:8px;background:#EBF4FF;color:#0070F4;display:flex;align-items:center;justify-content:center;flex-shrink:0;";
        iconWrap.innerHTML = '<i class="bi bi-receipt" style="font-size:16px;"></i>';

        const body = document.createElement("div");
        body.style.cssText = "flex:1;min-width:0;";

        const title = document.createElement("div");
        title.style.cssText = "font-weight:600;color:#182026;font-variant-numeric:tabular-nums;";
        title.textContent = "Đơn POS mới #" + (payload.maTraCuu || "") + " · " + dinhDangTien(payload.tongThanhToan);

        const meta = document.createElement("div");
        meta.style.cssText = "font-size:12px;color:#4B5563;margin-top:2px;";
        meta.textContent = (payload.tenNhanVien || "Nhân viên") + (payload.thoiGian ? " · " + payload.thoiGian : "");

        const actions = document.createElement("div");
        actions.style.cssText = "margin-top:8px;display:flex;align-items:center;gap:8px;";

        const btnReload = document.createElement("button");
        btnReload.type = "button";
        btnReload.textContent = "Làm mới";
        btnReload.style.cssText = "border:1px solid #0070F4;background:#EBF4FF;color:#0070F4;border-radius:6px;padding:3px 10px;font-size:12px;font-weight:600;cursor:pointer;";
        btnReload.addEventListener("click", function () {
            window.location.reload();
        });

        actions.appendChild(btnReload);
        body.appendChild(title);
        body.appendChild(meta);
        body.appendChild(actions);

        const btnClose = document.createElement("button");
        btnClose.type = "button";
        btnClose.setAttribute("aria-label", "Đóng thông báo");
        btnClose.style.cssText = "border:none;background:transparent;color:#8C95A2;padding:0;cursor:pointer;font-size:14px;line-height:1;";
        btnClose.innerHTML = '<i class="bi bi-x-lg"></i>';
        btnClose.addEventListener("click", function () {
            toast.remove();
        });

        toast.appendChild(iconWrap);
        toast.appendChild(body);
        toast.appendChild(btnClose);
        container.appendChild(toast);

        setTimeout(function () {
            if (toast.parentNode) toast.remove();
        }, 10000);
    }

    try {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/pos-realtime")
            .withAutomaticReconnect([2000, 5000, 10000, 30000])
            .configureLogging(signalR.LogLevel.None)
            .build();

        connection.on("CoDonHangPosMoi", hienToastDonPosMoi);

        connection.start().catch(function () {
            // Im lặng bỏ qua nếu chưa kết nối hoặc phiên đã hết hạn
        });
    } catch (_) {
        // Không làm ảnh hưởng giao diện quản trị
    }
})();
