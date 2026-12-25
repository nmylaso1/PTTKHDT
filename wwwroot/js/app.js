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

function escapeHtml(str) {
  return String(str ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function badgeHtml(status) {
  const s = STATUS_MAP[status] || { label: status || "Chưa tạo", cls: "badge-neutral" };
  return `<span class="badge ${s.cls}">${s.label}</span>`;
}

// Chuyển mã trạng thái khiếu nại sang tiếng Việt dễ đọc
const KN_STATUS_MAP = {
  CHO_XU_LY: { label: "Chờ xử lý", cls: "badge-warn" },
  CHUYEN_KHOA: { label: "Đã chuyển lên Khoa", cls: "badge-info" },
  CHAP_NHAN: { label: "Đã chấp nhận", cls: "badge-success" },
  TU_CHOI: { label: "Từ chối", cls: "badge-danger" }
};

function knStatusBadge(status) {
  const s = KN_STATUS_MAP[status] || { label: status || "Chờ xử lý", cls: "badge-neutral" };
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
  try {
    state.overview = await api("/api/overview");
    const openDot = state.overview.dots.find(d => d.trangThai === "DANG_MO") || state.overview.dots[0];
    const savedDot = sessionStorage.getItem("hcmue_drl_current_dot");
    const hasSavedDot = savedDot && state.overview.dots.some(d => d.maDot === savedDot);
    state.currentDot = hasSavedDot ? savedDot : (openDot?.maDot || "");

    const savedUser = sessionStorage.getItem("hcmue_drl_user") || localStorage.getItem("hcmue_drl_user");
    if (savedUser) {
      state.user = JSON.parse(savedUser);
      sessionStorage.setItem("hcmue_drl_user", savedUser);
      setupAuthenticatedShell();
    } else {
      renderLogin();
    }
  } catch (err) {
    document.getElementById("appRoot").innerHTML = `
      <div class="panel" style="max-width:520px;margin:40px auto;">
        <div class="panel-body" style="text-align:center;padding:24px;">
          <div class="alert alert-danger" style="text-align:left;margin-bottom:14px;">
            <b>Không thể tải dữ liệu hệ thống:</b> ${escapeHtml(err?.message || "Máy chủ chưa sẵn sàng hoặc đang khởi động.")}
          </div>
          <button class="btn btn-primary" onclick="location.reload()">Thử lại</button>
        </div>
      </div>
    `;
  }
}

async function renderLogin() {
  document.body.classList.add("login-mode");
  document.getElementById("userBar").innerHTML = `<span class="role-tag">Chưa đăng nhập</span>`;
  document.getElementById("subnav").classList.add("hidden");

  const openDot = state.overview.dots.find(d => d.trangThai === "DANG_MO");
  const rememberedUser = localStorage.getItem("hcmue_remember_user") || "";
  const rawRole = localStorage.getItem("hcmue_remember_role") || "SV";
  const rememberedRole = ["SV", "BCS_CVHT", "KHOA", "ADMIN_CTSV"].includes(rawRole) ? rawRole : "SV";
  let rememberedPass = "";
  try {
    const rawPass = localStorage.getItem("hcmue_remember_pass");
    if (rawPass) rememberedPass = atob(rawPass);
  } catch { rememberedPass = ""; }

  document.getElementById("appRoot").innerHTML = `
    <div class="login-wrap">
      <div class="login-card">
        <div class="login-card-head">
          <img src="/images/logo-hcmue.png" alt="HCMUE" class="login-logo-img" />
          <div>
            <h1 class="login-title">Đăng nhập hệ thống</h1>
            <p class="login-subtitle">Cổng Quản lý Đánh giá Kết quả Rèn luyện Sinh viên</p>
          </div>
        </div>

        <div class="login-card-body">
          <form id="loginForm" onsubmit="handleLogin(event)">
            <div class="field">
              <label>Vai trò truy cập<span class="req-star">*</span></label>
              <div class="role-radio-group" style="display:grid;grid-template-columns:1fr 1fr;gap:8px 12px;">
                <label class="role-radio-item">
                  <input type="radio" name="roleType" value="SV" ${rememberedRole === "SV" ? "checked" : ""} onchange="updateLoginPlaceholder()" />
                  Sinh viên
                </label>
                <label class="role-radio-item">
                  <input type="radio" name="roleType" value="BCS_CVHT" ${rememberedRole === "BCS_CVHT" ? "checked" : ""} onchange="updateLoginPlaceholder()" />
                  BCS lớp / CVHT
                </label>
                <label class="role-radio-item">
                  <input type="radio" name="roleType" value="KHOA" ${rememberedRole === "KHOA" ? "checked" : ""} onchange="updateLoginPlaceholder()" />
                  Cán bộ Khoa
                </label>
                <label class="role-radio-item">
                  <input type="radio" name="roleType" value="ADMIN_CTSV" ${rememberedRole === "ADMIN_CTSV" ? "checked" : ""} onchange="updateLoginPlaceholder()" />
                  P.CTCT-HSSV
                </label>
              </div>
            </div>

            <div class="field">
              <label for="loginUser">Tên đăng nhập — MSSV / Mã CB / Email<span class="req-star">*</span></label>
              <input id="loginUser" class="input" value="${escapeHtml(rememberedUser)}" placeholder="Nhập MSSV, Mã cán bộ hoặc Email" autocomplete="username" required />
            </div>

            <div class="field">
              <label for="loginPass">Mật khẩu<span class="req-star">*</span></label>
              <div class="password-wrap">
                <input id="loginPass" type="password" class="input" value="${escapeHtml(rememberedPass)}" placeholder="Nhập mật khẩu" autocomplete="current-password" required />
                <button type="button" class="password-toggle" onclick="togglePasswordVisibility()" aria-label="Hiện hoặc ẩn mật khẩu" title="Hiện / ẩn mật khẩu">
                  <svg id="eyeIcon" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                    <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path>
                    <circle cx="12" cy="12" r="3"></circle>
                  </svg>
                </button>
              </div>
            </div>

            <div class="login-options">
              <label class="remember-check">
                <input type="checkbox" id="rememberMe" ${rememberedUser ? "checked" : ""} />
                Ghi nhớ đăng nhập
              </label>
              <a href="#" class="forgot-link" onclick="openForgotPasswordModal(event)">Quên mật khẩu?</a>
            </div>

            <div id="loginAlert" style="margin-bottom:10px;"></div>

            <button type="submit" class="btn btn-primary" style="width:100%;padding:9px 14px;">Đăng nhập hệ thống</button>
          </form>
        </div>
      </div>

      ${openDot ? `
      <div class="login-period-note">
        Đợt đang mở: <b>${escapeHtml(openDot.tenDot)}</b> — Hạn SV tự đánh giá: <b>${escapeHtml(openDot.ngayKT_SV)}</b>
      </div>` : ""}
    </div>
  `;
  updateLoginPlaceholder();
}

function updateLoginPlaceholder() {
  const input = document.getElementById("loginUser");
  const selected = document.querySelector('input[name="roleType"]:checked')?.value;
  if (!input) return;
  if (selected === "SV") input.placeholder = "VD: 50.01.104.160 hoặc Email sinh viên";
  else if (selected === "BCS_CVHT") input.placeholder = "VD: 50.01.104.027 (BCS) hoặc CB_CVHT_01 (CVHT)";
  else if (selected === "KHOA") input.placeholder = "VD: CB_KHOA_01 hoặc Email cán bộ Khoa";
  else input.placeholder = "VD: CB_ADMIN_01 hoặc Email P.CTCT-HSSV";
}

function togglePasswordVisibility() {
  const input = document.getElementById("loginPass");
  const icon = document.getElementById("eyeIcon");
  if (!input) return;
  const isHidden = input.type === "password";
  input.type = isHidden ? "text" : "password";
  if (icon) {
    icon.innerHTML = isHidden
      ? `<path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94"></path><path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19"></path><line x1="1" y1="1" x2="23" y2="23"></line>`
      : `<path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path><circle cx="12" cy="12" r="3"></circle>`;
  }
}

function openForgotPasswordModal(e) {
  e.preventDefault();
  openModal("Quên mật khẩu?", `
    <p style="margin-top:0;">Hệ thống sử dụng tài khoản được cấp bởi Trường Đại học Sư phạm TP. Hồ Chí Minh.</p>
    <ul style="padding-left:18px;margin:8px 0 14px;color:var(--text-secondary);">
      <li><b>Sinh viên:</b> Liên hệ Cố vấn học tập hoặc Phòng CTCT-HSSV để được cấp lại mật khẩu.</li>
      <li><b>Tài khoản mẫu (Demo):</b> Mật khẩu mặc định là <code>123456</code>.</li>
    </ul>
    <div style="text-align:right;">
      <button class="btn btn-primary btn-sm" onclick="closeModal()">Đã hiểu</button>
    </div>
  `);
}

async function handleLogin(e) {
  e.preventDefault();
  const roleType = document.querySelector('input[name="roleType"]:checked').value;
  const username = document.getElementById("loginUser").value.trim();
  const password = document.getElementById("loginPass").value;
  const remember = document.getElementById("rememberMe")?.checked;

  try {
    const user = await api("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ roleType, username, password })
    });
    if (remember) {
      localStorage.setItem("hcmue_remember_user", username);
      localStorage.setItem("hcmue_remember_role", roleType);
      localStorage.setItem("hcmue_remember_pass", btoa(password));
      localStorage.setItem("hcmue_drl_user", JSON.stringify(user));
    } else {
      localStorage.removeItem("hcmue_remember_user");
      localStorage.removeItem("hcmue_remember_role");
      localStorage.removeItem("hcmue_remember_pass");
      localStorage.removeItem("hcmue_drl_user");
    }
    state.user = user;
    sessionStorage.setItem("hcmue_drl_user", JSON.stringify(user));
    setupAuthenticatedShell();
  } catch (err) {
    showAlert("loginAlert", "danger", err.message || "Tài khoản hoặc mật khẩu chưa chính xác. Vui lòng kiểm tra lại!");
  }
}

function logout() {
  state.user = null;
  sessionStorage.removeItem("hcmue_drl_user");
  localStorage.removeItem("hcmue_drl_user");
  sessionStorage.removeItem("hcmue_drl_active_tab");
  sessionStorage.removeItem("hcmue_drl_current_dot");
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
  if (u.userType === "ADMIN_CTSV") {
    return [
      { id: "admin_dot", label: "Quản lý đợt đánh giá" },
      { id: "admin_tieu_chi", label: "Bộ tiêu chí (100đ)" },
      { id: "admin_truong_duyet", label: "Xét duyệt cấp Trường & Công bố" },
      { id: "admin_phan_quyen", label: "Tài khoản & Phân quyền" },
      { id: "admin_thong_ke", label: "Thống kê & Nhật ký" }
    ];
  }
  return [];
}

function setupAuthenticatedShell() {
  document.body.classList.remove("login-mode");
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
    sessionStorage.setItem("hcmue_drl_current_dot", sel.value);
    renderActiveTab();
  };

  const tabs = getTabsForUser(u);
  const savedTab = sessionStorage.getItem("hcmue_drl_active_tab");
  state.activeTab = tabs.some(t => t.id === savedTab) ? savedTab : tabs[0].id;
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
  sessionStorage.setItem("hcmue_drl_active_tab", tabId);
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
    case "admin_phan_quyen": return renderAdminPhanQuyen();
    case "admin_thong_ke": return renderAdminThongKe();
  }
}

