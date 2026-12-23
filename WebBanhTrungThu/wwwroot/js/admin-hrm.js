(function () {
    "use strict";

    function norm(s) {
        return String(s || "")
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .trim();
    }

    function getAntiForgeryToken() {
        const tokenInput = document.querySelector('#formTokenHrm input[name="__RequestVerificationToken"]')
            || document.querySelector('#formThemLichLamViec input[name="__RequestVerificationToken"]')
            || document.querySelector('input[name="__RequestVerificationToken"]');
        return tokenInput ? tokenInput.value : "";
    }

    // 1. Live filter nhân viên trên lưới Lịch làm việc (không reload trang)
    const txtTimKiem = document.getElementById("txtTimKiemLichNv");
    if (txtTimKiem) {
        const rows = document.querySelectorAll("#bangLichTheoNhanVien tbody tr[data-search-nv]");
        if (rows.length > 0) {
            txtTimKiem.addEventListener("input", function () {
                const q = norm(this.value);
                rows.forEach(function (tr) {
                    const hay = norm(tr.getAttribute("data-search-nv") || tr.textContent);
                    tr.style.display = !q || hay.includes(q) ? "" : "none";
                });
            });
        }
    }

    // 2. Modal Thêm lịch làm việc
    const modalEl = document.getElementById("modalThemLichLamViec");
    if (modalEl && typeof bootstrap !== "undefined") {
        const modal = new bootstrap.Modal(modalEl);
        const inpNgayLam = document.getElementById("inpLichNgayLam");
        const phuDe = document.getElementById("phuDeModalThemLich");
        const selMaNv = document.getElementById("selLichMaNv");
        const khungChonNvChinh = document.getElementById("khungChonNhanVienChinh");
        const chkLapLai = document.getElementById("chkLapLaiHangTuan");
        const chkThemNvKhac = document.getElementById("chkThemNvKhac");
        const khungNvKhac = document.getElementById("khungChonNvKhac");
        const inpGhiChu = document.getElementById("inpLichGhiChu");
        const loiBox = document.getElementById("thongBaoLoiModalLich");
        const form = document.getElementById("formThemLichLamViec");
        const btnLuu = document.getElementById("btnLuuLichLamViec");

        function capNhatAnHienNvKhac() {
            const maNvChinh = selMaNv ? selMaNv.value : "";
            document.querySelectorAll(".dong-nv-khac").forEach(function (el) {
                const isSelf = el.getAttribute("data-ma-nv") === maNvChinh;
                el.style.display = isSelf ? "none" : "";
                if (isSelf) {
                    const chk = el.querySelector(".chk-nv-khac");
                    if (chk) chk.checked = false;
                }
            });
        }

        if (chkThemNvKhac && khungNvKhac) {
            chkThemNvKhac.addEventListener("change", function () {
                khungNvKhac.classList.toggle("d-none", !this.checked);
                if (!this.checked) {
                    khungNvKhac.querySelectorAll(".chk-nv-khac").forEach(function (c) { c.checked = false; });
                } else {
                    capNhatAnHienNvKhac();
                }
            });
        }

        if (selMaNv) {
            selMaNv.addEventListener("change", capNhatAnHienNvKhac);
        }

        document.querySelectorAll(".btn-mo-modal-them-lich").forEach(function (btn) {
            btn.addEventListener("click", function () {
                const maNv = this.getAttribute("data-ma-nv") || "";
                const tenNv = this.getAttribute("data-ten-nv") || "";
                const ngayIso = this.getAttribute("data-ngay-iso") || "";
                const ngayHienThi = this.getAttribute("data-ngay-hien-thi") || "";
                const maCaMacDinh = this.getAttribute("data-ma-ca-mac-dinh") || "";

                if (loiBox) {
                    loiBox.classList.add("d-none");
                    loiBox.textContent = "";
                }
                if (inpNgayLam) inpNgayLam.value = ngayIso;
                if (inpGhiChu) inpGhiChu.value = "";
                if (chkLapLai) chkLapLai.checked = false;
                if (chkThemNvKhac) {
                    chkThemNvKhac.checked = false;
                    if (khungNvKhac) khungNvKhac.classList.add("d-none");
                }
                document.querySelectorAll(".chk-nv-khac").forEach(function (c) { c.checked = false; });
                document.querySelectorAll(".chk-ca-lam-viec").forEach(function (c) {
                    c.checked = maCaMacDinh !== "" && c.value === maCaMacDinh;
                });

                if (maNv) {
                    if (selMaNv) selMaNv.value = maNv;
                    if (khungChonNvChinh) khungChonNvChinh.classList.add("d-none");
                    if (phuDe) phuDe.textContent = tenNv + " | " + ngayHienThi;
                } else {
                    if (khungChonNvChinh) khungChonNvChinh.classList.remove("d-none");
                    if (phuDe) phuDe.textContent = "Chọn nhân viên | " + ngayHienThi;
                }

                capNhatAnHienNvKhac();
                modal.show();
            });
        });

        if (form) {
            form.addEventListener("submit", async function (e) {
                e.preventDefault();
                const checkedCa = form.querySelectorAll(".chk-ca-lam-viec:checked");
                if (checkedCa.length === 0) {
                    if (loiBox) {
                        loiBox.textContent = "Vui lòng chọn ít nhất 1 ca làm việc.";
                        loiBox.classList.remove("d-none");
                    }
                    return;
                }

                if (btnLuu) btnLuu.disabled = true;
                try {
                    const res = await fetch(form.action, {
                        method: "POST",
                        headers: { "X-Requested-With": "XMLHttpRequest" },
                        body: new FormData(form)
                    });
                    const data = await res.json();
                    if (data && data.thanhCong) {
                        window.location.reload();
                    } else if (loiBox) {
                        loiBox.textContent = (data && data.thongBao) || "Không thể lưu lịch làm việc.";
                        loiBox.classList.remove("d-none");
                    }
                } catch {
                    if (loiBox) {
                        loiBox.textContent = "Lỗi kết nối máy chủ khi lưu lịch làm việc.";
                        loiBox.classList.remove("d-none");
                    }
                } finally {
                    if (btnLuu) btnLuu.disabled = false;
                }
            });
        }
    }

    // 3. Xóa nhanh 1 ca làm việc trên ma trận lịch
    document.querySelectorAll(".btn-xoa-lich").forEach(function (btn) {
        btn.addEventListener("click", async function (e) {
            e.stopPropagation();
            const maLich = this.getAttribute("data-ma-lich");
            const tenCa = this.getAttribute("data-ten-ca") || "ca làm việc";
            const tenNv = this.getAttribute("data-ten-nv") || "nhân viên";
            if (!maLich) return;

            if (!window.confirm("Xóa " + tenCa + " của " + tenNv + " khỏi lịch tuần?")) {
                return;
            }

            const fd = new FormData();
            fd.append("__RequestVerificationToken", getAntiForgeryToken());
            fd.append("maLich", maLich);

            try {
                const res = await fetch("/Admin/NhanVienAdmin/XoaLichLamViec", {
                    method: "POST",
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    body: fd
                });
                const data = await res.json();
                if (data && data.thanhCong) {
                    window.location.reload();
                } else {
                    window.alert((data && data.thongBao) || "Không thể xóa ca làm việc.");
                }
            } catch {
                window.alert("Lỗi kết nối khi xóa ca làm việc.");
            }
        });
    });

    // 4. Modal Thêm / Sửa ca làm việc (Thiết lập -> Ca làm việc)
    const modalCaEl = document.getElementById("modalCaLamViec");
    if (modalCaEl && typeof bootstrap !== "undefined") {
        const modalCa = new bootstrap.Modal(modalCaEl);
        const tieuDe = document.getElementById("tieuDeModalCa");
        const inpMaCa = document.getElementById("inpCaMaCa");
        const inpTenCa = document.getElementById("inpCaTenCa");
        const inpGioBd = document.getElementById("inpCaGioBd");
        const inpGioKt = document.getElementById("inpCaGioKt");
        const inpSoGio = document.getElementById("inpCaSoGio");
        const inpHeSo = document.getElementById("inpCaHeSo");
        const selMau = document.getElementById("selCaMau");
        const chkHoatDong = document.getElementById("chkCaHoatDong");

        const btnThemCa = document.getElementById("btnThemCaMoi");
        if (btnThemCa) {
            btnThemCa.addEventListener("click", function () {
                if (tieuDe) tieuDe.innerHTML = '<i class="bi bi-clock text-primary me-1"></i>Thêm ca làm việc';
                if (inpMaCa) inpMaCa.value = "0";
                if (inpTenCa) inpTenCa.value = "";
                if (inpGioBd) inpGioBd.value = "08:00";
                if (inpGioKt) inpGioKt.value = "12:00";
                if (inpSoGio) inpSoGio.value = "4";
                if (inpHeSo) inpHeSo.value = "1";
                if (selMau) selMau.value = "blue";
                if (chkHoatDong) chkHoatDong.checked = true;
                modalCa.show();
            });
        }

        document.querySelectorAll(".btn-sua-ca").forEach(function (btn) {
            btn.addEventListener("click", function () {
                if (tieuDe) tieuDe.innerHTML = '<i class="bi bi-pencil-square text-primary me-1"></i>Cập nhật ca làm việc';
                if (inpMaCa) inpMaCa.value = this.getAttribute("data-ma-ca") || "0";
                if (inpTenCa) inpTenCa.value = this.getAttribute("data-ten-ca") || "";
                if (inpGioBd) inpGioBd.value = this.getAttribute("data-gio-bd") || "08:00";
                if (inpGioKt) inpGioKt.value = this.getAttribute("data-gio-kt") || "12:00";
                if (inpSoGio) inpSoGio.value = this.getAttribute("data-so-gio") || "4";
                if (inpHeSo) inpHeSo.value = this.getAttribute("data-he-so") || "1";
                if (selMau) selMau.value = this.getAttribute("data-mau") || "blue";
                if (chkHoatDong) chkHoatDong.checked = this.getAttribute("data-hoat-dong") === "true";
                modalCa.show();
            });
        });
    }

    // 5. Modal Thiết lập lương & Hoa hồng POS
    const modalLuongEl = document.getElementById("modalThietLapLuong");
    if (modalLuongEl && typeof bootstrap !== "undefined") {
        const modalLuong = new bootstrap.Modal(modalLuongEl);
        const inpMaNv = document.getElementById("inpLuongMaNv");
        const phuDeLuong = document.getElementById("phuDeModalLuong");
        const selLoaiLuong = document.getElementById("selLoaiLuong");
        const inpMucLuong = document.getElementById("inpMucLuong");
        const inpHoaHong = document.getElementById("inpHoaHongPos");
        const inpPhuCap = document.getElementById("inpPhuCap");
        const inpGhiChuLuong = document.getElementById("inpLuongGhiChu");

        document.querySelectorAll(".btn-sua-luong").forEach(function (btn) {
            btn.addEventListener("click", function () {
                const tenNv = this.getAttribute("data-ten-nv") || "";
                const maCode = this.getAttribute("data-ma-code") || "";
                if (inpMaNv) inpMaNv.value = this.getAttribute("data-ma-nv") || "0";
                if (phuDeLuong) phuDeLuong.textContent = tenNv + " (" + maCode + ")";
                if (selLoaiLuong) selLoaiLuong.value = this.getAttribute("data-loai-luong") || "THEO_CA";
                if (inpMucLuong) inpMucLuong.value = this.getAttribute("data-muc-luong") || "0";
                if (inpHoaHong) inpHoaHong.value = this.getAttribute("data-hoa-hong") || "0";
                if (inpPhuCap) inpPhuCap.value = this.getAttribute("data-phu-cap") || "0";
                if (inpGhiChuLuong) inpGhiChuLuong.value = this.getAttribute("data-ghi-chu") || "";
                modalLuong.show();
            });
        });
    }

    // 6. Modal Tạo bảng lương - nút chọn nhanh Tuần này / Tháng này
    document.querySelectorAll(".btn-chon-ky-luong").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const inpTen = document.getElementById("inpTenBangLuong");
            const inpTu = document.getElementById("inpBlTuNgay");
            const inpDen = document.getElementById("inpBlDenNgay");
            if (inpTen) inpTen.value = this.getAttribute("data-ten") || "";
            if (inpTu) inpTu.value = this.getAttribute("data-tu") || "";
            if (inpDen) inpDen.value = this.getAttribute("data-den") || "";
        });
    });

    // 7. Modal Điều chỉnh thưởng / khấu trừ chi tiết bảng lương
    const modalCtblEl = document.getElementById("modalSuaChiTietLuong");
    if (modalCtblEl && typeof bootstrap !== "undefined") {
        const modalCtbl = new bootstrap.Modal(modalCtblEl);
        const inpMaCtbl = document.getElementById("inpCtblMaCtbl");
        const inpMaBl = document.getElementById("inpCtblMaBl");
        const phuDeCtbl = document.getElementById("phuDeModalCtbl");
        const inpThuong = document.getElementById("inpCtblThuong");
        const inpKhauTru = document.getElementById("inpCtblKhauTru");
        const inpGhiChu = document.getElementById("inpCtblGhiChu");

        document.querySelectorAll(".btn-sua-ctbl").forEach(function (btn) {
            btn.addEventListener("click", function () {
                if (inpMaCtbl) inpMaCtbl.value = this.getAttribute("data-ma-ctbl") || "0";
                if (inpMaBl) inpMaBl.value = this.getAttribute("data-ma-bl") || "0";
                if (phuDeCtbl) phuDeCtbl.textContent = this.getAttribute("data-ten-nv") || "";
                if (inpThuong) inpThuong.value = this.getAttribute("data-thuong") || "0";
                if (inpKhauTru) inpKhauTru.value = this.getAttribute("data-khau-tru") || "0";
                if (inpGhiChu) inpGhiChu.value = this.getAttribute("data-ghi-chu") || "";
                modalCtbl.show();
            });
        });
    }

    // 8. Modal Thanh toán bảng lương & Ghi Sổ quỹ
    const modalTtEl = document.getElementById("modalThanhToanBangLuong");
    if (modalTtEl && typeof bootstrap !== "undefined") {
        const modalTt = new bootstrap.Modal(modalTtEl);
        const inpTtMaBl = document.getElementById("inpTtMaBl");
        const lblTtTenBl = document.getElementById("lblTtTenBl");
        const lblTtMaPhieuChi = document.getElementById("lblTtMaPhieuChi");
        const lblTtSoNv = document.getElementById("lblTtSoNv");
        const lblTtSoTien = document.getElementById("lblTtSoTien");

        document.querySelectorAll(".btn-mo-modal-thanh-toan").forEach(function (btn) {
            btn.addEventListener("click", function () {
                const maCode = this.getAttribute("data-ma-code") || "";
                if (inpTtMaBl) inpTtMaBl.value = this.getAttribute("data-ma-bl") || "0";
                if (lblTtTenBl) lblTtTenBl.textContent = (this.getAttribute("data-ten-bl") || "") + " (" + maCode + ")";
                if (lblTtMaPhieuChi) lblTtMaPhieuChi.textContent = "PCH-LUONG-" + maCode;
                if (lblTtSoNv) lblTtSoNv.textContent = (this.getAttribute("data-so-nv") || "0") + " NV";
                if (lblTtSoTien) lblTtSoTien.textContent = (this.getAttribute("data-so-tien") || "0") + " đ";
                modalTt.show();
            });
        });
    }

    // 9. Xác nhận trước khi Chốt / Xóa bảng lương
    document.querySelectorAll("form.form-xac-nhan-hrm").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            const msg = this.getAttribute("data-confirm") || "Xác nhận thực hiện thao tác này?";
            if (!window.confirm(msg)) {
                e.preventDefault();
            }
        });
    });

    // 10. Thêm / xóa dòng ngày lễ trong Thiết lập -> Ngày làm & Nghỉ
    const btnThemNgayLe = document.getElementById("btnThemDongNgayLe");
    const tbodyNgayLe = document.getElementById("tbodyNgayLe");
    if (btnThemNgayLe && tbodyNgayLe) {
        btnThemNgayLe.addEventListener("click", function () {
            const tr = document.createElement("tr");
            tr.innerHTML =
                '<td class="ps-3">' +
                    '<input type="text" name="NgayLeDates" class="form-control form-control-sm so-tien" placeholder="dd/MM hoặc dd/MM/yyyy" maxlength="10" required />' +
                '</td>' +
                '<td>' +
                    '<input type="text" name="NgayLeNames" class="form-control form-control-sm" placeholder="VD: Ngày lễ cửa hàng" maxlength="100" required />' +
                '</td>' +
                '<td class="text-end pe-3">' +
                    '<button type="button" class="kv-btn-icon-flat is-danger btn-xoa-dong-ngay-le" title="Xóa ngày lễ">' +
                        '<i class="bi bi-trash3"></i>' +
                    '</button>' +
                '</td>';
            tbodyNgayLe.appendChild(tr);
            const inp = tr.querySelector('input[name="NgayLeDates"]');
            if (inp) inp.focus();
        });

        tbodyNgayLe.addEventListener("click", function (e) {
            const btn = e.target.closest(".btn-xoa-dong-ngay-le");
            if (!btn) return;
            const row = btn.closest("tr");
            if (row) row.remove();
        });
    }
})();
