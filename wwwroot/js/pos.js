/* DoMixi POS - màn hình bán hàng (vanilla JS, state tập trung) */
(function () {
    'use strict';

    // ---------- Dữ liệu từ server ----------
    const DRINKS = window.DRINKS || [];
    const CATEGORIES = window.CATEGORIES || [];
    const EXISTING = window.EXISTING || [];
    const MEMBER0 = window.MEMBER || null;
    const RULE = window.POINT_RULE || null;
    const SAVE_URL = window.SAVE_URL;
    const TOKEN = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    const IS_EDIT = !!window.IS_EDIT;
    const CATS_ENDPOINT = '/Bills/CategoriesJson'; // nếu không có sẽ fallback CATEGORIES

    const SUGAR_OPTS = [0, 30, 50, 70, 100];
    const ICE_OPTS = [['NONE', 'Không đá'], ['LESS', 'Ít đá'], ['NORMAL', 'Vừa'], ['MORE', 'Nhiều đá']];
    const MAX_QTY_PER_LINE = 99;
    const MAX_TOTAL_QTY = 500;
    const CAT_COLORS = ['#E9C9A0', '#D8BBA6', '#CFDCC4', '#E7C4CB', '#C9DDEB', '#F2DE9B'];
    const fmt = n => new Intl.NumberFormat('vi-VN').format(n || 0) + ' ₫';
    const strip = s => (s || '').normalize('NFD').replace(/[̀-ͯ]/g, '')
        .replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase().replace(/\s+/g, ' ').trim();
    const esc = s => { const d = document.createElement('div'); d.textContent = s == null ? '' : s; return d.innerHTML; };

    // ---------- State ----------
    const S = {
        lines: [],            // {key,drinkId,name,price,qty,note,sugar,ice}
        member: MEMBER0,      // {id,code,fullName,phone,points}
        cardId: window.INITIAL_CARD_ID ?? null,
        pointsUsed: window.INITIAL_POINTS_USED || 0,
        cat: 0,               // 0 = tất cả
        query: '',
        preview: { subtotal: 0, discount: 0, promoName: null, pointsValue: 0, total: 0, maxPoints: 0 },
        previewTimer: null,
        selIdx: -1,
        payMethod: 'CASH',
        cash: 0,
        paying: false
    };

    // ---------- DOM refs ----------
    const $ = id => document.getElementById(id);
    const linesEl = $('posLines'), searchEl = $('drinkSearch'), catEl = $('catFilter');
    const memberBox = $('memberBox'), cardBox = $('cardBox');
    const subEl = $('posSubtotal'), discEl = $('posDiscount'), ptsEl = $('posPoints'), totalEl = $('posTotal'), totalNote = $('posTotalNote');
    const btnSave = $('btnSave'), btnPay = $('btnPay'), btnClear = $('btnClear');
    const badgeEl = $('cartBadge'), cartToggle = $('cartToggle');
    const drinksGrid = $('drinkGrid'), countEl = $('drinkCount');

    // ---------- Khởi tạo giỏ từ EXISTING ----------
    EXISTING.forEach(it => addLine({ drinkId: it.drinkId, qty: it.quantity, note: it.note || '', sugar: it.sugarLevel ?? 100, ice: it.iceLevel ?? 'NORMAL' }, it.name, it.price));

    function drinkById(id) { return DRINKS.find(d => d.id === id); }
    function lineKey(drinkId, sugar, ice, note) { return [drinkId, sugar ?? 100, ice ?? 'NORMAL', (note || '').trim().toLowerCase()].join('|'); }

    function addLine(item, name, price) {
        if (!Number.isFinite(item.drinkId)) { console.error('addLine: drinkId không hợp lệ', item); return null; }
        const d = drinkById(item.drinkId);
        const dr = d || { name: name || `#${item.drinkId}`, price: price || 0 };
        const key = lineKey(item.drinkId, item.sugar, item.ice, item.note);
        const ex = S.lines.find(l => l.key === key);
        if (ex) { ex.qty += item.qty || 1; }
        else {
            S.lines.push({ key, drinkId: item.drinkId, name: dr.name, price: dr.price, qty: item.qty || 1, note: item.note || '', sugar: item.sugar ?? 100, ice: item.ice ?? 'NORMAL' });
        }
        schedulePreview(); renderCart(); renderMenu();
        return key;
    }

    function subtotal() { return S.lines.reduce((a, l) => a + l.qty * l.price, 0); }

    // ---------- Preview tổng tiền (server) ----------
    function schedulePreview() {
        clearTimeout(S.previewTimer);
        S.previewTimer = setTimeout(fetchPreview, 250);
    }
    async function fetchPreview(isRetry = false) {
        if (!S.lines.length) {
            S.preview = { subtotal: 0, discount: 0, promoName: null, pointsValue: 0, total: 0, maxPoints: 0 };
            if (S.pointsUsed > 0) {
                S.pointsUsed = 0;
                const ptsInput = $('pointsUsed'); if (ptsInput) ptsInput.value = 0;
                const chk = $('usePoints'); if (chk) chk.checked = false;
            }
            renderPointsBox();
            renderTotals();
            return;
        }
        try {
            const body = {
                items: S.lines.map(l => ({ drinkId: l.drinkId, quantity: l.qty, note: l.note || null, sugarLevel: l.sugar, iceLevel: l.ice })),
                cardId: S.cardId, memberId: S.member?.id || null, pointsUsed: S.pointsUsed,
                payNow: false
            };
            const r = await fetch('/Bills/Preview', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': TOKEN },
                body: JSON.stringify(body)
            });
            const j = await r.json();
            if (j.ok) {
                S.preview = { subtotal: j.subtotal, discount: j.discount, promoName: j.promoName, pointsValue: j.pointsValue, total: j.total, maxPoints: j.maxPoints ?? 0 };
                if (S.pointsUsed > 0 && (!S.member || S.pointsUsed > S.preview.maxPoints)) {
                    const minPts = RULE?.minRedeemPts || 0;
                    const newPts = (!S.member || S.preview.maxPoints < minPts) ? 0 : S.preview.maxPoints;
                    S.pointsUsed = newPts;
                    const ptsInput = $('pointsUsed'); if (ptsInput) ptsInput.value = newPts;
                    if (newPts === 0) {
                        const chk = $('usePoints'); if (chk) chk.checked = false;
                    }
                    toast('Điểm dùng đã được điều chỉnh theo giá trị đơn mới', false);
                    if (!isRetry) {
                        return fetchPreview(true);
                    }
                }
                renderPointsBox();
                const hintEl = $('pointsHint');
                if (hintEl) {
                    if (j.pointError) {
                        hintEl.textContent = j.pointError;
                        hintEl.classList.remove('text-muted');
                        hintEl.classList.add('text-danger');
                    } else {
                        hintEl.textContent = RULE ? `Tối thiểu ${RULE.minRedeemPts} điểm · tối đa ${RULE.maxRedeemPct}% đơn · 1 điểm = ${fmt(RULE.pointValue)}` : '';
                        hintEl.classList.remove('text-danger');
                        hintEl.classList.add('text-muted');
                    }
                }
            } else {
                S.preview = { subtotal: subtotal(), discount: 0, promoName: null, pointsValue: 0, total: subtotal(), maxPoints: 0 };
                if (j.message) toast(j.message, true);
            }
        } catch (e) {
            // mất mạng: hiển thị tạm tính, giữ giỏ
            S.preview = { subtotal: subtotal(), discount: 0, promoName: null, pointsValue: 0, total: subtotal(), maxPoints: 0 };
        }
        renderTotals();
    }

    function renderTotals() {
        const p = S.preview;
        subEl.textContent = fmt(p.subtotal);
        discEl.textContent = p.discount > 0 ? `-${fmt(p.discount)}${p.promoName ? ' · ' + p.promoName : ''}` : '—';
        discEl.parentElement.style.display = p.discount > 0 ? '' : 'none';
        const showPts = S.member && S.pointsUsed > 0 && p.pointsValue > 0;
        ptsEl.textContent = showPts ? `-${fmt(p.pointsValue)} (${S.pointsUsed} điểm)` : '—';
        ptsEl.parentElement.style.display = showPts ? '' : 'none';
        totalEl.textContent = fmt(p.total);
        const n = S.lines.reduce((a, l) => a + l.qty, 0);
        totalNote.textContent = n ? `${n} món` : '';
        btnPay.disabled = !S.lines.length || S.paying;
        if (btnPay && !IS_EDIT) btnPay.innerHTML = `THU TIỀN ${fmt(p.total)}`;
        const tb = $('cartBadge'); if (tb) tb.textContent = n;
        if (cartToggle) { cartToggle.innerHTML = `<i class="bi bi-receipt"></i> Phiếu (${n}) · ${fmt(p.total)}`; cartToggle.classList.toggle('show', n > 0); }
        saveDraft();
    }

    // ---------- Render giỏ ----------
    function renderCart() {
        if (!S.lines.length) {
            linesEl.innerHTML = `<div class="pos-empty"><i class="bi bi-cup-hot"></i><p>Chưa có món nào.<br/><small>Chạm vào đồ uống để thêm vào phiếu</small></p></div>`;
        } else {
            linesEl.innerHTML = S.lines.map((l, i) => `
                <div class="pos-line ${i === S.selIdx ? 'sel' : ''}" data-i="${i}">
                    <div class="d-flex justify-content-between align-items-start">
                        <div style="min-width:0">
                            <div class="ln-name">${esc(l.name)}</div>
                            <div class="ln-opt">${l.sugar}% đường · ${ICE_OPTS.find(x=>x[0]===l.ice)?.[1] || l.ice}${l.note ? ' · ' + esc(l.note) : ''}</div>
                        </div>
                        <div class="text-end" style="flex-shrink:0">
                            <div style="font-weight:800">${fmt(l.qty * l.price)}</div>
                            <div class="text-muted" style="font-size:.7rem">${fmt(l.price)} / ly</div>
                        </div>
                    </div>
                    <div class="d-flex align-items-center justify-content-between mt-1">
                        <div class="pos-qty">
                            <button data-act="dec" data-i="${i}">−</button><span>${l.qty}</span><button data-act="inc" data-i="${i}">+</button>
                        </div>
                        <div>
                            <button class="stf-icon-btn" data-act="edit" data-i="${i}" title="Tùy chọn"><i class="bi bi-pencil"></i></button>
                            <button class="stf-icon-btn" data-act="del" data-i="${i}" title="Xóa"><i class="bi bi-trash"></i></button>
                        </div>
                    </div>
                </div>`).join('');
        }
        renderTotals();
    }

    linesEl.addEventListener('click', e => {
        const b = e.target.closest('[data-act]'); if (!b) return;
        const i = +b.dataset.i, l = S.lines[i]; if (!l) return;
        const act = b.dataset.act;
        if (act === 'inc') {
            if (l.qty >= 99) { toast('Số lượng mỗi món tối đa 99', true); return; }
            const totalQty = S.lines.reduce((a, x) => a + x.qty, 0);
            if (totalQty >= 500) { toast('Tổng số lượng tối đa 500 món/phiếu', true); return; }
            l.qty++;
            schedulePreview();
        }
        else if (act === 'dec') { l.qty--; if (l.qty <= 0) removeLine(i, true); else schedulePreview(); }
        else if (act === 'del') removeLine(i, true);
        else if (act === 'edit') openOptionModal(l);
        renderCart(); renderMenu();
    });

    let undoLine = null, undoTimer = null;
    function removeLine(i, undoable) {
        const l = S.lines[i];
        S.lines.splice(i, 1);
        if (undoable && l) {
            undoLine = l;
            clearTimeout(undoTimer);
            undoTimer = setTimeout(() => { undoLine = null; }, 4000);
            toast(`Đã xóa ${l.name}`, false, 'Hoàn tác', () => { S.lines.push(l); renderCart(); renderMenu(); schedulePreview(); });
        }
        S.selIdx = -1;
        schedulePreview();
    }

    // ---------- Render thực đơn ----------
    // Khớp theo TỪNG TỪ (AND), không dấu, không phân biệt hoa thường
    function matchQuery(name, q) {
        if (!q) return true;
        const hay = ' ' + strip(name) + ' ';
        return q.split(' ').every(w => hay.includes(' ' + w));
    }
    function allMatches() {
        const q = strip(S.query.trim());
        return DRINKS.filter(d => matchQuery(d.name, q));
    }
    function filteredDrinks() {
        const q = strip(S.query.trim());
        return DRINKS.filter(d => {
            if (d.active === false) return false;
            if (S.cat !== 0 && d.categoryId !== S.cat) return false;
            return matchQuery(d.name, q);
        });
    }

    function qtyInCart(drinkId, sugar = 100, ice = 'NORMAL') {
        // badge tổng số ly của món (mọi tùy chọn)
        return S.lines.filter(l => l.drinkId === drinkId).reduce((a, l) => a + l.qty, 0);
    }

    function renderMenu() {
        const list = filteredDrinks();
        countEl.textContent = list.length ? `${list.length} món` : '';
        if (!list.length) {
            const q = strip(S.query.trim());
            const catName = S.cat !== 0 ? (CATEGORIES.find(c => c.id === S.cat)?.name || 'danh mục này') : null;
            if (q && catName && allMatches().length) {
                drinksGrid.innerHTML = `<div class="ad-empty" style="grid-column:1/-1"><i class="bi bi-search"></i>
                    <p>Không có trong ${esc(catName)}.</p>
                    <button class="btn btn-sm btn-outline-primary" data-search-all="1">Tìm trong tất cả</button></div>`;
            } else if (q) {
                drinksGrid.innerHTML = `<div class="ad-empty" style="grid-column:1/-1"><i class="bi bi-search"></i>
                    <p>Không tìm thấy “${esc(S.query.trim())}”</p>
                    <button class="btn btn-sm btn-outline-primary" data-clear-search="1">Xóa tìm kiếm</button></div>`;
            } else if (S.cat !== 0) {
                drinksGrid.innerHTML = `<div class="ad-empty" style="grid-column:1/-1"><i class="bi bi-cup-straw"></i><p>Loại này chưa có đồ uống</p></div>`;
            } else {
                drinksGrid.innerHTML = `<div class="ad-empty" style="grid-column:1/-1"><i class="bi bi-cup-straw"></i><p>Chưa có đồ uống nào</p></div>`;
            }
            return;
        }
        drinksGrid.innerHTML = list.map(d => {
            const q = qtyInCart(d.id);
            const src = d.image ? (/^https?:/i.test(d.image) ? d.image : '/' + d.image.replace(/^\/+/, '')) : null;
            const img = src
                ? `<img src="${esc(src)}" alt="" loading="lazy" decoding="async" referrerpolicy="no-referrer" onerror="posImgErr(this)" data-fb="${esc(d.seed || '')}">`
                : `<div class="ph"><i class="bi bi-cup-hot"></i></div>`;
            return `<button class="pos-drink" data-id="${d.id}" title="${esc(d.name)}">
                ${img}
                ${q ? `<span class="qty-badge">${q}</span>` : ''}
                <span class="opt-btn" data-opt="${d.id}" title="Tùy chọn"><i class="bi bi-sliders"></i></span>
                <span class="d-name">${esc(d.name)}</span>
                <span class="d-price">${fmt(d.price)}</span>
            </button>`;
        }).join('');
    }

    drinksGrid.addEventListener('click', e => {
        const optBtn = e.target.closest('[data-opt]');
        const card = e.target.closest('.pos-drink');
        if (!card) return;
        const d = drinkById(+card.dataset.id); if (!d) return;
        if (optBtn) { openOptionModal(null, d); return; }
        // chạm = thêm 1 ly tùy chọn mặc định (đường 100%, đá NORMAL)
        addLine({ drinkId: d.id, qty: 1, sugar: 100, ice: 'NORMAL', note: '' });
        flashBadge(d.id);
    });

    // Fallback ảnh: online/local -> bản sao seed -> placeholder (không bao giờ icon vỡ)
    window.posImgErr = function (img) {
        if (img.dataset && img.dataset.fb && !img.dataset.tried) {
            img.dataset.tried = '1'; img.src = img.dataset.fb; return;
        }
        img.outerHTML = '<div class="ph"><i class="bi bi-cup-hot"></i></div>';
    };

    function flashBadge(id) {
        const el = drinksGrid.querySelector(`.pos-drink[data-id="${id}"] .qty-badge`);
        if (el) { el.style.animation = 'none'; void el.offsetWidth; el.style.animation = 'posflash 1.2s ease'; }
    }

    // ---------- Danh mục ----------
    function renderCats() {
        const counts = {};
        DRINKS.forEach(d => counts[d.categoryId] = (counts[d.categoryId] || 0) + 1);
        let html = `<button class="pos-pill ${S.cat === 0 ? 'active' : ''}" data-cat="0">Tất cả<span class="cnt">${DRINKS.length}</span></button>`;
        CATEGORIES.forEach((c, i) => {
            const col = CAT_COLORS[i % CAT_COLORS.length];
            html += `<button class="pos-pill ${S.cat === c.id ? 'active' : ''}" data-cat="${c.id}"><span class="dotc" style="background:${col}"></span>${esc(c.name)}<span class="cnt">${counts[c.id] || 0}</span></button>`;
        });
        catEl.innerHTML = html;
    }
    catEl.addEventListener('click', e => {
        const p = e.target.closest('.pos-pill'); if (!p) return;
        S.cat = +p.dataset.cat; renderCats(); renderMenu();
    });

    // Nút trong trạng thái rỗng: "Tìm trong tất cả" / "Xóa tìm kiếm"
    drinksGrid.addEventListener('click', e => {
        if (e.target.closest('[data-search-all]')) { S.cat = 0; renderCats(); renderMenu(); return; }
        if (e.target.closest('[data-clear-search]')) { clearSearch(); return; }
    });

    // ---------- Tìm kiếm ----------
    const posSearch = $('posSearch');
    let searchTimer = null;
    function clearSearch() {
        searchEl.value = ''; S.query = '';
        posSearch.classList.remove('has-text');
        renderMenu(); searchEl.focus();
    }
    searchEl.addEventListener('input', () => {
        posSearch.classList.toggle('has-text', searchEl.value.length > 0);
        clearTimeout(searchTimer);
        searchTimer = setTimeout(() => { S.query = searchEl.value; renderMenu(); }, 120);
    });
    searchEl.addEventListener('keydown', e => {
        if (e.key === 'Escape') {
            if (searchEl.value) { clearSearch(); }
            else searchEl.blur();
        } else if (e.key === 'Enter') {
            S.query = searchEl.value;
            const list = filteredDrinks();
            if (list.length === 1) {
                const d = list[0];
                addLine({ drinkId: d.id, qty: 1, sugar: 100, ice: 'NORMAL', note: '' });
                clearSearch();
            }
        }
    });
    $('clearSearch').addEventListener('click', clearSearch);

    // Bóng đầu khu menu khi lưới đã cuộn
    const menuHead = $('posMenuHead');
    drinksGrid.addEventListener('scroll', () => menuHead.classList.toggle('scrolled', drinksGrid.scrollTop > 4), { passive: true });

    // ---------- Modal tùy chọn món ----------
    const optModalEl = $('optModal');
    let optDrink = null, optQty = 1, optLine = null;

    function openOptionModal(line, drink) {
        if (line) {
            optLine = line;
            const foundDrink = drinkById(line.drinkId);
            optDrink = foundDrink || { id: line.drinkId, name: line.name, price: line.price };
            if (!foundDrink) toast('Món này đã ngừng bán, hãy xóa khỏi phiếu trước khi lưu', true);
            optQty = line.qty;
        } else {
            optLine = null; optDrink = drink; optQty = 1;
        }
        const sugar = line ? line.sugar : 100;
        const ice = line ? line.ice : 'NORMAL';
        const note = line ? line.note : '';
        $('optTitle').textContent = optDrink.name;
        $('optPrice').textContent = fmt(optDrink.price);
        $('optSugar').innerHTML = SUGAR_OPTS.map(s => `<button type="button" class="opt-chip ${s === sugar ? 'sel' : ''}" data-s="${s}">${s}%</button>`).join('');
        $('optIce').innerHTML = ICE_OPTS.map(([v, t]) => `<button type="button" class="opt-chip ${v === ice ? 'sel' : ''}" data-ice="${v}">${t}</button>`).join('');
        $('optNote').value = note;
        $('optQtyNum').textContent = optQty;
        $('optConfirm').textContent = optLine ? 'Cập nhật' : 'Thêm vào phiếu';
        new bootstrap.Modal(optModalEl).show();
    }
    $('optSugar').addEventListener('click', e => { const b = e.target.closest('.opt-chip'); if (b) { $('optSugar').querySelectorAll('.opt-chip').forEach(x => x.classList.remove('sel')); b.classList.add('sel'); } });
    $('optIce').addEventListener('click', e => { const b = e.target.closest('.opt-chip'); if (b) { $('optIce').querySelectorAll('.opt-chip').forEach(x => x.classList.remove('sel')); b.classList.add('sel'); } });
    $('optQtyMinus').addEventListener('click', () => { optQty = Math.max(1, optQty - 1); $('optQtyNum').textContent = optQty; });
    $('optQtyPlus').addEventListener('click', () => { optQty = Math.min(MAX_QTY_PER_LINE, optQty + 1); $('optQtyNum').textContent = optQty; });
    $('optConfirm').addEventListener('click', () => {
        const rawSugar = $('optSugar').querySelector('.sel')?.dataset.s;
        const sugar = rawSugar !== undefined ? +rawSugar : 100;
        const ice = $('optIce').querySelector('.sel')?.dataset.ice ?? 'NORMAL';
        const note = $('optNote').value.trim();
        if (optLine) {
            // cập nhật dòng hiện có (nếu đổi tùy chọn trùng dòng khác -> gộp)
            const key = lineKey(optDrink.id, sugar, ice, note);
            const other = S.lines.find(l => l.key === key && l !== optLine);
            if (other) { other.qty += optQty; S.lines = S.lines.filter(l => l !== optLine); }
            else { optLine.qty = optQty; optLine.key = key; optLine.sugar = sugar; optLine.ice = ice; optLine.note = note; }
        } else {
            addLine({ drinkId: optDrink.id, qty: optQty, sugar, ice, note });
        }
        bootstrap.Modal.getInstance(optModalEl)?.hide();
        renderCart(); renderMenu();
    });

    // ---------- Hội viên ----------
    const memberInput = $('memberKey');
    async function attachMember() {
        const key = memberInput.value.trim();
        if (!key) return;
        try {
            const r = await fetch('/Members/LookupJson?key=' + encodeURIComponent(key));
            const j = await r.json();
            if (j.ok) { S.member = j.member; memberInput.value = ''; }
            else if (j.locked) toast(j.message || 'Hội viên đã bị khóa', true);
            else toast(j.message || 'Không tìm thấy hội viên', true);
        } catch (e) { toast('Lỗi kết nối, thử lại', true); }
        renderMember(); schedulePreview();
    }
    $('btnAttachMember').addEventListener('click', attachMember);
    memberInput.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); attachMember(); } });
    $('btnMemberQuick').addEventListener('click', () => { $('memberBox').classList.toggle('d-none'); memberInput.focus(); });
    $('btnRegisterMember').addEventListener('click', () => window.open('/Members/Register', '_blank'));

    function renderMember() {
        const m = S.member;
        memberBox.querySelector('#memberResult').innerHTML = m ? `
            <span class="pos-chip">${esc(m.fullName)} · ${m.points} điểm<button class="x" id="memberRemove">✕</button></span>` :
            `<span class="pos-guest">Khách vãng lai</span>`;
        const rm = $('memberRemove');
        if (rm) rm.addEventListener('click', () => { S.member = null; S.pointsUsed = 0; $('pointsUsed').value = 0; $('usePoints').checked = false; renderMember(); renderPointsBox(); schedulePreview(); });
        renderPointsBox();
    }

    // Điểm
    function maxUsablePoints() {
        if (!S.member) return 0;
        if (typeof S.preview.maxPoints === 'number') return Math.max(0, Math.min(S.member.points, S.preview.maxPoints));
        if (!RULE || RULE.pointValue <= 0) return 0;
        const base = S.preview.subtotal - S.preview.discount;
        const byPct = Math.floor(base * RULE.maxRedeemPct / 100 / RULE.pointValue);
        return Math.max(0, Math.min(S.member.points, byPct));
    }
    function renderPointsBox() {
        const box = $('pointsBox');
        if (!S.member) { box.classList.add('d-none'); return; }
        box.classList.remove('d-none');
        $('pointsMax').textContent = maxUsablePoints();
        $('pointsUsed').max = maxUsablePoints();
        const hintEl = $('pointsHint');
        hintEl.classList.remove('text-danger');
        hintEl.classList.add('text-muted');
        hintEl.textContent = RULE ? `Tối thiểu ${RULE.minRedeemPts} điểm · tối đa ${RULE.maxRedeemPct}% đơn · 1 điểm = ${fmt(RULE.pointValue)}` : '';
    }
    $('pointsUsed').addEventListener('input', () => {
        let v = Math.max(0, parseInt($('pointsUsed').value) || 0);
        const mx = maxUsablePoints();
        if (v > mx) v = mx;
        S.pointsUsed = v; $('pointsUsed').value = v;
        schedulePreview();
    });
    $('btnPointsMax').addEventListener('click', () => { $('pointsUsed').value = maxUsablePoints(); $('pointsUsed').dispatchEvent(new Event('input')); });
    $('usePoints').addEventListener('change', e => {
        const mx = maxUsablePoints(), minPts = RULE?.minRedeemPts || 0;
        if (!e.target.checked) {
            S.pointsUsed = 0; $('pointsUsed').value = 0;
        } else if (mx < minPts) {
            e.target.checked = false;
            S.pointsUsed = 0; $('pointsUsed').value = 0;
            toast(`Đơn hàng chưa đủ điều kiện dùng tối thiểu ${minPts} điểm`, true);
        } else {
            S.pointsUsed = minPts; $('pointsUsed').value = minPts;
        }
        schedulePreview(); renderPointsBox();
    });

    // ---------- Thẻ ----------
    const CARDS = window.CARDS || [];
    function renderCard() {
        const c = CARDS.find(x => x.id === S.cardId);
        cardBox.querySelector('#cardResult').innerHTML = S.cardId ?
            `<span class="pos-chip">Thẻ #${c ? esc(c.code) : S.cardId}<button class="x" id="cardRemove">✕</button></span>` :
            `<button class="btn btn-sm btn-outline-primary" id="btnPickCard">Chọn thẻ</button>`;
        const rm = $('cardRemove'); if (rm) rm.addEventListener('click', () => { S.cardId = null; renderCard(); schedulePreview(); });
        const pk = $('btnPickCard');
        if (pk) pk.addEventListener('click', openCardModal);
    }
    function openCardModal() {
        $('cardList').innerHTML = CARDS.map(c => `<button class="pos-pill" data-cid="${c.id}">#${c.code}</button>`).join('') || '<p class="text-muted small">Không có thẻ trống</p>';
        new bootstrap.Modal($('cardModal')).show();
    }
    $('cardList').addEventListener('click', e => {
        const b = e.target.closest('[data-cid]'); if (!b) return;
        S.cardId = +b.dataset.cid; bootstrap.Modal.getInstance($('cardModal'))?.hide(); renderCard(); schedulePreview();
    });

    // ---------- Khuyến mãi (tham khảo) ----------
    (window.PROMOS || []).length && ($('btnPromos').addEventListener('click', () => {
        $('promoList').innerHTML = window.PROMOS.map(p => `<div class="dr-item"><b>${esc(p.name)}</b><br><small class="text-muted">${esc(p.desc)} · đến ${p.end}</small></div>`).join('');
        new bootstrap.Modal($('promoModal')).show();
    }));

    // ---------- Drawer phiếu chờ / hôm nay ----------
    async function openBillsDrawer(url, title) {
        $('drawerTitle').textContent = title;
        $('drawerBody').innerHTML = '<div class="ad-skeleton" style="height:60px"></div>';
        $('drawerOverlay').classList.add('show'); $('drawer').classList.add('show');
        try {
            const r = await fetch(url); const j = await r.json();
            $('drawerBody').innerHTML = (j.items || []).length ? j.items.map(b => `
                <div class="dr-item d-flex justify-content-between align-items-center">
                    <div><b>${esc(b.code)}</b><br><small class="text-muted">${b.time} · ${b.count} món</small></div>
                    <div class="text-end"><b>${fmt(b.total)}</b><br>
                        <a class="btn btn-sm btn-outline-primary" href="/Bills/Edit/${b.id}">Mở</a>
                        ${b.status === 'PENDING' ? `<a class="btn btn-sm btn-success" href="/Bills/Details/${b.id}">TT</a>` : ''}
                    </div>
                </div>`).join('') : '<div class="ad-empty"><i class="bi bi-receipt"></i><p>Không có phiếu</p></div>';
        } catch (e) { $('drawerBody').innerHTML = '<div class="ad-empty"><p>Lỗi tải dữ liệu</p></div>'; }
    }
    $('btnPending').addEventListener('click', () => openBillsDrawer('/Bills/PendingJson', 'Phiếu chờ thanh toán'));
    $('btnToday').addEventListener('click', () => openBillsDrawer('/Bills/TodayJson', 'Hóa đơn hôm nay'));
    $('drawerClose').addEventListener('click', closeDrawer);
    $('drawerOverlay').addEventListener('click', closeDrawer);
    function closeDrawer() { $('drawerOverlay').classList.remove('show'); $('drawer').classList.remove('show'); }

    // ---------- Lưu / Thanh toán ----------
    function newRequestId() {
        return (window.crypto && crypto.randomUUID) ? crypto.randomUUID() : ('req-' + Date.now() + '-' + Math.random().toString(36).slice(2, 10));
    }
    function payload(payNow, pay, requestId) {
        return {
            items: S.lines.map(l => ({ drinkId: l.drinkId, quantity: l.qty, note: l.note || null, sugarLevel: l.sugar, iceLevel: l.ice })),
            cardId: S.cardId, memberId: S.member?.id || null, pointsUsed: S.pointsUsed,
            payNow, paymentMethod: pay?.method, cashReceived: pay?.cash, confirmReceived: pay?.confirm,
            requestId: requestId || null
        };
    }
    async function submit(payNow, pay) {
        if (!S.lines.length || S.paying) return;
        S.paying = true;
        btnSave.disabled = true;
        if (btnPay) btnPay.disabled = true;
        const confirmBtn = $('btnConfirmPay');
        if (confirmBtn) confirmBtn.disabled = true;

        const reqId = newRequestId();
        let j = null;
        try {
            const r = await fetch(SAVE_URL, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': TOKEN },
                body: JSON.stringify(payload(payNow, pay, reqId))
            });
            j = await r.json();
        } catch (e) {
            toast('Mất kết nối, thử lại', true);
            if (pay) $('payError').innerHTML = '<div class="alert alert-danger py-2 mb-0">Mất kết nối, vui lòng thử lại</div>';
            S.paying = false; btnSave.disabled = false; if (btnPay) btnPay.disabled = false; updateConfirmBtn(); renderTotals();
            return;
        }

        try {
            if (j && j.ok) {
                if (payNow) {
                    showSuccess(j);
                } else {
                    toast(`Đã lưu phiếu ${j.code || ''}`, false);
                    clearCart();
                }
            } else {
                const msg = (j && j.message) ? j.message : 'Lưu thất bại';
                toast(msg, true);
                if (pay) $('payError').innerHTML = `<div class="alert alert-danger py-2 mb-0">${esc(msg)}</div>`;
            }
        } catch (uiErr) {
            console.error('Lỗi hiển thị kết quả:', uiErr);
            toast((j && j.ok) ? `Đã tạo phiếu ${j.code || ''} nhưng lỗi hiển thị giao diện` : 'Có lỗi xảy ra', true);
            if (j && j.ok) clearCart();
        } finally {
            S.paying = false; btnSave.disabled = false; if (btnPay) btnPay.disabled = false; updateConfirmBtn(); renderTotals();
        }
    }
    $('btnNew').addEventListener('click', () => { if (!S.lines.length || confirm('Làm mới phiếu? Giỏ hàng hiện tại sẽ bị xóa.')) clearCart(); });
    btnSave.addEventListener('click', () => submit(false));
    if (btnPay) btnPay.addEventListener('click', () => { if (S.lines.length) openPayModal(); });
    $('btnClear').addEventListener('click', () => {
        if (!S.lines.length) return;
        if (confirm('Làm mới phiếu? Giỏ hàng hiện tại sẽ bị xóa.')) clearCart();
    });
    function clearCart() {
        S.lines = []; S.member = null; S.cardId = null; S.pointsUsed = 0;
        memberInput.value = ''; $('pointsUsed').value = 0;
        sessionStorage.removeItem('posDraft');
        renderMember(); renderCard(); renderCart(); renderMenu(); schedulePreview();
        searchEl.focus();
    }

    // ---------- Modal thanh toán ----------
    const payModalEl = $('payModal');
    function openPayModal() {
        $('payError').innerHTML = '';
        $('paySummary').innerHTML = `
            <div class="pos-total-row"><span>Số món</span><span>${S.lines.reduce((a,l)=>a+l.qty,0)}</span></div>
            <div class="pos-total-row"><span>Tạm tính</span><span>${fmt(S.preview.subtotal)}</span></div>
            ${S.preview.discount ? `<div class="pos-total-row discount"><span>Khuyến mãi${S.preview.promoName ? ' · '+esc(S.preview.promoName):''}</span><span>-${fmt(S.preview.discount)}</span></div>` : ''}
            ${S.pointsUsed ? `<div class="pos-total-row discount"><span>Điểm dùng (${S.pointsUsed})</span><span>-${fmt(S.preview.pointsValue)}</span></div>` : ''}
            <div class="pos-total-row" style="font-size:1.4rem;font-weight:800;color:var(--brand)"><span>TỔNG PHẢI THU</span><span>${fmt(S.preview.total)}</span></div>
            ${S.member ? `<div class="pos-total-row"><span>Hội viên</span><span>${esc(S.member.fullName)}</span></div>` : ''}`;
        S.payMethod = 'CASH'; S.cash = 0;
        const chk = $('confirmReceived'); if (chk) chk.checked = false;
        selectMethod('CASH'); updateCashDisplay();
        new bootstrap.Modal(payModalEl).show();
    }
    function selectMethod(m) {
        S.payMethod = m;
        document.querySelectorAll('.pay-method').forEach(el => el.classList.toggle('sel', el.dataset.m === m));
        $('cashPane').style.display = m === 'CASH' ? '' : 'none';
        $('confirmPane').style.display = m === 'CASH' ? 'none' : '';
        const nameEl = $('confirmMethodName');
        if (nameEl) nameEl.textContent = m === 'TRANSFER' ? 'chuyển khoản' : m === 'CARD' ? 'thẻ' : 'phương thức này';
        const chk = $('confirmReceived');
        if (chk) chk.checked = false;
        updateConfirmBtn();
    }
    document.querySelectorAll('.pay-method').forEach(el => el.addEventListener('click', () => selectMethod(el.dataset.m)));

    // Tiền mặt
    const CASH_CHIPS = [0, 50000, 100000, 200000, 500000];
    function setCash(v) { S.cash = Math.max(0, v | 0); updateCashDisplay(); }
    function updateCashDisplay() {
        $('cashDisplay').textContent = fmt(S.cash);
        const total = S.preview.total, change = S.cash - total;
        const ch = $('cashChange');
        if (S.cash === 0) { ch.textContent = ''; ch.className = ''; }
        else if (change >= 0) { ch.textContent = `Tiền thừa: ${fmt(change)}`; ch.className = 'pay-change-ok'; }
        else { ch.textContent = `Còn thiếu ${fmt(-change)}`; ch.className = 'pay-change-bad'; }
        $('cashChips').innerHTML = CASH_CHIPS.map(c => `<button type="button" data-cash="${c}">${c === 0 ? 'Đủ tiền' : fmt(c)}</button>`).join('');
        updateConfirmBtn();
    }
    $('cashChips').addEventListener('click', e => {
        const b = e.target.closest('[data-cash]'); if (!b) return;
        const c = +b.dataset.cash;
        setCash(c === 0 ? S.preview.total : (S.cash === S.preview.total ? c : c)); // Đủ tiền = đúng tổng; chip mệnh giá = đặt số tiền khách đưa
        if (c !== 0) setCash(c);
    });
    document.querySelectorAll('[data-key]').forEach(k => k.addEventListener('click', () => {
        const v = k.dataset.key;
        if (v === 'C') setCash(0);
        else if (v === '⌫') setCash(Math.floor(S.cash / 10));
        else if (v === '000') setCash(S.cash * 1000);
        else if (v === '00') setCash(S.cash * 100);
        else setCash(S.cash * 10 + (+v));
    }));
    document.addEventListener('keydown', e => {
        if (!payModalEl.classList.contains('show')) return;
        if (/^[0-9]$/.test(e.key)) setCash(S.cash * 10 + (+e.key));
        else if (e.key === 'Backspace') setCash(Math.floor(S.cash / 10));
        else if (e.key === 'Escape') bootstrap.Modal.getInstance(payModalEl)?.hide();
    });
    $('confirmReceived').addEventListener('change', updateConfirmBtn);
    function updateConfirmBtn() {
        const ok = S.payMethod === 'CASH' ? S.cash >= S.preview.total : $('confirmReceived').checked;
        $('btnConfirmPay').disabled = !ok || S.paying;
    }
    $('btnConfirmPay').addEventListener('click', () => {
        if (S.payMethod === 'CASH' && S.cash < S.preview.total) return;
        if (S.payMethod !== 'CASH' && !$('confirmReceived').checked) return;
        submit(true, { method: S.payMethod, cash: S.payMethod === 'CASH' ? S.cash : null, confirm: S.payMethod !== 'CASH' });
    });

    // ---------- Thành công ----------
    function showSuccess(j) {
        const change = S.payMethod === 'CASH' ? S.cash - (j.total ?? S.preview.total) : 0;
        $('successWrap').innerHTML = `
            <div class="text-center py-3">
                <i class="bi bi-check-circle-fill" style="font-size:3rem;color:var(--success)"></i>
                <h5 class="mt-2">Thanh toán thành công</h5>
                <p class="text-muted">Phiếu ${esc(j.code || '')}</p>
                ${change > 0 ? `<p class="pay-change-ok">Tiền thừa: ${fmt(change)}</p>` : ''}
                <div class="receipt text-start mt-3" id="printArea">
                    <div class="text-center"><h5 style="margin:0">DoMixi Drink</h5><small>Quán đồ uống</small></div>
                    <div class="r-line"></div>
                    <div class="d-flex justify-content-between"><span>Mã phiếu</span><b>${esc(j.code || '')}</b></div>
                    <div class="d-flex justify-content-between"><span>Thời gian</span><span>${new Date().toLocaleString('vi-VN')}</span></div>
                    <div class="r-line"></div>
                    ${S.lines.map(l => `<div class="d-flex justify-content-between"><span>${esc(l.name)} ×${l.qty}<br><small class="text-muted">${l.sugar}% đường · ${ICE_OPTS.find(x=>x[0]===l.ice)?.[1]||l.ice}${l.note?' · '+esc(l.note):''}</small></span><span>${fmt(l.qty*l.price)}</span></div>`).join('')}
                    <div class="r-line"></div>
                    <div class="d-flex justify-content-between"><span>Tạm tính</span><span>${fmt(S.preview.subtotal)}</span></div>
                    ${S.preview.discount ? `<div class="d-flex justify-content-between"><span>Khuyến mãi</span><span>-${fmt(S.preview.discount)}</span></div>` : ''}
                    ${S.pointsUsed ? `<div class="d-flex justify-content-between"><span>Điểm dùng</span><span>${S.pointsUsed} điểm</span></div>` : ''}
                    <div class="d-flex justify-content-between r-total"><span>TỔNG</span><span>${fmt(j.total ?? S.preview.total)}</span></div>
                    <div class="d-flex justify-content-between"><span>Phương thức</span><span>${{CASH:'Tiền mặt',TRANSFER:'Chuyển khoản',CARD:'Thẻ'}[S.payMethod]}</span></div>
                    ${S.member ? `<div class="r-line"></div><small>Hội viên: ${esc(S.member.fullName)} · điểm tích lũy sẽ được cộng</small>` : ''}
                </div>
                <div class="d-flex gap-2 justify-content-center mt-3">
                    <button class="btn btn-outline-primary" id="btnPrint"><i class="bi bi-printer"></i> In phiếu</button>
                    <button class="btn btn-primary" id="btnNewBill">Phiếu mới</button>
                </div>
            </div>`;
        $('btnPrint').addEventListener('click', () => window.print());
        $('btnNewBill').addEventListener('click', () => {
            bootstrap.Modal.getInstance(payModalEl)?.hide();
            clearCart();
        });
        // chuyển payModal sang hiển thị kết quả
        $('payModalLabel').textContent = 'Hoàn tất';
        $('payBody').classList.add('d-none'); $('successWrap').classList.remove('d-none');
        clearCart();
    }
    // reset modal khi đóng
    payModalEl.addEventListener('hidden.bs.modal', () => {
        $('payBody').classList.remove('d-none'); $('successWrap').classList.add('d-none');
        $('payModalLabel').textContent = 'Thanh toán';
        $('payError').innerHTML = '';
        const chk = $('confirmReceived'); if (chk) chk.checked = false;
    });

    // ---------- Phím tắt ----------
    document.addEventListener('keydown', e => {
        const tag = (e.target.tagName || '').toLowerCase();
        const typing = tag === 'input' || tag === 'textarea' || tag === 'select';
        if (e.key === 'F2' || (e.key === '/' && !typing)) { e.preventDefault(); searchEl.focus(); searchEl.select(); }
        else if (e.key === 'F4') { e.preventDefault(); $('btnMemberQuick').click(); }
        else if (e.key === 'F8') { e.preventDefault(); if (!IS_EDIT && !typing) btnSave.click(); else if (!typing) btnSave.click(); }
        else if (e.key === 'F9') { e.preventDefault(); if (!typing && !IS_EDIT) btnPay?.click(); }
        else if (!typing) {
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                e.preventDefault();
                if (!S.lines.length) return;
                S.selIdx = e.key === 'ArrowDown' ? Math.min(S.lines.length - 1, S.selIdx + 1) : Math.max(0, S.selIdx - 1);
                renderCart();
                const el = linesEl.querySelector(`[data-i="${S.selIdx}"]`); el?.scrollIntoView({ block: 'nearest' });
            } else if (S.selIdx >= 0 && S.lines[S.selIdx]) {
                const l = S.lines[S.selIdx];
                if (e.key === '+') {
                    if (l.qty >= MAX_QTY_PER_LINE) { toast(`Số lượng mỗi món tối đa ${MAX_QTY_PER_LINE}`, true); return; }
                    if (S.lines.reduce((a, x) => a + x.qty, 0) >= MAX_TOTAL_QTY) { toast(`Tổng số lượng tối đa ${MAX_TOTAL_QTY} món/phiếu`, true); return; }
                    l.qty++; schedulePreview(); renderCart(); renderMenu();
                }
                else if (e.key === '-') {
                    l.qty--;
                    if (l.qty <= 0) removeLine(S.selIdx, true);
                    else schedulePreview();
                    renderCart(); renderMenu();
                }
                else if (e.key === 'Delete') { removeLine(S.selIdx, true); renderCart(); renderMenu(); }
            } else if (e.key === 'Escape') { closeDrawer(); }
        }
    });

    // ---------- Mobile: mở panel giỏ ----------
    if (cartToggle) cartToggle.addEventListener('click', () => $('posCartPanel').classList.toggle('open'));
    document.querySelector('.pos-sheet-handle')?.addEventListener('click', () => $('posCartPanel').classList.remove('open'));

    // ---------- Toast ----------
    function toast(msg, isErr, actionLabel, actionFn) {
        const wrap = document.createElement('div');
        wrap.className = 'stf-toast' + (isErr ? ' error' : '');
        wrap.innerHTML = `<i class="bi ${isErr ? 'bi-exclamation-circle-fill text-danger' : 'bi-check-circle-fill text-success'}"></i><span style="flex:1">${esc(msg)}</span>`;
        if (actionLabel) {
            const b = document.createElement('button');
            b.className = 'btn btn-sm btn-link p-0'; b.textContent = actionLabel;
            b.addEventListener('click', () => { actionFn?.(); wrap.remove(); });
            wrap.appendChild(b);
        }
        let tw = document.querySelector('.stf-toast-wrap');
        if (!tw) { tw = document.createElement('div'); tw.className = 'stf-toast-wrap'; document.body.appendChild(tw); }
        tw.appendChild(wrap);
        setTimeout(() => wrap.remove(), 4000);
    }

    // ---------- Nháp giỏ (sessionStorage) ----------
    const DRAFT_KEY = 'posDraft';
    function saveDraft() {
        if (IS_EDIT) return;
        try {
            if (!S.lines.length && !S.member && !S.cardId) { sessionStorage.removeItem(DRAFT_KEY); return; }
            sessionStorage.setItem(DRAFT_KEY, JSON.stringify({
                v: 1,
                lines: S.lines.map(l => ({ d: l.drinkId, q: l.qty, n: l.note, s: l.sugar, i: l.ice })),
                member: S.member, cardId: S.cardId, pointsUsed: S.pointsUsed
            }));
        } catch (e) { }
    }
    function loadDraft() {
        if (IS_EDIT) return;
        try {
            const raw = sessionStorage.getItem(DRAFT_KEY); if (!raw) return;
            const d = JSON.parse(raw);
            if (d.v !== 1) { sessionStorage.removeItem(DRAFT_KEY); return; } // loại bỏ nháp từ bản lỗi cũ
            const valid = (d.lines || []).filter(l => Number.isFinite(l.d) && l.d > 0 && l.q > 0);
            if (valid.length !== (d.lines || []).length) { sessionStorage.removeItem(DRAFT_KEY); return; }
            valid.forEach(l => addLine({ drinkId: l.d, qty: l.q, note: l.n, sugar: l.s, ice: l.i }));
            if (d.member) { S.member = d.member; renderMember(); }
            if (d.cardId) { S.cardId = d.cardId; renderCard(); }
            if (d.pointsUsed) { S.pointsUsed = d.pointsUsed; $('pointsUsed').value = d.pointsUsed; $('usePoints').checked = d.pointsUsed > 0; }
            schedulePreview();
        } catch (e) { }
    }

    // ---------- Selftest (chỉ khi ?selftest=1 hoặc localStorage.posDebug='1') ----------
    function selfTest() {
        if (!(new URLSearchParams(location.search).has('selftest') || localStorage.getItem('posDebug') === '1')) return;
        const backup = S.lines.slice();
        const A = DRINKS[0], B = DRINKS[1] || DRINKS[0], C = DRINKS[2] || DRINKS[0];
        const ok = (cond, msg) => console.assert(cond, 'SELFTEST FAIL: ' + msg);
        try {
            S.lines = [];
            addLine({ drinkId: A.id, qty: 1, sugar: 100, ice: 'NORMAL', note: '' });
            addLine({ drinkId: B.id, qty: 1, sugar: 100, ice: 'NORMAL', note: '' });
            ok(S.lines.length === 2, 'A+B phải là 2 dòng riêng');
            addLine({ drinkId: A.id, qty: 1, sugar: 100, ice: 'NORMAL', note: '' });
            ok(S.lines.length === 2 && S.lines[0].qty === 2, 'A lặp phải gộp qty=2');
            addLine({ drinkId: A.id, qty: 1, sugar: 50, ice: 'NORMAL', note: '' });
            ok(S.lines.length === 3, 'A đường 50% phải là dòng riêng');
            addLine({ drinkId: A.id, qty: 1, sugar: 50, ice: 'NORMAL', note: '' });
            ok(S.lines[2].qty === 2, 'A 50% lặp phải gộp qty=2');
            addLine({ drinkId: C.id, qty: 1 });
            addLine({ drinkId: A.id, qty: 1 });
            addLine({ drinkId: A.id, qty: 1 });
            const qa = S.lines.filter(l => l.drinkId === A.id).reduce((s, l) => s + l.qty, 0);
            ok(qa === 4, 'tổng qty A phải = 4');
            ok(!S.lines.some(l => !Number.isFinite(l.drinkId)), 'mọi dòng phải có drinkId hợp lệ');
            console.log('SELFTEST DONE, lines=' + S.lines.length);
        } finally {
            S.lines = backup; renderCart(); renderMenu();
        }
    }

    // ---------- Init ----------
    renderCats(); renderMenu(); renderCart(); renderMember(); renderCard();
    if (S.pointsUsed > 0) { $('usePoints').checked = true; $('pointsUsed').value = S.pointsUsed; }
    loadDraft();
    selfTest();
    if (IS_EDIT) { const bt = $('btnSave'); if (bt) bt.textContent = 'Cập nhật phiếu'; }
    searchEl.focus();
})();
