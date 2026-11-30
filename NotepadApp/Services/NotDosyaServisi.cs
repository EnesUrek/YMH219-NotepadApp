using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using NotepadApp.Models;

namespace NotepadApp.Services;

public enum YuklemeDurumu
{
    Basarili,
    DosyaBulunamadi,
    DosyaBozuk
}

/// <summary>Yükleme işleminin sonucu: okunan notlar + kullanıcıya gösterilecek mesaj.</summary>
public class YuklemeSonucu
{
    public YuklemeDurumu Durum { get; init; }
    public List<Not> Notlar { get; init; } = new();
    public string Mesaj { get; init; } = "";
}

/// <summary>
/// Notları JSON biçiminde dosyaya serileştirir ve dosyadan geri okur (File I/O + Serialization).
/// </summary>
public class NotDosyaServisi
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        // Türkçe karakterler (ç, ğ, ş...) dosyaya kaçış kodu olarak değil, okunabilir şekilde yazılsın
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Varsayılan kayıt dosyası: %AppData%\YMH219-NotepadApp\notlar.json</summary>
    public static string VarsayilanDosyaYolu
    {
        get
        {
            string klasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "YMH219-NotepadApp");
            return Path.Combine(klasor, "notlar.json");
        }
    }

    /// <summary>
    /// Notları JSON olarak kaydeder. Önce geçici dosyaya yazılır, sonra asıl dosyanın yerine konur;
    /// böylece yazma sırasında hata olursa eski dosya bozulmaz.
    /// </summary>
    public void Kaydet(string dosyaYolu, IEnumerable<Not> notlar)
    {
        string klasor = Path.GetDirectoryName(dosyaYolu);
        if (!string.IsNullOrEmpty(klasor))
            Directory.CreateDirectory(klasor);

        string json = JsonSerializer.Serialize(notlar.ToList(), JsonAyarlari);
        string geciciDosya = dosyaYolu + ".tmp";

        using (var yazici = new StreamWriter(geciciDosya, false, new UTF8Encoding(false)))
        {
            yazici.Write(json);
        }

        File.Move(geciciDosya, dosyaYolu, overwrite: true);
    }

    /// <summary>
    /// JSON dosyasından notları okur. Dosya yoksa veya bozuksa uygulama çökmez;
    /// boş liste ve açıklayıcı bir mesaj döner. Bozuk dosyanın yedeği alınır.
    /// </summary>
    public YuklemeSonucu Yukle(string dosyaYolu)
    {
        if (!File.Exists(dosyaYolu))
        {
            return new YuklemeSonucu
            {
                Durum = YuklemeDurumu.DosyaBulunamadi,
                Mesaj = "Kayıt dosyası bulunamadı, boş not listesiyle başlandı."
            };
        }

        string json;
        try
        {
            using var okuyucu = new StreamReader(dosyaYolu, Encoding.UTF8);
            json = okuyucu.ReadToEnd();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            return new YuklemeSonucu
            {
                Durum = YuklemeDurumu.DosyaBozuk,
                Mesaj = "Dosya okunamadı: " + ex.Message
            };
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return new YuklemeSonucu
            {
                Durum = YuklemeDurumu.Basarili,
                Mesaj = "Kayıt dosyası boş."
            };
        }

        try
        {
            List<Not> notlar = JsonSerializer.Deserialize<List<Not>>(json, JsonAyarlari) ?? new List<Not>();
            notlar.RemoveAll(n => n == null);
            foreach (Not n in notlar)
            {
                // Elle düzenlenmiş dosyalarda eksik alanlar olabilir
                n.Baslik ??= "";
                n.Icerik ??= "";
                n.IcerikRtf ??= "";
                if (string.IsNullOrWhiteSpace(n.Kategori)) n.Kategori = "Genel";
            }
            return new YuklemeSonucu
            {
                Durum = YuklemeDurumu.Basarili,
                Notlar = notlar,
                Mesaj = $"{notlar.Count} not yüklendi."
            };
        }
        catch (JsonException)
        {
            string yedek = BozukDosyayiYedekle(dosyaYolu);
            return new YuklemeSonucu
            {
                Durum = YuklemeDurumu.DosyaBozuk,
                Mesaj = "Kayıt dosyası bozuk (geçerli JSON değil). Boş listeyle başlandı." +
                        (yedek != null ? $"\nBozuk dosyanın yedeği: {yedek}" : "")
            };
        }
    }

    private static string BozukDosyayiYedekle(string dosyaYolu)
    {
        try
        {
            string yedek = $"{dosyaYolu}.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(dosyaYolu, yedek, overwrite: true);
            return yedek;
        }
        catch
        {
            return null; // yedek alınamasa bile uygulama çalışmaya devam eder
        }
    }
}
