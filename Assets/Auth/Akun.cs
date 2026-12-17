using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Akun online (Supabase) dan hak Sandbox. Alamat server ada di Assets/Resources/layanan.json.
// Kunci rahasia Midtrans TIDAK pernah ada di game; hanya di server.
public static class Akun
{
    public const int HargaSandbox = 25000; // Hanya untuk ditampilkan; yang ditagih ditentukan server

    private const string KunciToken = "AkunToken", KunciEmail = "AkunEmail", KunciHak = "AkunSandbox";

    [Serializable] private class Setelan { public string url; public string kunciPublik; }
    [Serializable] private class Pengguna { public string id; public string email; }
    [Serializable] private class Sesi { public string access_token; public string refresh_token; public Pengguna user; }
    [Serializable] private class Galat { public string error_description; public string msg; public string message; }
    [Serializable] private class Hak { public bool sandbox; }
    [Serializable] private class DaftarHak { public Hak[] isi; }
    [Serializable] private class Bayar { public string redirect_url; public bool sudah_punya; }
    [Serializable] private class Isian { public string email; public string password; }
    [Serializable] private class Segar { public string refresh_token; }
    [Serializable] private class Lupa { public string email; }
    [Serializable] private class Verifikasi { public string type; public string email; public string token; }
    [Serializable] private class SandiBaru { public string password; }

    private static string token; // Token akses, hanya di memori

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => token = null;

    private static Setelan Baca()
    {
        TextAsset berkas = Resources.Load<TextAsset>("layanan");
        return berkas != null ? JsonUtility.FromJson<Setelan>(berkas.text) : new Setelan();
    }

    public static bool Terpasang
    {
        get { Setelan s = Baca(); return !string.IsNullOrEmpty(s.url) && !string.IsNullOrEmpty(s.kunciPublik); }
    }

    public static string Email => PlayerPrefs.GetString(KunciEmail, "");
    public static bool SudahMasuk => !string.IsNullOrEmpty(PlayerPrefs.GetString(KunciToken, ""));
    // Disimpan supaya pembeli tetap bisa bermain Sandbox saat tidak ada internet
    public static bool PunyaSandbox => SudahMasuk && PlayerPrefs.GetInt(KunciHak, 0) == 1;

    public static void Daftar(string email, string sandi, Action<bool, string> selesai) =>
        MintaSesi("/auth/v1/signup", JsonUtility.ToJson(new Isian { email = email, password = sandi }), selesai);

    public static void Masuk(string email, string sandi, Action<bool, string> selesai) =>
        MintaSesi("/auth/v1/token?grant_type=password", JsonUtility.ToJson(new Isian { email = email, password = sandi }), selesai);

    // Lupa kata sandi, langkah 1: server mengirim kode ke email
    public static void MintaKode(string email, Action<bool, string> selesai) =>
        Kirim("POST", "/auth/v1/recover", JsonUtility.ToJson(new Lupa { email = email }), false, (kode, balasan) =>
        {
            bool ok = kode >= 200 && kode < 300;
            selesai(ok, ok ? "Kalau email itu terdaftar, kodenya sudah dikirim. Cek juga folder spam." : Pesan(kode, balasan));
        });

    // Langkah 2: tukar kode dengan sesi, lalu pasang kata sandi baru
    public static void GantiSandi(string email, string kodeEmail, string sandi, Action<bool, string> selesai)
    {
        string isi = JsonUtility.ToJson(new Verifikasi { type = "recovery", email = email, token = kodeEmail });
        Kirim("POST", "/auth/v1/verify", isi, false, (kode, balasan) =>
        {
            if (kode < 200 || kode >= 300) { selesai(false, Pesan(kode, balasan)); return; }
            Sesi s = JsonUtility.FromJson<Sesi>(balasan);
            token = s.access_token;
            Kirim("PUT", "/auth/v1/user", JsonUtility.ToJson(new SandiBaru { password = sandi }), true, (k, b) =>
            {
                if (k < 200 || k >= 300) { token = null; selesai(false, Pesan(k, b) + ". Minta kode baru."); return; }
                Simpan(s);
                CekHak((punya, p) => selesai(true, "Kata sandi diganti"));
            });
        });
    }

    public static void Keluar()
    {
        token = null;
        PlayerPrefs.DeleteKey(KunciToken);
        PlayerPrefs.DeleteKey(KunciEmail);
        PlayerPrefs.DeleteKey(KunciHak);
        PlayerPrefs.Save();
    }

    private static void MintaSesi(string jalur, string isi, Action<bool, string> selesai) =>
        Kirim("POST", jalur, isi, false, (kode, balasan) =>
        {
            if (kode < 200 || kode >= 300) { selesai(false, Pesan(kode, balasan)); return; }
            Sesi s = JsonUtility.FromJson<Sesi>(balasan);
            if (s == null || string.IsNullOrEmpty(s.access_token))
            {
                selesai(false, "Akun dibuat. Buka email untuk konfirmasi, lalu tekan Masuk.");
                return;
            }
            Simpan(s);
            CekHak((berhasil, pesan) => selesai(true, "Berhasil masuk"));
        });

