// Global namespace
window.Gasic = window.Gasic || {};

/* ===========================
   DASHBOARD (Charts)
   =========================== */
// ============ DASHBOARD CHARTS ============

function initDashboardCharts(salesLabels, salesData, topLabels, topQtyData) {
    // Safety checks
    if (typeof Chart === "undefined") {
        console.warn("Chart.js not loaded, cannot render dashboard charts.");
        return;
    }

    // LINE CHART – SALES TREND
    (function () {
        const canvas = document.getElementById("salesLineChart");
        if (!canvas || !salesLabels || !salesLabels.length) return;

        const ctx = canvas.getContext("2d");

        new Chart(ctx, {
            type: "line",
            data: {
                labels: salesLabels,
                datasets: [{
                    label: "Sales",
                    data: salesData,
                    tension: 0.3,
                    borderWidth: 2,
                    borderColor: "#f97316",
                    backgroundColor: "rgba(249, 115, 22, 0.15)",
                    pointRadius: 3,
                    pointBackgroundColor: "#f97316",
                    pointBorderColor: "#f97316",
                    fill: true
                }]
            },
            options: {
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: {
                        ticks: {
                            autoSkip: true,
                            maxTicksLimit: 8
                        }
                    },
                    y: {
                        ticks: {
                            callback: function (value) {
                                return "₱ " + Number(value).toLocaleString();
                            }
                        }
                    }
                }
            }
        });
    })();

    // BAR CHART – TOP 5 PRODUCTS BY QTY
    (function () {
        const canvas = document.getElementById("topProductsBarChart");
        if (!canvas || !topLabels || !topLabels.length) return;

        const ctx = canvas.getContext("2d");

        new Chart(ctx, {
            type: "bar",
            data: {
                labels: topLabels,
                datasets: [{
                    label: "Qty Sold",
                    data: topQtyData,
                    borderWidth: 1,
                    backgroundColor: "#f97316",
                    borderColor: "#f97316"
                }]
            },
            options: {
                indexAxis: "y",
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: {
                        ticks: { precision: 0 }
                    }
                }
            }
        });
    })();
}


    // BAR CHART – TOP 5 PRODUCTS BY QTY
    (function () {
        const ctx = document.getElementById("topProductsBarChart");
        if (!ctx || !topLabels || topLabels.length === 0) return;

        new Chart(ctx, {
            type: "bar",
            data: {
                labels: topLabels,
                datasets: [{
                    label: "Qty Sold",
                    data: topQtyData,
                    borderWidth: 1,
                    backgroundColor: "#f97316",
                    borderColor: "#f97316"
                }]
            },
            options: {
                indexAxis: "y",
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: {
                        ticks: { precision: 0 }
                    }
                }
            }
        });
    })();


/* ===========================
   INVENTORY PAGE
   =========================== */
window.Gasic = window.Gasic || {};

