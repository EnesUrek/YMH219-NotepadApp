using System.Text;
using NotepadApp.Models;

namespace NotepadApp.Services;

/// <summary>Bir notu düz metin (.txt) dosyası olarak dışa aktarır.</summary>
public class TxtDisaAktarici
{
    public void DisaAktar(Not not, string dosyaYolu)
    {
        if (not == null) throw new ArgumentNullException(nameof(not));

        using var yazici = new StreamWriter(dosyaYolu, false, new UTF8Encoding(true));
        yazici.WriteLine(not.GorunenBaslik);
        yazici.WriteLine(new string('=', Math.Max(10, not.GorunenBaslik.Length)));
        yazici.WriteLine($"Kategori        : {not.Kategori}");
        yazici.WriteLine($"Oluşturulma     : {not.OlusturmaTarihi:dd.MM.yyyy HH:mm:ss}");
        yazici.WriteLine($"Son düzenleme   : {not.DuzenlemeTarihi:dd.MM.yyyy HH:mm:ss}");
        yazici.WriteLine();
        yazici.Write(not.Icerik);
    }

    /// <summary>Başlıktan, dosya adında kullanılamayan karakterleri temizleyerek önerilen dosya adını üretir.</summary>
    public static string OnerilenDosyaAdi(Not not)
    {
        string ad = not?.GorunenBaslik ?? "not";
        foreach (char c in Path.GetInvalidFileNameChars())
            ad = ad.Replace(c, '_');
        if (ad.Length > 60) ad = ad.Substring(0, 60);
        return ad + ".txt";
    }
}
