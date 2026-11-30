# Not Defteri Uygulaması (Dosya İşlemleri + Serileştirme)

> Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi

Notları bilgisayarda kalıcı olarak saklayan bir Windows Forms not defteri uygulamasıdır. Kullanıcı başlık ve içerikten oluşan notlar ekleyebilir, listeleyebilir, düzenleyebilir ve silebilir. Notlar `List<Not>` koleksiyonunda tutulur, **System.Text.Json** ile serileştirilerek JSON dosyasına yazılır (`StreamWriter`) ve uygulama açılırken bu dosyadan otomatik olarak geri yüklenir (`StreamReader`). Uygulama kapatılıp açılsa bile notlar korunur.

## Kullanılan Teknolojiler

- C# / .NET 8 (net8.0-windows)
- Windows Forms (MenuStrip, ListBox, TextBox, ComboBox, RichTextBox, StatusStrip)
- `System.IO`: `File`, `Directory`, `StreamReader`, `StreamWriter`
- `System.Text.Json` ile serileştirme (`JsonSerializer`)
- Harici NuGet paketi kullanılmamıştır

## Kurulum ve Çalıştırma

1. Depoyu klonlayın: `git clone https://github.com/EnesUrek/YMH219-NotepadApp.git`
2. `NotepadApp.sln` dosyasını Visual Studio 2022 (veya üstü) ile açın. **.NET 8 SDK** ve *.NET masaüstü geliştirme* iş yükü gereklidir.
3. `F5` ile çalıştırın. Komut satırından: `dotnet run --project NotepadApp`
4. Notlar otomatik olarak `%AppData%\YMH219-NotepadApp\notlar.json` dosyasına kaydedilir (*Dosya → Kayıt Klasörünü Aç* ile açılabilir).

## Temel Özellikler

- **Not ekleme / listeleme / düzenleme / silme**: Başlık, kategori ve içerik girilip *Notu Kaydet* ile eklenir; listeden seçilen not düzenlenip tekrar kaydedilir; *Sil* onay sorusundan sonra notu kaldırır.
- **JSON ile kalıcı kayıt**: Her ekleme, güncelleme ve silme işleminden sonra tüm notlar JSON dosyasına yazılır; uygulama açılınca otomatik geri yüklenir.
- **Kaydet / Yükle menüsü**: *Tüm Notları Dosyaya Kaydet* (Ctrl+Shift+S), *JSON Olarak Farklı Kaydet...*, *JSON Dosyasından Yükle...* (Ctrl+O).
- **TXT dışa aktarma**: Seçili not, başlığı, kategorisi ve tarihleriyle birlikte düz metin (`.txt`) olarak kaydedilir (Ctrl+E).
- **Tarih bilgisi**: Her notun oluşturma ve son düzenleme tarihi tutulur ve ekranda gösterilir.
- **Hata yönetimi**:
  - Kayıt dosyası yoksa uygulama boş listeyle açılır.
  - Dosya bozuksa (geçersiz JSON) uyarı gösterilir, bozuk dosyanın yedeği alınır (`notlar.json.bozuk-TARİH`) ve uygulama çökmez.
  - Seçilen dosya bulunamazsa veya okunamazsa mevcut notlar korunur.
  - Kaydetme önce geçici dosyaya yapılır; yazma sırasında hata olursa eski dosya bozulmaz.
  - Kaydedilmemiş değişiklik varken başka nota geçerken, yeni not açarken veya çıkarken kullanıcıya sorulur.
- **İsteğe bağlı geliştirmeler**:
  - Başlık veya içeriğe göre anlık **arama** ve **kategoriye göre filtreleme**
  - **Kategori** desteği (Genel, Okul, İş, Kişisel, Fikir veya kullanıcının yazdığı yeni kategori)
  - Her işlemden sonra **otomatik kaydetme** (*Ayarlar* menüsünden kapatılabilir)
  - RichTextBox ile **kalın / italik / altı çizili** biçimlendirme (Ctrl+B / Ctrl+I / Ctrl+U)
- Durum çubuğunda her işlemin sonucu ve kayıt dosyasının yolu gösterilir.

## Proje Yapısı (Sınıflar)

| Dosya / Sınıf | Görevi |
|---|---|
| `Program.cs` | Uygulamanın giriş noktası |
| `Models/Not.cs` | Not sınıfı: `Id`, `Baslik`, `Icerik`, `IcerikRtf`, `Kategori`, `OlusturmaTarihi`, `DuzenlemeTarihi` |
| `Services/NotDeposu.cs` | `List<Not>` koleksiyonunu yönetir: ekleme, güncelleme, silme, arama/filtreleme, kaydet/yükle |
| `Services/NotDosyaServisi.cs` | JSON serileştirme ile dosyaya yazma/okuma, eksik ve bozuk dosya kontrolü |
| `Services/TxtDisaAktarici.cs` | Bir notu `.txt` olarak dışa aktarır |
| `MainForm.cs` | Arayüz (kod ile oluşturulur), menü, buton ve liste olayları |

## Ekran Görüntüleri

![Uygulamanın ilk açılışı](screenshots/ekran1.png)

*İlk açılış: kayıt dosyası henüz yokken uygulama boş listeyle başlar ve durum çubuğunda bilgi verir (hata yönetimi)*

![Not listesi ve not düzenleme](screenshots/ekran2.png)

*Kaydedilmiş not listede (kategori ve düzenleme tarihiyle) görünürken yeni bir not yazılıyor*

![Dosya menüsü](screenshots/ekran3.png)

*Dosya menüsü: notu kaydet/sil, JSON olarak kaydet/yükle ve seçili notu TXT olarak dışa aktarma*

![Biçim menüsü](screenshots/ekran4.png)

*Biçim menüsü: RichTextBox ile kalın, italik ve altı çizili biçimlendirme*

![Ayarlar menüsü](screenshots/ekran5.png)

*Ayarlar: her işlemden sonra otomatik kaydetme seçeneği*

## Bilinen Sınırlamalar / Geliştirme Notları

- Notların tamamı tek bir JSON dosyasında tutulur; çok sayıda notta (binlerce) her kayıtta tüm dosya yeniden yazılır.
- *JSON Olarak Farklı Kaydet* veya *JSON Dosyasından Yükle* ile seçilen dosya yalnızca o oturum için kullanılır; uygulama yeniden açıldığında varsayılan dosyaya (`%AppData%`) döner.
- Biçimlendirme (kalın/italik) JSON içinde RTF olarak saklanır; `.txt` dışa aktarmada yalnızca düz metin yazılır.
- Geliştirme fikirleri: notları sabitleme (pin), çöp kutusu / geri al, son kullanılan dosyayı hatırlama.

## Öğrenci

**Mahmut Enes Ürek** — Öğrenci No: **250541050**