Gasic.initInventoryPage = function () {
    const modal         = document.getElementById("productModal");
    const openBtn       = document.getElementById("btnNewProduct");
    const closeBtn      = document.getElementById("btnCloseModal");
    const clearBtn      = document.getElementById("btnClearForm");
    const productForm   = document.getElementById("productForm");

    if (!modal || !productForm) {
        // not on inventory page
        return;
    }

    const stockInput    = document.getElementById("Stock");
    const itemTypeInput = document.getElementById("ItemType");
    const serialSection = document.getElementById("serialSection");
    const serialInputs  = document.getElementById("serialInputs");
    const serialError   = document.getElementById("serialError");
    const serialErrorText = document.getElementById("serialErrorText");
    const existingSerialsField = document.getElementById("ExistingSerials");

    const searchInput   = document.getElementById("searchInput");
    const rows          = document.querySelectorAll("#inventoryTableBody .inventory-row");

    const warningMessage = "Stock cannot be negative! Please enter a positive number.";

    function openModal() {
        modal.classList.add("show");
    }

    function closeModal() {
        modal.classList.remove("show");
    }

    function clearForm() {
        productForm.reset();
        existingSerialsField.value = "";
        serialInputs.innerHTML = "";
        serialError.style.display = "none";
        serialSection.style.display = "none";
    }

    // Live search
    if (searchInput) {
        searchInput.addEventListener("input", function () {
            const term = this.value.trim().toLowerCase();

            rows.forEach(row => {
                const brand    = (row.dataset.brand || "").toLowerCase();
                const type     = (row.dataset.type || "").toLowerCase();
                const supplier = (row.dataset.supplierName || "").toLowerCase();

                if (!term || brand.includes(term) || type.includes(term) || supplier.includes(term)) {
                    row.style.display = "";
                } else {
                    row.style.display = "none";
                }
            });
        });
    }

    // Open Add Product
    if (openBtn) {
        openBtn.addEventListener("click", () => {
            clearForm();
            openModal();
        });
    }

    // Close modal
    if (closeBtn) {
        closeBtn.addEventListener("click", closeModal);
    }
    modal.addEventListener("click", (e) => {
        if (e.target === modal) closeModal();
    });

    // Clear button
    if (clearBtn) {
        clearBtn.addEventListener("click", clearForm);
    }

    // Stock change => adjust serial inputs for LPG
    if (stockInput) {
        stockInput.addEventListener("input", function () {
            const stockVal = parseInt(this.value || "0", 10);

            if (stockVal < 0) {
                alert(warningMessage);
                this.value = "";
                serialError.style.display = "none";
                serialSection.style.display = "none";
                return;
            }

            if (stockVal === 0) {
                serialSection.style.display = "none";
                serialInputs.innerHTML = "";
                return;
            }

            renderSerialInputs(stockVal);
        });
    }

    function renderSerialInputs(stock) {
        serialInputs.innerHTML = "";

        const raw = (existingSerialsField.value || "").trim();
        const existingSerials = raw ? raw.split(",") : [];
        const existingCount = existingSerials.length;

        // Existing serials as read-only
        existingSerials.forEach((s, index) => {
            const wrapper = document.createElement("div");
            wrapper.classList.add("serial-row");
            wrapper.innerHTML = `
                <label>Existing Serial ${index + 1}</label>
                <input type="text"
                       class="form-control"
                       name="SerialNumbers[${index}]"
                       value="${s}"
                       readonly />
            `;
            serialInputs.appendChild(wrapper);
        });

        const totalNeeded = Math.max(stock, existingCount);

        for (let i = existingCount; i < totalNeeded; i++) {
            const wrapper = document.createElement("div");
            wrapper.classList.add("serial-row");
            wrapper.innerHTML = `
                <label>Serial Number ${i + 1}</label>
                <input type="text"
                       class="form-control"
                       name="SerialNumbers[${i}]"
                       placeholder="Serial Number ${i + 1}" />
            `;
            serialInputs.appendChild(wrapper);
        }

        serialSection.style.display = totalNeeded > 0 ? "block" : "none";
    }

    // Edit existing product
    document.querySelectorAll(".edit-btn").forEach(button => {
        button.addEventListener("click", function () {
            const row         = button.closest("tr");
            const id          = row.dataset.id;
            const brand       = row.dataset.brand;
            const itemType    = row.dataset.type;
            const netWeight   = row.dataset.net;
            const stock       = row.dataset.stock;
            const unitPrice   = row.dataset.unit;
            const sellingPrice= row.dataset.sell;
            const description = row.dataset.desc;
            const supplierId  = row.dataset.supplierId;
            const photoPath   = row.dataset.photo;
            const serialsRaw  = row.dataset.serial || "";

            document.getElementById("ItemId").value        = id;
            document.getElementById("BrandName").value     = brand;
            document.getElementById("ItemType").value      = itemType;
            document.getElementById("NetWeight").value     = netWeight;
            document.getElementById("Stock").value         = stock;
            document.getElementById("UnitPrice").value     = unitPrice;
            document.getElementById("SellingPrice").value  = sellingPrice;
            document.getElementById("Description").value   = description;
            document.getElementById("SupplierId").value    = supplierId || "";
            document.getElementById("ExistingPhotoPath").value = photoPath || "";

            existingSerialsField.value = serialsRaw;

            if (itemType && itemType.toUpperCase() === "LPG") {
                const stockInt = parseInt(stock || "0", 10);
                if (stockInt > 0) {
                    renderSerialInputs(stockInt);
                } else {
                    serialSection.style.display = "none";
                    serialInputs.innerHTML = "";
                }
            } else {
                serialSection.style.display = "none";
                serialInputs.innerHTML = "";
            }

            serialError.style.display = "none";
            openModal();
        });
    });

    // ================================
    // SERIAL VALIDATION ON SUBMIT
    // ================================
    productForm.addEventListener("submit", function (e) {
        const itemTypeVal = (itemTypeInput.value || "").toUpperCase();
        const stockVal = parseInt(stockInput.value || "0", 10);

        const serialInputElems = serialInputs.querySelectorAll("input[name^='SerialNumbers']");
        serialInputElems.forEach(inp => inp.classList.remove("is-invalid"));

        serialError.style.display = "none";
        if (serialErrorText) {
            serialErrorText.textContent = "Please fix the highlighted serial numbers.";
        }

        if (itemTypeVal === "LPG" && stockVal > 0 && serialInputElems.length > 0) {
            const duplicates = [];
            const emptyIndexes = [];
            const seen = {};
            let filledCount = 0;

            serialInputElems.forEach((inp, idx) => {
                const val = (inp.value || "").trim();

                if (!val) {
                    emptyIndexes.push(idx);
                    inp.classList.add("is-invalid");
                } else {
                    filledCount++;
                    if (seen[val] !== undefined) {
                        duplicates.push(val);
                        inp.classList.add("is-invalid");
                        serialInputElems[seen[val]].classList.add("is-invalid");
                    } else {
                        seen[val] = idx;
                    }
                }
            });

            const countMismatch = (filledCount !== stockVal);
            let hasError = false;
            const msgs = [];

            if (emptyIndexes.length > 0) {
                hasError = true;
                msgs.push("All serial numbers are required.");
            }

            if (duplicates.length > 0) {
                hasError = true;
                const uniqueDupes = [...new Set(duplicates)];
                msgs.push("Duplicate serial numbers: " + uniqueDupes.join(", ") + ".");
            }

            if (countMismatch) {
                hasError = true;
                msgs.push(`For LPG items, the number of serial numbers (${filledCount}) must match the stock (${stockVal}).`);
                serialInputElems.forEach(inp => inp.classList.add("is-invalid"));
            }

            if (hasError) {
                e.preventDefault(); // stop submit, keep modal open

                if (serialErrorText) {
                    serialErrorText.textContent = msgs.join(" ");
                }
                serialError.style.display = "flex";

                for (let i = 0; i < serialInputElems.length; i++) {
                    if (serialInputElems[i].classList.contains("is-invalid")) {
                        serialInputElems[i].focus();
                        break;
                    }
                }
            }
        }
    });
};



/* ===========================
   POS PAGE (Cart & Payment)
   =========================== */
window.Gasic = window.Gasic || {};


