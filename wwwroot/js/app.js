// ============================================================================
// HCMUE DRL PORTAL - CLIENT APPLICATION
// ============================================================================
const state = {
  user: null,
  overview: null,
  currentDot: null,
  activeTab: null,
  // role-specific state
  svPhieuData: null,
  svHistory: [],
  svKhieuNai: [],
  lopData: null,
  selectedLop: null,
  selectedLopSvId: null,
  lopKhieuNai: [],
  khoaData: null,
  khoaKhieuNai: [],
  thongKe: null,
  nhatKys: []
};

const STATUS_MAP = {
  DA_TAO: { label: "Bản nháp", cls: "badge-neutral" },
  DA_NOP: { label: "Đã nộp (chờ lớp)", cls: "badge-info" },
  YEU_CAU_BO_SUNG: { label: "Yêu cầu bổ sung MC", cls: "badge-danger" },
  DA_DUYET_LOP: { label: "Lớp đã duyệt", cls: "badge-warn" },
  DA_DUYET_KHOA: { label: "Khoa đã duyệt", cls: "badge-info" },
  DA_CHOT_CTSV: { label: "Đã công bố chính thức", cls: "badge-success" }
};

function badgeHtml(status) {
  const s = STATUS_MAP[status] || { label: status || "Chưa tạo", cls: "badge-neutral" };
  return `<span class="badge ${s.cls}">${s.label}</span>`;
}

function xepLoaiBadge(xl) {
  if (!xl) return `<span class="badge badge-neutral">Chưa xếp loại</span>`;
  const cls = xl === "Xuất sắc" || xl === "Tốt" ? "badge-success" : xl === "Khá" ? "badge-info" : xl === "Trung bình" ? "badge-warn" : "badge-danger";
  return `<span class="badge ${cls}">${xl}</span>`;
}

function tinhXepLoaiClient(d) {
  if (d >= 90) return "Xuất sắc";
  if (d >= 80) return "Tốt";
  if (d >= 65) return "Khá";
  if (d >= 50) return "Trung bình";
  if (d >= 35) return "Yếu";
  return "Kém";
}

async function api(url, opts = {}) {
  const res = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...opts
  });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) {
    throw data;
  }
  return data;
}

function showAlert(containerId, type, html) {
  const el = document.getElementById(containerId);
  if (!el) return;
  el.innerHTML = `<div class="alert alert-${type}">${html}</div>`;
}

function openModal(title, html) {
  document.getElementById("modalTitle").textContent = title;
  document.getElementById("modalBody").innerHTML = html;
  document.getElementById("modalBackdrop").classList.remove("hidden");
}

function closeModal() {
  document.getElementById("modalBackdrop").classList.add("hidden");
}

// ============================================================================
// INIT & LOGIN
// ============================================================================
async function init() {
  state.overview = await api("/api/overview");
  const openDot = state.overview.dots.find(d => d.trangThai === "DANG_MO") || state.overview.dots[0];
  state.currentDot = openDot?.maDot || "";

  const savedUser = sessionStorage.getItem("hcmue_drl_user");
  if (savedUser) {
    state.user = JSON.parse(savedUser);
    setupAuthenticatedShell();
  } else {
    renderLogin();
  }
}

async function renderLogin() {
  document.getElementById("userBar").innerHTML = `<span class="role-tag">Chưa đăng nhập</span>`;
  document.getElementById("subnav").classList.add("hidden");

  const demos = await api("/api/auth/demo-accounts");
  const openDot = state.overview.dots.find(d => d.trangThai === "DANG_MO");

  document.getElementById("appRoot").innerHTML = `
    <div class="login-shell">
      <div class="login-info">
        <div>
          <div style="font-size:12px;text-transform:uppercase;letter-spacing:0.6px;opacity:0.8;margin-bottom:6px;">
            Cổng thông tin điện tử — P.CTCT-HSSV
          </div>
          <h1 style="font-size:20px;margin:0 0 12px;line-height:1.35;">
            Hệ thống Quản lý &amp; Đánh giá Kết quả Rèn luyện Sinh viên
          </h1>
          <p style="font-size:13.5px;opacity:0.9;margin:0 0 18px;">
            Triển khai theo Thông tư 16/2015/TT-BGDĐT và Quyết định số 2000/QĐ-ĐHSP của Trường Đại học Sư phạm TP. Hồ Chí Minh.
          </p>
          ${openDot ? `
          <div style="background:rgba(255,255,255,0.1);border:1px solid rgba(255,255,255,0.22);padding:12px;border-radius:4px;font-size:12.5px;">
            <div style="font-weight:700;margin-bottom:6px;">ĐỢT ĐANG MỞ: ${openDot.tenDot}</div>
            <div>• Tự đánh giá (SV): <b>${openDot.ngayBD_SV}</b> đến <b>${openDot.ngayKT_SV}</b></div>
            <div>• Hạn xét duyệt cấp Lớp: <b>${openDot.ngayKT_Lop}</b></div>
            <div>• Hạn xét duyệt cấp Khoa: <b>${openDot.ngayKT_Khoa}</b></div>
            <div>• Ngày công bố dự kiến: <b>${openDot.ngayCongBo}</b></div>
          </div>` : ""}
        </div>
        <div style="font-size:12px;opacity:0.75;margin-top:20px;">
          CSDL mẫu đã được khởi tạo sẵn (không cần đăng ký tài khoản). Mật khẩu mặc định của tất cả tài khoản mẫu là <b>123456</b>.
        </div>
      </div>

      <div class="login-form-pane">
        <h2 style="margin:0 0 14px;font-size:17px;color:var(--navy-900);">Đăng nhập hệ thống</h2>
        <div id="loginAlert"></div>
        <form id="loginForm" onsubmit="handleLogin(event)">
          <div class="field">
            <label>Vai trò truy cập</label>
            <div style="display:flex;gap:14px;padding:4px 0;">
              <label style="display:flex;align-items:center;gap:5px;font-weight:500;cursor:pointer;">
                <input type="radio" name="roleType" value="SV" checked /> Sinh viên / BCS Lớp
              </label>
              <label style="display:flex;align-items:center;gap:5px;font-weight:500;cursor:pointer;">
                <input type="radio" name="roleType" value="CB" /> Cán bộ / CVHT / Khoa / P.CTCT
              </label>
            </div>
          </div>
          <div class="field">
            <label for="loginUser">MSSV / Mã cán bộ / Email</label>
            <input id="loginUser" class="input" value="50.01.104.160" required />
          </div>
          <div class="field">
            <label for="loginPass">Mật khẩu</label>
            <input id="loginPass" type="password" class="input" value="123456" required />
          </div>
          <button type="submit" class="btn btn-primary" style="width:100%;margin-top:4px;">Đăng nhập</button>
        </form>

        <div style="margin-top:18px;padding-top:14px;border-top:1px solid var(--border-color);">
          <div style="font-size:12.5px;font-weight:700;color:var(--text-secondary);">Đăng nhập nhanh theo vai trò (DB có sẵn):</div>
          <div class="demo-grid">
            ${demos.sinhViens.slice(0, 3).map(s => `
              <button type="button" class="demo-btn" onclick="quickLogin('SV','${s.maSV}')">
                <span><b>${s.hoTen}</b> (${s.maSV}) — Lớp ${s.maLop}</span>
                <span class="badge ${s.isBCS ? 'badge-warn' : 'badge-info'}">${s.isBCS ? 'BCS Lớp' : 'Sinh viên'}</span>
              </button>
            `).join("")}
            ${demos.canBos.map(c => `
              <button type="button" class="demo-btn" onclick="quickLogin('CB','${c.maCB}')">
                <span><b>${c.hoTen}</b> (${c.maCB})</span>
                <span class="badge badge-neutral">${c.vaiTro}</span>
              </button>
            `).join("")}
          </div>
        </div>
      </div>
    </div>
  `;
}

async function quickLogin(roleType, username) {
  try {
    const user = await api("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ roleType, username, password: "123456" })
    });
    state.user = user;
    sessionStorage.setItem("hcmue_drl_user", JSON.stringify(user));
    setupAuthenticatedShell();
  } catch (err) {
    showAlert("loginAlert", "danger", err.message || "Đăng nhập thất bại.");
  }
}

