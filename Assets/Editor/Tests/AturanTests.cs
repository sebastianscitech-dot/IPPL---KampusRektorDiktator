using NUnit.Framework;

public class AturanTests
{
    [Test]
    public void UKT_DikaliBonusAdmin()
    {
        Assert.AreEqual(90, Aturan.UKT(3, 0f));
        Assert.AreEqual(99, Aturan.UKT(3, Aturan.BonusUKT(1)));
    }

    [Test]
    public void EfekStaf_AdaBatasAtas()
    {
        Assert.AreEqual(0.5f, Aturan.BonusUKT(20), 0.001f);
        Assert.AreEqual(0.6f, Aturan.RedamEksposur(20), 0.001f);
        Assert.AreEqual(0.3f, Aturan.DiskonBangun(20), 0.001f);
    }

    [Test]
    public void Gaji_DibayarSesuaiJadwal()
    {
        Assert.IsTrue(Aturan.HariGajian(5, 1));
        Assert.IsFalse(Aturan.HariGajian(5, 3));
        Assert.IsTrue(Aturan.HariGajian(6, 3));
        Assert.IsTrue(Aturan.HariGajian(1, 0)); // jadwal rusak dianggap harian
    }

    [Test]
    public void DosenGila_MenurunkanAura()
    {
        Assert.AreEqual(2f, Aturan.AuraMengajar(2f, 0f, SifatDosen.Biasa), 0.001f);
        Assert.AreEqual(3f, Aturan.AuraMengajar(2f, 0f, SifatDosen.Teladan), 0.001f);
        Assert.AreEqual(-2f, Aturan.AuraMengajar(2f, 70f, SifatDosen.Teladan), 0.001f);
    }

    [Test]
    public void Penjilat_TidakPernahSampaiMogok()
    {
        Assert.Greater(Aturan.BatasKepatuhan(SifatDosen.Penjilat), 30f);
        Assert.AreEqual(0f, Aturan.BatasKepatuhan(SifatDosen.Biasa));
    }

    [Test]
    public void Gedung_TerbukaBertahapDanMakinSulit()
    {
        Assert.AreEqual(0, Aturan.TingkatBuka(0, 399, 8));
        Assert.AreEqual(1, Aturan.TingkatBuka(0, 400, 8));
        Assert.AreEqual(2, Aturan.TingkatBuka(1, 1000, 20));
        Assert.AreEqual(2, Aturan.TingkatBuka(2, 0, 0)); // yang sudah terbuka tidak tertutup lagi
        for (int i = 1; i < Aturan.UrutanBuka.Length; i++)
        {
            Assert.Greater(Aturan.UrutanBuka[i].uang, Aturan.UrutanBuka[i - 1].uang);
            Assert.Greater(Aturan.UrutanBuka[i].mahasiswa, Aturan.UrutanBuka[i - 1].mahasiswa);
        }
    }

    [Test]
    public void BangunDekatMahasiswa_AdaBatasDenda()
    {
        Assert.AreEqual(0, Aturan.DendaBangunDekat(0));
        Assert.AreEqual(4, Aturan.DendaBangunDekat(2));
        Assert.AreEqual(10, Aturan.DendaBangunDekat(50));
    }

    [Test]
    public void SumberUang()
    {
        Assert.AreEqual(90, Aturan.DanaPenelitian(2, 1));
        Assert.AreEqual(40, Aturan.Sumbangan(5));
        Assert.Greater(Aturan.PinjamanKembali, Aturan.Pinjaman);
    }

    [Test]
    public void DosenAcak_DalamBatasWajar()
    {
        for (int i = 0; i < 50; i++)
        {
            LecturerData d = LecturerData.GenerateRandomLecturer(1, false);
            Assert.IsNotEmpty(d.lecturerName);
            Assert.That(d.compliance, Is.InRange(50f, 100f));
            Assert.That(d.kegilaan, Is.LessThan(Aturan.BatasGila));
        }
    }

    [Test]
    public void Harga_NaikTiapHari()
    {
        Assert.AreEqual(100, Aturan.Harga(100, 1));
        Assert.AreEqual(125, Aturan.Harga(100, 6));
    }

    [Test]
    public void BiayaRekrut_TigaKaliGajiKelipatanLima()
    {
        Assert.AreEqual(55, Aturan.BiayaRekrut(18));
        Assert.AreEqual(70, Aturan.BiayaRekrut(23));
    }

    [Test]
    public void NaikGaji_HanyaKalauKurangPatuh()
    {
        Assert.AreEqual(0f, Aturan.PeluangNaikGaji(90f));
        Assert.Greater(Aturan.PeluangNaikGaji(40f), Aturan.PeluangNaikGaji(70f));
    }

    [Test]
    public void Suapan_BatasDanCicilan()
    {
        Assert.AreEqual(600, Aturan.MaksSuap(300));
        Assert.AreEqual(150, Aturan.MaksSuap(-50));
        Assert.AreEqual(720, Aturan.KembaliSuap(600));
        Assert.AreEqual(20, Aturan.PotonganSuap(100, 720));
        Assert.AreEqual(5, Aturan.PotonganSuap(100, 5));
    }

    [Test]
    public void BobotEvent_MengikutiAura()
    {
        Assert.AreEqual(1f, Aturan.BobotEvent(GameEvent.Jalur.Netral, 10f, 1f, -80f));
        Assert.AreEqual(0f, Aturan.BobotEvent(GameEvent.Jalur.Terang, 10f, 1f, 0f));
        Assert.AreEqual(0f, Aturan.BobotEvent(GameEvent.Jalur.Terang, 30f, 1f, 20f));
        Assert.AreEqual(0f, Aturan.BobotEvent(GameEvent.Jalur.Gelap, 10f, 1f, 50f));
        Assert.AreEqual(3f, Aturan.BobotEvent(GameEvent.Jalur.Gelap, 10f, 1f, -50f));
    }

    [Test]
    public void Eksposur_NaikSesuaiJumlahPenyelidikDanMentok()
    {
        Assert.AreEqual(12f, Aturan.Eksposur(10f, 0.5f, 2, 0f, 2f), 0.001f);
        Assert.AreEqual(11f, Aturan.Eksposur(10f, 0.5f, 2, 0.5f, 2f), 0.001f);
        Assert.AreEqual(100f, Aturan.Eksposur(99f, 0.5f, 10, 0f, 5f), 0.001f);
    }

    [Test]
    public void KondisiKalah()
    {
        Assert.IsFalse(Aturan.Dipenjara(99.9f));
        Assert.IsTrue(Aturan.Dipenjara(100f));
        Assert.IsFalse(Aturan.Bangkrut(2));
        Assert.IsTrue(Aturan.Bangkrut(3));
        Assert.IsFalse(Aturan.KehabisanManusia(3, 0, 0, 0, 0)); // masa tenggang
        Assert.IsTrue(Aturan.KehabisanManusia(4, 0, 0, 0, 0));
        Assert.IsFalse(Aturan.KehabisanManusia(4, 0, 0, 0, 1)); // masih ada yang dalam perjalanan
    }

    [Test]
    public void PaketIklan_LebihMurahDariSatuanTapiTetapNaik()
    {
        Assert.AreEqual(50, Aturan.HargaPaket(50, 0, 0, out int sesudah));
        Assert.AreEqual(100, sesudah);
        Assert.AreEqual(135, Aturan.HargaPaket(50, 0, 1, out sesudah)); // (50+100) - 10%
        Assert.AreEqual(200, sesudah);
    }
}