Gasic.initPosPage = function () {
    const posRoot = document.querySelector(".pos-card");
    if (!posRoot) return; // hindi POS page

    // ========== ELEMENT REFERENCES ==========

    // ADD-ITEM MODAL ELEMENTS
    const addItemModal      = document.getElementById("addItemModal");
    const btnCloseAddItem   = document.getElementById("btnCloseAddItem");
    const btnCancelAddItem  = document.getElementById("btnCancelAddItem");
    const btnAddOnly        = document.getElementById("btnAddOnly");
    const btnAddAndCheckout = document.getElementById("btnAddAndCheckout");
    const addItemName       = document.getElementById("AddItemName");
    const addItemPrice      = document.getElementById("AddItemPrice");
    const addItemStock      = document.getElementById("AddItemStock");
    const addItemQty        = document.getElementById("AddItemQty");
    const addItemTotal      = document.getElementById("AddItemTotal");
    const addItemError      = document.getElementById("addItemError");
    const addItemDescription= document.getElementById("AddItemDescription");

    // LPG SERIAL ELEMENTS
    const serialSection = document.getElementById("serialSection");
    const serialPickers = document.getElementById("serialPickers");

    // CART MODAL ELEMENTS
    const cartModal        = document.getElementById("cartModal");
    const btnOpenCart      = document.getElementById("btnOpenCart");
    const btnCloseCart     = document.getElementById("btnCloseCart");
    const btnCancelCart    = document.getElementById("btnCancelCart");
    const cartTableBody    = document.getElementById("cartTableBody");
    const cartHiddenFields = document.getElementById("cartHiddenFields");
    const emptyCartMessage = document.getElementById("emptyCartMessage");
    const cartCountBadge   = document.getElementById("cartCountBadge");
    const grandTotalInput  = document.getElementById("GrandTotal");
    const grandTotalDisp   = document.getElementById("GrandTotalDisplay");
    const cashInput        = document.getElementById("CashInput");
    const changeDisp       = document.getElementById("ChangeDisplay");
    const cartError        = document.getElementById("cartError");
    const checkoutForm     = document.getElementById("checkoutForm");

    // LIVE SEARCH (client-side filter)
    const searchInput    = document.getElementById("posSearchInput");
    const clearSearchBtn = document.getElementById("btnClearPosSearch");
    const productCards   = document.querySelectorAll(".product-card");

    // RETURN TANK MODAL ELEMENTS
    const returnModal        = document.getElementById("returnTankModal");
    const btnReturnTank      = document.getElementById("btnReturnTank");
    const btnCloseReturnTank = document.getElementById("btnCloseReturnTank");
    const btnCancelReturnTank= document.getElementById("btnCancelReturnTank");
    const btnSaveReturnTank  = document.getElementById("btnSaveReturnTank");
    const returnTankDropdown = document.getElementById("returnTankDropdown");
    const returnError        = document.getElementById("returnError");

    // URL para kunin available tanks ng isang item (galing sa data attribute kung meron)
    const posRootDiv = document.getElementById("posRoot");
const getTanksUrl =
    (posRootDiv && posRootDiv.dataset.gettanksUrl) ||
    "/Pos/GetTanks";

const getSoldTanksUrl =
    (posRootDiv && posRootDiv.dataset.getsoldtanksUrl) ||
    "/Pos/GetSoldTanks";

const returnTankUrl =
    (posRootDiv && posRootDiv.dataset.returntankUrl) ||
    "/Pos/ReturnTank";


    // ========== LIVE SEARCH (PRODUCT FILTER) ==========

    function applyProductFilter() {
        const term = (searchInput?.value || "").trim().toLowerCase();

        productCards.forEach(card => {
            const name  = (card.dataset.itemname  || "").toLowerCase();
            const brand = (card.dataset.brand     || "").toLowerCase();
            const type  = (card.dataset.itemtype  || "").toLowerCase();
            const desc = (card.dataset.description || "").toLowerCase();

            if (!term) {
                card.style.display = "";
                return;
            }

            const match =
                name.startsWith(term) ||
                brand.startsWith(term) ||
                type.startsWith(term);

            card.style.display = match ? "" : "none";
        });
    }

    if (searchInput) {
        searchInput.addEventListener("input", applyProductFilter);
    }

    if (clearSearchBtn) {
        clearSearchBtn.addEventListener("click", () => {
            if (!searchInput) return;
            searchInput.value = "";
            applyProductFilter();
            searchInput.focus();
        });
    }

    // Kung walang main modals, huwag na mag-continue
    if (!addItemModal || !cartModal || !checkoutForm) return;

    // ========== CART STATE ==========

    const cart = []; // { itemId, name, price, qty, itemType, isLpg, tankIds, tankSerials }

    let currentItemId          = null;
    let currentItemPrice       = 0;
    let currentItemStock       = 0;
    let currentItemType        = "";
    let currentIsLpg           = false;
    let currentAvailableTanks  = [];  // [{id, serial}]
    let currentSelectedTankIds = [];
    let currentSelectedSerials = [];

    // ========== RETURN TANK MODAL LOGIC ==========

    function openReturnModal() {
        if (!returnModal) return;

        if (returnError) {
            returnError.classList.add("hidden");
            returnError.textContent = "";
        }

        if (returnTankDropdown) {
            returnTankDropdown.innerHTML = '<option value="">-- Select serial --</option>';
        }

        // Load SOLD tanks
       // Load SOLD tanks
        fetch(getSoldTanksUrl, { cache: "no-cache" })

            .then(r => r.json())
            .then(data => {
                if (!returnTankDropdown) return;

                if (!data || data.length === 0) {
                    if (returnError) {
                        returnError.textContent = "No SOLD tanks found.";
                        returnError.classList.remove("hidden");
                    }
                    return;
                }

                data.forEach(tank => {
                    const opt = document.createElement("option");
                    opt.value = tank.id || tank.Id;
                    opt.textContent = tank.serialNumber || tank.SerialNumber;
                    returnTankDropdown.appendChild(opt);
                });
            })
            .catch(err => {
                if (returnError) {
                    returnError.textContent = "Error loading tanks: " + err;
                    returnError.classList.remove("hidden");
                }
            });

        returnModal.classList.remove("hidden");
        returnModal.classList.add("show");
        document.body.classList.add("modal-open");
    }

    function closeReturnModal() {
        if (!returnModal) return;
        returnModal.classList.remove("show");
        returnModal.classList.add("hidden");
        document.body.classList.remove("modal-open");
    }

    if (btnReturnTank && returnModal) {
        btnReturnTank.addEventListener("click", openReturnModal);
    }
    if (btnCloseReturnTank) {
        btnCloseReturnTank.addEventListener("click", closeReturnModal);
    }
    if (btnCancelReturnTank) {
        btnCancelReturnTank.addEventListener("click", closeReturnModal);
    }
    if (returnModal) {
        returnModal.addEventListener("click", (e) => {
            if (e.target === returnModal) closeReturnModal();
        });
    }

    if (btnSaveReturnTank) {
        btnSaveReturnTank.addEventListener("click", () => {
            if (!returnTankDropdown) return;

            const tankId = returnTankDropdown.value;
            if (!tankId) {
                if (returnError) {
                    returnError.textContent = "Please select a serial number.";
                    returnError.classList.remove("hidden");
                }
                return;
            }

                fetch(returnTankUrl, {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ tankId: parseInt(tankId, 10) })
                })

                .then(r => r.json())
                .then(res => {
                    if (res.success) {
                        alert("Tank status updated to RETURNED.");
                        closeReturnModal();
                        
                    } else {
                        if (returnError) {
                            returnError.textContent = res.message || "Error updating tank.";
                            returnError.classList.remove("hidden");
                        }
                    }
                })
                .catch(err => {
                    if (returnError) {
                        returnError.textContent = "Error updating tank status: " + err;
                        returnError.classList.remove("hidden");
                    }
                });
        });
    }

    // ========== MODAL HELPERS (ADD ITEM & CART) ==========

    function showAddItemModal() {
        addItemError.classList.add("hidden");
        addItemError.textContent = "";
        addItemQty.value = "1";

        currentSelectedTankIds = [];
        currentSelectedSerials = [];

        if (serialSection && serialPickers) {
            serialPickers.innerHTML = "";
            serialSection.classList.add("hidden");
        }

        recomputeAddItemTotal();

        addItemModal.classList.remove("hidden");
        addItemModal.classList.add("show");
        document.body.classList.add("modal-open");
        addItemQty.focus();
    }

    function closeAddItemModal() {
        addItemModal.classList.remove("show");
        addItemModal.classList.add("hidden");
        document.body.classList.remove("modal-open");
        currentItemId = null;
        currentIsLpg  = false;
        currentAvailableTanks = [];
    }

    function openCartModal() {
        if (cart.length === 0) {
            showCartError("Cart is empty. Please add items first.");
            return;
        }
        hideCartError();
        updateCartUI();
        cartModal.classList.remove("hidden");
        cartModal.classList.add("show");
        document.body.classList.add("modal-open");
        if (cashInput) cashInput.focus();
    }

    function closeCartModal() {
        cartModal.classList.remove("show");
        cartModal.classList.add("hidden");
        document.body.classList.remove("modal-open");
    }

    function showCartError(message) {
        cartError.textContent = message;
        cartError.classList.remove("hidden");
    }

    function hideCartError() {
        cartError.classList.add("hidden");
        cartError.textContent = "";
    }

    function updateCartBadge() {
        const totalQty = cart.reduce((sum, c) => sum + c.qty, 0);
        if (cartCountBadge) {
            cartCountBadge.textContent = totalQty;
        }
    }

    // ========== CART LOGIC ==========

    function addToCart(itemId, name,description, price, qty, itemType, isLpg, tankIds, tankSerials) {
        if (isLpg) {
            cart.push({
                itemId,
                name,
                description,
                price,  
                qty,
                itemType,
                isLpg: true,
                tankIds: tankIds ? [...tankIds] : [],
                tankSerials: tankSerials ? [...tankSerials] : []
            });
        } else {
            const existing = cart.find(c => c.itemId === itemId && !c.isLpg);
            if (existing) {
                existing.qty += qty;
            } else {
                cart.push({
                    itemId,
                    name,
                    price,
                    qty,
                    itemType,
                    isLpg: false,
                    tankIds: [],
                    tankSerials: []
                });
            }
        }

        updateCartBadge();
        updateCartUI();
    }

    function removeFromCart(itemId, index) {
        if (typeof index === "number") {
            cart.splice(index, 1);
        } else {
            const idx = cart.findIndex(c => c.itemId === itemId);
            if (idx >= 0) cart.splice(idx, 1);
        }
        updateCartBadge();
        updateCartUI();
    }

    function updateQty(itemId, newQty) {
        const item = cart.find(c => c.itemId === itemId && !c.isLpg);
        if (!item) return;

        const qtyVal = parseInt(newQty, 10);
        if (isNaN(qtyVal) || qtyVal <= 0) {
            const index = cart.indexOf(item);
            removeFromCart(itemId, index);
        } else {
            item.qty = qtyVal;
        }
        updateCartBadge();
        updateCartUI();
    }

    function updateCartUI() {
        if (!cartTableBody || !cartHiddenFields) return;

        cartTableBody.innerHTML = "";
        cartHiddenFields.innerHTML = "";

        if (cart.length === 0) {
            if (emptyCartMessage) emptyCartMessage.style.display = "block";
            if (grandTotalInput) grandTotalInput.value = "0";
            if (grandTotalDisp)  grandTotalDisp.value  = "0.00";
            if (changeDisp)      changeDisp.value      = "";
            return;
        } else {
            if (emptyCartMessage) emptyCartMessage.style.display = "none";
        }

        let grandTotal = 0;

        cart.forEach((item, index) => {
            const lineTotal = item.price * item.qty;
            grandTotal += lineTotal;

            const tr = document.createElement("tr");

            const sub = (item.isLpg && item.tankSerials && item.tankSerials.length)
                ? `<div class="cart-sub">${item.tankSerials.join(", ")}</div>`
                : "";

            const qtyCellHtml = item.isLpg
                ? `<span>${item.qty}</span>`
                : `<input type="number"
                           min="1"
                           class="qty-input"
                           data-id="${item.itemId}"
                           value="${item.qty}" />`;

            tr.innerHTML = `
                <td>${item.name}${sub}</td>
                <td class="col-qty">
                    ${qtyCellHtml}
                </td>
                <td class="col-price">₱${item.price.toFixed(2)}</td>
                <td class="col-total">₱${lineTotal.toFixed(2)}</td>
                <td class="col-remove">
                    <button type="button"
                            class="btn-icon btn-remove"
                            data-index="${index}">
                        <i class="fa fa-times"></i>
                    </button>
                </td>
            `;
            cartTableBody.appendChild(tr);

            const hiddenBlock = document.createElement("div");
            hiddenBlock.innerHTML = `
                <input type="hidden" name="Cart[${index}].ItemId" value="${item.itemId}" />
                <input type="hidden" name="Cart[${index}].ItemName" value="${item.name}" />
                <input type="hidden" name="Cart[${index}].Description" value="${item.description || ""}" />
                <input type="hidden" name="Cart[${index}].ItemType" value="${item.itemType || ""}" />
                <input type="hidden" name="Cart[${index}].UnitPrice" value="${item.price}" />
                <input type="hidden" name="Cart[${index}].Quantity" value="${item.qty}" />
                <input type="hidden" name="Cart[${index}].LineTotal" value="${lineTotal.toFixed(2)}" />
                <input type="hidden" name="Cart[${index}].TankIdsCsv" value="${item.tankIds && item.tankIds.length ? item.tankIds.join(",") : ""}" />
            `;
            cartHiddenFields.appendChild(hiddenBlock);
        });

        if (grandTotalInput) grandTotalInput.value = grandTotal.toFixed(2);
        if (grandTotalDisp)  grandTotalDisp.value  = "₱" + grandTotal.toFixed(2);

        if (cashInput && cashInput.value) {
            recomputeChange();
        }

        bindCartRowEvents();
    }

    function recomputeChange() {
        const total = parseFloat(grandTotalInput?.value || "0") || 0;
        const cash  = parseFloat(cashInput?.value      || "0") || 0;
        const change = cash - total;
        if (changeDisp) {
            changeDisp.value = (change >= 0 ? "₱" + change.toFixed(2) : "₱0.00");
        }
    }

    function bindCartRowEvents() {
        document.querySelectorAll(".qty-input").forEach(input => {
            input.addEventListener("change", () => {
                const itemId = parseInt(input.dataset.id, 10);
                updateQty(itemId, input.value);
            });
        });

        document.querySelectorAll(".btn-remove").forEach(btn => {
            btn.addEventListener("click", () => {
                const index = parseInt(btn.dataset.index, 10);
                removeFromCart(null, index);
            });
        });
    }

    // ========== LPG SERIAL HANDLING ==========

    function renderSerialDropdowns(qty) {
        if (!serialSection || !serialPickers) return;

        serialPickers.innerHTML = "";

        if (!currentIsLpg) {
            serialSection.classList.add("hidden");
            return;
        }

        if (!currentAvailableTanks || currentAvailableTanks.length === 0) {
            serialSection.classList.remove("hidden");
            serialPickers.innerHTML =
                `<div class="text-muted" style="font-size:0.8rem;">No available cylinders for this item.</div>`;
            return;
        }

        if (qty > currentAvailableTanks.length) {
            serialSection.classList.remove("hidden");
            serialPickers.innerHTML =
                `<div class="text-muted" style="font-size:0.8rem;">Not enough cylinders available for the requested quantity.</div>`;
            return;
        }

        serialSection.classList.remove("hidden");

        for (let i = 0; i < qty; i++) {
            const wrapper = document.createElement("div");
            wrapper.className = "serial-row";

            const select = document.createElement("select");
            select.className = "form-control serial-select";
            select.innerHTML = `<option value="">-- select serial --</option>` +
                currentAvailableTanks
                    .map(t => `<option value="${t.id}">${t.serial}</option>`)
                    .join("");

            wrapper.appendChild(select);
            serialPickers.appendChild(wrapper);
        }
    }

    function loadTanksForItem(itemId, qty) {
        currentAvailableTanks = [];
        if (!getTanksUrl || !serialSection || !serialPickers) return;

        serialSection.classList.remove("hidden");
        serialPickers.innerHTML =
            `<div class="text-muted" style="font-size:0.8rem;">Loading cylinders...</div>`;

        fetch(getTanksUrl + "?itemId=" + itemId, { cache: "no-cache" })
            .then(r => r.json())
            .then(data => {
                currentAvailableTanks = (data || []).map(x => ({
                    id: x.id || x.Id,
                    serial: x.serialNumber || x.SerialNumber || ""
                }));
                renderSerialDropdowns(qty);
            })
            .catch(() => {
                serialPickers.innerHTML =
                    `<div class="text-muted" style="font-size:0.8rem;">Error loading cylinders.</div>`;
            });
    }

    // ========== ADD-ITEM MODAL LOGIC ==========

    function recomputeAddItemTotal() {
        const qty = parseInt(addItemQty.value, 10) || 0;
        const total = currentItemPrice * qty;
        addItemTotal.value = "₱" + total.toFixed(2);

        if (currentIsLpg && currentAvailableTanks.length) {
            renderSerialDropdowns(qty);
        }
    }

    if (addItemQty) {
        addItemQty.addEventListener("input", () => {
            addItemError.classList.add("hidden");
            addItemError.textContent = "";
            recomputeAddItemTotal();
        });
    }

    function validateAddItem() {
        const qty = parseInt(addItemQty.value, 10);

        if (isNaN(qty) || qty <= 0) {
            addItemError.textContent = "Quantity must be at least 1.";
            addItemError.classList.remove("hidden");
            return null;
        }
        if (currentItemStock > 0 && qty > currentItemStock) {
            addItemError.textContent = "Quantity exceeds available stock.";
            addItemError.classList.remove("hidden");
            return null;
        }

        currentSelectedTankIds = [];
        currentSelectedSerials = [];

        if (currentIsLpg) {
            if (!currentAvailableTanks || currentAvailableTanks.length === 0) {
                addItemError.textContent = "No available cylinders for this item.";
                addItemError.classList.remove("hidden");
                return null;
            }
            if (qty > currentAvailableTanks.length) {
                addItemError.textContent = "Not enough cylinders for the requested quantity.";
                addItemError.classList.remove("hidden");
                return null;
            }

            const selects = serialPickers.querySelectorAll(".serial-select");
            if (!selects.length) {
                addItemError.textContent = "Please select serial numbers.";
                addItemError.classList.remove("hidden");
                return null;
            }

            const chosen = [];
            const chosenSerials = [];

            for (const sel of selects) {
                const val = sel.value;
                if (!val) {
                    addItemError.textContent = "Please select all serial numbers.";
                    addItemError.classList.remove("hidden");
                    return null;
                }
                const id = parseInt(val, 10);
                if (chosen.includes(id)) {
                    addItemError.textContent = "Each cylinder must be unique. Remove duplicates.";
                    addItemError.classList.remove("hidden");
                    return null;
                }
                chosen.push(id);

                const t = currentAvailableTanks.find(x => x.id === id);
                chosenSerials.push(t ? t.serial : "");
            }

            if (chosen.length !== qty) {
                addItemError.textContent = "Number of serials must match quantity.";
                addItemError.classList.remove("hidden");
                return null;
            }

            currentSelectedTankIds = chosen;
            currentSelectedSerials = chosenSerials;
        }

        return qty;
    }

    if (btnAddOnly) {
        btnAddOnly.addEventListener("click", () => {
            const qty = validateAddItem();
            if (qty == null) return;
            addToCart(
                currentItemId,
                addItemName.value,
                addItemDescription.value,
                currentItemPrice,
                qty,
                currentItemType,
                currentIsLpg,
                currentSelectedTankIds,
                currentSelectedSerials
            );
            closeAddItemModal();
        });
    }

    if (btnAddAndCheckout) {
        btnAddAndCheckout.addEventListener("click", () => {
            const qty = validateAddItem();
            if (qty == null) return;
                                // inside btnAddAndCheckout click handler
                    addToCart(
                        currentItemId,
                        addItemName.value,
                        addItemDescription.value,   // description in 3rd param 
                        currentItemPrice,           // price in 4th param
                        qty,
                        currentItemType,
                        currentIsLpg,
                        currentSelectedTankIds,
                        currentSelectedSerials
                    );

            closeAddItemModal();
            openCartModal();
        });
    }

    // ========== EVENT WIRING ==========

    // Product cards → open Add-to-Cart modal
    document.querySelectorAll(".product-card").forEach(card => {
        card.addEventListener("click", () => {
            currentItemId    = parseInt(card.dataset.itemid, 10);
            const name       = card.dataset.brand;
            const description = card.dataset.description;
            currentItemPrice = parseFloat(card.dataset.price);
            currentItemStock = parseInt(card.dataset.stock, 10) || 0;
            currentItemType  = (card.dataset.itemtype || "").trim();
            const typeUpper  = currentItemType.toUpperCase();
            currentIsLpg     = typeUpper.indexOf("LPG") >= 0;

            addItemName.value  = name;
            addItemPrice.value = "₱" + currentItemPrice.toFixed(2);
            addItemStock.value = currentItemStock > 0 ? currentItemStock : "-";
            addItemDescription.value = description;

            currentAvailableTanks  = [];
            currentSelectedTankIds = [];
            currentSelectedSerials = [];

            if (currentIsLpg && getTanksUrl && serialSection && serialPickers) {
                serialSection.classList.remove("hidden");
                serialPickers.innerHTML =
                    `<div class="text-muted" style="font-size:0.8rem;">Loading cylinders...</div>`;
                const qty = parseInt(addItemQty.value, 10) || 1;
                loadTanksForItem(currentItemId, qty);
            } else if (serialSection && serialPickers) {
                serialSection.classList.add("hidden");
                serialPickers.innerHTML = "";
            }

            showAddItemModal();
        });
    });

    // Cart button
    if (btnOpenCart) {
        btnOpenCart.addEventListener("click", () => openCartModal());
    }

    // Close add-item modal
    if (btnCloseAddItem) btnCloseAddItem.addEventListener("click", closeAddItemModal);
    if (btnCancelAddItem) btnCancelAddItem.addEventListener("click", closeAddItemModal);

    if (addItemModal) {
        addItemModal.addEventListener("click", (e) => {
            if (e.target === addItemModal) closeAddItemModal();
        });
    }

    // Close cart modal
    if (btnCloseCart) btnCloseCart.addEventListener("click", closeCartModal);
    if (btnCancelCart) btnCancelCart.addEventListener("click", closeCartModal);

    if (cartModal) {
        cartModal.addEventListener("click", (e) => {
            if (e.target === cartModal) closeCartModal();
        });
    }

    // Cash change
    if (cashInput) {
        cashInput.addEventListener("input", () => {
            hideCartError();
            recomputeChange();
        });
    }

    // Checkout validation
    if (checkoutForm) {
        checkoutForm.addEventListener("submit", (e) => {
            if (cart.length === 0) {
                e.preventDefault();
                showCartError("Cart is empty.");
                return;
            }
            const total = parseFloat(grandTotalInput?.value || "0") || 0;
            const cash  = parseFloat(cashInput?.value      || "0") || 0;
            if (cash < total) {
                e.preventDefault();
                showCartError("Cash is not enough for this transaction.");
            }
        });
    }
};



