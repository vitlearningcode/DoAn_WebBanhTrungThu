(function () {
    "use strict";

    const fmtNum = new Intl.NumberFormat("vi-VN");
    const fmtVnd = (val) => `${fmtNum.format(Math.round(Number(val) || 0))} đ`;
    const fmtShortVnd = (val) => {
        const n = Number(val) || 0;
        if (Math.abs(n) >= 1_000_000_000) return `${(n / 1_000_000_000).toFixed(1)} tỷ`;
        if (Math.abs(n) >= 1_000_000) return `${(n / 1_000_000).toFixed(1)} tr`;
        if (Math.abs(n) >= 1_000) return `${Math.round(n / 1_000)}k`;
        return `${Math.round(n)}`;
    };

    const truncateLabel = (text, maxLen) => {
        const str = String(text || "");
        return str.length > maxLen ? `${str.slice(0, maxLen - 1)}...` : str;
    };

    const escapeHtml = (unsafe) =>
        String(unsafe ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");

    let chartDoanhThu = null;
    let chartTopHang = null;
    let chartNhanVien = null;

    let currentKieuDoanhThu = "NGAY";

    const initData = window.__DASHBOARD_INIT__ || {
        phamVi: "TAT_CA",
        kieuDoanhThu: "NGAY",
        kieuTopHang: "DOANH_THU",
        tongDoanhThuKy: 0,
        soDonKy: 0,
        nhanDoanhThu: [],
        giaTriDoanhThu: [],
        topHangBanChay: [],
        topKhachHang: [],
        doanhThuNhanVien: []
    };

    currentKieuDoanhThu = initData.kieuDoanhThu || "NGAY";

    async function fetchDuLieu(phamVi, kieuDoanhThu, kieuTopHang) {
        const params = new URLSearchParams({
            phamVi: phamVi || "TAT_CA",
            kieuDoanhThu: kieuDoanhThu || "NGAY",
            kieuTopHang: kieuTopHang || "DOANH_THU"
        });
        const res = await fetch(`/Admin/Dashboard/DuLieuBieuDo?${params.toString()}`, {
            headers: { "Accept": "application/json" }
        });
        if (!res.ok) {
            throw new Error(`HTTP ${res.status}`);
        }
        return await res.json();
    }

    function toggleEmpty(canvasId, emptyId, isEmpty) {
        const canvas = document.getElementById(canvasId);
        const empty = document.getElementById(emptyId);
        if (canvas) canvas.style.display = isEmpty ? "none" : "block";
        if (empty) empty.style.display = isEmpty ? "flex" : "none";
    }

    function renderDoanhThu(data) {
        const lblTong = document.getElementById("lblTongDoanhThuKy");
        const lblSoDon = document.getElementById("lblSoDonKy");
        if (lblTong) lblTong.textContent = fmtVnd(data.tongDoanhThuKy || 0);
        if (lblSoDon) lblSoDon.textContent = `${fmtNum.format(data.soDonKy || 0)} đơn`;

        const labels = data.nhanDoanhThu || [];
        const values = (data.giaTriDoanhThu || []).map((v) => Number(v) || 0);
        const hasData = labels.length > 0 && values.some((v) => v > 0);

        toggleEmpty("chartDoanhThu", "emptyDoanhThu", !hasData);
        if (!hasData || typeof Chart === "undefined") {
            if (chartDoanhThu) {
                chartDoanhThu.destroy();
                chartDoanhThu = null;
            }
            return;
        }

        const ctx = document.getElementById("chartDoanhThu");
        if (!ctx) return;

        if (chartDoanhThu) {
            chartDoanhThu.data.labels = labels;
            chartDoanhThu.data.datasets[0].data = values;
            chartDoanhThu.update();
            return;
        }

        chartDoanhThu = new Chart(ctx, {
            type: "bar",
            data: {
                labels: labels,
                datasets: [{
                    label: "Doanh thu thuần",
                    data: values,
                    backgroundColor: "#0070F4",
                    hoverBackgroundColor: "#005AC3",
                    borderRadius: 4,
                    borderSkipped: false,
                    maxBarThickness: 36
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: "#111827",
                        padding: 10,
                        cornerRadius: 6,
                        callbacks: {
                            label: (item) => `Doanh thu: ${fmtVnd(item.parsed.y)}`
                        }
                    }
                },
                scales: {
                    x: {
                        grid: { display: false },
                        ticks: { color: "#6B7280", font: { size: 11 } }
                    },
                    y: {
                        beginAtZero: true,
                        border: { display: false },
                        grid: { color: "#F3F4F6" },
                        ticks: {
                            color: "#6B7280",
                            font: { size: 11 },
                            callback: (val) => fmtShortVnd(val)
                        }
                    }
                }
            }
        });
    }

    function renderTopHang(data) {
        const items = data.topHangBanChay || [];
        const kieu = data.kieuTopHang || "DOANH_THU";
        const isQty = kieu === "SO_LUONG";
        const hasData = items.length > 0;

        toggleEmpty("chartTopHang", "emptyTopHang", !hasData);
        if (!hasData || typeof Chart === "undefined") {
            if (chartTopHang) {
                chartTopHang.destroy();
                chartTopHang = null;
            }
            return;
        }

        const ctx = document.getElementById("chartTopHang");
        if (!ctx) return;

        const labels = items.map((x) => truncateLabel(x.tenBanh, 26));
        const values = items.map((x) => (isQty ? Number(x.soLuongBan) : Number(x.doanhThu)));

        if (chartTopHang) {
            chartTopHang.destroy();
        }

        chartTopHang = new Chart(ctx, {
            type: "bar",
            data: {
                labels: labels,
                datasets: [{
                    label: isQty ? "Số lượng bán" : "Doanh thu thuần",
                    data: values,
                    backgroundColor: "#0070F4",
                    hoverBackgroundColor: "#005AC3",
                    borderRadius: 4,
                    barThickness: 16
                }]
            },
            options: {
                indexAxis: "y",
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: "#111827",
                        padding: 10,
                        cornerRadius: 6,
                        callbacks: {
                            title: (tooltipItems) => {
                                const idx = tooltipItems[0]?.dataIndex ?? 0;
                                return items[idx]?.tenBanh || "";
                            },
                            label: (item) => {
                                const row = items[item.dataIndex];
                                if (!row) return "";
                                return isQty
                                    ? `Số lượng: ${fmtNum.format(row.soLuongBan)} (${fmtVnd(row.doanhThu)})`
                                    : `Doanh thu: ${fmtVnd(row.doanhThu)} (SL: ${fmtNum.format(row.soLuongBan)})`;
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        border: { display: false },
                        grid: { color: "#F3F4F6" },
                        ticks: {
                            color: "#6B7280",
                            font: { size: 11 },
                            callback: (val) => (isQty ? fmtNum.format(val) : fmtShortVnd(val))
                        }
                    },
                    y: {
                        grid: { display: false },
                        ticks: { color: "#374151", font: { size: 11.5 } }
                    }
                }
            }
        });
    }

    function renderTopKhachHang(data) {
        const container = document.getElementById("listTopKhachHang");
        if (!container) return;

        const items = data.topKhachHang || [];
        if (!items.length) {
            container.innerHTML = `
                <div class="kv-dash-empty" style="min-height: 220px;">
                    <i class="bi bi-inbox"></i>
                    <span>Chưa có dữ liệu khách hàng trong kỳ này</span>
                </div>`;
            return;
        }

        const maxSpend = Math.max(1, ...items.map((x) => Number(x.tongChiTieu) || 0));
        container.innerHTML = items.map((kh, idx) => {
            const pct = Math.max(6, Math.round(((Number(kh.tongChiTieu) || 0) / maxSpend) * 100));
            const rankClass = idx === 0 ? "top1" : idx === 1 ? "top2" : idx === 2 ? "top3" : "";
            const tag = kh.laHoiVien
                ? '<span class="kv-tag-mini member">Hội viên</span>'
                : '<span class="kv-tag-mini">Khách lẻ</span>';
            return `
                <div class="kv-dash-rank-item">
                    <div class="d-flex align-items-center justify-content-between gap-2 mb-1">
                        <div class="d-flex align-items-center gap-2 min-w-0">
                            <span class="kv-dash-rank-badge ${rankClass}">${idx + 1}</span>
                            <div class="min-w-0">
                                <div class="fw-semibold text-dark text-truncate" style="font-size: 13px;" title="${escapeHtml(kh.tenKhachHang)}">${escapeHtml(kh.tenKhachHang)}</div>
                                <div class="d-flex align-items-center gap-2 text-muted" style="font-size: 11.5px;">
                                    <span>${fmtNum.format(kh.soDonHang)} đơn</span>
                                    ${tag}
                                </div>
                            </div>
                        </div>
                        <div class="text-end fw-bold text-primary flex-shrink-0 so-tien" style="font-size: 13px;">
                            ${fmtVnd(kh.tongChiTieu)}
                        </div>
                    </div>
                    <div class="kv-dash-rank-bar">
                        <div class="kv-dash-rank-fill" style="width: ${pct}%;"></div>
                    </div>
                </div>`;
        }).join("");
    }

    function renderNhanVien(data) {
        const items = data.doanhThuNhanVien || [];
        const hasData = items.length > 0 && items.some((x) => Number(x.doanhThu) > 0);

        toggleEmpty("chartNhanVien", "emptyNhanVien", !hasData);
        if (!hasData || typeof Chart === "undefined") {
            if (chartNhanVien) {
                chartNhanVien.destroy();
                chartNhanVien = null;
            }
            return;
        }

        const ctx = document.getElementById("chartNhanVien");
        if (!ctx) return;

        const labels = items.map((x) => truncateLabel(x.hoTen, 18));
        const values = items.map((x) => Number(x.doanhThu) || 0);

        if (chartNhanVien) {
            chartNhanVien.destroy();
        }

        chartNhanVien = new Chart(ctx, {
            type: "bar",
            data: {
                labels: labels,
                datasets: [{
                    label: "Doanh thu POS",
                    data: values,
                    backgroundColor: "#0D9488",
                    hoverBackgroundColor: "#0F766E",
                    borderRadius: 4,
                    maxBarThickness: 42
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: "#111827",
                        padding: 10,
                        cornerRadius: 6,
                        callbacks: {
                            title: (tooltipItems) => {
                                const idx = tooltipItems[0]?.dataIndex ?? 0;
                                const row = items[idx];
                                return row ? `${row.hoTen} (${row.maCodeNv})` : "";
                            },
                            label: (item) => {
                                const row = items[item.dataIndex];
                                if (!row) return "";
                                return [
                                    `Doanh thu: ${fmtVnd(row.doanhThu)}`,
                                    `Số đơn lập: ${fmtNum.format(row.soDonHang)}`
                                ];
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: { display: false },
                        ticks: { color: "#374151", font: { size: 11.5 } }
                    },
                    y: {
                        beginAtZero: true,
                        border: { display: false },
                        grid: { color: "#F3F4F6" },
                        ticks: {
                            color: "#6B7280",
                            font: { size: 11 },
                            callback: (val) => fmtShortVnd(val)
                        }
                    }
                }
            }
        });
    }

    function bindEvents() {
        const selPhamViDoanhThu = document.getElementById("selPhamViDoanhThu");
        const selPhamViTopHang = document.getElementById("selPhamViTopHang");
        const selKieuTopHang = document.getElementById("selKieuTopHang");
        const selPhamViTopKhach = document.getElementById("selPhamViTopKhach");
        const selPhamViNhanVien = document.getElementById("selPhamViNhanVien");

        async function refreshDoanhThu() {
            const pv = selPhamViDoanhThu?.value || "TAT_CA";
            const kth = selKieuTopHang?.value || "DOANH_THU";
            try {
                const data = await fetchDuLieu(pv, currentKieuDoanhThu, kth);
                renderDoanhThu(data);
            } catch (err) {
                console.error("Lỗi tải biểu đồ doanh thu:", err);
            }
        }

        async function refreshTopHang() {
            const pv = selPhamViTopHang?.value || "TAT_CA";
            const kth = selKieuTopHang?.value || "DOANH_THU";
            try {
                const data = await fetchDuLieu(pv, currentKieuDoanhThu, kth);
                renderTopHang(data);
            } catch (err) {
                console.error("Lỗi tải top hàng bán chạy:", err);
            }
        }

        async function refreshTopKhach() {
            const pv = selPhamViTopKhach?.value || "TAT_CA";
            try {
                const data = await fetchDuLieu(pv, currentKieuDoanhThu, selKieuTopHang?.value || "DOANH_THU");
                renderTopKhachHang(data);
            } catch (err) {
                console.error("Lỗi tải top khách hàng:", err);
            }
        }

        async function refreshNhanVien() {
            const pv = selPhamViNhanVien?.value || "TAT_CA";
            try {
                const data = await fetchDuLieu(pv, currentKieuDoanhThu, selKieuTopHang?.value || "DOANH_THU");
                renderNhanVien(data);
            } catch (err) {
                console.error("Lỗi tải doanh thu nhân viên:", err);
            }
        }

        selPhamViDoanhThu?.addEventListener("change", refreshDoanhThu);
        selPhamViTopHang?.addEventListener("change", refreshTopHang);
        selKieuTopHang?.addEventListener("change", refreshTopHang);
        selPhamViTopKhach?.addEventListener("change", refreshTopKhach);
        selPhamViNhanVien?.addEventListener("change", refreshNhanVien);

        document.querySelectorAll(".kv-dash-tab[data-kieu-doanh-thu]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const kieu = btn.getAttribute("data-kieu-doanh-thu") || "NGAY";
                currentKieuDoanhThu = kieu;
                document.querySelectorAll(".kv-dash-tab[data-kieu-doanh-thu]").forEach((b) => {
                    b.classList.toggle("active", b === btn);
                });
                refreshDoanhThu();
            });
        });
    }

    window.kichHoatXaKhoNhanhDashboard = async function (maLo, nutBam) {
        if (!nutBam) return;
        nutBam.disabled = true;
        nutBam.textContent = "Đang áp giá...";

        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
            const fd = new FormData();
            fd.append("maLo", maLo);
            fd.append("mucGiam", 30);
            if (token) fd.append("__RequestVerificationToken", token);

            const res = await fetch(`/Admin/BanHangPos/KichHoatXaKhoNhanh?maLo=${maLo}&mucGiam=30`, {
                method: "POST",
                body: fd
            });
            const data = await res.json();
            if (data && data.thanhCong) {
                nutBam.classList.add("da-ap-gia-xa");
                nutBam.innerHTML = '<i class="bi bi-check-lg me-1"></i>Đã xả -30%';

                const badgeGiam = document.getElementById("badgeGiamLoDashboard_" + maLo);
                if (badgeGiam) {
                    badgeGiam.textContent = "-30%";
                    badgeGiam.className = "kv-fefo-pill warn";
                }
            } else {
                nutBam.disabled = false;
                nutBam.innerHTML = '<i class="bi bi-lightning-charge me-1"></i>Xả kho -30%';
                alert((data && data.thongBao) || "Không thể kích hoạt xả kho!");
            }
        } catch (err) {
            nutBam.disabled = false;
            nutBam.innerHTML = '<i class="bi bi-lightning-charge me-1"></i>Xả kho -30%';
            alert("Lỗi kết nối máy chủ khi kích hoạt xả kho!");
        }
    };

    document.addEventListener("DOMContentLoaded", () => {
        renderDoanhThu(initData);
        renderTopHang(initData);
        renderTopKhachHang(initData);
        renderNhanVien(initData);
        bindEvents();
    });
})();
