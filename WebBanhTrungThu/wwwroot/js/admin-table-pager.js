(function () {
    "use strict";

    const instances = new Map();

    function getMasterRows(table) {
        const tbody = table.tBodies[0];
        if (!tbody) return [];
        const rows = Array.from(tbody.children).filter(el => el.tagName === "TR");
        const explicitMasters = rows.filter(r => r.classList.contains("kv-master-row"));
        if (explicitMasters.length > 0) return explicitMasters;
        return rows.filter(r => {
            if (r.classList.contains("kv-detail-row")) return false;
            if (r.hasAttribute("data-master-id")) return false;
            if (r.id && r.id.startsWith("rowTrong")) return false;
            if (r.children.length === 1 && r.children[0].hasAttribute("colspan")) return false;
            return true;
        });
    }

    function getDetailRow(tr) {
        const detailId = tr.getAttribute("data-detail-id");
        if (detailId) {
            const byId = document.getElementById(detailId);
            if (byId) return byId;
        }
        const next = tr.nextElementSibling;
        if (next && (next.classList.contains("kv-detail-row") || next.hasAttribute("data-master-id"))) {
            return next;
        }
        return null;
    }

    function hideDetail(tr) {
        tr.classList.remove("active-row");
        const d = getDetailRow(tr);
        if (d) {
            d.classList.remove("open");
            d.classList.add("d-none");
            d.classList.add("kv-page-hidden");
        }
    }

    function buildPageList(current, total) {
        if (total <= 7) {
            return Array.from({ length: total }, (_, i) => i + 1);
        }
        const pages = [1];
        if (current > 3) pages.push("...");
        const start = Math.max(2, current - 1);
        const end = Math.min(total - 1, current + 1);
        for (let i = start; i <= end; i++) pages.push(i);
        if (current < total - 2) pages.push("...");
        pages.push(total);
        return pages;
    }

    function initPager(table) {
        if (instances.has(table)) return instances.get(table);
        const scrollBox = table.closest(".kv-table-scroll-box") || table.parentElement;
        if (!scrollBox || !scrollBox.parentElement) return null;

        const defaultSize = parseInt(table.getAttribute("data-kv-paginate") || "15", 10);
        const state = {
            table,
            scrollBox,
            pageSize: isNaN(defaultSize) || defaultSize <= 0 ? 15 : defaultSize,
            currentPage: 1,
            footer: document.createElement("div")
        };

        state.footer.className = "kv-pager-bar";
        scrollBox.insertAdjacentElement("afterend", state.footer);

        function render(resetPage) {
            const masters = getMasterRows(table);
            const matched = masters.filter(tr => tr.style.display !== "none");
            const total = matched.length;
            const size = state.pageSize === -1 ? Math.max(1, total) : state.pageSize;
            const totalPages = Math.max(1, Math.ceil(total / size));

            if (resetPage) state.currentPage = 1;
            if (state.currentPage > totalPages) state.currentPage = totalPages;
            if (state.currentPage < 1) state.currentPage = 1;

            const startIdx = total === 0 ? 0 : (state.currentPage - 1) * size;
            const endIdx = total === 0 ? 0 : Math.min(total, startIdx + size);

            // Hide all detail rows of non-matched masters as well
            masters.forEach(tr => {
                if (tr.style.display === "none") {
                    tr.classList.add("kv-page-hidden");
                    hideDetail(tr);
                }
            });

            matched.forEach((tr, idx) => {
                const visible = idx >= startIdx && idx < endIdx;
                tr.classList.toggle("kv-page-hidden", !visible);
                const d = getDetailRow(tr);
                if (!visible) {
                    hideDetail(tr);
                } else if (d) {
                    d.classList.remove("kv-page-hidden");
                }
            });

            const labelText = total === 0
                ? "Hiển thị 0 / 0"
                : `Hiển thị ${startIdx + 1} - ${endIdx} / ${total}`;

            const pageButtons = buildPageList(state.currentPage, totalPages).map(p => {
                if (p === "...") return `<span class="kv-pager-ellipsis">...</span>`;
                return `<button type="button" class="kv-pager-btn${p === state.currentPage ? " active" : ""}" data-page="${p}">${p}</button>`;
            }).join("");

            state.footer.innerHTML = `
                <div class="kv-pager-left">
                    <span>${labelText}</span>
                    <select class="kv-pager-size form-select form-select-sm" style="width: auto; min-height: 28px; height: 28px;" aria-label="Số dòng mỗi trang">
                        <option value="15"${state.pageSize === 15 ? " selected" : ""}>15</option>
                        <option value="30"${state.pageSize === 30 ? " selected" : ""}>30</option>
                        <option value="50"${state.pageSize === 50 ? " selected" : ""}>50</option>
                        <option value="-1"${state.pageSize === -1 ? " selected" : ""}>Tất cả</option>
                    </select>
                </div>
                <div class="kv-pager-right">
                    <button type="button" class="kv-pager-btn" data-page="${state.currentPage - 1}"${state.currentPage <= 1 ? " disabled" : ""} title="Trang trước"><i class="bi bi-chevron-left"></i></button>
                    ${pageButtons}
                    <button type="button" class="kv-pager-btn" data-page="${state.currentPage + 1}"${state.currentPage >= totalPages ? " disabled" : ""} title="Trang sau"><i class="bi bi-chevron-right"></i></button>
                </div>
            `;

            const sel = state.footer.querySelector(".kv-pager-size");
            if (sel) {
                sel.addEventListener("change", () => {
                    state.pageSize = parseInt(sel.value, 10);
                    state.currentPage = 1;
                    render(false);
                });
            }

            state.footer.querySelectorAll("button[data-page]").forEach(btn => {
                btn.addEventListener("click", () => {
                    if (btn.disabled) return;
                    const target = parseInt(btn.getAttribute("data-page"), 10);
                    if (!isNaN(target) && target >= 1 && target <= totalPages) {
                        state.currentPage = target;
                        render(false);
                        state.scrollBox.scrollTop = 0;
                    }
                });
            });
        }

        state.render = render;
        instances.set(table, state);
        render(false);
        return state;
    }

    window.kvRefreshPager = function (tableOrSelector, resetPage) {
        if (!tableOrSelector) {
            instances.forEach(s => s.render(Boolean(resetPage)));
            return;
        }
        const el = typeof tableOrSelector === "string"
            ? document.querySelector(tableOrSelector)
            : tableOrSelector;
        if (!el) return;
        const st = instances.get(el) || initPager(el);
        if (st) st.render(Boolean(resetPage));
    };

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("table[data-kv-paginate]").forEach(initPager);
    });
})();
