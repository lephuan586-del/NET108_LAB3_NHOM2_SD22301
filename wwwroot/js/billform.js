// Giỏ hàng tạo/sửa phiếu bán hàng - JS thuần (UC05, UC21-UC24)
(function () {
    const drinks = window.DRINKS || [];
    const categories = window.CATEGORIES || [];
    const existing = window.EXISTING || [];
    const saveUrl = window.SAVE_URL;
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    const fmt = n => n.toLocaleString('vi-VN') + 'đ';
    const norm = s => (s || '').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/\s+/g, '');
    const SUGAR = [0, 30, 50, 70, 100];
    const ICE = ['NONE', 'LESS', 'NORMAL', 'MORE'];
    const ICE_LABEL = { NONE: 'Không đá', LESS: 'Ít đá', NORMAL: 'Vừa', MORE: 'Nhiều đá' };

    // cart key = drinkId|sugar|ice -> {drinkId, qty, note, sugar, ice}
    let cart = {};
    existing.forEach(it => {
        const key = `${it.drinkId}|${it.sugarLevel ?? 100}|${it.iceLevel ?? 'NORMAL'}`;
        cart[key] = { drinkId: it.drinkId, qty: it.quantity, note: it.note || '', sugar: it.sugarLevel ?? 100, ice: it.iceLevel ?? 'NORMAL' };
    });

    let member = window.MEMBER || null; // {id, code, fullName, points}
    let activeCat = 0; // 0 = tất cả
    let keyword = '';

    // ===== Danh sách đồ uống (UC21 tìm nhanh + UC22 lọc loại) =====
    function renderDrinks() {
        const wrap = document.getElementById('drinkList');
        const kw = norm(keyword);
        let html = '', lastCat = null, shown = 0;
        drinks.forEach(d => {
            if (activeCat && d.categoryId !== activeCat) return;
            if (kw && !norm(d.name).includes(kw)) return;
            shown++;
            if (d.categoryName !== lastCat) {
                html += `<div class="drink-cat-head">${d.categoryName}</div>`;
                lastCat = d.categoryName;
            }
            html += `<button type="button" class="drink-tile" onclick="addDrink(${d.id})">
                ${d.image ? `<img src="/${d.image}" alt="" loading="lazy">` : '<div style="height:74px"></div>'}
                <span class="dt-name">${d.name}</span><span class="dt-price">${fmt(d.price)}</span></button>`;
        });
        if (shown === 0) {
            html = activeCat && !kw ? '<p class="text-muted">Loại này chưa có đồ uống</p>' : '<p class="text-muted">Không tìm thấy đồ uống</p>';
        }
        wrap.innerHTML = html;
    }

    // Nút loại
    const catWrap = document.getElementById('catFilter');
    let catHtml = `<button type="button" class="btn btn-sm btn-dark m-1" data-cat="0">Tất cả</button>`;
    categories.forEach(c => { catHtml += `<button type="button" class="btn btn-sm btn-outline-dark m-1" data-cat="${c.id}">${c.name}</button>`; });
    catWrap.innerHTML = catHtml;
    catWrap.addEventListener('click', e => {
        const b = e.target.closest('button[data-cat]');
        if (!b) return;
        activeCat = parseInt(b.dataset.cat);
        catWrap.querySelectorAll('button').forEach(x => x.className = 'btn btn-sm btn-outline-dark m-1');
        b.className = 'btn btn-sm btn-dark m-1';
        renderDrinks();
    });

    document.getElementById('drinkSearch').addEventListener('input', e => { keyword = e.target.value; renderDrinks(); });

    // ===== Giỏ hàng =====
    window.addDrink = function (id) {
        const key = `${id}|100|NORMAL`;
        if (!cart[key]) {
            const d = drinks.find(x => x.id === id);
            cart[key] = { drinkId: id, qty: 1, note: '', sugar: 100, ice: 'NORMAL', name: d.name, price: d.price };
        } else cart[key].qty++;
        renderCart();
    };

    function drinkInfo(id) {
        return drinks.find(x => x.id == id) || (existing.find(x => x.drinkId == id) || {});
    }

    function renderCart() {
        const tb = document.getElementById('cartBody');
        let subtotal = 0, html = '';
        Object.keys(cart).forEach(key => {
            const it = cart[key];
            const d = drinkInfo(it.drinkId);
            const price = d.price || 0;
            const line = price * it.qty;
            subtotal += line;
            const sugarOpts = SUGAR.map(s => `<option value="${s}" ${s == it.sugar ? 'selected' : ''}>${s}%</option>`).join('');
            const iceOpts = ICE.map(i => `<option value="${i}" ${i == it.ice ? 'selected' : ''}>${ICE_LABEL[i]}</option>`).join('');
            html += `<tr data-key="${key}">
                <td>${d.name || it.drinkId}<br><small class="text-muted">${it.sugar}% - ${ICE_LABEL[it.ice] || it.ice}</small></td>
                <td><input type="number" min="1" value="${it.qty}" style="width:70px" onchange="setQty('${key}', this.value)"></td>
                <td>${fmt(price)}</td>
                <td>
                    <select class="form-select form-select-sm mb-1" onchange="changeOpt('${key}','sugar',this.value)">${sugarOpts}</select>
                    <select class="form-select form-select-sm mb-1" onchange="changeOpt('${key}','ice',this.value)">${iceOpts}</select>
                    <input class="form-control form-control-sm" value="${it.note || ''}" onchange="setNote('${key}', this.value)" placeholder="Ghi chú">
                </td>
                <td>${fmt(line)}</td>
                <td><button class="btn btn-sm btn-danger" onclick="delItem('${key}')">X</button></td>
            </tr>`;
        });
        tb.innerHTML = html || '<tr><td colspan="6" class="text-muted">Giỏ hàng trống</td></tr>';
        document.getElementById('subtotal').innerText = fmt(subtotal);
        calcTotal();
    }

    window.setQty = function (key, v) {
        v = parseInt(v);
        if (v <= 0) delete cart[key]; else cart[key].qty = v;
        renderCart();
    };
    window.setNote = function (key, v) { cart[key].note = v; };
    window.delItem = function (key) { delete cart[key]; renderCart(); };
    // UC23: đổi đường/đá -> tách dòng riêng
    window.changeOpt = function (key, field, value) {
        const it = cart[key];
        delete cart[key];
        it[field] = field === 'sugar' ? parseInt(value) : value;
        const newKey = `${it.drinkId}|${it.sugar}|${it.ice}`;
        if (cart[newKey]) cart[newKey].qty += it.qty;
        else cart[newKey] = it;
        renderCart();
    };

    // ===== Hội viên =====
    window.attachMember = function () {
        const key = document.getElementById('memberKey').value.trim();
        if (!key) { alert('Nhập SĐT hoặc mã hội viên'); return; }
        fetch('/Members/LookupJson?key=' + encodeURIComponent(key))
            .then(r => r.json()).then(res => {
                if (res.ok) {
                    member = res.member;
                    renderMember();
                } else {
                    alert(res.message);
                    if (res.locked) member = null;
                }
            });
    };
    window.detachMember = function () { member = null; renderMember(); };
    window.openRegister = function () { window.open('/Members/Register', '_blank'); };

    function renderMember() {
        const box = document.getElementById('memberInfo');
        const pts = document.getElementById('pointsUsed');
        if (member) {
            box.innerHTML = `<span class="badge bg-success">${member.fullName} - ${member.code} (${member.points} điểm)</span>
                <button type="button" class="btn btn-sm btn-outline-danger" onclick="detachMember()">Bỏ</button>`;
            pts.disabled = false;
            pts.max = member.points;
        } else {
            box.innerHTML = '<span class="text-muted">Khách vãng lai</span>';
            pts.disabled = true; pts.value = 0;
        }
        calcTotal();
    }

    // ===== Tính tổng (gợi ý client, server tính lại) =====
    function cartSubtotal() {
        let s = 0;
        Object.keys(cart).forEach(key => {
            const it = cart[key];
            const d = drinkInfo(it.drinkId);
            s += (d.price || 0) * it.qty;
        });
        return s;
    }
    function calcTotal() {
        const sub = cartSubtotal();
        // hiển thị đơn giản: server sẽ trừ KM/điểm; ở đây chỉ trừ điểm ước tính
        const pts = member ? (parseInt(document.getElementById('pointsUsed').value) || 0) : 0;
        const rule = window.POINT_RULE;
        const est = sub - (rule ? pts * rule.pointValue : 0);
        document.getElementById('total').innerText = fmt(Math.max(est, 0));
        document.getElementById('totalNote').innerText = '(chưa gồm khuyến mãi - server tính chính xác)';
    }
    document.getElementById('pointsUsed').addEventListener('input', calcTotal);

    // ===== Thanh toán modal (UC24) =====
    const payModalEl = document.getElementById('payModal');
    let payModal = null;
    function getPayModal() {
        if (!payModal && payModalEl && window.bootstrap) payModal = new bootstrap.Modal(payModalEl);
        return payModal;
    }

    function payload(payNow, pay) {
        const items = Object.keys(cart).map(key => {
            const it = cart[key];
            return { drinkId: it.drinkId, quantity: it.qty, note: it.note, sugarLevel: it.sugar, iceLevel: it.ice };
        });
        const cardSel = document.getElementById('cardId');
        const pts = member ? (parseInt(document.getElementById('pointsUsed').value) || 0) : 0;
        return {
            items, cardId: cardSel.value ? parseInt(cardSel.value) : null,
            payNow, memberId: member ? member.id : null, pointsUsed: pts,
            paymentMethod: pay ? pay.method : null,
            cashReceived: pay && pay.method === 'CASH' ? pay.cash : null,
            confirmReceived: pay ? pay.confirm : false
        };
    }

    function doSubmit(payNow, pay) {
        fetch(saveUrl, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(payload(payNow, pay))
        }).then(r => r.json()).then(res => {
            if (res.ok) {
                alert((payNow ? 'Thanh toán' : 'Lưu phiếu') + ' thành công: ' + res.code + ' - ' + fmt(res.total));
                location.href = '/Bills/Details/' + res.id;
            } else {
                alert(res.message || 'Có lỗi xảy ra');
            }
        }).catch(() => alert('Lỗi kết nối server'));
    }

    // hiển thị tiền thừa / yêu cầu tick nhận tiền
    function onPayMethodChange() {
        const m = document.querySelector('input[name="payMethod"]:checked');
        const cashWrap = document.getElementById('cashWrap');
        const confirmWrap = document.getElementById('confirmWrap');
        const changeBox = document.getElementById('changeBox');
        if (!m) { cashWrap.style.display = 'none'; confirmWrap.style.display = 'none'; return; }
        if (m.value === 'CASH') {
            cashWrap.style.display = 'block'; confirmWrap.style.display = 'none';
            const total = cartSubtotal();
            const cash = parseInt(document.getElementById('cashInput').value) || 0;
            changeBox.innerText = cash >= total ? 'Tiền thừa: ' + fmt(cash - total) : 'Tiền khách đưa chưa đủ';
        } else {
            cashWrap.style.display = 'none'; confirmWrap.style.display = 'block';
        }
    }
    document.querySelectorAll('input[name="payMethod"]').forEach(r => r.addEventListener('change', onPayMethodChange));
    const cashInput = document.getElementById('cashInput');
    if (cashInput) cashInput.addEventListener('input', onPayMethodChange);

    document.getElementById('btnSave').onclick = () => {
        if (Object.keys(cart).length === 0) { alert('Giỏ hàng trống'); return; }
        doSubmit(false, null);
    };
    const btnPay = document.getElementById('btnPay');
    if (btnPay) btnPay.onclick = () => {
        if (Object.keys(cart).length === 0) { alert('Giỏ hàng trống'); return; }
        const m = getPayModal(); if (m) m.show();
    };
    document.getElementById('btnConfirmPay').onclick = () => {
        const m = document.querySelector('input[name="payMethod"]:checked');
        if (!m) { alert('Vui lòng chọn phương thức thanh toán'); return; }
        let cash = null, confirm = false;
        if (m.value === 'CASH') {
            cash = parseInt(cashInput.value);
            if (!cash || cash < cartSubtotal()) { alert('Tiền khách đưa phải >= tổng tiền'); return; }
        } else {
            confirm = document.getElementById('confirmReceived').checked;
            if (!confirm) { alert('Vui lòng xác nhận đã nhận tiền'); return; }
        }
        const m2 = getPayModal(); if (m2) m2.hide();
        doSubmit(true, { method: m.value, cash, confirm });
    };

    renderDrinks();
    renderCart();
    renderMember();
})();