/* ===========================
   REPORTS PAGE (no JS yet)
   =========================== */
Gasic.initReportsPage = function () {
    // currently walang special JS; placeholder lang
};

/* ===========================
   ARCHIVE PAGE (no JS)
   =========================== */
Gasic.initArchivePage = function () {
    // nothing for now
};
/* ===========================
   SUPPLIERS PAGE
   =========================== */
Gasic.initSuppliersPage = function () {
    const idInput        = document.getElementById("SupplierId");
    const nameInput      = document.getElementById("SupplierName");
    const contactInput   = document.getElementById("ContactPerson");
    const contactNoInput = document.getElementById("ContactNo");
    const addressInput   = document.getElementById("Address");
    const remarksInput   = document.getElementById("Remarks");
    const clearBtn       = document.getElementById("btnClearForm");

    // safety check – kung wala yung form, huwag mag-error sa ibang pages
    if (!nameInput || !idInput) return;

    function clearForm() {
        idInput.value        = "";
        nameInput.value      = "";
        contactInput.value   = "";
        contactNoInput.value = "";
        addressInput.value   = "";
        remarksInput.value   = "";
        nameInput.focus();
    }

    // Click row → load to form
    document.querySelectorAll(".supplier-row").forEach(row => {
        row.addEventListener("click", () => {
            idInput.value        = row.dataset.id || "";
            nameInput.value      = row.dataset.name || "";
            contactInput.value   = row.dataset.contact || "";
            contactNoInput.value = row.dataset.contactno || "";
            addressInput.value   = row.dataset.address || "";
            remarksInput.value   = row.dataset.remarks || "";
        });
    });

    // Clear button
    if (clearBtn) {
        clearBtn.addEventListener("click", clearForm);
    }
};

