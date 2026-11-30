using System.Text.Json.Serialization;

namespace NotepadApp.Models;

/// <summary>
/// Tek bir notu temsil eder. JSON'a serileştirilen sınıf budur.
/// </summary>
public class Not
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Baslik { get; set; } = "";

    /// <summary>Notun düz metin içeriği (arama ve .txt dışa aktarma için).</summary>
    public string Icerik { get; set; } = "";

    /// <summary>Biçimlendirilmiş içerik (kalın/italik vb.). Boşsa düz metin kullanılır.</summary>
    public string IcerikRtf { get; set; } = "";

    public string Kategori { get; set; } = "Genel";

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public DateTime DuzenlemeTarihi { get; set; } = DateTime.Now;

    /// <summary>Başlık boşsa listede gösterilecek yedek başlık.</summary>
    [JsonIgnore]
    public string GorunenBaslik => string.IsNullOrWhiteSpace(Baslik) ? "(Başlıksız not)" : Baslik.Trim();

    /// <summary>ListBox bu metni gösterir.</summary>
    public override string ToString() => $"{GorunenBaslik}   [{Kategori}]   {DuzenlemeTarihi:dd.MM.yyyy HH:mm}";
}
