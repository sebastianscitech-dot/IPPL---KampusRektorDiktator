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
}