/* ========== INVENTORY PAGE (Product Modal + LPG logic) ========== */
document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("productModal");
    if (!modal) return; // hindi Inventory page, exit

    const openBtn       = document.getElementById("btnNewProduct");
    const closeBtn      = document.getElementById("btnCloseModal");

    const id            = document.getElementById("ItemId");
    const brand         = document.getElementById("BrandName");
    const nameBox       = document.getElementById("ItemName");
    const type          = document.getElementById("ItemType");
    const sup           = document.getElementById("SupplierId");
    const net           = document.getElementById("NetWeight");
    const stock         = document.getElementById("Stock");
    const unit          = document.getElementById("UnitPrice");
    const sell          = document.getElementById("SellingPrice");
    const desc          = document.getElementById("Description");
    const clearBtn      = document.getElementById("btnClearForm");
    const existingPhoto = document.getElementById("ExistingPhotoPath");
    const photoInput    = document.getElementById("Photo");

    const serialSection = document.getElementById("serialSection");
    const serialInputs  = document.getElementById("serialInputs");

    const lpgWrapper    = document.getElementById("lpgTanksWrapper");
    const tanksFrame    = document.getElementById("tanksFrame");

    function openModal()  { modal.classList.add("show"); }
    function closeModal() { modal.classList.remove("show"); }

    function clearForm() {
        if (!id) return;
        id.value       = "";
        brand.value    = "";
        nameBox.value  = "";
        type.value     = "";
        sup.value      = "";
        net.value      = "";
        stock.value    = "";
        unit.value     = "";
        sell.value     = "";
        desc.value     = "";
        if (existingPhoto) existingPhoto.value = "";
        if (photoInput) photoInput.value = "";

        if (serialSection) serialSection.style.display = "none";
        if (serialInputs) serialInputs.innerHTML = "";

        if (lpgWrapper) lpgWrapper.style.display = "none";
        if (tanksFrame) {
            tanksFrame.style.display = "none";
            tanksFrame.src = "";
        }
    }

    function isLpgCategory(val) {
        if (!val) return false;
        return val.toUpperCase() === "LPG";
    }

    function renderSerialInputsForNewLpg() {
        if (!serialInputs || !stock) return;
        serialInputs.innerHTML = "";
        const count = parseInt(stock.value || "0", 10);
        if (isNaN(count) || count <= 0) return;

        for (let i = 0; i < count; i++) {
            const row = document.createElement("div");
            row.className = "serial-row";

            const label = document.createElement("span");
            label.className = "serial-label";
            label.textContent = `Serial #${i + 1}`;

            const input = document.createElement("input");
            input.type = "text";
            input.name = "SerialNumbers";
            input.className = "form-control serial-input";
            input.placeholder = "Enter unique serial number";

            row.appendChild(label);
            row.appendChild(input);
            serialInputs.appendChild(row);
        }
    }

    function updateLpgUi() {
        if (!type) return;
        const currentType = type.value || "";

        if (isLpgCategory(currentType)) {
            if (!id || !id.value) {
                // NEW LPG
                if (serialSection) serialSection.style.display = "block";
                if (lpgWrapper) lpgWrapper.style.display = "none";
                if (tanksFrame) {
                    tanksFrame.style.display = "none";
                    tanksFrame.src = "";
                }
                renderSerialInputsForNewLpg();
            } else {
                // EXISTING LPG
                if (serialSection) serialSection.style.display = "none";
                if (serialInputs) serialInputs.innerHTML = "";

                if (lpgWrapper) lpgWrapper.style.display = "block";
                if (tanksFrame) {
                    tanksFrame.style.display = "block";
                    const url = "/Tanks?itemId=" + encodeURIComponent(id.value);
                    if (tanksFrame.src !== url) {
                        tanksFrame.src = url;
                    }
                }
            }
        } else {
            if (serialSection) serialSection.style.display = "none";
            if (serialInputs) serialInputs.innerHTML = "";
            if (lpgWrapper) lpgWrapper.style.display = "none";
            if (tanksFrame) {
                tanksFrame.style.display = "none";
                tanksFrame.src = "";
            }
        }
    }

    // Open empty form
    if (openBtn) {
        openBtn.addEventListener("click", () => {
            clearForm();
            updateLpgUi();
            openModal();
            if (brand) brand.focus();
        });
    }

    // Close modal (X)
    if (closeBtn) closeBtn.addEventListener("click", closeModal);

    // Close when clicking outside card
    modal.addEventListener("click", (e) => {
        if (e.target === modal) {
            closeModal();
        }
    });

    // Clear button inside modal
    if (clearBtn) {
        clearBtn.addEventListener("click", () => {
            clearForm();
            updateLpgUi();
            if (brand) brand.focus();
        });
    }

    // Category change (check if LPG)
    if (type) {
        type.addEventListener("change", () => {
            updateLpgUi();
        });
    }

    // Stock change = rebuild serial inputs if NEW LPG
    if (stock) {
        stock.addEventListener("input", () => {
            if (isLpgCategory(type.value) && (!id || !id.value)) {
                renderSerialInputsForNewLpg();
            }
        });
    }

    // CLICK ROW TO EDIT
    document.querySelectorAll(".inventory-row").forEach(row => {
        row.addEventListener("click", () => {
            if (!id) return;
            id.value        = row.dataset.id || "";
            nameBox.value   = row.dataset.name || "";
            brand.value     = row.dataset.brand || "";

            const cat = row.dataset.type || "";
            if (type) {
                // ensure existing option
                let found = false;
                for (let i = 0; i < type.options.length; i++) {
                    if (type.options[i].value === cat) { found = true; break; }
                }
                if (!found && cat) {
                    const opt = document.createElement("option");
                    opt.value = cat;
                    opt.textContent = cat;
                    type.appendChild(opt);
                }
                type.value = cat;
            }

            sup.value       = row.dataset.supplierId || "";
            net.value       = row.dataset.net || "";
            stock.value     = row.dataset.stock || "";
            unit.value      = row.dataset.unit || "";
            sell.value      = row.dataset.sell || "";
            desc.value      = row.dataset.desc || "";
            if (existingPhoto) existingPhoto.value = row.dataset.photo || "";
            if (photoInput) photoInput.value = "";

            updateLpgUi();
            openModal();
        });
    });

    // Initial state
    updateLpgUi();
});
window.Gasic = window.Gasic || {};

