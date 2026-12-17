# Akun dan pembayaran Sandbox

Game → Supabase (akun, hak Sandbox) → Midtrans (pembayaran).
Status "sudah beli" hanya ditulis server setelah Midtrans mengirim notifikasi bertanda tangan.

Kerjakan dulu semuanya dengan **mode Sandbox Midtrans** (uang mainan).

## 1. Supabase (akun — bisa dipakai tanpa Midtrans)
1. Buat akun dan project di https://supabase.com (region Singapore paling dekat).
2. **SQL Editor** → tempel isi `supabase/migrations/001_akun_dan_pembelian.sql` → Run.
3. **Authentication → Sign In / Providers → Email**: matikan "Confirm email".
4. **Authentication → Emails → SMTP Settings**: aktifkan custom SMTP. Ini harus lebih dulu: project gratis tidak bisa mengubah template
   selama memakai email bawaan. Cara termudah memakai Gmail (buat satu khusus untuk game):
   - Aktifkan Verifikasi 2 Langkah, lalu buat sandi aplikasi di https://myaccount.google.com/apppasswords.
   - Host `smtp.gmail.com`, port `587`, username dan sender email = alamat Gmail itu, password = sandi aplikasi, sender name `Bikin Kampus`.
5. **Authentication → Emails → Templates → Reset password**: subject `Kode ganti kata sandi`, isi:
   `<p>Kode ganti kata sandi Bikin Kampus: <b>{{ .Token }}</b></p>`
6. Isi `Assets/Resources/layanan.json` (lihat langkah 5 di bawah), lalu Play → tombol **Akun**.

## 2. Midtrans
1. Daftar di https://dashboard.midtrans.com dan pilih environment **Sandbox**.
2. **Settings → Access Keys → General Credentials**. Ada dua kunci yang dibutuhkan:
   - **Server Key**: buat lewat *Generate Server Key* dengan izin **Snap Checkout: Write**.
   - **Signature Secret Key**: dipakai untuk memeriksa notifikasi pembayaran.

   Keduanya rahasia: jangan ditaruh di folder `Assets`, jangan di-commit, jangan dikirim lewat chat.

## 3. Pasang fungsi server
1. Supabase → **Edge Functions → Secrets**: tambahkan `MIDTRANS_SERVER_KEY` (Server Key) dan `MIDTRANS_SIGNATURE_KEY` (Signature Secret Key).
2. Di PowerShell, dari folder `server`. `REF` = kode project Supabase (bagian depan alamat `https://REF.supabase.co`).

```powershell
npx supabase login
```

```powershell
npx supabase functions deploy buat-pembayaran --project-ref REF
```

```powershell
npx supabase functions deploy notifikasi-midtrans --no-verify-jwt --project-ref REF
```

`--no-verify-jwt` diperlukan karena Midtrans tidak punya akun Supabase; keasliannya dicek lewat tanda tangan.

## 4. Sambungkan Midtrans ke server
Dashboard Midtrans → **Settings → Payment → Notification URL**:

`https://REF.supabase.co/functions/v1/notifikasi-midtrans`

## 5. Sambungkan game
Isi `Assets/Resources/layanan.json` dari Supabase → **Project Settings → API**:

```json
{
  "url": "https://REF.supabase.co",
  "kunciPublik": "kunci anon / publishable"
}
```

Hanya kunci **anon/publishable**. Jangan pernah `service_role`.

## 6. Coba
Play → daftar akun → Beli → bayar di browser memakai simulator Midtrans
(https://simulator.sandbox.midtrans.com) → kembali ke game → "Saya sudah bayar".

## 7. Uang asli
1. Selesaikan verifikasi merchant Midtrans.
2. Di **Edge Functions → Secrets**, ganti kedua kunci dengan milik **Production** dan tambahkan `MIDTRANS_PRODUKSI` = `true`.
3. Isi Notification URL yang sama di environment Production.

## Catatan
- Harga ada di `functions/buat-pembayaran/index.ts` (`HARGA`). Kalau diubah, ubah juga `HargaSandbox` di `Assets/Auth/Akun.cs`.
- Tanpa internet, pembeli yang sudah pernah masuk tetap bisa membuka Sandbox.
- Kunci Sandbox dicek di komputer pemain, jadi game yang dibongkar masih bisa diakali. Wajar untuk mode pemain tunggal.
- Selama `layanan.json` kosong, Sandbox hanya terbuka di Unity Editor. Di hasil build, Sandbox terkunci.
