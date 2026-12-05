// Kiểm thử nhanh Game API sau Lab 7 (TC-A01 … TC-A22 + vài ca thêm). Cần Node.js 18+. BE phải đang chạy.
//
//   node tools/smoke-api.mjs
//   node tools/smoke-api.mjs http://localhost:5254 admin Admin@123
//
// Script tự đăng ký 2 tài khoản Player mới (A, B) có hậu tố ngẫu nhiên nên chạy lại nhiều lần không trùng.
// TC-A22 (đặt Level = 100 trong Workbench) được thay bằng cách gọi level-up liên tục tới cấp 100.

const BASE = (process.argv[2] ?? "http://localhost:5254").replace(/\/+$/, "");
const ADMIN_USER = process.argv[3] ?? "admin";
const ADMIN_PASS = process.argv[4] ?? "Admin@123";
const suffix = Date.now().toString(36).slice(-6);
const PASSWORD = "matkhau123";
const NEW_PASSWORD = "matkhaumoi456";

let passed = 0;
let failed = 0;

function report(id, name, ok, detail = "") {
  if (ok) passed++;
  else failed++;
  console.log(`${ok ? "PASS" : "FAIL"}  ${id.padEnd(8)} ${name}${ok || !detail ? "" : `\n         → ${detail}`}`);
}