/* ===========================
   TANKS PAGE
   =========================== */
Gasic.initTanksPage = function () {
    const modal    = document.getElementById("tankModal");
    if (!modal) return; // hindi Tanks page

    const openBtn  = document.getElementById("btnNewTank");
    const closeBtn = document.getElementById("btnCloseModal");

    const id        = document.getElementById("TankId");
    const item      = document.getElementById("ItemId");
    const serial    = document.getElementById("SerialNumber");
    const status    = document.getElementById("Status");
    const net       = document.getElementById("NetWeightText");
    const supplier  = document.getElementById("SupplierId");
    const lastInsp  = document.getElementById("LastInspectionDate");
    const expiry    = document.getElementById("ExpiryDate");
    const batch     = document.getElementById("BatchNo");
    const damaged   = document.getElementById("IsDamaged");
    const dmgNotes  = document.getElementById("DamageNotes");
    const remarks   = document.getElementById("Remarks");
    const clearBtn  = document.getElementById("btnClearForm");

    function openModal() {
        modal.classList.remove("hidden");
        modal.classList.add("show");
        document.body.classList.add("modal-open");
    }

    function closeModal() {
        modal.classList.remove("show");
        modal.classList.add("hidden");
        document.body.classList.remove("modal-open");
    }

    function clearForm() {
        if (id)       id.value       = "";
        if (item)     item.value     = "";
        if (serial)   serial.value   = "";
        if (status)   status.value   = "IN_STOCK";
        if (net)      net.value      = "";
        if (supplier) supplier.value = "";
        if (lastInsp) lastInsp.value = "";
        if (expiry)   expiry.value   = "";
        if (batch)    batch.value    = "";
        if (damaged)  damaged.checked = false;
        if (dmgNotes) dmgNotes.value = "";
        if (remarks)  remarks.value  = "";
        if (item)     item.focus();
    }

    // Open empty form
    if (openBtn) {
        openBtn.addEventListener("click", () => {
            clearForm();
            openModal();
        });
    }

    // Close modal (X)
    if (closeBtn) {
        closeBtn.addEventListener("click", () => {
            closeModal();
        });
    }

    // Close when clicking outside card
    modal.addEventListener("click", (e) => {
        if (e.target === modal) {
            closeModal();
        }
    });

    // Clear button inside modal
    if (clearBtn) {
        clearBtn.addEventListener("click", () => {
            clearForm();
        });
    }

    // CLICK ROW TO EDIT
    document.querySelectorAll(".tank-row").forEach(row => {
        row.addEventListener("click", () => {
            if (id)       id.value       = row.dataset.id || "";
            if (item)     item.value     = row.dataset.itemid || "";
            if (serial)   serial.value   = row.dataset.serial || "";
            if (status)   status.value   = row.dataset.status || "IN_STOCK";
            if (net)      net.value      = row.dataset.netweight || "";
            if (supplier) supplier.value = row.dataset.supplierid || "";
            if (lastInsp) lastInsp.value = row.dataset.lastinspection || "";
            if (expiry)   expiry.value   = row.dataset.expiry || "";
            if (batch)    batch.value    = row.dataset.batch || "";
            if (remarks)  remarks.value  = row.dataset.remarks || "";
            if (dmgNotes) dmgNotes.value = row.dataset.damagenotes || "";
            if (damaged)  damaged.checked = (row.dataset.damaged === "true");

            openModal();
        });
    });
};
/* ===========================
   ITEM CATEGORY PAGE
   =========================== */
