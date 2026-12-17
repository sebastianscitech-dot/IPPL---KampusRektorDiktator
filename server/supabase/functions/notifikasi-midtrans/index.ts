// Dipanggil Midtrans setiap status pembayaran berubah. Hak Sandbox hanya diberikan dari sini.
import { createClient } from "jsr:@supabase/supabase-js@2";

// Kunci rahasia disediakan Supabase sendiri; yang lama dipakai hanya kalau yang baru tidak ada
const kunciBaru = Deno.env.get("SUPABASE_SECRET_KEYS");
const db = createClient(
  Deno.env.get("SUPABASE_URL")!,
  kunciBaru ? JSON.parse(kunciBaru)["default"] : Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!,
);

async function sha512(teks: string): Promise<string> {
  const hash = await crypto.subtle.digest("SHA-512", new TextEncoder().encode(teks));
  return Array.from(new Uint8Array(hash), (b) => b.toString(16).padStart(2, "0")).join("");
}

Deno.serve(async (req) => {
  if (req.method !== "POST") return new Response("Metode tidak didukung", { status: 405 });

  const n = await req.json().catch(() => null);
  if (!n) return new Response("Bukan JSON", { status: 400 });

  const { data: pesanan, error: galat } = await db.from("pesanan").select("*").eq("order_id", n.order_id ?? "").maybeSingle();
  if (galat) return new Response("Gagal membaca", { status: 500 }); // Midtrans akan mengirim ulang
  // Bukan pesanan kita, misalnya tombol tes di dashboard Midtrans: jawab saja, tidak ada yang diubah
  if (!pesanan) return new Response("OK");

  // Tanda tangan membuktikan pengirimnya Midtrans. Akun baru punya Signature Secret Key tersendiri;
  // akun lama memakai Server Key
  const kunci = (Deno.env.get("MIDTRANS_SIGNATURE_KEY") || Deno.env.get("MIDTRANS_SERVER_KEY") || "").trim();
  const tanda = await sha512(`${n.order_id}${n.status_code}${n.gross_amount}${kunci}`);
  if (tanda !== n.signature_key) {
    console.error(`Tanda tangan salah untuk ${n.order_id}: cek MIDTRANS_SIGNATURE_KEY`);
    return new Response("Tanda tangan salah", { status: 403 });
  }

  if (Number(n.gross_amount) !== pesanan.jumlah) return new Response("Jumlah tidak cocok", { status: 400 });

  const lunas = n.transaction_status === "settlement" ||
    (n.transaction_status === "capture" && n.fraud_status === "accept");
  const batal = n.transaction_status === "refund" || n.transaction_status === "chargeback";

  if (lunas || batal) {
    const { error } = await db.from("hak").upsert({
      user_id: pesanan.user_id,
      sandbox: lunas,
      diperbarui: new Date().toISOString(),
    });
    if (error) return new Response("Gagal menyimpan", { status: 500 }); // Midtrans akan mengirim ulang
  }

  await db.from("pesanan").update({ status: n.transaction_status }).eq("order_id", n.order_id);
  return new Response("OK");
});