async function handleLogin(e) {
  e.preventDefault();
  const roleType = document.querySelector('input[name="roleType"]:checked').value;
  const username = document.getElementById("loginUser").value.trim();
  const password = document.getElementById("loginPass").value;
  try {
    const user = await api("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ roleType, username, password })
    });
    state.user = user;
    sessionStorage.setItem("hcmue_drl_user", JSON.stringify(user));
    setupAuthenticatedShell();
  } catch (err) {
    showAlert("loginAlert", "danger", err.message || "Sai thông tin đăng nhập.");
  }
}

function logout() {
  state.user = null;
  sessionStorage.removeItem("hcmue_drl_user");
  renderLogin();
}

// ============================================================================
// AUTHENTICATED SHELL & NAVIGATION
// ============================================================================
function getTabsForUser(u) {
  if (u.userType === "SINH_VIEN") {
    return [
      { id: "sv_tu_danh_gia", label: "Tự đánh giá rèn luyện" },
      { id: "sv_minh_chung", label: "Quản lý minh chứng" },
      { id: "sv_khieu_nai", label: "Khiếu nại & Phản hồi" },
      { id: "sv_tra_cuu", label: "Tra cứu kết quả" }
    ];
  }
  if (u.userType === "BCS") {
    return [
      { id: "lop_cham", label: "Chấm & Duyệt cấp lớp" },
      { id: "lop_bien_ban", label: "Biên bản họp lớp" },
      { id: "lop_khieu_nai", label: "Xử lý phản hồi lớp" },
      { id: "sv_tu_danh_gia", label: "Phiếu cá nhân (SV)" },
      { id: "sv_tra_cuu", label: "Kết quả cá nhân" }
    ];
  }
  if (u.userType === "CVHT") {
    return [
      { id: "lop_cham", label: "Chấm & Duyệt cấp lớp" },
      { id: "lop_bien_ban", label: "Biên bản họp lớp" },
      { id: "lop_khieu_nai", label: "Xử lý phản hồi lớp" }
    ];
  }
  if (u.userType === "KHOA") {
    return [
      { id: "khoa_duyet", label: "Thẩm định & Duyệt cấp Khoa" },
      { id: "khoa_khieu_nai", label: "Giải quyết khiếu nại" },
      { id: "admin_thong_ke", label: "Thống kê cấp Khoa" }
    ];
  }
  return [
    { id: "admin_dot", label: "Quản lý đợt đánh giá" },
    { id: "admin_tieu_chi", label: "Bộ tiêu chí (100đ)" },
    { id: "admin_truong_duyet", label: "Xét duyệt cấp Trường & Công bố" },
    { id: "admin_thong_ke", label: "Thống kê & Nhật ký" }
  ];
}

function setupAuthenticatedShell() {
  const u = state.user;
  const roleLabel = {
    SINH_VIEN: "Sinh viên",
    BCS: "Ban cán sự lớp",
    CVHT: "Cố vấn học tập",
    KHOA: "Hội đồng Khoa",
    ADMIN_CTSV: "P.CTCT-HSSV / Admin"
  }[u.userType] || u.userType;

  document.getElementById("userBar").innerHTML = `
    <span class="role-tag">${roleLabel}</span>
    <span><b>${u.hoTen}</b> (${u.id})</span>
    <button class="btn btn-sm btn-ghost" onclick="logout()">Đăng xuất</button>
  `;

  const sel = document.getElementById("globalDotSelect");
  sel.innerHTML = state.overview.dots.map(d =>
    `<option value="${d.maDot}" ${d.maDot === state.currentDot ? "selected" : ""}>${d.maDot} (${d.hocKy} ${d.namHoc})${d.trangThai === "DANG_MO" ? " — Đang mở" : ""}</option>`
  ).join("");
  sel.onchange = () => {
    state.currentDot = sel.value;
    renderActiveTab();
  };

  const tabs = getTabsForUser(u);
  state.activeTab = tabs[0].id;
  document.getElementById("subnav").classList.remove("hidden");
  renderTabs(tabs);
  renderActiveTab();
}

function renderTabs(tabs) {
  document.getElementById("navTabs").innerHTML = tabs.map(t => `
    <button class="nav-tab ${t.id === state.activeTab ? "active" : ""}" onclick="switchTab('${t.id}')">${t.label}</button>
  `).join("");
}

function switchTab(tabId) {
  state.activeTab = tabId;
  renderTabs(getTabsForUser(state.user));
  renderActiveTab();
}

function renderActiveTab() {
  switch (state.activeTab) {
    case "sv_tu_danh_gia": return renderSvTuDanhGia();
    case "sv_minh_chung": return renderSvMinhChung();
    case "sv_khieu_nai": return renderSvKhieuNai();
    case "sv_tra_cuu": return renderSvTraCuu();
    case "lop_cham": return renderLopCham();
    case "lop_bien_ban": return renderLopBienBan();
    case "lop_khieu_nai": return renderLopKhieuNai();
    case "khoa_duyet": return renderKhoaDuyet();
    case "khoa_khieu_nai": return renderKhoaKhieuNai();
    case "admin_dot": return renderAdminDot();
    case "admin_tieu_chi": return renderAdminTieuChi();
    case "admin_truong_duyet": return renderAdminTruongDuyet();
    case "admin_thong_ke": return renderAdminThongKe();
  }
}

// ============================================================================
// SINH VIÊN: TỰ ĐÁNH GIÁ
// ============================================================================
async function renderSvTuDanhGia() {
  const data = await api(`/api/sv/phieu?maSV=${encodeURIComponent(state.user.id)}&maDot=${encodeURIComponent(state.currentDot)}`);
  state.svPhieuData = data;
  const { phieu, chiTiets, minhChungs, dot } = data;
  const ctMap = Object.fromEntries(chiTiets.map(c => [c.maTieuChi, c]));
  const leafIds = new Set(state.overview.leafIds);
  const locked = dot.trangThai !== "DANG_MO" || ["DA_DUYET_LOP", "DA_DUYET_KHOA", "DA_CHOT_CTSV"].includes(phieu.trangThai);

  const rowsHtml = state.overview.tieuChis.map(tc => {
    const isRoot = !tc.maTieuChiCha;
    const isLeaf = leafIds.has(tc.maTieuChi);
    if (isRoot) {
      return `
        <tr class="group-row">
          <td>${tc.maTieuChi}</td>
          <td colspan="2">${tc.tenTieuChi}</td>
          <td class="text-center tabular">${tc.diemToiDa}</td>
          <td class="text-center tabular" id="grp_${tc.maTieuChi}">0</td>
          <td></td>
        </tr>`;
    }
    if (!isLeaf) {
      return `
        <tr class="subgroup-row">
          <td>${tc.maTieuChi}</td>
          <td colspan="2">${tc.tenTieuChi}</td>
          <td class="text-center tabular">${tc.diemToiDa}</td>
          <td class="text-center tabular" id="sub_${tc.maTieuChi}">—</td>
          <td></td>
        </tr>`;
    }
    const ct = ctMap[tc.maTieuChi];
    const mcs = minhChungs.filter(m => m.maChiTiet === ct?.maChiTiet);
    return `
      <tr>
        <td style="color:var(--text-muted);font-size:12.5px;">${tc.maTieuChi}</td>
        <td>
          ${tc.tenTieuChi}
          ${tc.yeuCauMinhChung ? `<span class="badge badge-warn" style="margin-left:6px;">Bắt buộc MC</span>` : ""}
        </td>
        <td class="text-center tabular" style="font-size:12.5px;color:var(--text-secondary);">0 – ${tc.diemToiDa}</td>
        <td class="text-center tabular">${tc.diemToiDa}</td>
        <td class="text-center">
          <input type="number" min="0" max="${tc.diemToiDa}" step="1"
            class="input input-score sv-score-input"
            data-tc="${tc.maTieuChi}" data-max="${tc.diemToiDa}"
            value="${ct?.diemSV ?? 0}" ${locked ? "disabled" : ""}
            oninput="recalcSvTotals()" />
        </td>
        <td class="text-center">
          <button type="button" class="btn btn-sm" onclick="openMcModal('${ct?.maChiTiet}','${tc.maTieuChi}')">
            ${mcs.length > 0 ? `Xem / Thêm (${mcs.length})` : "Đính kèm"}
          </button>
        </td>
      </tr>`;
  }).join("");

  document.getElementById("appRoot").innerHTML = `
    <div class="info-strip">
      <div class="info-cell"><div class="info-label">Sinh viên</div><div class="info-value">${state.user.hoTen} (${state.user.id})</div></div>
      <div class="info-cell"><div class="info-label">Lớp / Khoa</div><div class="info-value">${state.user.maLop} — ${state.user.tenKhoa}</div></div>
      <div class="info-cell"><div class="info-label">Hạn SV nộp (${dot.maDot})</div><div class="info-value tabular">${dot.ngayKT_SV}</div></div>
      <div class="info-cell"><div class="info-label">Trạng thái phiếu</div><div class="info-value">${badgeHtml(phieu.trangThai)}</div></div>
      <div class="info-cell"><div class="info-label">Tổng điểm tự chấm</div><div class="info-value tabular"><span id="svTotalScore">${phieu.tongDiemSV}</span> / 100 · <span id="svTotalRank">${tinhXepLoaiClient(phieu.tongDiemSV)}</span></div></div>
    </div>

    <div id="svPhieuAlert"></div>

    ${phieu.trangThai === "YEU_CAU_BO_SUNG" ? `<div class="alert alert-danger"><b>Cấp lớp yêu cầu bổ sung minh chứng:</b> Vui lòng kiểm tra lại các tệp đính kèm và nhấn "Gửi phiếu đánh giá" lại.</div>` : ""}

    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Phiếu Tự Đánh giá Kết quả Rèn luyện (${phieu.maPhieu})</h2>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          ${!locked ? `
            <button class="btn" onclick="saveSvPhieu(false)">Lưu phiếu tạm</button>
            <button class="btn btn-primary" onclick="saveSvPhieu(true)">Gửi phiếu đánh giá</button>
          ` : `<span class="badge badge-neutral">Phiếu đã khóa chỉnh sửa</span>`}
        </div>
      </div>
      <div class="panel-body" style="padding:0;">
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th style="width:90px;">Mã</th>
                <th>Nội dung tiêu chí đánh giá</th>
                <th class="text-center" style="width:90px;">Khung</th>
                <th class="text-center" style="width:80px;">Tối đa</th>
                <th class="text-center" style="width:100px;">SV tự chấm</th>
                <th class="text-center" style="width:130px;">Minh chứng</th>
              </tr>
            </thead>
            <tbody>${rowsHtml}</tbody>
          </table>
        </div>
      </div>
    </div>
  `;
  recalcSvTotals();
}