Gasic.initCategoryPage = function () {
    const modal       = document.getElementById("categoryModal");
    const openBtn     = document.getElementById("btnNewCategory");
    const closeBtn    = document.getElementById("btnCloseCategoryModal");
    const clearBtn    = document.getElementById("btnClearCategory");

    const idInput     = document.getElementById("CategoryId");
    const nameInput   = document.getElementById("CategoryName");
    const descInput   = document.getElementById("CategoryDescription");

    const searchInput = document.getElementById("categorySearch");
    const rows        = document.querySelectorAll(".category-row");

    if (!modal) return; // hindi ito Category page

    function openModal() {
        modal.classList.add("show");
    }

    function closeModal() {
        modal.classList.remove("show");
    }

    function clearForm() {
        if (idInput)   idInput.value   = "";
        if (nameInput) nameInput.value = "";
        if (descInput) descInput.value = "";
    }

    // NEW CATEGORY
    if (openBtn) {
        openBtn.addEventListener("click", () => {
            clearForm();
            openModal();
            if (nameInput) nameInput.focus();
        });
    }

    // CLOSE MODAL
    if (closeBtn) {
        closeBtn.addEventListener("click", closeModal);
    }

    modal.addEventListener("click", (e) => {
        if (e.target === modal) {
            closeModal();
        }
    });

    // CLEAR
    if (clearBtn) {
        clearBtn.addEventListener("click", () => {
            clearForm();
            if (nameInput) nameInput.focus();
        });
    }

    // EDIT BUTTON
    document.querySelectorAll(".btn-edit-category").forEach(btn => {
        btn.addEventListener("click", (e) => {
            e.stopPropagation();
            const row = btn.closest(".category-row");
            if (!row) return;

            if (idInput)   idInput.value   = row.dataset.id   || "";
            if (nameInput) nameInput.value = row.dataset.name || "";
            if (descInput) descInput.value = row.dataset.desc || "";

            openModal();
            if (nameInput) nameInput.focus();
        });
    });

    // CLICK ROW PARA EDIT
    rows.forEach(row => {
        row.addEventListener("click", () => {
            if (idInput)   idInput.value   = row.dataset.id   || "";
            if (nameInput) nameInput.value = row.dataset.name || "";
            if (descInput) descInput.value = row.dataset.desc || "";

            openModal();
            if (nameInput) nameInput.focus();
        });
    });

    // ✅ LIVE SEARCH – name starts with letters habang nagta-type
    if (searchInput) {
        searchInput.addEventListener("input", () => {
            const term = searchInput.value.trim().toLowerCase();

            rows.forEach(row => {
                const name = (row.dataset.name || "").toLowerCase();

                if (!term) {
                    // walang search → lahat visible
                    row.style.display = "";
                } else if (name.startsWith(term)) {
                    row.style.display = "";
                } else {
                    row.style.display = "none";
                }
            });
        });
    }
};