    private static void Simpan(Sesi s)
    {
        token = s.access_token;
        PlayerPrefs.SetString(KunciToken, s.refresh_token);
        if (s.user != null && !string.IsNullOrEmpty(s.user.email)) PlayerPrefs.SetString(KunciEmail, s.user.email);
        PlayerPrefs.Save();
    }

    // Token akses berumur pendek: tukar token simpanan dengan yang baru
    private static void Perbarui(Action<bool, string> lanjut)
    {
        string segar = PlayerPrefs.GetString(KunciToken, "");
        if (string.IsNullOrEmpty(segar)) { lanjut(false, "Masuk dulu"); return; }

        Kirim("POST", "/auth/v1/token?grant_type=refresh_token", JsonUtility.ToJson(new Segar { refresh_token = segar }), false, (kode, balasan) =>
        {
            if (kode >= 200 && kode < 300) { Simpan(JsonUtility.FromJson<Sesi>(balasan)); lanjut(true, ""); return; }
            if (kode == 400 || kode == 401) Keluar(); // Sesi sudah tidak berlaku
            lanjut(false, Pesan(kode, balasan));
        });
    }

    public static void CekHak(Action<bool, string> selesai)
    {
        if (!SudahMasuk) { selesai(false, "Masuk dulu"); return; }
        if (token == null) { Perbarui((ok, pesan) => { if (ok) CekHak(selesai); else selesai(PunyaSandbox, pesan); }); return; }

        Kirim("GET", "/rest/v1/hak?select=sandbox", null, true, (kode, balasan) =>
        {
            if (kode < 200 || kode >= 300)
            {
                if (kode == 401) token = null;
                selesai(PunyaSandbox, Pesan(kode, balasan));
                return;
            }
            DaftarHak d = JsonUtility.FromJson<DaftarHak>("{\"isi\":" + balasan + "}");
            bool punya = d != null && d.isi != null && d.isi.Length > 0 && d.isi[0].sandbox;
            PlayerPrefs.SetInt(KunciHak, punya ? 1 : 0);
            PlayerPrefs.Save();
            selesai(punya, punya ? "Sandbox sudah terbuka" : "Pembayaran belum tercatat");
        });
    }

    // Membuka halaman bayar Midtrans di browser pemain
    public static void Beli(Action<string> pesan)
    {
        if (token == null) { Perbarui((ok, p) => { if (ok) Beli(pesan); else pesan(p); }); return; }

        Kirim("POST", "/functions/v1/buat-pembayaran", "{}", true, (kode, balasan) =>
        {
            if (kode == 404) { pesan("Pembayaran belum dibuka."); return; }
            if (kode < 200 || kode >= 300) { if (kode == 401) token = null; pesan(Pesan(kode, balasan)); return; }
            Bayar b = JsonUtility.FromJson<Bayar>(balasan);
            if (b.sudah_punya) { CekHak((punya, p) => pesan(p)); return; }
            if (string.IsNullOrEmpty(b.redirect_url) || !b.redirect_url.StartsWith("https://")) { pesan("Alamat pembayaran tidak sah"); return; }
            Application.OpenURL(b.redirect_url);
            pesan("Selesaikan pembayaran di browser, lalu tekan \"Saya sudah bayar\".");
        });
    }

    private static void Kirim(string metode, string jalur, string isi, bool pakaiToken, Action<long, string> selesai)
    {
        Setelan s = Baca();
        var req = new UnityWebRequest(s.url.TrimEnd('/') + jalur, metode) { downloadHandler = new DownloadHandlerBuffer(), timeout = 20 };
        if (isi != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(isi));
        req.SetRequestHeader("apikey", s.kunciPublik);
        req.SetRequestHeader("Content-Type", "application/json");
        if (pakaiToken) req.SetRequestHeader("Authorization", "Bearer " + token);

        req.SendWebRequest().completed += _ =>
        {
            long kode = req.responseCode;
            string balasan = req.downloadHandler.text;
            req.Dispose();
            selesai(kode, balasan);
        };
    }

    private static string Pesan(long kode, string balasan)
    {
        if (kode == 0) return "Tidak bisa terhubung. Periksa internet.";
        if (kode == 429) return "Terlalu sering mencoba. Tunggu beberapa menit.";
        Galat g = null;
        try { g = JsonUtility.FromJson<Galat>(balasan); } catch (ArgumentException) { }
        string p = g?.error_description ?? "";
        if (p == "") p = g?.msg ?? "";
        if (p == "") p = g?.message ?? "";
        return p != "" ? p : $"Server menolak ({kode})";
    }
}