// ============================================================================
// SINH VIÊN: TỰ ĐÁNH GIÁ
// ============================================================================
// Tính điểm có giới hạn trần từng mục (20/25/20/25/10) và [0, 100] giống Backend
function computeTreeScoresClient(tieuChis, leafScoreMap) {
  const childrenMap = {};
  for (const tc of tieuChis) {
    if (tc.maTieuChiCha) {
      if (!childrenMap[tc.maTieuChiCha]) childrenMap[tc.maTieuChiCha] = [];
      childrenMap[tc.maTieuChiCha].push(tc);
    }
  }
  const nodeTotals = {};
  function evalNode(node) {
    const children = childrenMap[node.maTieuChi];
    if (!children || children.length === 0) {
      return Number(leafScoreMap[node.maTieuChi] ?? 0);
    }
    let sum = children.reduce((acc, c) => acc + evalNode(c), 0);
    if (node.diemToiDa > 0) sum = Math.min(Math.max(sum, 0), node.diemToiDa);
    else if (node.diemToiDa < 0) sum = Math.min(Math.max(sum, node.diemToiDa), 0);
    sum = Math.round(sum * 100) / 100;
    nodeTotals[node.maTieuChi] = sum;
    return sum;
  }
  const roots = tieuChis.filter(t => !t.maTieuChiCha);
  const grandTotal = Math.round(Math.min(Math.max(roots.reduce((a, r) => a + evalNode(r), 0), 0), 100) * 100) / 100;
  return { nodeTotals, grandTotal };
}

