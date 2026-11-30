using NotepadApp.Models;

namespace NotepadApp.Services;

/// <summary>
/// Notların bellekteki koleksiyonunu (List&lt;Not&gt;) yönetir:
/// ekleme, güncelleme, silme, arama ve dosyaya kaydetme/yükleme.
/// Form bu sınıfı kullanır; dosya ayrıntılarını bilmez.
/// </summary>
public class NotDeposu
{
    private readonly List<Not> _notlar = new();
    private readonly NotDosyaServisi _dosyaServisi;

    public NotDeposu(NotDosyaServisi dosyaServisi, string dosyaYolu)
    {
        _dosyaServisi = dosyaServisi;
        DosyaYolu = dosyaYolu;
    }

    /// <summary>Notların kaydedildiği JSON dosyasının yolu.</summary>
    public string DosyaYolu { get; private set; }

    public IReadOnlyList<Not> Notlar => _notlar;

    public int Sayi => _notlar.Count;

    public Not YeniNotEkle(string baslik, string icerik, string icerikRtf, string kategori)
    {
        var not = new Not
        {
            Baslik = (baslik ?? "").Trim(),
            Icerik = icerik ?? "",
            IcerikRtf = icerikRtf ?? "",
            Kategori = KategoriDuzelt(kategori),
            OlusturmaTarihi = DateTime.Now,
            DuzenlemeTarihi = DateTime.Now
        };
        _notlar.Add(not);
        return not;
    }

    public void Guncelle(Not not, string baslik, string icerik, string icerikRtf, string kategori)
    {
        if (not == null || !_notlar.Contains(not))
            throw new InvalidOperationException("Güncellenecek not listede bulunamadı.");

        not.Baslik = (baslik ?? "").Trim();
        not.Icerik = icerik ?? "";
        not.IcerikRtf = icerikRtf ?? "";
        not.Kategori = KategoriDuzelt(kategori);
        not.DuzenlemeTarihi = DateTime.Now;
    }

    public bool Sil(Not not) => not != null && _notlar.Remove(not);

    /// <summary>Başlık veya içerikte geçen metne ve kategoriye göre filtreler; en son düzenlenen en üstte.</summary>
    public List<Not> Ara(string aranan, string kategori)
    {
        IEnumerable<Not> sonuc = _notlar;

        if (!string.IsNullOrWhiteSpace(kategori) && kategori != TumKategoriler)
            sonuc = sonuc.Where(n => string.Equals(n.Kategori, kategori, StringComparison.CurrentCultureIgnoreCase));

        if (!string.IsNullOrWhiteSpace(aranan))
        {
            string a = aranan.Trim();
            sonuc = sonuc.Where(n =>
                n.Baslik.Contains(a, StringComparison.CurrentCultureIgnoreCase) ||
                n.Icerik.Contains(a, StringComparison.CurrentCultureIgnoreCase));
        }

        return sonuc.OrderByDescending(n => n.DuzenlemeTarihi).ToList();
    }

    public const string TumKategoriler = "(Tümü)";

    public List<string> Kategoriler() =>
        _notlar.Select(n => n.Kategori)
               .Where(k => !string.IsNullOrWhiteSpace(k))
               .Distinct(StringComparer.CurrentCultureIgnoreCase)
               .OrderBy(k => k)
               .ToList();

    /// <summary>Tüm notları varsayılan dosyaya kaydeder.</summary>
    public void Kaydet() => _dosyaServisi.Kaydet(DosyaYolu, _notlar);

    /// <summary>Notları başka bir JSON dosyasına kaydeder (Farklı Kaydet). Sonraki kayıtlar bu dosyaya yapılır.</summary>
    public void FarkliKaydet(string yeniYol)
    {
        _dosyaServisi.Kaydet(yeniYol, _notlar);
        DosyaYolu = yeniYol;
    }

    /// <summary>Uygulama açılışında varsayılan dosyadan yükler; dosya yoksa veya bozuksa liste boş başlar.</summary>
    public YuklemeSonucu Yukle()
    {
        YuklemeSonucu sonuc = _dosyaServisi.Yukle(DosyaYolu);
        _notlar.Clear();
        _notlar.AddRange(sonuc.Notlar);
        return sonuc;
    }

    /// <summary>
    /// Kullanıcının seçtiği JSON dosyasından yükler. Yalnızca başarılı olursa mevcut liste değiştirilir
    /// ve sonraki kayıtlar bu dosyaya yapılır.
    /// </summary>
    public YuklemeSonucu DosyadanYukle(string yol)
    {
        YuklemeSonucu sonuc = _dosyaServisi.Yukle(yol);
        if (sonuc.Durum == YuklemeDurumu.Basarili)
        {
            _notlar.Clear();
            _notlar.AddRange(sonuc.Notlar);
            DosyaYolu = yol;
        }
        return sonuc;
    }

    private static string KategoriDuzelt(string kategori) =>
        string.IsNullOrWhiteSpace(kategori) || kategori == TumKategoriler ? "Genel" : kategori.Trim();
}