function recalcSvTotals() {
  const inputs = [...document.querySelectorAll(".sv-score-input")];
  let total = 0;
  const grpTotals = {};
  inputs.forEach(inp => {
    const val = parseInt(inp.value, 10);
    const max = parseInt(inp.dataset.max, 10);
    const tc = inp.dataset.tc;
    if (isNaN(val) || val < 0 || val > max) {
      inp.classList.add("input-error");
    } else {
      inp.classList.remove("input-error");
      total += val;
      const root = tc.split(".")[0];
      grpTotals[root] = (grpTotals[root] || 0) + val;
    }
  });
  Object.entries(grpTotals).forEach(([k, v]) => {
    const el = document.getElementById(`grp_${k}`);
    if (el) el.textContent = v;
  });
  const totEl = document.getElementById("svTotalScore");
  const rankEl = document.getElementById("svTotalRank");
  if (totEl) totEl.textContent = total;
  if (rankEl) rankEl.textContent = tinhXepLoaiClient(total);
}

async function saveSvPhieu(submit) {
  const inputs = [...document.querySelectorAll(".sv-score-input")];
  const scores = [];
  for (const inp of inputs) {
    const val = parseInt(inp.value, 10);
    const max = parseInt(inp.dataset.max, 10);
    if (isNaN(val) || val < 0 || val > max) {
      inp.classList.add("input-error");
      inp.focus();
      showAlert("svPhieuAlert", "danger", `Lỗi nhập liệu tại tiêu chí <b>${inp.dataset.tc}</b>: Điểm phải là số nguyên từ 0 đến ${max} (RB4).`);
      return;
    }
    scores.push({ maTieuChi: inp.dataset.tc, diemSV: val });
  }

  try {
    const res = await api("/api/sv/phieu/save", {
      method: "POST",
      body: JSON.stringify({ maPhieu: state.svPhieuData.phieu.maPhieu, scores, submit })
    });
    if (res.alreadySubmitted) {
      showAlert("svPhieuAlert", "warn", res.message);
    } else {
      await renderSvTuDanhGia();
      showAlert("svPhieuAlert", "success", res.message);
    }
  } catch (err) {
    const extra = err.missingCriteria ? `<ul style="margin:6px 0 0 18px;">${err.missingCriteria.map(x => `<li>${x}</li>`).join("")}</ul>` : "";
    showAlert("svPhieuAlert", "danger", (err.message || "Lỗi lưu phiếu.") + extra);
  }
}