// Sắp xếp bộ tiêu chí theo đúng thứ tự cây (Cha -> Con theo ThuTu)
function orderTieuChisTree(list) {
  const childrenMap = {};
  for (const t of list) {
    if (t.maTieuChiCha) {
      if (!childrenMap[t.maTieuChiCha]) childrenMap[t.maTieuChiCha] = [];
      childrenMap[t.maTieuChiCha].push(t);
    }
  }
  Object.values(childrenMap).forEach(arr => arr.sort((a, b) => a.thuTu - b.thuTu));
  const ordered = [];
  function visit(node) {
    ordered.push(node);
    for (const c of (childrenMap[node.maTieuChi] || [])) visit(c);
  }
  const roots = list.filter(t => !t.maTieuChiCha).sort((a, b) => a.thuTu - b.thuTu);
  roots.forEach(visit);
  return ordered;
}

async function renderSvTuDanhGia() {
  const data = await api(`/api/sv/phieu?maSV=${encodeURIComponent(state.user.id)}&maDot=${encodeURIComponent(state.currentDot)}`);
  state.svPhieuData = data;
  const { phieu, chiTiets, minhChungs, dot } = data;
  const ctMap = Object.fromEntries(chiTiets.map(c => [c.maTieuChi, c]));
  const leafIds = new Set(state.overview.leafIds);
  const locked = dot.trangThai !== "DANG_MO" || ["DA_DUYET_LOP", "DA_DUYET_KHOA", "DA_CHOT_CTSV"].includes(phieu.trangThai);
  const orderedTieuChis = orderTieuChisTree(state.overview.tieuChis);

  const rowsHtml = orderedTieuChis.map(tc => {
    const isRoot = !tc.maTieuChiCha;
    const isLeaf = leafIds.has(tc.maTieuChi);
    if (isRoot) {
      return `
        <tr class="group-row">
          <td>${tc.maTieuChi}</td>
          <td>${escapeHtml(tc.tenTieuChi)}</td>
          <td class="text-center tabular">${tc.diemToiDa}</td>
          <td class="text-center tabular" id="grp_${tc.maTieuChi}">0</td>
          <td></td>
          <td></td>
        </tr>`;
    }
    if (!isLeaf) {
      return `
        <tr class="subgroup-row">
          <td></td>
          <td>${escapeHtml(tc.tenTieuChi)}</td>
          <td class="text-center tabular">${tc.diemToiDa}</td>
          <td class="text-center tabular" id="sub_${tc.maTieuChi}">0</td>
          <td></td>
          <td></td>
        </tr>`;
    }
    const ct = ctMap[tc.maTieuChi];
    const curVal = ct?.diemSV ?? 0;
    const mcs = minhChungs.filter(m => m.maChiTiet === ct?.maChiTiet);
    const minVal = Math.min(0, tc.diemToiDa);
    const maxVal = Math.max(0, tc.diemToiDa);

    let controlHtml = "";
    if (tc.loaiNhap === "CHECKBOX") {
      const isChecked = curVal !== 0;
      controlHtml = `
        <input type="checkbox" class="sv-check-input sv-score-ctrl"
          data-tc="${tc.maTieuChi}" data-type="CHECKBOX" data-val="${tc.diemToiDa}"
          ${isChecked ? "checked" : ""} ${locked ? "disabled" : ""}
          onchange="recalcSvTotals()" />`;
    } else if (tc.loaiNhap === "RADIO") {
      const isSelected = curVal !== 0 && curVal === tc.diemToiDa;
      controlHtml = `
        <input type="radio" name="sv_radio_${tc.nhomRadio}" class="sv-radio-input sv-score-ctrl"
          data-tc="${tc.maTieuChi}" data-type="RADIO" data-val="${tc.diemToiDa}"
          ${isSelected ? "checked" : ""} ${locked ? "disabled" : ""}
          onchange="recalcSvTotals()" />`;
    } else {
      const penaltyMatch = tc.diemToiDa < 0 && tc.ghiChu ? tc.ghiChu.match(/-(\d+(?:\.\d+)?)\s*điểm/i) : null;
      if (penaltyMatch) {
        const step = parseFloat(penaltyMatch[1]);
        const opts = [0];
        for (let v = -step; v >= minVal; v = Math.round((v - step) * 100) / 100) {
          opts.push(v);
        }
        controlHtml = `
          <select class="select sv-score-ctrl" style="min-width:96px;text-align:center;"
            data-tc="${tc.maTieuChi}" data-type="NUMBER" data-min="${minVal}" data-max="${maxVal}"
            ${locked ? "disabled" : ""} onchange="recalcSvTotals()">
            ${opts.map((v, idx) => `<option value="${v}" ${curVal === v ? "selected" : ""}>${v === 0 ? "0" : `${v} (${idx} lần)`}</option>`).join("")}
          </select>`;
      } else {
        controlHtml = `
          <input type="number" min="${minVal}" max="${maxVal}" step="0.5"
            class="input input-score sv-score-input sv-score-ctrl"
            data-tc="${tc.maTieuChi}" data-type="NUMBER" data-min="${minVal}" data-max="${maxVal}"
            value="${curVal}" ${locked ? "disabled" : ""}
            oninput="recalcSvTotals()" />`;
      }
    }

    return `
      <tr>
        <td style="color:var(--text-muted);font-size:12px;">${tc.maTieuChi}</td>
        <td>
          ${escapeHtml(tc.tenTieuChi)}
          ${tc.yeuCauMinhChung ? `<span class="badge badge-warn" style="margin-left:6px;">Bắt buộc MC</span>` : ""}
        </td>
        <td class="text-center tabular">${tc.diemToiDa}</td>
        <td class="text-center">${controlHtml}</td>
        <td style="font-size:12px;color:var(--text-secondary);">${escapeHtml(tc.ghiChu || "")}</td>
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
                <th style="width:85px;">Mã</th>
                <th>Nội dung ý kiến đánh giá</th>
                <th class="text-center" style="width:80px;">Mức điểm</th>
                <th class="text-center" style="width:95px;">Điểm</th>
                <th style="width:135px;">Ghi chú</th>
                <th class="text-center" style="width:125px;">Minh chứng</th>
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

function readSvScoreMap() {
  const ctrls = [...document.querySelectorAll(".sv-score-ctrl")];
  const scoreMap = {};
  let hasError = null;
  for (const el of ctrls) {
    const tc = el.dataset.tc;
    const type = el.dataset.type;
    if (type === "CHECKBOX" || type === "RADIO") {
      scoreMap[tc] = el.checked ? parseFloat(el.dataset.val) : 0;
    } else {
      const val = parseFloat(el.value);
      const min = parseFloat(el.dataset.min);
      const max = parseFloat(el.dataset.max);
      if (isNaN(val) || val < min || val > max) {
        el.classList.add("input-error");
        if (!hasError) hasError = { el, tc, min, max };
        scoreMap[tc] = 0;
      } else {
        el.classList.remove("input-error");
        scoreMap[tc] = val;
      }
    }
  }
  return { scoreMap, hasError };
}

function recalcSvTotals() {
  const { scoreMap } = readSvScoreMap();
  const { nodeTotals, grandTotal } = computeTreeScoresClient(state.overview.tieuChis, scoreMap);

  Object.entries(nodeTotals).forEach(([k, v]) => {
    const gEl = document.getElementById(`grp_${k}`);
    if (gEl) gEl.textContent = v.toFixed(2);
    const sEl = document.getElementById(`sub_${k}`);
    if (sEl) sEl.textContent = v.toFixed(2);
  });

  const totEl = document.getElementById("svTotalScore");
  const rankEl = document.getElementById("svTotalRank");
  if (totEl) totEl.textContent = grandTotal;
  if (rankEl) rankEl.textContent = tinhXepLoaiClient(grandTotal);
}

async function saveSvPhieu(submit) {
  const { scoreMap, hasError } = readSvScoreMap();
  if (hasError) {
    hasError.el.focus();
    showAlert("svPhieuAlert", "danger", `Lỗi nhập liệu tại tiêu chí <b>${hasError.tc}</b>: Điểm phải nằm trong khoảng [${hasError.min}, ${hasError.max}] (RB4).`);
    return;
  }
  const scores = Object.entries(scoreMap).map(([maTieuChi, diemSV]) => ({ maTieuChi, diemSV }));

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
            <label for="knFilePicker">Tệp minh chứng bổ sung (PDF, JPG, JPEG, PNG ≤ 5 MB)</label>
            <input id="knFilePicker" type="file" class="input" accept=".pdf,.jpg,.jpeg,.png" onchange="onSelectKnFile(this)" />
            <input id="knFile" type="hidden" value="" />
            <div id="knFilePreview" style="font-size:12px;color:var(--text-muted);margin-top:4px;"></div>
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
                  <td>${knStatusBadge(k.trangThai)}</td>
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

function onSelectKnFile(input) {
  const file = input.files && input.files[0];
  const hidden = document.getElementById("knFile");
  const preview = document.getElementById("knFilePreview");
  if (!file) {
    if (hidden) hidden.value = "";
    if (preview) preview.innerHTML = "";
    return;
  }

  const ext = file.name.split(".").pop().toLowerCase();
  if (!["pdf", "jpg", "jpeg", "png"].includes(ext)) {
    input.value = "";
    if (hidden) hidden.value = "";
    if (preview) preview.innerHTML = `<span style="color:var(--red-700);">Định dạng không hợp lệ. Chỉ chấp nhận PDF, JPG, JPEG, PNG.</span>`;
    return;
  }

  const sizeMb = file.size / (1024 * 1024);
  if (sizeMb > 5) {
    input.value = "";
    if (hidden) hidden.value = "";
    if (preview) preview.innerHTML = `<span style="color:var(--red-700);">Dung lượng vượt quá 5 MB (${sizeMb.toFixed(2)} MB).</span>`;
    return;
  }

  if (hidden) hidden.value = file.name;
  if (preview) {
    preview.innerHTML = `Đã chọn: <b>${escapeHtml(file.name)}</b> (${sizeMb.toFixed(2)} MB) <a href="#" onclick="clearKnFile(event)" style="margin-left:8px;color:var(--red-700);">Bỏ chọn</a>`;
  }
}

function clearKnFile(e) {
  e.preventDefault();
  const picker = document.getElementById("knFilePicker");
  const hidden = document.getElementById("knFile");
  const preview = document.getElementById("knFilePreview");
  if (picker) picker.value = "";
  if (hidden) hidden.value = "";
  if (preview) preview.innerHTML = "";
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
                          <input type="number" min="${Math.min(0, tc?.diemToiDa ?? 0)}" max="${Math.max(0, tc?.diemToiDa ?? 0)}" step="0.5" class="input input-score lop-score-input" data-tc="${ct.maTieuChi}" value="${valLop}" />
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
    diemLop: parseFloat(i.value) || 0,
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

// Lưu tạm danh sách và bộ lọc trang xử lý phản hồi
let knState = {
  title: "",
  list: [],
  selectedMaDon: null,
  filterStatus: "ALL",
  searchText: ""
};

function renderKhieuNaiProcessor(title, list) {
  knState.title = title;
  knState.list = list;

  const isKhoaView = state.user?.userType === "KHOA";
  const pendingStatus = isKhoaView ? "CHUYEN_KHOA" : "CHO_XU_LY";

  // Nếu chưa chọn đơn nào (hoặc đơn đang chọn không còn trong danh sách), chọn đơn đầu tiên
  const stillExists = list.some(x => x.don.maDon === knState.selectedMaDon);
  if (!stillExists) {
    const firstPending = list.find(x => x.don.trangThai === pendingStatus);
    knState.selectedMaDon = (firstPending || list[0])?.don.maDon || null;
  }

  drawKhieuNaiProcessor();
}

function drawKhieuNaiProcessor() {
  const { title, list, filterStatus, searchText } = knState;
  const keyword = searchText.trim().toLowerCase();
  const isKhoaView = state.user?.userType === "KHOA";
  const pendingStatus = isKhoaView ? "CHUYEN_KHOA" : "CHO_XU_LY";

  // Lọc theo trạng thái và từ khóa tìm kiếm (mã đơn, tên SV, MSSV)
  const filtered = list.filter(x => {
    const matchStatus = filterStatus === "ALL" || x.don.trangThai === filterStatus;
    const matchText = !keyword ||
      x.don.maDon.toLowerCase().includes(keyword) ||
      x.sinhVien.hoTen.toLowerCase().includes(keyword) ||
      x.sinhVien.maSV.toLowerCase().includes(keyword);
    return matchStatus && matchText;
  });

  const pendingCount = list.filter(x => x.don.trangThai === pendingStatus).length;
  const selected = filtered.find(x => x.don.maDon === knState.selectedMaDon) || filtered[0] || null;
  if (selected) knState.selectedMaDon = selected.don.maDon;
  const canResolve = selected && selected.don.trangThai === pendingStatus;

  document.getElementById("appRoot").innerHTML = `
    <div class="panel" style="margin-bottom:14px;">
      <div class="panel-header">
        <div>
          <h2 class="panel-title" style="margin:0;">${escapeHtml(title)}</h2>
          <div style="font-size:12.5px;color:var(--text-muted);margin-top:2px;">
            Tổng cộng ${list.length} đơn — <b style="color:var(--amber-700);">${pendingCount} đơn ${isKhoaView ? "chờ Khoa xử lý" : "chờ xử lý"}</b>
          </div>
        </div>
        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
          <select class="select" style="width:auto;" onchange="knState.filterStatus=this.value; drawKhieuNaiProcessor();">
            <option value="ALL" ${filterStatus === "ALL" ? "selected" : ""}>Tất cả trạng thái</option>
            <option value="CHO_XU_LY" ${filterStatus === "CHO_XU_LY" ? "selected" : ""}>Chờ xử lý</option>
            <option value="CHUYEN_KHOA" ${filterStatus === "CHUYEN_KHOA" ? "selected" : ""}>Đã chuyển lên Khoa</option>
            <option value="CHAP_NHAN" ${filterStatus === "CHAP_NHAN" ? "selected" : ""}>Đã chấp nhận</option>
            <option value="TU_CHOI" ${filterStatus === "TU_CHOI" ? "selected" : ""}>Từ chối</option>
          </select>
          <input class="input" style="width:220px;" placeholder="Tìm MSSV, họ tên, mã đơn..." value="${escapeHtml(searchText)}"
            oninput="knState.searchText=this.value; drawKhieuNaiProcessor();" />
        </div>
      </div>
    </div>

    ${filtered.length === 0 ? `
      <div class="panel">
        <div class="panel-body" style="text-align:center;color:var(--text-muted);padding:32px;">
          ${isKhoaView ? "Hiện chưa có đơn nào được Cố vấn học tập chuyển lên cấp Khoa." : "Không có đơn phản hồi hoặc kiến nghị nào phù hợp."}
        </div>
      </div>
    ` : `
      <div class="kn-layout">
        <!-- Cột trái: Danh sách đơn -->
        <div class="panel" style="margin-bottom:0;overflow:hidden;">
          <div class="panel-header">
            <span class="panel-title" style="font-size:13.5px;">Danh sách đơn (${filtered.length})</span>
          </div>
          <div>
            ${filtered.map(x => `
              <div class="kn-list-item ${selected && selected.don.maDon === x.don.maDon ? "active" : ""}"
                   onclick="knState.selectedMaDon='${x.don.maDon}'; drawKhieuNaiProcessor();">
                <div class="kn-item-top">
                  <div>
                    <b>${escapeHtml(x.sinhVien.hoTen)}</b>
                    <div style="font-size:12px;color:var(--text-muted);">${escapeHtml(x.sinhVien.maSV)} • ${escapeHtml(x.don.maDon)}</div>
                  </div>
                  ${knStatusBadge(x.don.trangThai)}
                </div>
                <div style="font-size:12px;color:var(--navy-700);font-weight:600;">
                  Tiêu chí ${escapeHtml(x.don.maTieuChi)} • Ngày gửi: ${escapeHtml(x.don.ngayGui)}
                </div>
                <div class="kn-item-preview">${escapeHtml(x.don.noiDung)}</div>
              </div>
            `).join("")}
          </div>
        </div>

        <!-- Cột phải: Chi tiết & xử lý đơn đang chọn -->
        <div class="panel" style="margin-bottom:0;">
          <div class="panel-header">
            <div>
              <h3 class="panel-title" style="margin:0;">Chi tiết đơn ${escapeHtml(selected.don.maDon)}</h3>
              <div style="font-size:12.5px;color:var(--text-muted);margin-top:2px;">
                Sinh viên: <b>${escapeHtml(selected.sinhVien.hoTen)}</b> (${escapeHtml(selected.sinhVien.maSV)}) • Tiêu chí: <b>${escapeHtml(selected.don.maTieuChi)}</b>
              </div>
            </div>
            ${knStatusBadge(selected.don.trangThai)}
          </div>
          <div class="panel-body">
            <div id="knProcAlert"></div>

            <div class="kn-section-box">
              <div class="kn-section-label">Nội dung kiến nghị của sinh viên</div>
              <div style="font-size:13.5px;line-height:1.55;">${escapeHtml(selected.don.noiDung)}</div>
            </div>

            ${selected.don.fileDinhKem ? `
              <div class="kn-section-box">
                <div class="kn-section-label">Minh chứng đính kèm</div>
                <div style="font-size:13px;color:var(--navy-800);font-weight:600;">
                  📎 ${escapeHtml(selected.don.fileDinhKem)}
                </div>
              </div>
            ` : ""}

            ${canResolve ? `
              <div style="border-top:1px solid var(--border-color);padding-top:14px;margin-top:6px;">
                <div class="form-grid">
                  <div class="field">
                    <label for="knDecision">Quyết định xử lý</label>
                    <select id="knDecision" class="select" onchange="toggleKnScoreInput()">
                      <option value="accept">Chấp nhận &amp; Điều chỉnh điểm</option>
                      <option value="reject">Từ chối (giữ nguyên điểm)</option>
                      ${!isKhoaView ? `<option value="escalate">Chuyển lên Hội đồng Khoa (vượt thẩm quyền lớp)</option>` : ""}
                    </select>
                  </div>
                  <div class="field" id="knNewScoreWrap">
                    <label for="knNewScore">Điểm điều chỉnh mới (${escapeHtml(selected.don.maTieuChi)})</label>
                    <input id="knNewScore" type="number" class="input" placeholder="VD: 8" />
                  </div>
                </div>
                <div class="field">
                  <label for="knReply">Nội dung phản hồi / Ghi chú chuyển cấp</label>
                  <textarea id="knReply" class="textarea" rows="3" placeholder="Nhập lý do giải quyết hoặc lý do chuyển lên Khoa..."></textarea>
                </div>
                <button class="btn btn-primary" onclick="submitXuLyKn('${selected.don.maDon}')">Xác nhận</button>
              </div>
            ` : selected.don.trangThai === "CHO_XU_LY" ? `
              <div class="kn-section-box" style="background:var(--amber-50);border-color:var(--amber-border);margin-bottom:0;">
                <div class="kn-section-label" style="color:var(--amber-700);">Đang chờ cấp Lớp xử lý</div>
                <div style="font-size:13.5px;">Đơn này đang ở bước Cố vấn học tập / BCS Lớp xem xét.</div>
              </div>
            ` : `
              <div class="kn-section-box" style="background:${selected.don.trangThai === "CHUYEN_KHOA" ? "var(--navy-50)" : "var(--green-50)"};border-color:${selected.don.trangThai === "CHUYEN_KHOA" ? "var(--navy-100)" : "var(--green-border)"};margin-bottom:0;">
                <div class="kn-section-label" style="color:${selected.don.trangThai === "CHUYEN_KHOA" ? "var(--navy-800)" : "var(--green-700)"};">
                  ${selected.don.trangThai === "CHUYEN_KHOA" ? "Đang chờ Hội đồng Khoa xác minh" : "Kết quả giải quyết"}
                </div>
                <div style="font-size:13.5px;">${escapeHtml(selected.don.ketQuaPhanHoi || "Đã xử lý.")}</div>
                ${selected.don.nguoiXuLy ? `
                  <div style="font-size:12px;color:var(--text-muted);margin-top:6px;">
                    Người thực hiện: <b>${escapeHtml(selected.don.nguoiXuLy)}</b>${selected.don.ngayGiaiQuyet ? ` • Ngày: ${escapeHtml(selected.don.ngayGiaiQuyet)}` : ""}
                  </div>
                ` : ""}
              </div>
            `}
          </div>
        </div>
      </div>
    `}
  `;
}

function toggleKnScoreInput() {
  const decision = document.getElementById("knDecision")?.value;
  const wrap = document.getElementById("knNewScoreWrap");
  if (wrap) wrap.style.display = decision === "accept" ? "block" : "none";
}

async function submitXuLyKn(maDon) {
  const decision = document.getElementById("knDecision").value;
  const chapNhan = decision === "accept";
  const chuyenKhoa = decision === "escalate";
  const rawScore = document.getElementById("knNewScore")?.value ?? "";
  const diemMoi = !chapNhan || rawScore === "" ? null : parseInt(rawScore, 10);
  try {
    await api(`/api/khieunai/${maDon}/xuly`, {
      method: "POST",
      body: JSON.stringify({
        chapNhan,
        chuyenKhoa,
        diemMoi,
        ketQuaPhanHoi: document.getElementById("knReply").value,
        nguoiXuLy: state.user.hoTen
      })
    });
    renderActiveTab();
  } catch (err) {
    showAlert("knProcAlert", "danger", err.message || "Lỗi xử lý đơn kiến nghị.");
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
  const khoaList = list.filter(x => x.don.capXuLy === "KHOA" || x.don.trangThai === "CHUYEN_KHOA");
  renderKhieuNaiProcessor(`Giải quyết đơn khiếu nại — ${state.user.tenKhoa}`, khoaList);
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
  state.thongKe = tk;
  state.nhatKys = nhatKys;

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
        <div class="panel-header">
          <h2 class="panel-title">Thống kê chi tiết theo lớp</h2>
          <button class="btn btn-sm btn-primary" onclick="exportThongKeCsv()">Xuất báo cáo (.csv)</button>
        </div>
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
        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
          <input id="nkSearch" class="input" style="width:210px;" placeholder="Tìm người, hành động, chi tiết..." oninput="filterAuditLogs()" />
          <select id="nkRole" class="select" style="width:auto;" onchange="filterAuditLogs()">
            <option value="">Tất cả vai trò</option>
            <option value="SINH_VIEN">SINH_VIEN</option>
            <option value="BCS">BCS</option>
            <option value="CAP_LOP">CAP_LOP</option>
            <option value="CAP_KHOA">CAP_KHOA</option>
            <option value="ADMIN_CTSV">ADMIN_CTSV</option>
          </select>
          ${state.user.userType === "ADMIN_CTSV" ? `<button class="btn btn-sm" onclick="resetDemoDb()">Khôi phục dữ liệu mẫu ban đầu</button>` : ""}
        </div>
      </div>
      <div class="panel-body" style="padding:0;">
        <table class="data-table">
          <thead><tr><th>Thời gian</th><th>Người thực hiện</th><th>Vai trò</th><th>Hành động</th><th>Chi tiết</th></tr></thead>
          <tbody id="nkTableBody"></tbody>
        </table>
      </div>
    </div>
  `;
  filterAuditLogs();
}

function filterAuditLogs() {
  const kw = (document.getElementById("nkSearch")?.value || "").trim().toLowerCase();
  const role = document.getElementById("nkRole")?.value || "";
  const body = document.getElementById("nkTableBody");
  if (!body) return;

  const list = (state.nhatKys || []).filter(n => {
    const matchRole = !role || n.vaiTro === role;
    const matchKw = !kw ||
      (n.nguoiThucHien || "").toLowerCase().includes(kw) ||
      (n.hanhDong || "").toLowerCase().includes(kw) ||
      (n.chiTiet || "").toLowerCase().includes(kw) ||
      (n.thoiGian || "").toLowerCase().includes(kw);
    return matchRole && matchKw;
  });

  body.innerHTML = list.length === 0
    ? `<tr><td colspan="5" class="text-center" style="color:var(--text-muted);">Không có nhật ký phù hợp.</td></tr>`
    : list.slice(0, 30).map(n => `
      <tr>
        <td class="tabular" style="font-size:12.5px;">${escapeHtml(n.thoiGian)}</td>
        <td>${escapeHtml(n.nguoiThucHien)}</td>
        <td><span class="badge badge-neutral">${escapeHtml(n.vaiTro)}</span></td>
        <td><b>${escapeHtml(n.hanhDong)}</b></td>
        <td>${escapeHtml(n.chiTiet)}</td>
      </tr>
    `).join("");
}

function exportThongKeCsv() {
  const tk = state.thongKe;
  if (!tk) return;
  const rows = [
    ["Lop", "Si so", "Da danh gia", "Xuat sac", "Tot", "Kha", "TB/Yeu", "Diem TB"],
    ...tk.lopStats.map(l => [l.maLop, l.siSo, l.daDanhGia, l.xuatSac, l.tot, l.kha, l.tbYeu, l.diemTB])
  ];
  const csv = "\uFEFF" + rows.map(r => r.map(v => `"${String(v).replace(/"/g, '""')}"`).join(",")).join("\n");
  const blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = `BaoCao_DRL_${state.currentDot}.csv`;
  a.click();
  URL.revokeObjectURL(a.href);
}

async function renderAdminPhanQuyen() {
  const data = await api("/api/admin/accounts");
  const khoaMap = Object.fromEntries(state.overview.khoas.map(k => [k.maKhoa, k.tenKhoa]));

  document.getElementById("appRoot").innerHTML = `
    <div id="pqAlert"></div>
    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Quản lý Tài khoản Cán bộ &amp; Phân quyền (${data.canBos.length})</h2>
        <button class="btn btn-sm btn-primary" onclick="openCanBoModal()">+ Thêm cán bộ</button>
      </div>
      <div class="panel-body" style="padding:0;">
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr><th>Mã CB</th><th>Họ tên &amp; Email</th><th>Đơn vị Khoa</th><th>Vai trò (Phân quyền)</th><th class="text-center">Thao tác</th></tr>
            </thead>
            <tbody>
              ${data.canBos.map(c => `
                <tr>
                  <td><b>${escapeHtml(c.maCB)}</b></td>
                  <td><b>${escapeHtml(c.hoTen)}</b><div style="font-size:12px;color:var(--text-muted);">${escapeHtml(c.email)} · ${escapeHtml(c.chucDanh || "")}</div></td>
                  <td>${escapeHtml(khoaMap[c.maKhoa] || "Phòng CTCT-HSSV")}</td>
                  <td>
                    <select class="select" style="width:auto;" onchange="quickUpdateCanBoRole('${escapeHtml(c.maCB)}', this)"
                      data-cb='${escapeHtml(JSON.stringify(c))}'>
                      <option value="CVHT" ${c.vaiTro === "CVHT" ? "selected" : ""}>Cố vấn học tập (CVHT)</option>
                      <option value="KHOA" ${c.vaiTro === "KHOA" ? "selected" : ""}>Hội đồng Khoa (KHOA)</option>
                      <option value="ADMIN_CTSV" ${c.vaiTro === "ADMIN_CTSV" ? "selected" : ""}>P.CTCT-HSSV / Admin</option>
                    </select>
                  </td>
                  <td class="text-center">
                    <button class="btn btn-sm" onclick='openCanBoModal(${JSON.stringify(c)})'>Sửa</button>
                    <button class="btn btn-sm" onclick="deleteAccount('canbo','${escapeHtml(c.maCB)}')">Xóa</button>
                  </td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div class="panel">
      <div class="panel-header">
        <h2 class="panel-title">Quản lý Tài khoản Sinh viên &amp; Ban cán sự lớp (${data.sinhViens.length})</h2>
        <button class="btn btn-sm btn-primary" onclick="openSinhVienModal()">+ Thêm sinh viên</button>
      </div>
      <div class="panel-body" style="padding:0;">
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr><th>MSSV</th><th>Họ tên &amp; Email</th><th>Lớp</th><th>Quyền Ban cán sự (BCS)</th><th class="text-center">Thao tác</th></tr>
            </thead>
            <tbody>
              ${data.sinhViens.map(s => `
                <tr>
                  <td><b>${escapeHtml(s.maSV)}</b></td>
                  <td><b>${escapeHtml(s.hoTen)}</b><div style="font-size:12px;color:var(--text-muted);">${escapeHtml(s.email)}</div></td>
                  <td>${escapeHtml(s.maLop)}</td>
                  <td>
                    <label style="display:inline-flex;align-items:center;gap:6px;cursor:pointer;">
                      <input type="checkbox" ${s.isBCS ? "checked" : ""} onchange='toggleSvBcs(${JSON.stringify(s)}, this.checked)' />
                      <span class="badge ${s.isBCS ? "badge-warn" : "badge-neutral"}">${s.isBCS ? "Ban cán sự lớp" : "Sinh viên"}</span>
                    </label>
                  </td>
                  <td class="text-center">
                    <button class="btn btn-sm" onclick='openSinhVienModal(${JSON.stringify(s)})'>Sửa</button>
                    <button class="btn btn-sm" onclick="deleteAccount('sinhvien','${escapeHtml(s.maSV)}')">Xóa</button>
                  </td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `;
}

async function quickUpdateCanBoRole(maCB, sel) {
  const newRole = sel.value;
  const c = JSON.parse(sel.dataset.cb);
  try {
    const res = await api("/api/admin/accounts/canbo", {
      method: "POST",
      body: JSON.stringify({
        maCB: c.maCB, hoTen: c.hoTen, email: c.email, matKhau: "",
        vaiTro: newRole, maKhoa: c.maKhoa || "", chucDanh: c.chucDanh || "",
        nguoiThucHien: state.user.hoTen
      })
    });
    await renderAdminPhanQuyen();
    showAlert("pqAlert", "success", res.message);
  } catch (err) {
    showAlert("pqAlert", "danger", err.message || "Lỗi cập nhật vai trò.");
  }
}

async function toggleSvBcs(s, isBCS) {
  try {
    const res = await api("/api/admin/accounts/sinhvien", {
      method: "POST",
      body: JSON.stringify({
        maSV: s.maSV, hoTen: s.hoTen, email: s.email, matKhau: "",
        maLop: s.maLop, isBCS, chucVuLop: isBCS ? "Ban cán sự lớp" : "Sinh viên",
        nguoiThucHien: state.user.hoTen
      })
    });
    await renderAdminPhanQuyen();
    showAlert("pqAlert", "success", res.message);
  } catch (err) {
    showAlert("pqAlert", "danger", err.message || "Lỗi cập nhật quyền BCS.");
  }
}

function openCanBoModal(c = null) {
  openModal(c ? `Cập nhật cán bộ ${c.maCB}` : "Thêm tài khoản cán bộ", `
    <div id="cbModalAlert"></div>
    <div class="form-grid">
      <div class="field"><label>Mã cán bộ</label><input id="cbId" class="input" value="${escapeHtml(c?.maCB || "")}" ${c ? "readonly" : ""} placeholder="VD: CB_CVHT_03" /></div>
      <div class="field"><label>Họ tên</label><input id="cbTen" class="input" value="${escapeHtml(c?.hoTen || "")}" /></div>
      <div class="field"><label>Email</label><input id="cbEmail" class="input" value="${escapeHtml(c?.email || "")}" /></div>
      <div class="field"><label>Mật khẩu ${c ? "(để trống nếu giữ nguyên)" : "(mặc định 123456)"}</label><input id="cbPass" type="password" class="input" placeholder="123456" /></div>
      <div class="field">
        <label>Vai trò phân quyền</label>
        <select id="cbRole" class="select">
          <option value="CVHT" ${c?.vaiTro === "CVHT" ? "selected" : ""}>Cố vấn học tập (CVHT)</option>
          <option value="KHOA" ${c?.vaiTro === "KHOA" ? "selected" : ""}>Hội đồng Khoa (KHOA)</option>
          <option value="ADMIN_CTSV" ${c?.vaiTro === "ADMIN_CTSV" ? "selected" : ""}>P.CTCT-HSSV / Admin</option>
        </select>
      </div>
      <div class="field">
        <label>Đơn vị Khoa</label>
        <select id="cbKhoa" class="select">
          <option value="">Phòng CTCT-HSSV (Toàn trường)</option>
          ${state.overview.khoas.map(k => `<option value="${k.maKhoa}" ${c?.maKhoa === k.maKhoa ? "selected" : ""}>${escapeHtml(k.tenKhoa)}</option>`).join("")}
        </select>
      </div>
    </div>
    <div class="field"><label>Chức danh</label><input id="cbChucDanh" class="input" value="${escapeHtml(c?.chucDanh || "")}" /></div>
    <button class="btn btn-primary" onclick="saveCanBo()">Lưu tài khoản</button>
  `);
}

async function saveCanBo() {
  try {
    const res = await api("/api/admin/accounts/canbo", {
      method: "POST",
      body: JSON.stringify({
        maCB: document.getElementById("cbId").value,
        hoTen: document.getElementById("cbTen").value,
        email: document.getElementById("cbEmail").value,
        matKhau: document.getElementById("cbPass").value,
        vaiTro: document.getElementById("cbRole").value,
        maKhoa: document.getElementById("cbKhoa").value,
        chucDanh: document.getElementById("cbChucDanh").value,
        nguoiThucHien: state.user.hoTen
      })
    });
    closeModal();
    await renderAdminPhanQuyen();
    showAlert("pqAlert", "success", res.message);
  } catch (err) {
    showAlert("cbModalAlert", "danger", err.message || "Lỗi lưu tài khoản.");
  }
}

function openSinhVienModal(s = null) {
  openModal(s ? `Cập nhật sinh viên ${s.maSV}` : "Thêm tài khoản sinh viên", `
    <div id="svModalAlert"></div>
    <div class="form-grid">
      <div class="field"><label>MSSV</label><input id="svId" class="input" value="${escapeHtml(s?.maSV || "")}" ${s ? "readonly" : ""} placeholder="VD: 50.01.104.300" /></div>
      <div class="field"><label>Họ tên</label><input id="svTen" class="input" value="${escapeHtml(s?.hoTen || "")}" /></div>
      <div class="field"><label>Email</label><input id="svEmail" class="input" value="${escapeHtml(s?.email || "")}" /></div>
      <div class="field"><label>Mật khẩu ${s ? "(để trống nếu giữ nguyên)" : "(mặc định 123456)"}</label><input id="svPass" type="password" class="input" placeholder="123456" /></div>
      <div class="field">
        <label>Lớp sinh hoạt</label>
        <select id="svLop" class="select">
          ${state.overview.lops.map(l => `<option value="${l.maLop}" ${s?.maLop === l.maLop ? "selected" : ""}>${escapeHtml(l.maLop)}</option>`).join("")}
        </select>
      </div>
      <div class="field">
        <label>Chức vụ lớp</label>
        <input id="svChucVu" class="input" value="${escapeHtml(s?.chucVuLop || "Sinh viên")}" />
      </div>
    </div>
    <div class="field">
      <label style="display:inline-flex;align-items:center;gap:6px;cursor:pointer;">
        <input id="svIsBcs" type="checkbox" ${s?.isBCS ? "checked" : ""} /> Cấp quyền Ban cán sự lớp (BCS)
      </label>
    </div>
    <button class="btn btn-primary" onclick="saveSinhVien()">Lưu tài khoản</button>
  `);
}

async function saveSinhVien() {
  try {
    const res = await api("/api/admin/accounts/sinhvien", {
      method: "POST",
      body: JSON.stringify({
        maSV: document.getElementById("svId").value,
        hoTen: document.getElementById("svTen").value,
        email: document.getElementById("svEmail").value,
        matKhau: document.getElementById("svPass").value,
        maLop: document.getElementById("svLop").value,
        isBCS: document.getElementById("svIsBcs").checked,
        chucVuLop: document.getElementById("svChucVu").value,
        nguoiThucHien: state.user.hoTen
      })
    });
    closeModal();
    await renderAdminPhanQuyen();
    showAlert("pqAlert", "success", res.message);
  } catch (err) {
    showAlert("svModalAlert", "danger", err.message || "Lỗi lưu tài khoản.");
  }
}

async function deleteAccount(type, id) {
  try {
    const res = await api(`/api/admin/accounts/${type}/${encodeURIComponent(id)}`, { method: "DELETE" });
    await renderAdminPhanQuyen();
    showAlert("pqAlert", "success", res.message);
  } catch (err) {
    showAlert("pqAlert", "danger", err.message || "Không thể xóa tài khoản.");
  }
}

async function resetDemoDb() {
  await api("/api/admin/reset-db", { method: "POST" });
  renderActiveTab();
}

init();
