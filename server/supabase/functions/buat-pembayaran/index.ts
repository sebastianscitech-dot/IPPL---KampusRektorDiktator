// Membuat halaman bayar Midtrans Snap untuk pemain yang sedang masuk.
// Harga ditentukan di sini, bukan di game, supaya tidak bisa diubah pemain.
import { createClient } from "jsr:@supabase/supabase-js@2";

const HARGA = 25000;

// Kunci rahasia disediakan Supabase sendiri; yang lama dipakai hanya kalau yang baru tidak ada
const kunciBaru = Deno.env.get("SUPABASE_SECRET_KEYS");
const db = createClient(
  Deno.env.get("SUPABASE_URL")!,
  kunciBaru ? JSON.parse(kunciBaru)["default"] : Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!,
);

const balas = (isi: unknown, status = 200) =>
  new Response(JSON.stringify(isi), { status, headers: { "Content-Type": "application/json" } });

Deno.serve(async (req) => {
  if (req.method !== "POST") return balas({ message: "Metode tidak didukung" }, 405);

  const token = (req.headers.get("Authorization") ?? "").replace("Bearer ", "");
  const { data: { user } } = await db.auth.getUser(token);
  if (!user) return balas({ message: "Masuk dulu" }, 401);

  const { data: hak } = await db.from("hak").select("sandbox").eq("user_id", user.id).maybeSingle();
  if (hak?.sandbox) return balas({ sudah_punya: true });

  const orderId = "SB-" + crypto.randomUUID().replaceAll("-", "");
  const { error } = await db.from("pesanan").insert({ order_id: orderId, user_id: user.id, jumlah: HARGA });
  if (error) return balas({ message: "Pesanan gagal dibuat" }, 500);

  const produksi = Deno.env.get("MIDTRANS_PRODUKSI") === "true";
  const alamat = produksi
    ? "https://app.midtrans.com/snap/v1/transactions"
    : "https://app.sandbox.midtrans.com/snap/v1/transactions";

  const hasil = await fetch(alamat, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Accept: "application/json",
      Authorization: "Basic " + btoa((Deno.env.get("MIDTRANS_SERVER_KEY") ?? "").trim() + ":"),
    },
    body: JSON.stringify({
      transaction_details: { order_id: orderId, gross_amount: HARGA },
      item_details: [{ id: "sandbox", price: HARGA, quantity: 1, name: "Mode Sandbox" }],
      customer_details: { email: user.email },
    }),
  });

  const isi = await hasil.json().catch(() => ({}));
  if (!hasil.ok) {
    const alasan = (isi.error_messages ?? []).join(", ").slice(0, 120);
    console.error(`Midtrans menolak ${orderId}: ${hasil.status} ${alasan}`);
    return balas({ message: `Midtrans menolak (${hasil.status}) ${alasan}` }, 502);
  }
  return balas({ redirect_url: isi.redirect_url });
});
