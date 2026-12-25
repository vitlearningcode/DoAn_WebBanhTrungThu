(function () {
    "use strict";

    const CFG = window.MOBILE_POS_DATA || {};
    const PRODUCTS = Array.isArray(CFG.products) ? CFG.products : [];
    const VOUCHERS = Array.isArray(CFG.vouchers) ? CFG.vouchers : [];
    const QR_CFG = CFG.qrConfig || {};

    const FALLBACK_SVG = "data:image/svg+xml;utf8," + encodeURIComponent(
        '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="120" viewBox="0 0 120 120">' +
        '<rect width="120" height="120" fill="#F2F4F7"/>' +
        '<circle cx="60" cy="54" r="24" fill="#0070F4" opacity="0.14"/>' +
        '<text x="60" y="96" font-family="sans-serif" font-size="12" fill="#8C95A2" text-anchor="middle">Nguyệt Cát</text>' +
        '</svg>'
    );

    const state = {
        brandFilter: "ALL",
        search: "",
        cart: new Map(), // key -> { product, qty }
        vipMember: null,
        voucherCode: "",
        payMethod: "TIEN_MAT",
        cashGiven: 0,
        cashEdited: false,
        orderFilter: "ALL",
        ordersLoaded: false,
        shiftsLoaded: false,
        submitting: false,
        currentIdemKey: null,
        scanner: null,
        scannerRunning: false
    };

    if ("serviceWorker" in navigator) {
        navigator.serviceWorker.register("/sw-pos.js").catch(function () { });
    }

    function fmtNum(n) {
        return Math.round(Number(n) || 0).toLocaleString("en-US");
    }

    function normText(s) {
        return String(s || "")
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .trim();
    }

    function makeUuid() {
        if (window.crypto && typeof window.crypto.randomUUID === "function") {
            return window.crypto.randomUUID();
        }
        return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, function (c) {
            const r = Math.random() * 16 | 0;
            const v = c === "x" ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
    }

    function escapeHtml(s) {
        return String(s == null ? "" : s)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    let toastTimer = null;
    function showToast(msg) {
        const el = document.getElementById("mposToast");
        if (!el) return;
        el.textContent = msg;
        el.classList.add("show");
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () {
            el.classList.remove("show");
        }, 2200);
    }

    function productKey(p) {
        return (p.loai === 2 ? "C_" : "B_") + p.id;
    }

    function matchesBrand(p, filter) {
        if (filter === "ALL") return true;
        if (filter === "COMBO") return p.loai === 2;
        const brandNorm = normText(p.thuongHieu);
        const targetNorm = normText(filter);
        return brandNorm.includes(targetNorm);
    }

    function recalcComboStocks() {
        const cakeStockMap = new Map();
        PRODUCTS.forEach(function (p) {
            if (p.loai === 1) {
                cakeStockMap.set(Number(p.id), Math.max(0, Number(p.tonKho) || 0));
            }
        });

        let changed = false;
        PRODUCTS.forEach(function (p) {
            if (p.loai !== 2) return;
            const tonVo = Math.max(0, Number(p.tonKhoVo != null ? p.tonKhoVo : p.tonKho) || 0);
            let effective = tonVo;
            if (Array.isArray(p.thanhPhan) && p.thanhPhan.length > 0) {
                let minBoxes = Infinity;
                p.thanhPhan.forEach(function (tp) {
                    const maBanh = Number(tp.maBanh);
                    const needed = Math.max(1, Number(tp.soLuong) || 1);
                    const stock = cakeStockMap.has(maBanh) ? cakeStockMap.get(maBanh) : 0;
                    const boxes = Math.floor(stock / needed);
                    if (boxes < minBoxes) minBoxes = boxes;
                });
                effective = Math.min(tonVo, minBoxes === Infinity ? tonVo : minBoxes);
            }
            if (p.tonKho !== effective) {
                p.tonKho = effective;
                changed = true;
            }
        });
        return changed;
    }

    function renderGrid() {
        const grid = document.getElementById("mposProductGrid");
        if (!grid) return;
        const kw = normText(state.search);

        const filtered = PRODUCTS.filter(function (p) {
            if (!matchesBrand(p, state.brandFilter)) return false;
            if (!kw) return true;
            const hay = normText(p.ten + " " + p.sku + " " + p.maVach + " " + p.thuongHieu);
            return hay.includes(kw);
        });

        if (filtered.length === 0) {
            grid.innerHTML = '<div class="mpos-empty" style="grid-column:1/-1;"><i class="bi bi-search"></i>Không tìm thấy sản phẩm phù hợp.</div>';
            return;
        }

        const html = filtered.map(function (p) {
            const key = productKey(p);
            const entry = state.cart.get(key);
            const qty = entry ? entry.qty : 0;
            const outOfStock = (Number(p.tonKho) || 0) <= 0;
            const imgSrc = p.anh ? escapeHtml(p.anh) : FALLBACK_SVG;
            const stockText = p.loai === 2 ? ("Combo · Tồn " + fmtNum(p.tonKho)) : ("Tồn " + fmtNum(p.tonKho));
            const atMax = qty >= (Number(p.tonKho) || 0);

            let footerHtml;
            if (outOfStock) {
                footerHtml =
                    '<div class="mpos-prod-foot">' +
                    '<span class="mpos-prod-price">' + fmtNum(p.gia) + "</span>" +
                    '<span class="mpos-pill-tag mpos-pill-red">Hết hàng</span>' +
                    "</div>";
            } else if (qty > 0) {
                const leftIcon = qty === 1 ? "bi-trash3" : "bi-dash-lg";
                const leftCls = qty === 1 ? "mpos-card-step-btn danger" : "mpos-card-step-btn";
                const leftLabel = qty === 1 ? "Xóa khỏi giỏ" : "Giảm số lượng";
                footerHtml =
                    '<div class="mpos-prod-price-row">' + fmtNum(p.gia) + "</div>" +
                    '<div class="mpos-card-stepper">' +
                    '<button type="button" class="' + leftCls + '" data-step-key="' + escapeHtml(key) + '" data-step-delta="-1" aria-label="' + leftLabel + '"><i class="bi ' + leftIcon + '"></i></button>' +
                    '<span class="mpos-card-step-qty">' + qty + "</span>" +
                    '<button type="button" class="mpos-card-step-btn" data-step-key="' + escapeHtml(key) + '" data-step-delta="1" aria-label="Tăng số lượng"' + (atMax ? " disabled" : "") + '><i class="bi bi-plus-lg"></i></button>' +
                    "</div>";
            } else {
                footerHtml =
                    '<div class="mpos-prod-foot">' +
                    '<span class="mpos-prod-price">' + fmtNum(p.gia) + "</span>" +
                    '<span class="mpos-prod-stock">' + escapeHtml(stockText) + "</span>" +
                    "</div>";
            }

            return (
                '<div role="button" tabindex="' + (outOfStock ? "-1" : "0") + '" class="mpos-prod-card' +
                (qty > 0 ? " in-cart" : "") +
                (outOfStock ? " out-of-stock" : "") +
                '" data-pkey="' + escapeHtml(key) + '" aria-disabled="' + (outOfStock ? "true" : "false") + '">' +
                '<span class="mpos-qty-badge">' + qty + "</span>" +
                '<div class="mpos-prod-img-wrap">' +
                '<img src="' + imgSrc + '" alt="' + escapeHtml(p.ten) + '" class="mpos-prod-img" loading="lazy" onerror="this.onerror=null;this.src=\'' + FALLBACK_SVG + '\';" />' +
                "</div>" +
                '<div class="mpos-prod-name">' + escapeHtml(p.ten) + "</div>" +
                footerHtml +
                "</div>"
            );
        }).join("");

        grid.innerHTML = html;

        grid.querySelectorAll(".mpos-prod-card").forEach(function (card) {
            card.addEventListener("click", function () {
                if (card.classList.contains("out-of-stock")) return;
                const key = card.getAttribute("data-pkey");
                const existing = state.cart.get(key);
                if (existing && existing.qty > 0) return;
                addProductByKey(key);
            });
            card.addEventListener("keydown", function (e) {
                if (e.key !== "Enter" && e.key !== " ") return;
                if (card.classList.contains("out-of-stock")) return;
                e.preventDefault();
                const key = card.getAttribute("data-pkey");
                const existing = state.cart.get(key);
                if (existing && existing.qty > 0) return;
                addProductByKey(key);
            });
        });

        grid.querySelectorAll(".mpos-card-step-btn").forEach(function (btn) {
            btn.addEventListener("click", function (e) {
                e.stopPropagation();
                const key = btn.getAttribute("data-step-key");
                const delta = Number(btn.getAttribute("data-step-delta")) || 0;
                const entry = state.cart.get(key);
                if (!entry) return;
                if (delta > 0 && entry.qty >= (Number(entry.product.tonKho) || 0)) {
                    showToast("Chỉ còn tồn " + fmtNum(entry.product.tonKho) + " sản phẩm");
                    return;
                }
                changeCartQty(key, delta);
            });
        });
    }

    function addProductByKey(key) {
        const p = PRODUCTS.find(function (x) { return productKey(x) === key; });
        if (!p) return;
        if ((Number(p.tonKho) || 0) <= 0) {
            showToast("Sản phẩm đã hết tồn kho");
            return;
        }
        const existing = state.cart.get(key);
        const nextQty = existing ? existing.qty + 1 : 1;
        if (nextQty > (Number(p.tonKho) || 0)) {
            showToast("Chỉ còn tồn " + fmtNum(p.tonKho) + " sản phẩm");
            return;
        }
        state.cart.set(key, { product: p, qty: nextQty });
        state.currentIdemKey = null; // cart changed
        updateCartUI();
        renderGrid();
    }

    function changeCartQty(key, delta) {
        const entry = state.cart.get(key);
        if (!entry) return;
        const nextQty = entry.qty + delta;
        if (nextQty <= 0) {
            state.cart.delete(key);
        } else if (nextQty > (Number(entry.product.tonKho) || 0)) {
            showToast("Chỉ còn tồn " + fmtNum(entry.product.tonKho) + " sản phẩm");
            return;
        } else {
            entry.qty = nextQty;
        }
        state.currentIdemKey = null;
        updateCartUI();
        renderGrid();
        renderCheckoutSheet();
    }

    function calcTotals() {
        let totalQty = 0;
        let subtotal = 0;
        state.cart.forEach(function (entry) {
            totalQty += entry.qty;
            subtotal += Math.round(entry.product.gia) * entry.qty;
        });

        let voucherDiscount = 0;
        if (state.voucherCode) {
            const v = VOUCHERS.find(function (k) { return k.code === state.voucherCode; });
            if (v && subtotal >= v.donToiThieu) {
                if (v.loaiGiam === "PHAN_TRAM") {
                    voucherDiscount = Math.round(subtotal * (v.giaTriGiam / 100));
                } else {
                    voucherDiscount = Math.round(v.giaTriGiam);
                }
                if (v.giamToiDa > 0 && voucherDiscount > v.giamToiDa) {
                    voucherDiscount = Math.round(v.giamToiDa);
                }
            }
        }

        const afterVoucher = Math.max(0, subtotal - voucherDiscount);
        let vipDiscount = 0;
        if (state.vipMember && state.vipMember.phanTramUuDaiVip > 0) {
            vipDiscount = Math.round(afterVoucher * (state.vipMember.phanTramUuDaiVip / 100));
        }

        const finalTotal = Math.max(0, afterVoucher - vipDiscount);
        return { totalQty, subtotal, voucherDiscount, vipDiscount, finalTotal };
    }

    function updateCartUI() {
        const totals = calcTotals();
        const bar = document.getElementById("mposCartBar");
        const cntEl = document.getElementById("mposCartCount");
        const totEl = document.getElementById("mposCartTotal");
        if (bar && cntEl && totEl) {
            if (totals.totalQty > 0 && isSellTabActive()) {
                bar.classList.add("visible");
            } else {
                bar.classList.remove("visible");
            }
            cntEl.textContent = totals.totalQty + " món";
            totEl.textContent = fmtNum(totals.finalTotal) + " đ";
        }
    }

    function isSellTabActive() {
        const sellPane = document.getElementById("paneBanHang");
        return sellPane && sellPane.classList.contains("active");
    }

    function renderCheckoutSheet() {
        const listEl = document.getElementById("mposCheckoutItems");
        if (!listEl) return;

        if (state.cart.size === 0) {
            listEl.innerHTML = '<div class="mpos-empty" style="padding:18px 0;">Chưa có sản phẩm nào trong đơn.</div>';
        } else {
            const rows = [];
            state.cart.forEach(function (entry, key) {
                const p = entry.product;
                rows.push(
                    '<div class="mpos-cart-item">' +
                    '<div class="mpos-cart-item-info">' +
                    '<div class="mpos-cart-item-name">' + escapeHtml(p.ten) + "</div>" +
                    '<div class="mpos-cart-item-price">' + fmtNum(p.gia) + " đ x " + entry.qty + " = " + fmtNum(p.gia * entry.qty) + " đ</div>" +
                    "</div>" +
                    '<div class="mpos-qty-ctrl">' +
                    '<button type="button" class="mpos-qty-btn" data-qty-key="' + escapeHtml(key) + '" data-delta="-1" aria-label="Giảm"><i class="bi bi-dash"></i></button>' +
                    '<span class="mpos-qty-val">' + entry.qty + "</span>" +
                    '<button type="button" class="mpos-qty-btn" data-qty-key="' + escapeHtml(key) + '" data-delta="1" aria-label="Tăng"><i class="bi bi-plus"></i></button>' +
                    '<button type="button" class="mpos-qty-btn" data-qty-key="' + escapeHtml(key) + '" data-delta="' + (-entry.qty) + '" aria-label="Xóa" style="color:#C81E1E;"><i class="bi bi-trash3"></i></button>' +
                    "</div>" +
                    "</div>"
                );
            });
            listEl.innerHTML = rows.join("");

            listEl.querySelectorAll(".mpos-qty-btn").forEach(function (btn) {
                btn.addEventListener("click", function () {
                    const key = btn.getAttribute("data-qty-key");
                    const delta = Number(btn.getAttribute("data-delta")) || 0;
                    changeCartQty(key, delta);
                });
            });
        }

        const totals = calcTotals();
        document.getElementById("mposSumSubtotal").textContent = fmtNum(totals.subtotal) + " đ";
        document.getElementById("mposSumVoucher").textContent = "-" + fmtNum(totals.voucherDiscount) + " đ";
        document.getElementById("mposSumVip").textContent = "-" + fmtNum(totals.vipDiscount) + " đ";
        document.getElementById("mposSumTotal").textContent = fmtNum(totals.finalTotal) + " đ";
        document.getElementById("mposRowVoucher").style.display = totals.voucherDiscount > 0 ? "flex" : "none";
        document.getElementById("mposRowVip").style.display = totals.vipDiscount > 0 ? "flex" : "none";

        const cashInput = document.getElementById("inpMposCashGiven");
        if (cashInput && !state.cashEdited) {
            state.cashGiven = totals.finalTotal;
            cashInput.value = totals.finalTotal > 0 ? String(totals.finalTotal) : "";
        }
        taoGoiYTienMat(totals.finalTotal);
        updateCashChange();
        updateVietQrImage(totals.finalTotal);
    }

    function nextMultiple(val, step) {
        return Math.floor(val / step) * step + step;
    }

    function dinhDangMenhGiaNgan(amount) {
        const val = Math.round(Number(amount) || 0);
        if (val >= 1000000) {
            const tr = val / 1000000;
            return (Number.isInteger(tr) ? String(tr) : tr.toFixed(1).replace(/\.0$/, "")) + "tr";
        }
        if (val >= 1000) {
            const k = val / 1000;
            return (Number.isInteger(k) ? String(k) : k.toFixed(1).replace(/\.0$/, "")) + "k";
        }
        return fmtNum(val);
    }

    function taoGoiYTienMat(tongTien) {
        const container = document.getElementById("mposQuickPills");
        if (!container) return;
        const total = Math.max(0, Math.round(Number(tongTien) || 0));

        let candidates;
        if (total < 100000) {
            candidates = [
                nextMultiple(total, 10000),
                nextMultiple(total, 50000),
                50000, 100000, 200000, 500000
            ];
        } else if (total < 1000000) {
            candidates = [
                nextMultiple(total, 50000),
                nextMultiple(total, 100000),
                nextMultiple(total, 200000),
                nextMultiple(total, 500000),
                200000, 500000, 1000000
            ];
        } else {
            candidates = [
                nextMultiple(total, 100000),
                nextMultiple(total, 500000),
                nextMultiple(total, 1000000),
                1000000, 2000000, 5000000
            ];
        }

        const uniqueHigher = Array.from(new Set(candidates.filter(function (v) { return v > total; })))
            .sort(function (a, b) { return a - b; })
            .slice(0, 3);

        const pills = [{ amount: total, label: "Chính xác" }];
        uniqueHigher.forEach(function (v) {
            pills.push({ amount: v, label: dinhDangMenhGiaNgan(v) });
        });

        container.innerHTML = pills.map(function (p) {
            return '<button type="button" class="mpos-quick-pill" data-amount="' + p.amount + '">' + escapeHtml(p.label) + "</button>";
        }).join("");

        const cashInp = document.getElementById("inpMposCashGiven");
        container.querySelectorAll(".mpos-quick-pill").forEach(function (pill) {
            pill.addEventListener("click", function () {
                const amt = Number(pill.getAttribute("data-amount")) || 0;
                state.cashEdited = true;
                state.cashGiven = amt;
                if (cashInp) cashInp.value = String(amt);
                updateCashChange();
            });
        });
    }

    function updateCashChange() {
        const totals = calcTotals();
        const given = Number(state.cashGiven) || 0;
        const labelEl = document.getElementById("mposCashChangeLabel");
        const valEl = document.getElementById("mposCashChange");
        const btnPay = document.getElementById("btnMposConfirmPay");

        if (state.payMethod === "TIEN_MAT") {
            if (given < totals.finalTotal) {
                if (labelEl) {
                    labelEl.textContent = "Còn thiếu";
                    labelEl.style.color = "#C81E1E";
                }
                if (valEl) {
                    valEl.textContent = fmtNum(totals.finalTotal - given) + " đ";
                    valEl.style.color = "#C81E1E";
                }
                if (btnPay && !state.submitting) {
                    btnPay.disabled = true;
                }
            } else {
                if (labelEl) {
                    labelEl.textContent = "Tiền thừa trả khách";
                    labelEl.style.color = "";
                }
                if (valEl) {
                    valEl.textContent = fmtNum(given - totals.finalTotal) + " đ";
                    valEl.style.color = "#0070F4";
                }
                if (btnPay && !state.submitting) {
                    btnPay.disabled = totals.totalQty === 0;
                }
            }
        } else {
            if (btnPay && !state.submitting) {
                btnPay.disabled = totals.totalQty === 0;
            }
        }
    }

    function updateVietQrImage(amount) {
        const img = document.getElementById("mposVietQrImg");
        const cap = document.getElementById("mposVietQrCaption");
        if (!img) return;
        const bin = (QR_CFG.maBin || "970422").trim();
        const stk = (QR_CFG.soTaiKhoan || "").trim();
        const bank = (QR_CFG.tenNganHang || "VietQR").trim();
        const owner = (QR_CFG.tenChuTaiKhoan || "NGUYET CAT").trim();
        if (cap) cap.textContent = bank + (stk ? " · " + stk : "") + " · " + owner;
        if (stk) {
            img.src = "https://img.vietqr.io/image/" +
                encodeURIComponent(bin) + "-" +
                encodeURIComponent(stk) + "-compact2.png?amount=" +
                Math.max(0, Math.round(amount)) +
                "&addInfo=" + encodeURIComponent("POS NGUYET CAT") +
                "&accountName=" + encodeURIComponent(owner);
        }
    }

    function openSheet(id) {
        const el = document.getElementById(id);
        if (el) el.classList.add("open");
    }

    function closeSheet(id) {
        const el = document.getElementById(id);
        if (el) el.classList.remove("open");
    }

    async function lookupVip() {
        const inp = document.getElementById("inpMposVipPhone");
        const resEl = document.getElementById("mposVipResult");
        if (!inp || !resEl) return;
        const sdt = inp.value.trim();
        state.currentIdemKey = null;
        if (!sdt) {
            state.vipMember = null;
            resEl.textContent = "";
            renderCheckoutSheet();
            return;
        }
        resEl.textContent = "Đang tra cứu...";
        try {
            const resp = await fetch("/Admin/BanHangPos/TraCuuHoiVienPos?sdt=" + encodeURIComponent(sdt));
            const data = await resp.json();
            if (data && data.thanhCong) {
                state.vipMember = data;
                resEl.innerHTML = '<span class="mpos-pill-tag mpos-pill-green"><i class="bi bi-award"></i>' +
                    escapeHtml(data.hoTen) + " · Hạng " + escapeHtml(data.hangThanhVien || data.hangTv) +
                    (data.phanTramUuDaiVip > 0 ? " (-" + data.phanTramUuDaiVip + "%)" : "") +
                    "</span>";
            } else {
                state.vipMember = null;
                resEl.innerHTML = '<span style="color:#B45309;font-size:12px;">' + escapeHtml((data && data.thongBao) || "Không tìm thấy hội viên.") + "</span>";
            }
        } catch (_) {
            state.vipMember = null;
            resEl.innerHTML = '<span style="color:#C81E1E;font-size:12px;">Lỗi kết nối khi tra cứu.</span>';
        }
        renderCheckoutSheet();
    }

    async function submitCheckout() {
        if (state.submitting) return;
        if (state.cart.size === 0) {
            showToast("Chưa có sản phẩm trong đơn");
            return;
        }

        const totalsCheck = calcTotals();
        if (state.payMethod === "TIEN_MAT" && (Number(state.cashGiven) || 0) < totalsCheck.finalTotal) {
            showToast("Tiền khách đưa chưa đủ để thanh toán");
            updateCashChange();
            return;
        }

        const btn = document.getElementById("btnMposConfirmPay");
        state.submitting = true;
        if (btn) {
            btn.disabled = true;
            btn.innerHTML = '<i class="bi bi-hourglass-split"></i><span>Đang xử lý...</span>';
        }

        if (!state.currentIdemKey) {
            state.currentIdemKey = makeUuid();
        }

        const items = [];
        state.cart.forEach(function (entry) {
            const p = entry.product;
            items.push({
                loaiSanPham: p.loai,
                maBanh: p.loai === 1 ? p.id : null,
                maCb: p.loai === 2 ? p.id : null,
                soLuong: entry.qty
            });
        });

        const payload = {
            maNd: state.vipMember ? state.vipMember.maNd : null,
            hoTenKhach: state.vipMember ? state.vipMember.hoTen : "Khách lẻ tại quầy",
            sdtKhach: state.vipMember ? state.vipMember.sdt : "0900000000",
            cheDoMua: "TAI_QUAY",
            codeKm: state.voucherCode || null,
            phuongThucTt: state.payMethod,
            tienKhachDua: state.payMethod === "TIEN_MAT" ? (Number(state.cashGiven) || 0) : 0,
            tongTienDuKienClient: totalsCheck.finalTotal,
            dungDiemTichLuy: false,
            idempotencyKey: state.currentIdemKey,
            danhSachMon: items
        };

        try {
            const resp = await fetch("/Admin/BanHangPos/ThanhToanTaiQuay", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });
            const data = await resp.json();
            if (data && data.thanhCong) {
                // Decrease local stock display immediately
                state.cart.forEach(function (entry) {
                    if (entry.product.loai === 1) {
                        entry.product.tonKho = Math.max(0, entry.product.tonKho - entry.qty);
                    } else if (entry.product.loai === 2) {
                        if (entry.product.tonKhoVo != null) {
                            entry.product.tonKhoVo = Math.max(0, entry.product.tonKhoVo - entry.qty);
                        }
                        if (Array.isArray(entry.product.thanhPhan)) {
                            entry.product.thanhPhan.forEach(function (tp) {
                                const cake = PRODUCTS.find(function (x) { return x.loai === 1 && Number(x.id) === Number(tp.maBanh); });
                                if (cake) {
                                    cake.tonKho = Math.max(0, cake.tonKho - (Math.max(1, Number(tp.soLuong) || 1) * entry.qty));
                                }
                            });
                        }
                    }
                });
                recalcComboStocks();
                closeSheet("sheetCheckout");
                showReceipt(data);
                state.ordersLoaded = false; // refresh orders on next open
                updateAccountKpi(data.tongThanhToan);
            } else {
                if (data && Array.isArray(data.tonKhoCapNhat)) {
                    apDungCapNhatTonKho(data.tonKhoCapNhat);
                }
                showToast((data && data.thongBao) || "Không thể thanh toán đơn hàng");
                if (data && data.loiLechGia === true) {
                    setTimeout(function () { window.location.reload(); }, 1400);
                }
            }
        } catch (_) {
            showToast("Lỗi mạng, vui lòng thử lại");
        } finally {
            state.submitting = false;
            if (btn) {
                btn.innerHTML = '<i class="bi bi-check2-circle"></i><span>Hoàn tất thanh toán</span>';
            }
            updateCashChange();
        }
    }

    function showReceipt(data) {
        const body = document.getElementById("mposReceiptBody");
        if (body) {
            const ptLabel = data.phuongThucTt === "CHUYEN_KHOAN_QR" ? "VietQR" : "Tiền mặt";
            body.innerHTML =
                '<div style="text-align:center;margin-bottom:14px;">' +
                '<div style="width:52px;height:52px;border-radius:999px;background:#E3F7EC;color:#0F8A43;display:inline-flex;align-items:center;justify-content:center;font-size:26px;margin-bottom:8px;"><i class="bi bi-check2"></i></div>' +
                '<div style="font-size:18px;font-weight:700;color:#182026;">Thanh toán thành công</div>' +
                '<div style="font-size:13px;color:#0070F4;font-weight:600;margin-top:2px;">#' + escapeHtml(data.maDon) + "</div>" +
                "</div>" +
                '<div class="mpos-card">' +
                '<div class="mpos-summary-row"><span>Thời gian</span><span>' + escapeHtml(data.ngayDat || "") + "</span></div>" +
                '<div class="mpos-summary-row"><span>Khách hàng</span><span>' + escapeHtml(data.hoTenKhach || "Khách lẻ tại quầy") + "</span></div>" +
                '<div class="mpos-summary-row"><span>Phương thức</span><span>' + escapeHtml(ptLabel) + "</span></div>" +
                '<div class="mpos-summary-row"><span>Tiền hàng</span><span>' + fmtNum(data.tongTienHang) + " đ</span></div>" +
                (data.tienGiamVoucher > 0 ? '<div class="mpos-summary-row"><span>Voucher</span><span>-' + fmtNum(data.tienGiamVoucher) + " đ</span></div>" : "") +
                (data.tienGiamVip > 0 ? '<div class="mpos-summary-row"><span>Ưu đãi VIP</span><span>-' + fmtNum(data.tienGiamVip) + " đ</span></div>" : "") +
                '<div class="mpos-summary-row total"><span>Đã thanh toán</span><span>' + fmtNum(data.tongThanhToan) + " đ</span></div>" +
                "</div>";
        }
        openSheet("sheetReceipt");
    }

    function resetForNewOrder() {
        state.cart.clear();
        state.vipMember = null;
        state.voucherCode = "";
        state.payMethod = "TIEN_MAT";
        state.cashGiven = 0;
        state.cashEdited = false;
        state.currentIdemKey = null;

        const vipInp = document.getElementById("inpMposVipPhone");
        if (vipInp) vipInp.value = "";
        const vipRes = document.getElementById("mposVipResult");
        if (vipRes) vipRes.textContent = "";
        const selV = document.getElementById("selMposVoucher");
        if (selV) selV.value = "";
        const cashInp = document.getElementById("inpMposCashGiven");
        if (cashInp) cashInp.value = "";

        setPayMethod("TIEN_MAT");
        closeSheet("sheetReceipt");
        renderGrid();
        updateCartUI();
    }

    function updateAccountKpi(addedAmount) {
        const salesEl = document.getElementById("mposKpiSales");
        const ordersEl = document.getElementById("mposKpiOrders");
        if (salesEl) {
            const cur = Number(salesEl.getAttribute("data-raw")) || 0;
            const next = cur + (Number(addedAmount) || 0);
            salesEl.setAttribute("data-raw", String(next));
            salesEl.textContent = fmtNum(next) + " đ";
        }
        if (ordersEl) {
            const cur = Number(ordersEl.getAttribute("data-raw")) || 0;
            const next = cur + 1;
            ordersEl.setAttribute("data-raw", String(next));
            ordersEl.textContent = fmtNum(next);
        }
    }

    function setPayMethod(pt) {
        if (state.payMethod !== pt) {
            state.currentIdemKey = null;
        }
        state.payMethod = pt;
        const btnCash = document.getElementById("btnPayCash");
        const btnQr = document.getElementById("btnPayQr");
        const boxCash = document.getElementById("boxPayCash");
        const boxQr = document.getElementById("boxPayQr");
        if (btnCash) btnCash.classList.toggle("active", pt === "TIEN_MAT");
        if (btnQr) btnQr.classList.toggle("active", pt === "CHUYEN_KHOAN_QR");
        if (boxCash) boxCash.style.display = pt === "TIEN_MAT" ? "block" : "none";
        if (boxQr) boxQr.style.display = pt === "CHUYEN_KHOAN_QR" ? "block" : "none";
        if (pt === "CHUYEN_KHOAN_QR") {
            updateVietQrImage(calcTotals().finalTotal);
        }
        updateCashChange();
    }

    // Orders Tab
    async function loadOrders(force) {
        if (state.ordersLoaded && !force) return;
        const list = document.getElementById("mposOrdersList");
        if (!list) return;
        list.innerHTML = '<div class="mpos-empty">Đang tải đơn hàng...</div>';
        try {
            const resp = await fetch("/Admin/BanHangPos/DanhSachDonMobileJson?boLoc=" + encodeURIComponent(state.orderFilter));
            const data = await resp.json();
            state.ordersLoaded = true;
            const rows = (data && Array.isArray(data.danhSach)) ? data.danhSach : [];
            if (rows.length === 0) {
                list.innerHTML = '<div class="mpos-empty"><i class="bi bi-receipt"></i>Không có đơn hàng nào.</div>';
                return;
            }
            list.innerHTML = rows.map(function (o) {
                const isPos = o.kenhBan === "POS_TAI_QUAY";
                const statusInfo = getOrderStatusBadge(o.trangThaiDh, o.trangThaiTt);
                return (
                    '<div class="mpos-card">' +
                    '<div class="mpos-order-head">' +
                    '<span class="mpos-order-code">#' + escapeHtml(o.maTraCuu) + "</span>" +
                    '<span class="mpos-pill-tag ' + statusInfo.cls + '">' + escapeHtml(statusInfo.label) + "</span>" +
                    "</div>" +
                    '<div class="mpos-order-row">' +
                    "<span>" + escapeHtml(o.hoTenKhach) + " · " + fmtNum(o.soMon) + " sp</span>" +
                    '<strong style="color:#182026;font-variant-numeric:tabular-nums;">' + fmtNum(o.tongThanhToan) + " đ</strong>" +
                    "</div>" +
                    '<div class="mpos-order-row" style="font-size:12px;color:#8C95A2;">' +
                    "<span>" + escapeHtml(o.ngayDat) + "</span>" +
                    '<span class="mpos-pill-tag ' + (isPos ? "mpos-pill-blue" : "mpos-pill-gray") + '">' + (isPos ? "POS" : "Online") + "</span>" +
                    "</div>" +
                    "</div>"
                );
            }).join("");
        } catch (_) {
            list.innerHTML = '<div class="mpos-empty">Không thể tải danh sách đơn hàng.</div>';
        }
    }

    function getOrderStatusBadge(dh, tt) {
        if (dh === "HOAN_TAT") return { label: "Hoàn tất", cls: "mpos-pill-green" };
        if (dh === "DA_HUY") return { label: "Đã hủy", cls: "mpos-pill-red" };
        if (dh === "DANG_GIAO") return { label: "Đang giao", cls: "mpos-pill-blue" };
        if (dh === "CHO_LAY_HANG") return { label: "Chờ lấy hàng", cls: "mpos-pill-amber" };
        if (tt === "CHO_XAC_NHAN_CK") return { label: "Chờ XN CK", cls: "mpos-pill-amber" };
        return { label: "Chờ xác nhận", cls: "mpos-pill-amber" };
    }

    // Shifts Tab
    async function loadShifts(force) {
        if (state.shiftsLoaded && !force) return;
        const list = document.getElementById("mposShiftsList");
        const rangeEl = document.getElementById("mposShiftRange");
        if (!list) return;
        list.innerHTML = '<div class="mpos-empty">Đang tải lịch làm việc...</div>';
        try {
            const resp = await fetch("/Admin/BanHangPos/LichLamCuaToiJson");
            const data = await resp.json();
            state.shiftsLoaded = true;
            if (rangeEl && data && data.tuNgay && data.denNgay) {
                rangeEl.textContent = "Tuần " + data.tuNgay + " - " + data.denNgay;
            }
            const rows = (data && Array.isArray(data.danhSach)) ? data.danhSach : [];
            if (!data || !data.coHoSo) {
                list.innerHTML = '<div class="mpos-empty"><i class="bi bi-calendar-week"></i>Tài khoản hiện chưa gắn hồ sơ nhân viên phân ca.</div>';
                return;
            }
            if (rows.length === 0) {
                list.innerHTML = '<div class="mpos-empty"><i class="bi bi-calendar-check"></i>Tuần này bạn chưa có ca làm việc được phân.</div>';
                return;
            }
            list.innerHTML = rows.map(function (s) {
                const chipCls = mapShiftColor(s.mauHienThi);
                return (
                    '<div class="mpos-shift-card' + (s.laHomNay ? " today" : "") + '">' +
                    "<div>" +
                    '<div style="font-size:14px;font-weight:700;color:#182026;">' + escapeHtml(s.thuHienThi) + " · " + escapeHtml(s.ngayHienThi) +
                    (s.laHomNay ? ' <span class="mpos-pill-tag mpos-pill-blue" style="margin-left:4px;">Hôm nay</span>' : "") + "</div>" +
                    '<div style="font-size:12px;color:#4B5563;margin-top:3px;font-variant-numeric:tabular-nums;">' + escapeHtml(s.gioBatDau) + " - " + escapeHtml(s.gioKetThuc) + " (" + escapeHtml(s.soGioCong) + " giờ)</div>" +
                    (s.ghiChu ? '<div style="font-size:12px;color:#8C95A2;margin-top:2px;">' + escapeHtml(s.ghiChu) + "</div>" : "") +
                    "</div>" +
                    '<span class="mpos-pill-tag ' + chipCls + '">' + escapeHtml(s.tenCa) + "</span>" +
                    "</div>"
                );
            }).join("");
        } catch (_) {
            list.innerHTML = '<div class="mpos-empty">Không thể tải lịch làm việc.</div>';
        }
    }

    function mapShiftColor(color) {
        const c = String(color || "").toLowerCase();
        if (c.includes("green")) return "mpos-pill-green";
        if (c.includes("orange") || c.includes("amber") || c.includes("yellow")) return "mpos-pill-amber";
        if (c.includes("purple")) return "mpos-pill-purple";
        if (c.includes("red")) return "mpos-pill-red";
        return "mpos-pill-blue";
    }

    // Camera Scanner
    async function openScanner() {
        const msgEl = document.getElementById("mposScannerMsg");
        const boxEl = document.getElementById("mposScannerReader");
        openSheet("sheetScanner");

        if (msgEl) {
            msgEl.textContent = "Đang khởi động camera sau...";
            msgEl.style.color = "#4B5563";
        }
        if (boxEl) boxEl.innerHTML = "";

        if (typeof Html5Qrcode === "undefined") {
            if (msgEl) {
                msgEl.textContent = "Chưa tải được thư viện quét mã vạch. Vui lòng nhập mã vạch hoặc SKU vào ô tìm kiếm.";
                msgEl.style.color = "#B45309";
            }
            return;
        }

        const isSecure = window.isSecureContext || location.hostname === "localhost" || location.hostname === "127.0.0.1";
        if (!isSecure || !navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            if (msgEl) {
                msgEl.textContent = "Camera yêu cầu kết nối HTTPS hoặc quyền truy cập trên Safari. Vui lòng mở qua HTTPS/tunnel hoặc tìm bằng mã vạch/SKU.";
                msgEl.style.color = "#B45309";
            }
            return;
        }

        try {
            if (!state.scanner) {
                state.scanner = new Html5Qrcode("mposScannerReader");
            }
            await state.scanner.start(
                { facingMode: "environment" },
                { fps: 10, qrbox: { width: 230, height: 140 }, aspectRatio: 1.33 },
                function (decodedText) {
                    const code = String(decodedText || "").trim();
                    const found = PRODUCTS.find(function (p) {
                        return (p.maVach && p.maVach.toLowerCase() === code.toLowerCase()) ||
                            (p.sku && p.sku.toLowerCase() === code.toLowerCase());
                    });
                    if (found) {
                        addProductByKey(productKey(found));
                        showToast("Đã thêm: " + found.ten);
                        closeScanner();
                    } else if (msgEl) {
                        msgEl.textContent = "Không tìm thấy mã: " + code;
                        msgEl.style.color = "#B45309";
                    }
                },
                function () { }
            );
            state.scannerRunning = true;
            if (msgEl) {
                msgEl.textContent = "Hướng camera vào mã vạch sản phẩm.";
                msgEl.style.color = "#4B5563";
            }
        } catch (_) {
            state.scannerRunning = false;
            if (msgEl) {
                msgEl.textContent = "Không thể mở camera (chưa cấp quyền hoặc thiết bị không hỗ trợ). Vui lòng nhập mã vạch/SKU vào ô tìm kiếm.";
                msgEl.style.color = "#B45309";
            }
        }
    }

    async function closeScanner() {
        if (state.scanner && state.scannerRunning) {
            try {
                await state.scanner.stop();
            } catch (_) { }
            state.scannerRunning = false;
        }
        closeSheet("sheetScanner");
    }

    // Tab navigation
    function switchTab(tabId) {
        document.querySelectorAll(".mpos-pane").forEach(function (pane) {
            pane.classList.toggle("active", pane.id === tabId);
        });
        document.querySelectorAll(".mpos-tab-item").forEach(function (btn) {
            btn.classList.toggle("active", btn.getAttribute("data-tab") === tabId);
        });
        updateCartUI();
        if (tabId === "paneDonHang") loadOrders(false);
        if (tabId === "paneLichLam") loadShifts(false);
    }

    function bindEvents() {
        document.querySelectorAll(".mpos-tab-item").forEach(function (btn) {
            btn.addEventListener("click", function () {
                switchTab(btn.getAttribute("data-tab"));
            });
        });

        const searchInp = document.getElementById("inpMposSearch");
        const clearBtn = document.getElementById("btnMposSearchClear");
        if (searchInp) {
            searchInp.addEventListener("input", function () {
                state.search = searchInp.value;
                if (clearBtn) clearBtn.style.display = state.search ? "flex" : "none";
                renderGrid();
            });
        }
        if (clearBtn && searchInp) {
            clearBtn.addEventListener("click", function () {
                searchInp.value = "";
                state.search = "";
                clearBtn.style.display = "none";
                renderGrid();
            });
        }

        document.querySelectorAll("#mposBrandChips .mpos-chip").forEach(function (chip) {
            chip.addEventListener("click", function () {
                document.querySelectorAll("#mposBrandChips .mpos-chip").forEach(function (c) { c.classList.remove("active"); });
                chip.classList.add("active");
                state.brandFilter = chip.getAttribute("data-brand") || "ALL";
                renderGrid();
            });
        });

        document.querySelectorAll("#mposOrderChips .mpos-chip").forEach(function (chip) {
            chip.addEventListener("click", function () {
                document.querySelectorAll("#mposOrderChips .mpos-chip").forEach(function (c) { c.classList.remove("active"); });
                chip.classList.add("active");
                state.orderFilter = chip.getAttribute("data-filter") || "ALL";
                loadOrders(true);
            });
        });

        const btnRefreshOrders = document.getElementById("btnRefreshOrders");
        if (btnRefreshOrders) btnRefreshOrders.addEventListener("click", function () { loadOrders(true); });

        const btnOpenCart = document.getElementById("btnOpenCheckout");
        if (btnOpenCart) {
            btnOpenCart.addEventListener("click", function () {
                state.cashEdited = false;
                renderCheckoutSheet();
                openSheet("sheetCheckout");
            });
        }

        const btnCloseCheckout = document.getElementById("btnCloseCheckout");
        if (btnCloseCheckout) btnCloseCheckout.addEventListener("click", function () { closeSheet("sheetCheckout"); });

        const btnOpenScanner = document.getElementById("btnOpenScanner");
        if (btnOpenScanner) btnOpenScanner.addEventListener("click", openScanner);

        const btnCloseScanner = document.getElementById("btnCloseScanner");
        if (btnCloseScanner) btnCloseScanner.addEventListener("click", closeScanner);

        const btnNewOrder = document.getElementById("btnMposNewOrder");
        if (btnNewOrder) btnNewOrder.addEventListener("click", resetForNewOrder);

        const btnVip = document.getElementById("btnMposLookupVip");
        if (btnVip) btnVip.addEventListener("click", lookupVip);

        const selVoucher = document.getElementById("selMposVoucher");
        if (selVoucher) {
            selVoucher.addEventListener("change", function () {
                state.voucherCode = selVoucher.value;
                state.currentIdemKey = null;
                renderCheckoutSheet();
                updateCartUI();
            });
        }

        const btnCash = document.getElementById("btnPayCash");
        const btnQr = document.getElementById("btnPayQr");
        if (btnCash) btnCash.addEventListener("click", function () { setPayMethod("TIEN_MAT"); });
        if (btnQr) btnQr.addEventListener("click", function () { setPayMethod("CHUYEN_KHOAN_QR"); });

        const cashInp = document.getElementById("inpMposCashGiven");
        if (cashInp) {
            cashInp.addEventListener("input", function () {
                state.cashEdited = true;
                state.cashGiven = Number(cashInp.value) || 0;
                updateCashChange();
            });
        }

        const btnPay = document.getElementById("btnMposConfirmPay");
        if (btnPay) btnPay.addEventListener("click", submitCheckout);

        // Backdrop tap-outside close
        ["sheetCheckout", "sheetScanner"].forEach(function (id) {
            const el = document.getElementById(id);
            if (!el) return;
            el.addEventListener("click", function (e) {
                if (e.target === el) {
                    if (id === "sheetScanner") closeScanner();
                    else closeSheet(id);
                }
            });
        });
    }

    function apDungCapNhatTonKho(updates) {
        if (!Array.isArray(updates) || updates.length === 0) return;
        let coThayDoi = false;
        const canhBao = [];

        updates.forEach(function (u) {
            const maBanh = Number(u.maBanh);
            const tonKhoMoi = Math.max(0, Number(u.tonKhoMoi) || 0);
            const p = PRODUCTS.find(function (x) { return x.loai === 1 && Number(x.id) === maBanh; });
            if (!p) return;
            if (p.tonKho !== tonKhoMoi) {
                p.tonKho = tonKhoMoi;
                coThayDoi = true;
            }
            const key = productKey(p);
            const entry = state.cart.get(key);
            if (entry && entry.qty > tonKhoMoi) {
                if (tonKhoMoi <= 0) {
                    state.cart.delete(key);
                } else {
                    entry.qty = tonKhoMoi;
                }
                state.currentIdemKey = null;
                coThayDoi = true;
                canhBao.push("Tồn kho " + p.ten + " vừa thay đổi còn " + fmtNum(tonKhoMoi) + " cái do máy khác vừa bán");
            }
        });

        if (recalcComboStocks()) {
            coThayDoi = true;
        }

        // Check combos in draft cart against newly calculated combo stock
        state.cart.forEach(function (entry, key) {
            const p = entry.product;
            if (p.loai === 2 && entry.qty > p.tonKho) {
                if (p.tonKho <= 0) {
                    state.cart.delete(key);
                } else {
                    entry.qty = p.tonKho;
                }
                state.currentIdemKey = null;
                coThayDoi = true;
                canhBao.push("Tồn kho " + p.ten + " vừa thay đổi còn " + fmtNum(p.tonKho) + " hộp do nguyên liệu bánh thay đổi");
            }
        });

        // Warn if combined loose cake + combo demand in draft cart exceeds updated cake stock
        const cakeDemand = new Map();
        state.cart.forEach(function (entry) {
            const p = entry.product;
            if (p.loai === 1) {
                const id = Number(p.id);
                cakeDemand.set(id, (cakeDemand.get(id) || 0) + entry.qty);
            } else if (p.loai === 2 && Array.isArray(p.thanhPhan)) {
                p.thanhPhan.forEach(function (tp) {
                    const id = Number(tp.maBanh);
                    cakeDemand.set(id, (cakeDemand.get(id) || 0) + (Math.max(1, Number(tp.soLuong) || 1) * entry.qty));
                });
            }
        });
        cakeDemand.forEach(function (needed, maBanh) {
            const cake = PRODUCTS.find(function (x) { return x.loai === 1 && Number(x.id) === maBanh; });
            if (cake && needed > cake.tonKho) {
                canhBao.push("Tổng SL " + cake.ten + " (bánh lẻ + combo) vượt tồn kho còn " + fmtNum(cake.tonKho) + " cái");
            }
        });

        if (coThayDoi) {
            renderGrid();
            updateCartUI();
            const sheet = document.getElementById("sheetCheckout");
            if (sheet && sheet.classList.contains("open")) {
                renderCheckoutSheet();
            }
        }
        if (canhBao.length > 0) {
            showToast(canhBao[0]);
        }
    }

    function ketNoiSignalRPos() {
        if (typeof window.signalR === "undefined" || !window.signalR.HubConnectionBuilder) return;
        try {
            const conn = new window.signalR.HubConnectionBuilder()
                .withUrl("/hubs/pos-realtime")
                .withAutomaticReconnect()
                .build();
            conn.on("CapNhatTonKhoRealtime", apDungCapNhatTonKho);
            conn.start().catch(function () { });
        } catch (_) { }
    }

    recalcComboStocks();
    bindEvents();
    renderGrid();
    updateCartUI();
    ketNoiSignalRPos();
})();
