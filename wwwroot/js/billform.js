// Giỏ hàng tạo/sửa phiếu bán hàng - JS thuần
(function () {
    const drinks = window.DRINKS || [];
    const existing = window.EXISTING || [];
    const isEdit = !!window.BILL_ID;
    const saveUrl = window.SAVE_URL;
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    const fmt = n => n.toLocaleString('vi-VN') + 'đ';

    // cart: drinkId -> { qty, note }
    let cart = {};
    existing.forEach(it => {
        cart[it.drinkId] = { qty: it.quantity, note: it.note || '' };
    });

    // Danh sách đồ uống nhóm theo loại
    const wrap = document.getElementById('drinkList');
    let html = '';
    let lastCat = null;
    drinks.forEach(d => {
        if (d.categoryName !== lastCat) {
            html += `<h6 class="mt-3 mb-2 text-primary">${d.categoryName}</h6>`;
            lastCat = d.categoryName;
        }
        html += `<button type="button" class="btn btn-outline-secondary btn-sm m-1" onclick="addDrink(${d.id})">
            ${d.name} <b>${fmt(d.price)}</b></button>`;
    });
    wrap.innerHTML = html;

    window.addDrink = function (id) {
        if (!cart[id]) {
            const d = drinks.find(x => x.id === id);
            cart[id] = { qty: 1, note: '' };
        } else cart[id].qty++;
        renderCart();
    };

    function renderCart() {
        const tb = document.getElementById('cartBody');
        let total = 0, html = '';
        Object.keys(cart).forEach(id => {
            const d = drinks.find(x => x.id == id) || existing.find(x => x.drinkId == id);
            const it = cart[id];
            const price = d.price;
            const line = price * it.qty;
            total += line;
            html += `<tr>
                <td>${d.name}</td>
                <td><input type="number" min="1" value="${it.qty}" style="width:70px" onchange="setQty(${id}, this.value)"></td>
                <td>${fmt(price)}</td>
                <td><input class="form-control form-control-sm" value="${it.note || ''}" onchange="setNote(${id}, this.value)" placeholder="Ghi chú"></td>
                <td>${fmt(line)}</td>
                <td><button class="btn btn-sm btn-danger" onclick="delItem(${id})">X</button></td>
            </tr>`;
        });
        tb.innerHTML = html || '<tr><td colspan="6" class="text-muted">Giỏ hàng trống</td></tr>';
        document.getElementById('total').innerText = fmt(total);
    }

    window.setQty = function (id, v) {
        v = parseInt(v);
        if (v <= 0) delete cart[id]; else cart[id].qty = v;
        renderCart();
    };
    window.setNote = function (id, v) { cart[id].note = v; };
    window.delItem = function (id) { delete cart[id]; renderCart(); };

    function submit(payNow) {
        const items = Object.keys(cart).map(id => ({ drinkId: parseInt(id), quantity: cart[id].qty, note: cart[id].note }));
        const cardSel = document.getElementById('cardId');
        fetch(saveUrl, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ items, cardId: cardSel.value ? parseInt(cardSel.value) : null, payNow })
        }).then(r => r.json()).then(res => {
            if (res.ok) {
                alert((payNow ? 'Thanh toán' : 'Lưu phiếu') + ' thành công: ' + res.code + ' - ' + fmt(res.total));
                location.href = '/Bills/Details/' + res.id;
            } else {
                alert(res.message || 'Có lỗi xảy ra');
            }
        }).catch(() => alert('Lỗi kết nối server'));
    }

    document.getElementById('btnSave').onclick = () => submit(false);
    document.getElementById('btnPay').onclick = () => {
        if (Object.keys(cart).length === 0) { alert('Giỏ hàng trống'); return; }
        submit(true);
    };
    renderCart();
})();