/* ===========================
   REPORTS PAGE (optional)
   =========================== */
Gasic.initReportsPage = function () {
    // currently walang extra JS logic needed for Reports.
    // Dito mo pwede ilagay in future:
    // - auto-submit on date change
    // - keyboard shortcuts, etc.
};
Gasic.initTanksArchivePage = function () {
    // Future enhancement for Tanks Archive page
};
// Make sure Gasic exists
window.Gasic = window.Gasic || {};

// GLOBAL LIVE SEARCH – reusable sa lahat ng pages
Gasic.initGlobalLiveSearch = function () {
    const inputs = document.querySelectorAll(".js-live-search");
    if (!inputs.length) return;

    inputs.forEach(input => {
        const selector = input.dataset.target; // e.g. ".inventory-row"
        if (!selector) return;

        let items = Array.from(document.querySelectorAll(selector));
        if (!items.length) return;

        const mode = (input.dataset.mode || "contains").toLowerCase(); 
        // "starts" or "contains"

        function applyFilter() {
            const term = (input.value || "").trim().toLowerCase();

            items.forEach(el => {
                const sourceText =
                    (el.dataset.search || el.textContent || "").toLowerCase();

                let match = false;
                if (!term) {
                    match = true; // walang search => show all
                } else if (mode === "starts") {
                    match = sourceText.startsWith(term);
                } else {
                    match = sourceText.indexOf(term) !== -1;
                }

                el.style.display = match ? "" : "none";
            });
        }

        // habang nagta-type
        input.addEventListener("input", applyFilter);

        // kung may initial value (galing server), apply agad
        if (input.value && input.value.trim() !== "") {
            applyFilter();
        }
    });
};

window.Gasic = window.Gasic || {};
var Gasic = Gasic || {};

Gasic.initUsersPage = function () {
    const modal = document.getElementById("userModal");
    const openBtn = document.getElementById("btnNewUser");
    const closeBtn = document.getElementById("btnCloseModal");
    const clearBtn = document.getElementById("btnClearUserForm");

    const idInput = document.getElementById("UserId");
    const usernameInput = document.getElementById("Username");
    const firstNameInput = document.getElementById("FirstName");
    const lastNameInput = document.getElementById("LastName");
    const passwordInput = document.getElementById("Password");
    const confirmPasswordInput = document.getElementById("ConfirmPassword");

    const rows = document.querySelectorAll(".user-row");

    if (!modal) return; // Ensure we're on the users page

    // Open the modal
    function openModal() {
        modal.classList.remove("hidden");
    }

    // Close the modal
    function closeModal() {
        modal.classList.add("hidden");
    }

    // Clear the form fields
    function clearForm() {
        idInput.value = "";
        usernameInput.value = "";
        firstNameInput.value = "";
        lastNameInput.value = "";
        passwordInput.value = "";
        confirmPasswordInput.value = "";
    }

    // Add new user functionality
    if (openBtn) {
        openBtn.addEventListener("click", function () {
            clearForm();
            openModal();
        });
    }

    // Close the modal when clicking on the close button
    if (closeBtn) {
        closeBtn.addEventListener("click", closeModal);
    }

    // Close modal when clicking outside
    modal.addEventListener("click", (e) => {
        if (e.target === modal) {
            closeModal();
        }
    });

    // Clear form functionality
    if (clearBtn) {
        clearBtn.addEventListener("click", clearForm);
    }

    // Edit user functionality
    rows.forEach(row => {
        row.addEventListener("click", function () {
            const userId = row.dataset.id;
            const username = row.dataset.username;
            const firstName = row.dataset.firstname;
            const lastName = row.dataset.lastname;

            idInput.value = userId;
            usernameInput.value = username;
            firstNameInput.value = firstName;
            lastNameInput.value = lastName;

            openModal();
        });
    });
};