async function call(path, { method = "GET", token, body } = {}) {
  const response = await fetch(BASE + path, {
    method,
    headers: {
      ...(body !== undefined ? { "Content-Type": "application/json" } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = text;
  }
  return { status: response.status, data, text };
}

const show = (r) => `status ${r.status} ${r.text.slice(0, 300)}`;

async function login(username, password) {
  return call("/api/auth/login", { method: "POST", body: { username, password } });
}

async function main() {
  try {
    await fetch(BASE + "/swagger/index.html");
  } catch {
    console.error(`Không kết nối được ${BASE}. Hãy chạy BE trước (.\\run-local.ps1).`);
    process.exit(2);
  }

  const userA = `smoke_a_${suffix}`;
  const userB = `smoke_b_${suffix}`;

  // ---------- Công khai ----------
  let r = await call("/api/classes");
  const expectedClasses = [
    [1, "Warrior", 150, 12, 10, 20, 3, 3],
    [2, "Mage", 90, 18, 4, 10, 5, 1],
    [3, "Archer", 110, 15, 6, 14, 4, 2],
  ];
  const classesOk =
    r.status === 200 &&
    Array.isArray(r.data) &&
    r.data.length === 3 &&
    expectedClasses.every(
      ([id, name, hp, atk, def, hpl, atkl, defl], i) =>
        r.data[i].id === id && r.data[i].name === name && r.data[i].baseHp === hp && r.data[i].baseAttack === atk &&
        r.data[i].baseDefense === def && r.data[i].hpPerLevel === hpl && r.data[i].attackPerLevel === atkl && r.data[i].defensePerLevel === defl,
    );
  report("TC-A01", "GET /api/classes không token → 200, đúng 3 lớp và số liệu Mục 4.2", classesOk, show(r));

  r = await call("/api/topup-packages");
  const silver = Array.isArray(r.data) ? r.data.find((p) => p.name === "Gói Bạc") : null;
  const sorted = Array.isArray(r.data) && r.data.every((p, i, all) => i === 0 || all[i - 1].price <= p.price);
  report("TC-A02", "GET /api/topup-packages → 200, 4 gói theo giá tăng dần; Gói Bạc totalXu = 525", r.status === 200 && r.data.length === 4 && silver?.totalXu === 525 && sorted, show(r));

  // ---------- Đăng ký / đăng nhập ----------
  r = await call("/api/auth/register", { method: "POST", body: { username: userA, password: PASSWORD, role: "Admin" } });
  const codeA = r.data?.accountCode;
  report("TC-A03", "Đăng ký A → 201, accountCode = GA + 6 ký tự (không có I, O, 0, 1)", r.status === 201 && /^GA[A-HJ-NP-Z2-9]{6}$/.test(codeA ?? ""), show(r));
  await call("/api/auth/register", { method: "POST", body: { username: userB, password: PASSWORD } });

  r = await call("/api/auth/register", { method: "POST", body: { username: userA, password: PASSWORD } });
  report("EXTRA", "Đăng ký trùng tên → 409", r.status === 409 && Boolean(r.data?.message), show(r));

  const loginA = await login(userA, PASSWORD);
  const loginAdmin = await login(ADMIN_USER, ADMIN_PASS);
  report(
    "TC-A04",
    "Đăng nhập A → role Player (gửi role Admin lúc đăng ký bị bỏ qua); admin → role Admin",
    loginA.status === 200 && loginA.data?.role === "Player" && Boolean(loginA.data?.token) && loginAdmin.status === 200 && loginAdmin.data?.role === "Admin",
    `A: ${show(loginA)} | admin: ${show(loginAdmin)}`,
  );
  let tokenA = loginA.data?.token;
  const tokenAdmin = loginAdmin.data?.token;
  const tokenB = (await login(userB, PASSWORD)).data?.token;
  if (!tokenA || !tokenAdmin || !tokenB) {
    console.log("\nDừng: không lấy được token A / B / admin. Kiểm tra mục SeedAdmin trong appsettings.json.");
    return;
  }

  r = await call("/api/accounts/me", { token: tokenA });
  report(
    "TC-A05",
    "GET /api/accounts/me (A) → balance 0, accountCode trùng TC-A03, createdAt có chữ Z, không có passwordHash",
    r.status === 200 && r.data?.balance === 0 && r.data?.accountCode === codeA && /Z$/.test(r.data?.createdAt ?? "") && !("passwordHash" in (r.data ?? {})) && r.data?.role === "Player",
    show(r),
  );

  // ---------- Đổi mật khẩu ----------
  r = await call("/api/accounts/me/password", { method: "PUT", token: tokenA, body: { currentPassword: "sai-mat-khau", newPassword: NEW_PASSWORD } });
  const wrongOk = r.status === 400 && r.data?.message === "Mật khẩu hiện tại không đúng";
  const r2 = await call("/api/accounts/me/password", { method: "PUT", token: tokenA, body: { currentPassword: PASSWORD, newPassword: NEW_PASSWORD } });
  const relogin = await login(userA, NEW_PASSWORD);
  report("TC-A06", "Đổi mật khẩu: sai mật khẩu cũ → 400; đúng → 204; đăng nhập mật khẩu mới → 200", wrongOk && r2.status === 204 && relogin.status === 200, `${show(r)} | ${show(r2)} | ${show(relogin)}`);
  tokenA = relogin.data?.token ?? tokenA;

  // ---------- Nhân vật ----------
  r = await call("/api/characters", { method: "POST", token: tokenA, body: { name: "Thay Bua A", classId: 2 } });
  const charA = r.data;
  report(
    "TC-A07",
    "A tạo nhân vật classId = 2 → 201, Mage, cấp 1, HP 90, Công 18, Thủ 4",
    r.status === 201 && charA?.className === "Mage" && charA?.classId === 2 && charA?.level === 1 && charA?.hp === 90 && charA?.attack === 18 && charA?.defense === 4,
    show(r),
  );

  r = await call("/api/characters", { method: "POST", token: tokenA, body: { name: "Lop La", classId: 99 } });
  report("TC-A08", "A tạo nhân vật classId = 99 → 400 'Lớp nhân vật không tồn tại'", r.status === 400 && r.data?.message === "Lớp nhân vật không tồn tại", show(r));

  r = await call(`/api/characters/${charA?.id}/level-up`, { method: "POST", token: tokenA });
  report("TC-A09", "A level-up → 200, cấp 2, HP 100, Công 23, Thủ 5", r.status === 200 && r.data?.level === 2 && r.data?.hp === 100 && r.data?.attack === 23 && r.data?.defense === 5, show(r));

  r = await call(`/api/characters/${charA?.id}/level-up`, { method: "POST", token: tokenB });
  let mineA = (await call("/api/characters", { token: tokenA })).data ?? [];
  report("TC-A10", "B level-up nhân vật của A → 404; nhân vật A vẫn cấp 2", r.status === 404 && mineA.find((c) => c.id === charA?.id)?.level === 2, show(r));

  r = await call(`/api/characters/${charA?.id}`, { method: "PUT", token: tokenA, body: { name: "Thay Bua Moi", level: 100, hp: 99999 } });
  report(
    "TC-A11",
    "A đổi tên (PUT chỉ name; level/hp gửi kèm bị bỏ qua) → 200, tên mới, cấp và chỉ số giữ nguyên",
    r.status === 200 && r.data?.name === "Thay Bua Moi" && r.data?.level === 2 && r.data?.hp === 100 && r.data?.attack === 23,
    show(r),
  );

  // ---------- Nạp tiền phía người chơi ----------
  r = await call("/api/topups", { method: "POST", token: tokenA, body: { packageId: 2 } });
  const orderA = r.data;
  report(
    "TC-A12",
    "A tạo đơn packageId = 2 → 201, Pending, amount 50000, xuReceived 525, transferContent = mã A",
    r.status === 201 && orderA?.status === "Pending" && orderA?.amount === 50000 && orderA?.xuReceived === 525 && orderA?.transferContent === codeA && /Z$/.test(orderA?.createdAt ?? ""),
    show(r),
  );

  r = await call("/api/topups", { method: "POST", token: tokenA, body: { packageId: 1 } });
  report("TC-A13", "A tạo thêm 1 đơn → 409 'Bạn đang có đơn nạp chờ duyệt…'", r.status === 409 && (r.data?.message ?? "").startsWith("Bạn đang có đơn nạp chờ duyệt"), show(r));

  r = await call("/api/topups", { method: "POST", token: tokenB, body: { packageId: 999 } });
  report("EXTRA", "Gói không tồn tại → 400 'Gói nạp không tồn tại hoặc đã ngừng bán'", r.status === 400 && r.data?.message === "Gói nạp không tồn tại hoặc đã ngừng bán", show(r));

  // ---------- Phân quyền ----------
  const noToken = await call("/api/admin/topups");
  const playerToken = await call("/api/admin/topups", { token: tokenA });
  report("TC-A14", "GET /api/admin/topups: không token → 401; token A → 403", noToken.status === 401 && playerToken.status === 403, `${noToken.status} / ${playerToken.status}`);

  r = await call("/api/admin/topups?status=Pending", { token: tokenAdmin });
  const listed = Array.isArray(r.data) ? r.data.find((o) => o.id === orderA?.id) : null;
  report("TC-A15", "Admin GET ?status=Pending → 200, có đơn của A kèm username, accountCode", r.status === 200 && listed?.username === userA && listed?.accountCode === codeA, show(r));

  r = await call("/api/admin/topups?status=KhongCo", { token: tokenAdmin });
  report("EXTRA", "status không có trong enum → 400 (ASP.NET tự trả)", r.status === 400, show(r));

  // ---------- Duyệt / từ chối ----------
  r = await call(`/api/admin/topups/${orderA?.id}/approve`, { method: "PUT", token: tokenAdmin });
  let meA = (await call("/api/accounts/me", { token: tokenA })).data;
  report("TC-A16", "Admin duyệt đơn của A → 200 Approved; A balance = 525", r.status === 200 && r.data?.status === "Approved" && /Z$/.test(r.data?.processedAt ?? "") && meA?.balance === 525, `${show(r)} | balance ${meA?.balance}`);

  r = await call(`/api/admin/topups/${orderA?.id}/approve`, { method: "PUT", token: tokenAdmin });
  meA = (await call("/api/accounts/me", { token: tokenA })).data;
  report("TC-A17", "Duyệt lại đúng đơn đó → 409 'Đơn đã được xử lý trước đó'; balance A vẫn 525", r.status === 409 && r.data?.message === "Đơn đã được xử lý trước đó" && meA?.balance === 525, `${show(r)} | balance ${meA?.balance}`);

  // Hai admin bấm Duyệt cùng lúc: chỉ 1 request thành công, Xu chỉ cộng 1 lần.
  const orderB = (await call("/api/topups", { method: "POST", token: tokenB, body: { packageId: 1 } })).data;
  const both = await Promise.all([
    call(`/api/admin/topups/${orderB?.id}/approve`, { method: "PUT", token: tokenAdmin }),
    call(`/api/admin/topups/${orderB?.id}/approve`, { method: "PUT", token: tokenAdmin }),
  ]);
  const meB = (await call("/api/accounts/me", { token: tokenB })).data;
  const codes = both.map((x) => x.status).sort().join(",");
  report("EXTRA", "2 lệnh duyệt cùng lúc một đơn → 1 lần 200 + 1 lần 409; B chỉ được cộng 200 Xu", codes === "200,409" && meB?.balance === 200, `${codes} | balance B ${meB?.balance}`);

  const orderA2 = (await call("/api/topups", { method: "POST", token: tokenA, body: { packageId: 1 } })).data;
  const shortNote = await call(`/api/admin/topups/${orderA2?.id}/reject`, { method: "PUT", token: tokenAdmin, body: { note: "ab" } });
  r = await call(`/api/admin/topups/${orderA2?.id}/reject`, { method: "PUT", token: tokenAdmin, body: { note: "Không thấy giao dịch" } });
  meA = (await call("/api/accounts/me", { token: tokenA })).data;
  report(
    "TC-A18",
    "A tạo đơn packageId = 1; admin từ chối với note → 200 Rejected, note đúng; balance A vẫn 525 (note 2 ký tự → 400)",
    shortNote.status === 400 && r.status === 200 && r.data?.status === "Rejected" && r.data?.note === "Không thấy giao dịch" && meA?.balance === 525,
    `${show(shortNote)} | ${show(r)} | balance ${meA?.balance}`,
  );

  const orderA3 = (await call("/api/topups", { method: "POST", token: tokenA, body: { packageId: 3 } })).data;
  r = await call(`/api/topups/${orderA3?.id}/cancel`, { method: "PUT", token: tokenA });
  const again = await call(`/api/topups/${orderA3?.id}/cancel`, { method: "PUT", token: tokenA });
  const otherCancel = await call(`/api/topups/${orderA3?.id}/cancel`, { method: "PUT", token: tokenB });
  report(
    "TC-A19",
    "A tạo đơn mới rồi hủy → 200 Cancelled; hủy lần nữa → 409; B hủy đơn của A → 404",
    r.status === 200 && r.data?.status === "Cancelled" && again.status === 409 && again.data?.message === "Đơn này đã được xử lý, không hủy được" && otherCancel.status === 404,
    `${show(r)} | ${show(again)} | ${otherCancel.status}`,
  );

  r = await call("/api/topups", { token: tokenA });
  const statuses = Array.isArray(r.data) ? r.data.map((o) => o.status).join(",") : "";
  report("EXTRA", "GET /api/topups (A) → mới nhất trước: Cancelled, Rejected, Approved", r.status === 200 && statuses === "Cancelled,Rejected,Approved", `${r.status} ${statuses}`);

  // ---------- Quản trị tài khoản / nhân vật ----------
  const accounts = await call("/api/admin/accounts", { token: tokenAdmin });
  const characters = await call("/api/admin/characters", { token: tokenAdmin });
  const accountRow = Array.isArray(accounts.data) ? accounts.data.find((a) => a.username === userA) : null;
  const characterRow = Array.isArray(characters.data) ? characters.data.find((c) => c.id === charA?.id) : null;
  report(
    "TC-A20",
    "Admin GET accounts và characters → 200; thấy A balance 525, 1 nhân vật; nhân vật của A có ownerUsername",
    accounts.status === 200 && accountRow?.balance === 525 && accountRow?.characterCount === 1 && accountRow?.accountCode === codeA && characters.status === 200 && characterRow?.ownerUsername === userA,
    `${show(accounts)} | ${show(characters)}`,
  );

  r = await call(`/api/admin/characters/${charA?.id}`, { method: "DELETE", token: tokenAdmin });
  mineA = (await call("/api/characters", { token: tokenA })).data ?? [];
  const deleteAgain = await call(`/api/admin/characters/${charA?.id}`, { method: "DELETE", token: tokenAdmin });
  report("TC-A21", "Admin xóa nhân vật của A → 204; A GET /api/characters không còn; xóa lại → 404", r.status === 204 && !mineA.some((c) => c.id === charA?.id) && deleteAgain.status === 404, `${r.status} / ${deleteAgain.status}`);

  // ---------- Cấp tối đa (thay cho đặt Level = 100 trong Workbench) ----------
  const warrior = (await call("/api/characters", { method: "POST", token: tokenB, body: { name: "Arthur", classId: 1 } })).data;
  let last = null;
  for (let level = 1; level < 100; level++) {
    last = await call(`/api/characters/${warrior?.id}/level-up`, { method: "POST", token: tokenB });
    if (last.status !== 200) break;
  }
  const atMax = await call(`/api/characters/${warrior?.id}/level-up`, { method: "POST", token: tokenB });
  report(
    "TC-A22",
    "Lên tới cấp 100 (HP 150+99×20 = 2130) rồi level-up → 409 'Nhân vật đã đạt cấp tối đa (100)'",
    last?.data?.level === 100 && last?.data?.hp === 2130 && last?.data?.attack === 309 && atMax.status === 409 && atMax.data?.message === "Nhân vật đã đạt cấp tối đa (100)",
    `${show(last ?? { status: 0, text: "" })} | ${show(atMax)}`,
  );
}

await main();
console.log(`\n${passed}/${passed + failed} ca đạt`);
process.exit(failed ? 1 : 0);
