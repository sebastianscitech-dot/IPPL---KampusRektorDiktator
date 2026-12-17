# Server akun dan pembayaran

Game -> Supabase (akun) -> Midtrans Sandbox (pembayaran uji coba).

## Cara pasang
1. Supabase: buat project, jalankan `supabase/migrations/001_akun_dan_pembelian.sql` di SQL Editor.
2. Authentication: matikan "Confirm email", pasang SMTP sendiri, lalu di template Reset password pakai `{{ .Token }}`.
3. Edge Functions -> Secrets: isi `MIDTRANS_SERVER_KEY` dan `MIDTRANS_SIGNATURE_KEY`. Jangan taruh kunci ini di repo.
4. Dari folder `server`, ganti `REF` dengan kode project:

```powershell
npx supabase functions deploy buat-pembayaran --project-ref REF
```

```powershell
npx supabase functions deploy notifikasi-midtrans --no-verify-jwt --project-ref REF
```

5. Midtrans -> Notification URL: `https://REF.supabase.co/functions/v1/notifikasi-midtrans`
6. Isi `Assets/Resources/layanan.json` dengan URL project dan kunci publishable.

Harga ada di `functions/buat-pembayaran/index.ts` dan `Assets/Auth/Akun.cs`.