function openMcModal(maChiTiet, maTieuChi) {
  const mcs = (state.svPhieuData?.minhChungs || []).filter(m => m.maChiTiet === maChiTiet);
  openModal(`Minh chứng cho tiêu chí ${maTieuChi}`, `
    <div id="mcModalAlert"></div>
    <div class="field">
      <label>Tên mô tả minh chứng</label>
      <input id="mcTen" class="input" placeholder="VD: Giấy chứng nhận tham gia Hội thảo NCKH" />
    </div>
    <div class="field">
      <label>Chọn tệp tin (PDF, JPG, JPEG, PNG — tối đa 5.0 MB)</label>
      <input id="mcFile" type="file" class="input" accept=".pdf,.jpg,.jpeg,.png" />
    </div>
    <div style="display:flex;justify-content:flex-end;gap:8px;margin-bottom:14px;">
      <button class="btn btn-primary" onclick="uploadMc('${maChiTiet}')">Tải lên minh chứng</button>
    </div>
    <div style="border-top:1px solid var(--border-color);padding-top:12px;">
      <strong style="font-size:13px;">Danh sách tệp đã đính kèm (${mcs.length}):</strong>
      ${mcs.length === 0 ? `<div style="color:var(--text-muted);font-size:13px;margin-top:6px;">Chưa có tệp minh chứng nào.</div>` : `
        <table class="data-table" style="margin-top:8px;">
          <thead><tr><th>Tên minh chứng</th><th>Tệp</th><th class="text-center">Dung lượng</th><th class="text-center">Xóa</th></tr></thead>
          <tbody>
            ${mcs.map(m => `
              <tr>
                <td>${m.tenMinhChung}</td>
                <td style="font-size:12px;">${m.tenTapTin}</td>
                <td class="text-center tabular">${m.dungLuongMB} MB</td>
                <td class="text-center"><button class="btn btn-sm" onclick="deleteMc('${m.maMinhChung}')">Xóa</button></td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      `}
    </div>
  `);
}

async function uploadMc(maChiTiet) {
  const ten = document.getElementById("mcTen").value.trim();
  const fileInput = document.getElementById("mcFile");
  const file = fileInput.files[0];
  if (!file) {
    showAlert("mcModalAlert", "danger", "Vui lòng chọn tệp tin minh chứng.");
    return;
  }
  const sizeMB = file.size / (1024 * 1024);
  try {
    await api("/api/sv/minhchung", {
      method: "POST",
      body: JSON.stringify({
        maChiTiet,
        tenMinhChung: ten || file.name,
        tenTapTin: file.name,
        dungLuongMB: Math.max(0.01, sizeMB)
      })
    });
    closeModal();
    if (state.activeTab === "sv_tu_danh_gia") await renderSvTuDanhGia();
    else await renderSvMinhChung();
  } catch (err) {
    showAlert("mcModalAlert", "danger", err.message || "Tệp không hợp lệ.");
  }
}

async function deleteMc(id) {
  await api(`/api/sv/minhchung/${id}`, { method: "DELETE" });
  closeModal();
  if (state.activeTab === "sv_tu_danh_gia") await renderSvTuDanhGia();
  else await renderSvMinhChung();
}

// ============================================================================
// SINH VIÊN: QUẢN LÝ MINH CHỨNG
// ============================================================================
async function renderSvMinhChung() {
  const data = await api(`/api/sv/phieu?maSV=${encodeURIComponent(state.user.id)}&maDot=${encodeURIComponent(state.currentDot)}`);
  state.svPhieuData = data;
  const { chiTiets, minhChungs } = data;
  const leafIds = new Set(state.overview.leafIds);
  const mcTieuChis = state.overview.tieuChis.filter(t => leafIds.has(t.maTieuChi));
  const ctByTc = Object.fromEntries(chiTiets.map(c => [c.maTieuChi, c.maChiTiet]));
  const tcByCt = Object.fromEntries(chiTiets.map(c => [c.maChiTiet, c.maTieuChi]));

  document.getElementById("appRoot").innerHTML = `
    <div class="split-2">
      <div class="panel">
        <div class="panel-header"><h2 class="panel-title">Tải lên minh chứng mới (RB8)</h2></div>
        <div class="panel-body">
          <div id="mcPageAlert"></div>
          <div class="field">
            <label>Chọn tiêu chí áp dụng</label>
            <select id="mcSelectTc" class="select">
              ${mcTieuChis.map(t => `<option value="${ctByTc[t.maTieuChi]}">${t.maTieuChi} — ${t.tenTieuChi}</option>`).join("")}
            </select>
          </div>
          <div class="field">
            <label>Tên mô tả minh chứng</label>
            <input id="mcPageTen" class="input" placeholder="VD: Giấy xác nhận Tuần SHCD 2026" />
          </div>
          <div class="field">
            <label>Tệp tin (PDF, JPG, JPEG, PNG ≤ 5 MB)</label>
            <input id="mcPageFile" type="file" class="input" accept=".pdf,.jpg,.jpeg,.png" />
          </div>
          <button class="btn btn-primary" style="width:100%;" onclick="uploadMcFromPage()">Tải lên hệ thống</button>
        </div>
      </div>

      <div class="panel">
        <div class="panel-header"><h2 class="panel-title">Danh sách minh chứng đã tải (${minhChungs.length} tệp)</h2></div>
        <div class="panel-body" style="padding:0;">
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr><th>Tiêu chí</th><th>Tên minh chứng &amp; Tệp</th><th class="text-center">Định dạng</th><th class="text-center">Dung lượng</th><th class="text-center">Ngày tải</th><th class="text-center">Thao tác</th></tr>
              </thead>
              <tbody>
                ${minhChungs.length === 0 ? `<tr><td colspan="6" class="text-center" style="color:var(--text-muted);">Chưa có minh chứng nào trong đợt này.</td></tr>` :
                minhChungs.map(m => `
                  <tr>
                    <td><b>${tcByCt[m.maChiTiet] || ""}</b></td>
                    <td>${m.tenMinhChung}<div style="font-size:12px;color:var(--text-muted);">${m.tenTapTin}</div></td>
                    <td class="text-center"><span class="badge badge-info">${m.dinhDang.toUpperCase()}</span></td>
                    <td class="text-center tabular">${m.dungLuongMB} MB</td>
                    <td class="text-center tabular">${m.ngayTaiLen}</td>
                    <td class="text-center"><button class="btn btn-sm" onclick="deleteMc('${m.maMinhChung}')">Xóa</button></td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  `;
}

async function uploadMcFromPage() {
  const maChiTiet = document.getElementById("mcSelectTc").value;
  const ten = document.getElementById("mcPageTen").value.trim();
  const file = document.getElementById("mcPageFile").files[0];
  if (!file) return showAlert("mcPageAlert", "danger", "Vui lòng chọn tệp tin.");
  try {
    await api("/api/sv/minhchung", {
      method: "POST",
      body: JSON.stringify({ maChiTiet, tenMinhChung: ten || file.name, tenTapTin: file.name, dungLuongMB: Math.max(0.01, file.size / (1024 * 1024)) })
    });
    await renderSvMinhChung();
  } catch (err) {
    showAlert("mcPageAlert", "danger", err.message || "Lỗi tải lên.");
  }
}

// ============================================================================
// SINH VIÊN: KHIẾU NẠI & TRA CỨU
// ============================================================================
async function renderSvKhieuNai() {
  const [phieuRes, knList] = await Promise.all([
    api(`/api/sv/phieu?maSV=${encodeURIComponent(state.user.id)}&maDot=${encodeURIComponent(state.currentDot)}`),
    api(`/api/sv/khieunai?maSV=${encodeURIComponent(state.user.id)}`)
  ]);
  const leafIds = new Set(state.overview.leafIds);
  const mcTieuChis = state.overview.tieuChis.filter(t => leafIds.has(t.maTieuChi));

  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Gửi đơn phản hồi / khiếu nại điểm rèn luyện (${state.currentDot})</h2></div>
      <div class="panel-body">
        <div id="svKnAlert"></div>
        <div class="form-grid">
          <div class="field">
            <label>Mục tiêu chí đề nghị xem xét</label>
            <select id="knTc" class="select">
              ${mcTieuChis.map(t => `<option value="${t.maTieuChi}">${t.maTieuChi} — ${t.tenTieuChi}</option>`).join("")}
            </select>
          </div>
          <div class="field">
            <label>Tên tệp minh chứng bổ sung (nếu có)</label>
            <input id="knFile" class="input" placeholder="VD: giay_xac_nhan_bo_sung.pdf" />
          </div>
        </div>
        <div class="field">
          <label>Nội dung trình bày / Lý do khiếu nại</label>
          <textarea id="knNoiDung" class="textarea" rows="3" placeholder="Trình bày rõ lý do đề nghị điều chỉnh điểm..."></textarea>
        </div>
        <button class="btn btn-primary" onclick="submitSvKhieuNai('${phieuRes.phieu.maPhieu}')">Gửi đơn phản hồi</button>
      </div>
    </div>

    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Lịch sử đơn khiếu nại &amp; Kết quả giải quyết</h2></div>
      <div class="panel-body" style="padding:0;">
        <div class="table-wrap">
          <table class="data-table">
            <thead><tr><th>Mã đơn</th><th>Ngày gửi</th><th>Tiêu chí</th><th>Nội dung</th><th>Trạng thái</th><th>Kết quả phản hồi</th></tr></thead>
            <tbody>
              ${knList.length === 0 ? `<tr><td colspan="6" class="text-center" style="color:var(--text-muted);">Chưa có đơn khiếu nại nào.</td></tr>` :
              knList.map(k => `
                <tr>
                  <td><b>${k.maDon}</b></td>
                  <td class="tabular">${k.ngayGui}</td>
                  <td>${k.maTieuChi}</td>
                  <td>${k.noiDung}${k.fileDinhKem ? `<div style="font-size:12px;color:var(--navy-700);">Đính kèm: ${k.fileDinhKem}</div>` : ""}</td>
                  <td><span class="badge ${k.trangThai === 'CHAP_NHAN' ? 'badge-success' : k.trangThai === 'TU_CHOI' ? 'badge-danger' : 'badge-warn'}">${k.trangThai}</span></td>
                  <td>${k.ketQuaPhanHoi || "<span style='color:var(--text-muted);'>Đang chờ xử lý</span>"}</td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `;
}

async function submitSvKhieuNai(maPhieu) {
  try {
    await api("/api/sv/khieunai", {
      method: "POST",
      body: JSON.stringify({
        maPhieu,
        maSV: state.user.id,
        maTieuChi: document.getElementById("knTc").value,
        noiDung: document.getElementById("knNoiDung").value,
        fileDinhKem: document.getElementById("knFile").value
      })
    });
    await renderSvKhieuNai();
    showAlert("svKnAlert", "success", "Đã gửi đơn phản hồi thành công.");
  } catch (err) {
    showAlert("svKnAlert", "danger", err.message || "Không thể gửi đơn.");
  }
}

async function renderSvTraCuu() {
  const list = await api(`/api/sv/history?maSV=${encodeURIComponent(state.user.id)}`);
  const cur = list.find(x => x.phieu.maDot === state.currentDot) || list[0];

  document.getElementById("appRoot").innerHTML = `
    ${cur ? `
    <div class="info-strip">
      <div class="info-cell"><div class="info-label">Đợt đang xem</div><div class="info-value">${cur.dot?.hocKy} (${cur.dot?.namHoc})</div></div>
      <div class="info-cell"><div class="info-label">Điểm SV tự chấm</div><div class="info-value tabular">${cur.phieu.tongDiemSV}</div></div>
      <div class="info-cell"><div class="info-label">Điểm Cấp Lớp</div><div class="info-value tabular">${cur.phieu.tongDiemLop ?? "—"}</div></div>
      <div class="info-cell"><div class="info-label">Điểm Chính thức</div><div class="info-value tabular">${cur.phieu.tongDiemChinhThuc ?? cur.phieu.tongDiemKhoa ?? "—"}</div></div>
      <div class="info-cell"><div class="info-label">Xếp loại</div><div class="info-value">${xepLoaiBadge(cur.phieu.xepLoai)}</div></div>
    </div>

    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Chi tiết bảng điểm theo 5 nhóm tiêu chí</h2>
        <button class="btn btn-sm" onclick="window.print()">In phiếu điểm</button>
      </div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Nhóm</th><th>Nội dung tiêu chí</th><th class="text-center">Tối đa</th><th class="text-center">SV chấm</th><th class="text-center">Lớp duyệt</th><th class="text-center">Khoa duyệt</th><th class="text-center">Chính thức</th></tr></thead>
          <tbody>
            ${cur.nhomDiem.map(n => `
              <tr>
                <td><b>${n.maTieuChi}</b></td>
                <td>${n.tenTieuChi}</td>
                <td class="text-center tabular">${n.diemToiDa}</td>
                <td class="text-center tabular">${n.diemSV}</td>
                <td class="text-center tabular">${n.diemLop ?? "—"}</td>
                <td class="text-center tabular">${n.diemKhoa ?? "—"}</td>
                <td class="text-center tabular"><b>${n.diemChot ?? "—"}</b></td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>` : `<div class="alert alert-info">Chưa có dữ liệu phiếu đánh giá.</div>`}

    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Lịch sử kết quả rèn luyện toàn khóa</h2></div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Năm học</th><th>Học kỳ</th><th class="text-center">SV chấm</th><th class="text-center">Lớp</th><th class="text-center">Chính thức</th><th class="text-center">Xếp loại</th><th>Trạng thái / Quyết định</th></tr></thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="tabular">${x.dot?.namHoc || ""}</td>
                <td>${x.dot?.hocKy || x.phieu.maDot}</td>
                <td class="text-center tabular">${x.phieu.tongDiemSV}</td>
                <td class="text-center tabular">${x.phieu.tongDiemLop ?? "—"}</td>
                <td class="text-center tabular"><b>${x.phieu.tongDiemChinhThuc ?? "—"}</b></td>
                <td class="text-center">${xepLoaiBadge(x.phieu.xepLoai)}</td>
                <td>${badgeHtml(x.phieu.trangThai)} ${x.phieu.soQuyetDinh ? `<span style="font-size:12px;color:var(--text-secondary);margin-left:6px;">${x.phieu.soQuyetDinh}</span>` : ""}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

// ============================================================================
// CẤP LỚP (BCS / CVHT)
// ============================================================================
function getLopForUser() {
  if (state.user.maLop) return state.user.maLop;
  if (state.selectedLop) return state.selectedLop;
  return state.user.assignedLops?.[0] || state.overview.lops[0]?.maLop;
}

async function renderLopCham() {
  const maLop = getLopForUser();
  state.selectedLop = maLop;
  const data = await api(`/api/lop/danhsach?maLop=${encodeURIComponent(maLop)}&maDot=${encodeURIComponent(state.currentDot)}`);
  state.lopData = data;

  if (!state.selectedLopSvId || !data.rows.some(r => r.sinhVien.maSV === state.selectedLopSvId)) {
    state.selectedLopSvId = data.rows[0]?.sinhVien.maSV;
  }
  const activeRow = data.rows.find(r => r.sinhVien.maSV === state.selectedLopSvId);
  const tcMap = Object.fromEntries(state.overview.tieuChis.map(t => [t.maTieuChi, t]));

  document.getElementById("appRoot").innerHTML = `
    <div class="info-strip">
      <div class="info-cell"><div class="info-label">Lớp sinh hoạt</div><div class="info-value">${data.lop.maLop} (Sĩ số: ${data.lop.siSo})</div></div>
      <div class="info-cell"><div class="info-label">Đợt đánh giá</div><div class="info-value">${state.currentDot}</div></div>
      <div class="info-cell"><div class="info-label">Biên bản họp lớp (RB11)</div><div class="info-value">${data.bienBan ? `<span class="badge ${data.bienBan.tyLeDongThuan > 50 ? 'badge-success' : 'badge-danger'}">Đồng thuận ${data.bienBan.tyLeDongThuan}%</span>` : `<span class="badge badge-warn">Chưa lập biên bản</span>`}</div></div>
      ${state.user.assignedLops?.length > 1 ? `
        <div class="info-cell">
          <div class="info-label">Chọn lớp phụ trách</div>
          <select class="select" onchange="state.selectedLop=this.value;renderLopCham();">
            ${state.user.assignedLops.map(l => `<option value="${l}" ${l === maLop ? "selected" : ""}>${l}</option>`).join("")}
          </select>
        </div>` : ""}
    </div>

    <div class="split-2">
      <div class="panel">
        <div class="panel-header"><h2 class="panel-title">Danh sách sinh viên (${data.rows.length})</h2></div>
        <div class="panel-body" style="padding:0;">
          <table class="data-table">
            <thead><tr><th>MSSV / Họ tên</th><th class="text-center">SV</th><th class="text-center">Lớp</th><th>Trạng thái</th></tr></thead>
            <tbody>
              ${data.rows.map(r => `
                <tr class="clickable ${r.sinhVien.maSV === state.selectedLopSvId ? "selected" : ""}" onclick="state.selectedLopSvId='${r.sinhVien.maSV}';renderLopCham();">
                  <td><b>${r.sinhVien.hoTen}</b><div style="font-size:12px;color:var(--text-muted);">${r.sinhVien.maSV}</div></td>
                  <td class="text-center tabular">${r.phieu?.tongDiemSV ?? "—"}</td>
                  <td class="text-center tabular"><b>${r.phieu?.tongDiemLop ?? "—"}</b></td>
                  <td>${badgeHtml(r.phieu?.trangThai)}</td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>

      <div class="panel">
        <div class="panel-header">
          <h2 class="panel-title">Chi tiết phiếu: ${activeRow?.sinhVien.hoTen} (${activeRow?.sinhVien.maSV})</h2>
          ${activeRow?.phieu ? `<div>${badgeHtml(activeRow.phieu.trangThai)}</div>` : ""}
        </div>
        <div class="panel-body">
          <div id="lopChamAlert"></div>
          ${!activeRow?.phieu ? `<div class="alert alert-info">Sinh viên chưa tạo phiếu trong đợt này.</div>` : `
            <div class="alert alert-info" style="font-size:12.5px;">
              <b>Quy tắc RB10:</b> Khi điều chỉnh <b>Điểm Lớp khác Điểm SV</b>, bắt buộc nhập lý do vào cột Ghi chú điều chỉnh.
            </div>
            <div class="table-wrap">
              <table class="data-table">
                <thead><tr><th>Tiêu chí</th><th class="text-center">Tối đa</th><th class="text-center">Minh chứng</th><th class="text-center">SV</th><th class="text-center">Lớp chấm</th><th>Ghi chú điều chỉnh (RB10)</th></tr></thead>
                <tbody>
                  ${activeRow.chiTiets.map(ct => {
                    const tc = tcMap[ct.maTieuChi];
                    const mcs = activeRow.minhChungs.filter(m => m.maChiTiet === ct.maChiTiet);
                    const valLop = ct.diemLop ?? ct.diemSV;
                    return `
                      <tr>
                        <td><b>${tc?.maTieuChi}</b><div style="font-size:12.5px;color:var(--text-secondary);">${tc?.tenTieuChi || ""}</div></td>
                        <td class="text-center tabular">${tc?.diemToiDa}</td>
                        <td class="text-center">${mcs.length > 0 ? mcs.map(m => `<span class="badge badge-info" title="${m.tenTapTin}">${m.dinhDang.toUpperCase()}</span>`).join(" ") : (tc?.yeuCauMinhChung ? `<span class="badge badge-danger">Thiếu</span>` : "—")}</td>
                        <td class="text-center tabular">${ct.diemSV}</td>
                        <td class="text-center">
                          <input type="number" min="0" max="${tc?.diemToiDa}" class="input input-score lop-score-input" data-tc="${ct.maTieuChi}" value="${valLop}" />
                        </td>
                        <td>
                          <input type="text" class="input lop-note-input" data-tc="${ct.maTieuChi}" value="${ct.ghiChuDieuChinh || ""}" placeholder="Nhập lý do nếu lệch điểm..." />
                        </td>
                      </tr>`;
                  }).join("")}
                </tbody>
              </table>
            </div>
            <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:14px;flex-wrap:wrap;">
              <button class="btn" onclick="submitLopCham('${activeRow.phieu.maPhieu}', false, true)">Yêu cầu SV bổ sung MC</button>
              <button class="btn" onclick="submitLopCham('${activeRow.phieu.maPhieu}', false, false)">Lưu điểm tạm</button>
              <button class="btn btn-success" onclick="submitLopCham('${activeRow.phieu.maPhieu}', true, false)">Xác nhận &amp; Duyệt cấp lớp</button>
            </div>
          `}
        </div>
      </div>
    </div>
  `;
}

async function submitLopCham(maPhieu, approve, requestSupplement) {
  const scoreInputs = [...document.querySelectorAll(".lop-score-input")];
  const noteInputs = Object.fromEntries([...document.querySelectorAll(".lop-note-input")].map(i => [i.dataset.tc, i.value]));
  const scores = scoreInputs.map(i => ({
    maTieuChi: i.dataset.tc,
    diemLop: parseInt(i.value, 10) || 0,
    ghiChu: noteInputs[i.dataset.tc] || ""
  }));

  try {
    const res = await api("/api/lop/cham", {
      method: "POST",
      body: JSON.stringify({ maPhieu, nguoiCham: state.user.hoTen, scores, approve, requestSupplement })
    });
    await renderLopCham();
    showAlert("lopChamAlert", "success", res.message);
  } catch (err) {
    showAlert("lopChamAlert", "danger", err.message || "Lỗi chấm điểm cấp lớp.");
  }
}

async function renderLopBienBan() {
  const maLop = getLopForUser();
  const data = await api(`/api/lop/danhsach?maLop=${encodeURIComponent(maLop)}&maDot=${encodeURIComponent(state.currentDot)}`);
  const bb = data.bienBan;

  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Biên bản họp xét Kết quả Rèn luyện Cấp lớp — ${data.lop.maLop} (${state.currentDot})</h2>
        <span class="badge badge-info">Sĩ số lớp: ${data.lop.siSo} SV</span>
      </div>
      <div class="panel-body">
        <div id="bbAlert"></div>
        <div class="alert alert-info" style="font-size:12.5px;">
          <b>Quy tắc RB11:</b> Tổng (Sĩ số có mặt + Sĩ số vắng) phải bằng sĩ số lớp (${data.lop.siSo}). Phiếu chỉ được chuyển sang <b>Lớp đã duyệt</b> khi tỷ lệ đồng thuận &gt; 50%.
        </div>
        <div class="form-grid">
          <div class="field"><label>Thời gian họp</label><input id="bbTime" class="input" value="${bb?.thoiGianHop || "2026-12-14 14:00"}" /></div>
          <div class="field"><label>Địa điểm</label><input id="bbPlace" class="input" value="${bb?.diaDiem || "Phòng B.204 - 280 An Dương Vương"}" /></div>
          <div class="field"><label>Số SV có mặt</label><input id="bbPresent" type="number" class="input" value="${bb?.siSoCoMat ?? data.lop.siSo - 2}" /></div>
          <div class="field"><label>Số SV vắng mặt</label><input id="bbAbsent" type="number" class="input" value="${bb?.siSoVang ?? 2}" /></div>
          <div class="field"><label>Tỷ lệ đồng thuận (%)</label><input id="bbRatio" type="number" step="0.1" class="input" value="${bb?.tyLeDongThuan ?? 93.3}" /></div>
          <div class="field"><label>Tệp biên bản scan</label><input id="bbFile" class="input" value="${bb?.fileBienBanURL || `BienBan_${maLop}_${state.currentDot}.pdf`}" /></div>
        </div>
        <div class="field">
          <label>Ý kiến nhận xét &amp; kiến nghị của Cố vấn học tập</label>
          <textarea id="bbNote" class="textarea" rows="3">${bb?.yKienNhanXet || `Tập thể lớp ${maLop} đã họp công khai, đối soát minh chứng và thống nhất bảng điểm rèn luyện chuyển lên Hội đồng Khoa.`}</textarea>
        </div>
        <button class="btn btn-primary" onclick="saveBienBan('${maLop}')">Lưu biên bản họp lớp</button>
      </div>
    </div>
  `;
}

async function saveBienBan(maLop) {
  try {
    const res = await api("/api/lop/bienban", {
      method: "POST",
      body: JSON.stringify({
        maLop,
        maDot: state.currentDot,
        thoiGianHop: document.getElementById("bbTime").value,
        diaDiem: document.getElementById("bbPlace").value,
        siSoCoMat: parseInt(document.getElementById("bbPresent").value, 10) || 0,
        siSoVang: parseInt(document.getElementById("bbAbsent").value, 10) || 0,
        tyLeDongThuan: parseFloat(document.getElementById("bbRatio").value) || 0,
        yKienNhanXet: document.getElementById("bbNote").value,
        fileBienBanURL: document.getElementById("bbFile").value
      })
    });
    showAlert("bbAlert", "success", res.message);
  } catch (err) {
    showAlert("bbAlert", "danger", err.message || "Lỗi lưu biên bản.");
  }
}

async function renderLopKhieuNai() {
  const maLop = getLopForUser();
  const list = await api(`/api/lop/khieunai?maLop=${encodeURIComponent(maLop)}`);
  renderKhieuNaiProcessor(`Xử lý phản hồi & kiến nghị — Lớp ${maLop}`, list);
}

function renderKhieuNaiProcessor(title, list) {
  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">${title} (${list.length})</h2></div>
      <div class="panel-body" style="padding:0;">
        <div id="knProcAlert" style="padding:12px 16px 0;"></div>
        <table class="data-table">
          <thead><tr><th>Mã đơn</th><th>Sinh viên</th><th>Tiêu chí</th><th>Nội dung kiến nghị</th><th>Trạng thái</th><th>Xử lý</th></tr></thead>
          <tbody>
            ${list.length === 0 ? `<tr><td colspan="6" class="text-center" style="color:var(--text-muted);">Không có đơn kiến nghị nào.</td></tr>` :
            list.map(x => `
              <tr>
                <td><b>${x.don.maDon}</b><div style="font-size:12px;color:var(--text-muted);">${x.don.ngayGui}</div></td>
                <td><b>${x.sinhVien.hoTen}</b><div style="font-size:12px;color:var(--text-muted);">${x.sinhVien.maSV}</div></td>
                <td>${x.don.maTieuChi}</td>
                <td>${x.don.noiDung}${x.don.fileDinhKem ? `<div style="font-size:12px;color:var(--navy-700);">Tệp: ${x.don.fileDinhKem}</div>` : ""}</td>
                <td><span class="badge ${x.don.trangThai === 'CHAP_NHAN' ? 'badge-success' : x.don.trangThai === 'TU_CHOI' ? 'badge-danger' : 'badge-warn'}">${x.don.trangThai}</span></td>
                <td>
                  ${x.don.trangThai === "CHO_XU_LY" ? `
                    <button class="btn btn-sm btn-primary" onclick="openXuLyKnModal('${x.don.maDon}','${x.don.maTieuChi}')">Giải quyết</button>
                  ` : `<span style="font-size:12.5px;">${x.don.ketQuaPhanHoi || ""}</span>`}
                </td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function openXuLyKnModal(maDon, maTieuChi) {
  openModal(`Giải quyết đơn ${maDon} (${maTieuChi})`, `
    <div id="knModalAlert"></div>
    <div class="field">
      <label>Quyết định xử lý</label>
      <select id="knDecision" class="select">
        <option value="true">Chấp nhận khiếu nại &amp; Điều chỉnh điểm</option>
        <option value="false">Từ chối khiếu nại (giữ nguyên điểm)</option>
      </select>
    </div>
    <div class="field">
      <label>Điểm điều chỉnh mới cho tiêu chí ${maTieuChi} (nếu chấp nhận)</label>
      <input id="knNewScore" type="number" class="input" placeholder="VD: 8" />
    </div>
    <div class="field">
      <label>Nội dung phản hồi chính thức cho sinh viên</label>
      <textarea id="knReply" class="textarea" rows="3" placeholder="Đã kiểm tra minh chứng hợp lệ..."></textarea>
    </div>
    <button class="btn btn-primary" onclick="submitXuLyKn('${maDon}')">Xác nhận giải quyết</button>
  `);
}

async function submitXuLyKn(maDon) {
  const chapNhan = document.getElementById("knDecision").value === "true";
  const rawScore = document.getElementById("knNewScore").value;
  const diemMoi = rawScore === "" ? null : parseInt(rawScore, 10);
  try {
    await api(`/api/khieunai/${maDon}/xuly`, {
      method: "POST",
      body: JSON.stringify({
        chapNhan,
        diemMoi,
        ketQuaPhanHoi: document.getElementById("knReply").value,
        nguoiXuLy: state.user.hoTen
      })
    });
    closeModal();
    renderActiveTab();
  } catch (err) {
    showAlert("knModalAlert", "danger", err.message || "Lỗi xử lý.");
  }
}

// ============================================================================
// CẤP KHOA (HỘI ĐỒNG KHOA)
// ============================================================================
async function renderKhoaDuyet() {
  const data = await api(`/api/khoa/danhsach?maKhoa=${encodeURIComponent(state.user.maKhoa || "")}&maDot=${encodeURIComponent(state.currentDot)}`);
  state.khoaData = data;

  document.getElementById("appRoot").innerHTML = `
    <div id="khoaAlert"></div>
    ${data.map(item => `
      <div class="panel">
        <div class="panel-header">
          <div>
            <h2 class="panel-title">Lớp ${item.lop.maLop} — ${item.lop.nganh} (Sĩ số: ${item.lop.siSo} | CVHT: ${item.cvht})</h2>
          </div>
          <div style="display:flex;align-items:center;gap:8px;">
            ${item.bienBan ? `<span class="badge badge-success">Biên bản: Đồng thuận ${item.bienBan.tyLeDongThuan}%</span>` : `<span class="badge badge-warn">Chưa có biên bản lớp</span>`}
            <button class="btn btn-sm btn-primary" onclick="approveKhoaLop('${item.lop.maLop}')">Phê duyệt lớp chuyển cấp Trường</button>
          </div>
        </div>
        <div class="panel-body" style="padding:0;">
          <table class="data-table">
            <thead><tr><th>MSSV</th><th>Họ và tên</th><th class="text-center">SV chấm</th><th class="text-center">Lớp duyệt</th><th class="text-center">Khoa duyệt</th><th class="text-center">Trạng thái</th></tr></thead>
            <tbody>
              ${item.phieus.map(x => `
                <tr>
                  <td class="tabular">${x.sinhVien.maSV}</td>
                  <td><b>${x.sinhVien.hoTen}</b></td>
                  <td class="text-center tabular">${x.phieu?.tongDiemSV ?? "—"}</td>
                  <td class="text-center tabular">${x.phieu?.tongDiemLop ?? "—"}</td>
                  <td class="text-center tabular"><b>${x.phieu?.tongDiemKhoa ?? "—"}</b></td>
                  <td class="text-center">${badgeHtml(x.phieu?.trangThai)}</td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>
    `).join("")}
  `;
}

async function approveKhoaLop(maLop) {
  try {
    const res = await api("/api/khoa/duyet-lop", {
      method: "POST",
      body: JSON.stringify({ maLop, maDot: state.currentDot, nguoiDuyet: state.user.hoTen })
    });
    await renderKhoaDuyet();
    showAlert("khoaAlert", "success", res.message);
  } catch (err) {
    showAlert("khoaAlert", "danger", err.message || "Lỗi phê duyệt.");
  }
}

async function renderKhoaKhieuNai() {
  const list = await api(`/api/khoa/khieunai?maKhoa=${encodeURIComponent(state.user.maKhoa || "")}`);
  renderKhieuNaiProcessor(`Giải quyết đơn khiếu nại — ${state.user.tenKhoa}`, list);
}

// ============================================================================
// ADMIN / PHÒNG CTCT-HSSV / HỘI ĐỒNG TRƯỜNG
// ============================================================================
async function renderAdminDot() {
  state.overview = await api("/api/overview");
  const dots = state.overview.dots;

  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Thiết lập / Cập nhật Đợt đánh giá (Kiểm tra RB1)</h2></div>
      <div class="panel-body">
        <div id="dotAlert"></div>
        <div class="form-grid">
          <div class="field"><label>Mã đợt</label><input id="dotMa" class="input" value="DOT2026_2" /></div>
          <div class="field"><label>Tên đợt đánh giá</label><input id="dotTen" class="input" value="Đánh giá kết quả rèn luyện Học kỳ 2 năm học 2026-2027" /></div>
          <div class="field"><label>Học kỳ</label><input id="dotHk" class="input" value="Học kỳ 2" /></div>
          <div class="field"><label>Năm học</label><input id="dotNh" class="input" value="2026-2027" /></div>
          <div class="field"><label>1. Bắt đầu SV chấm</label><input id="dotBdSv" type="date" class="input" value="2027-05-01" /></div>
          <div class="field"><label>2. Hạn chót SV nộp</label><input id="dotKtSv" type="date" class="input" value="2027-05-15" /></div>
          <div class="field"><label>3. Hạn chót Cấp Lớp</label><input id="dotKtLop" type="date" class="input" value="2027-05-25" /></div>
          <div class="field"><label>4. Hạn chót Cấp Khoa</label><input id="dotKtKhoa" type="date" class="input" value="2027-06-05" /></div>
          <div class="field"><label>5. Ngày công bố KQ</label><input id="dotCongBo" type="date" class="input" value="2027-06-15" /></div>
          <div class="field"><label>Trạng thái</label>
            <select id="dotStatus" class="select"><option value="DANG_MO">Đang mở (DANG_MO)</option><option value="DA_DONG">Đã đóng (DA_DONG)</option></select>
          </div>
        </div>
        <button class="btn btn-primary" onclick="saveDot()">Lưu đợt đánh giá</button>
      </div>
    </div>

    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Danh sách các đợt đánh giá</h2></div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Mã đợt</th><th>Tên đợt</th><th>Thời gian SV</th><th>Hạn Lớp / Khoa / Công bố</th><th>Trạng thái</th></tr></thead>
          <tbody>
            ${dots.map(d => `
              <tr>
                <td><b>${d.maDot}</b></td>
                <td>${d.tenDot}</td>
                <td class="tabular">${d.ngayBD_SV} → ${d.ngayKT_SV}</td>
                <td class="tabular">Lớp: ${d.ngayKT_Lop} | Khoa: ${d.ngayKT_Khoa} | CB: ${d.ngayCongBo}</td>
                <td><span class="badge ${d.trangThai === 'DANG_MO' ? 'badge-success' : 'badge-neutral'}">${d.trangThai}</span></td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function saveDot() {
  try {
    await api("/api/admin/dot", {
      method: "POST",
      body: JSON.stringify({
        maDot: document.getElementById("dotMa").value.trim(),
        tenDot: document.getElementById("dotTen").value.trim(),
        hocKy: document.getElementById("dotHk").value.trim(),
        namHoc: document.getElementById("dotNh").value.trim(),
        ngayBD_SV: document.getElementById("dotBdSv").value,
        ngayKT_SV: document.getElementById("dotKtSv").value,
        ngayKT_Lop: document.getElementById("dotKtLop").value,
        ngayKT_Khoa: document.getElementById("dotKtKhoa").value,
        ngayCongBo: document.getElementById("dotCongBo").value,
        trangThai: document.getElementById("dotStatus").value
      })
    });
    await renderAdminDot();
    showAlert("dotAlert", "success", "Đã lưu đợt đánh giá hợp lệ (RB1).");
  } catch (err) {
    showAlert("dotAlert", "danger", err.message || "Lỗi lưu đợt.");
  }
}

async function renderAdminTieuChi() {
  const roots = state.overview.tieuChis.filter(t => !t.maTieuChiCha);
  const sumRoots = roots.reduce((s, r) => s + r.diemToiDa, 0);

  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Cấu trúc Bộ tiêu chí Đánh giá Điểm rèn luyện (RB6)</h2>
        <span class="badge ${sumRoots === 100 ? 'badge-success' : 'badge-danger'}">Tổng điểm các nhóm gốc: ${sumRoots} / 100 điểm</span>
      </div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Mã</th><th>Tên tiêu chí</th><th>Cấp cha</th><th class="text-center">Điểm tối đa</th><th class="text-center">Mặc định</th><th class="text-center">Minh chứng</th></tr></thead>
          <tbody>
            ${state.overview.tieuChis.map(t => `
              <tr class="${!t.maTieuChiCha ? 'group-row' : ''}">
                <td>${t.maTieuChi}</td>
                <td>${t.tenTieuChi}</td>
                <td>${t.maTieuChiCha || "Gốc"}</td>
                <td class="text-center tabular">${t.diemToiDa}</td>
                <td class="text-center tabular">${t.diemMacDinh}</td>
                <td class="text-center">${t.yeuCauMinhChung ? `<span class="badge badge-warn">Bắt buộc</span>` : "Không"}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function renderAdminTruongDuyet() {
  const data = await api(`/api/khoa/danhsach?maKhoa=&maDot=${encodeURIComponent(state.currentDot)}`);
  const waiting = data.flatMap(d => d.phieus.filter(p => p.phieu?.trangThai === "DA_DUYET_KHOA").map(p => ({ lop: d.lop.maLop, ...p })));

  document.getElementById("appRoot").innerHTML = `
    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Xét duyệt Cấp Trường &amp; Ban hành Quyết định Công nhận (${state.currentDot})</h2></div>
      <div class="panel-body">
        <div id="truongAlert"></div>
        <div class="form-grid" style="align-items:end;">
          <div class="field" style="margin:0;">
            <label>Số Quyết định công nhận</label>
            <input id="soQdInput" class="input" value="QĐ số 2026/QĐ-ĐHSP ngày 16/12/2026" />
          </div>
          <div>
            <button class="btn btn-success" onclick="chotCongBo()" ${waiting.length === 0 ? "disabled" : ""}>
              Chốt &amp; Công bố chính thức (${waiting.length} phiếu đã duyệt Khoa)
            </button>
          </div>
        </div>
      </div>
    </div>

    <div class="panel">
      <div class="panel-header"><h2 class="panel-title">Danh sách hồ sơ chờ Hội đồng Trường chốt kết quả (${waiting.length})</h2></div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Lớp</th><th>MSSV</th><th>Họ và tên</th><th class="text-center">Điểm Khoa duyệt</th><th class="text-center">Xếp loại dự kiến</th><th>Trạng thái</th></tr></thead>
          <tbody>
            ${waiting.length === 0 ? `<tr><td colspan="6" class="text-center" style="color:var(--text-muted);">Không có phiếu nào đang chờ cấp Trường chốt trong đợt này.</td></tr>` :
            waiting.map(w => `
              <tr>
                <td>${w.lop}</td>
                <td class="tabular">${w.sinhVien.maSV}</td>
                <td><b>${w.sinhVien.hoTen}</b></td>
                <td class="text-center tabular"><b>${w.phieu.tongDiemKhoa}</b></td>
                <td class="text-center">${xepLoaiBadge(w.phieu.xepLoai)}</td>
                <td>${badgeHtml(w.phieu.trangThai)}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function chotCongBo() {
  try {
    const res = await api("/api/admin/chot-congbo", {
      method: "POST",
      body: JSON.stringify({
        maDot: state.currentDot,
        soQuyetDinh: document.getElementById("soQdInput").value.trim(),
        nguoiChot: state.user.hoTen
      })
    });
    await renderAdminTruongDuyet();
    showAlert("truongAlert", "success", res.message);
  } catch (err) {
    showAlert("truongAlert", "danger", err.message || "Lỗi công bố.");
  }
}

async function renderAdminThongKe() {
  const [tk, nhatKys] = await Promise.all([
    api(`/api/admin/thongke?maDot=${encodeURIComponent(state.currentDot)}&maKhoa=${encodeURIComponent(state.user.maKhoa || "")}`),
    api("/api/admin/nhatky")
  ]);

  const total = Math.max(1, tk.tongPhieu);
  const distRows = [
    { label: "Xuất sắc (90–100)", count: tk.dist.xuatSac },
    { label: "Tốt (80–89)", count: tk.dist.tot },
    { label: "Khá (65–79)", count: tk.dist.kha },
    { label: "Trung bình (50–64)", count: tk.dist.trungBinh },
    { label: "Yếu / Kém (< 50)", count: tk.dist.yeuKem }
  ];

  document.getElementById("appRoot").innerHTML = `
    <div class="info-strip">
      <div class="info-cell"><div class="info-label">Tổng phiếu đã ghi nhận</div><div class="info-value tabular">${tk.tongPhieu} / ${tk.tongSinhVien} SV</div></div>
      <div class="info-cell"><div class="info-label">Điểm rèn luyện trung bình</div><div class="info-value tabular">${tk.diemTrungBinh} đ</div></div>
      <div class="info-cell"><div class="info-label">Tỷ lệ Xuất sắc &amp; Tốt</div><div class="info-value tabular" style="color:var(--green-700);">${tk.tyLeXuatSacTot}%</div></div>
      <div class="info-cell"><div class="info-label">Tỷ lệ Yếu / Kém</div><div class="info-value tabular" style="color:var(--red-700);">${tk.tyLeYeuKem}%</div></div>
    </div>

    <div class="split-2">
      <div class="panel">
        <div class="panel-header"><h2 class="panel-title">Phân bố xếp loại (RB12)</h2></div>
        <div class="panel-body">
          ${distRows.map(r => {
            const pct = Math.round((r.count / total) * 100);
            return `
              <div style="margin-bottom:12px;">
                <div style="display:flex;justify-content:space-between;font-size:13px;margin-bottom:4px;">
                  <span>${r.label}</span>
                  <span class="tabular"><b>${r.count}</b> (${pct}%)</span>
                </div>
                <div class="bar-track"><div class="bar-fill" style="width:${pct}%"></div></div>
              </div>`;
          }).join("")}
        </div>
      </div>

      <div class="panel">
        <div class="panel-header"><h2 class="panel-title">Thống kê chi tiết theo lớp</h2></div>
        <div class="panel-body" style="padding:0;">
          <table class="data-table">
            <thead><tr><th>Lớp</th><th class="text-center">Sĩ số</th><th class="text-center">Đã đánh giá</th><th class="text-center">Xuất sắc</th><th class="text-center">Tốt</th><th class="text-center">Khá</th><th class="text-center">TB/Yếu</th><th class="text-center">Điểm TB</th></tr></thead>
            <tbody>
              ${tk.lopStats.map(l => `
                <tr>
                  <td><b>${l.maLop}</b></td>
                  <td class="text-center tabular">${l.siSo}</td>
                  <td class="text-center tabular">${l.daDanhGia}</td>
                  <td class="text-center tabular">${l.xuatSac}</td>
                  <td class="text-center tabular">${l.tot}</td>
                  <td class="text-center tabular">${l.kha}</td>
                  <td class="text-center tabular">${l.tbYeu}</td>
                  <td class="text-center tabular"><b>${l.diemTB}</b></td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Nhật ký thao tác hệ thống (Audit Log)</h2>
        ${state.user.userType === "ADMIN_CTSV" ? `<button class="btn btn-sm" onclick="resetDemoDb()">Khôi phục dữ liệu mẫu ban đầu</button>` : ""}
      </div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Thời gian</th><th>Người thực hiện</th><th>Vai trò</th><th>Hành động</th><th>Chi tiết</th></tr></thead>
          <tbody>
            ${nhatKys.slice(0, 15).map(n => `
              <tr>
                <td class="tabular" style="font-size:12.5px;">${n.thoiGian}</td>
                <td>${n.nguoiThucHien}</td>
                <td><span class="badge badge-neutral">${n.vaiTro}</span></td>
                <td><b>${n.hanhDong}</b></td>
                <td>${n.chiTiet}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function resetDemoDb() {
  await api("/api/admin/reset-db", { method: "POST" });
  renderActiveTab();
}

init();
