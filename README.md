# Göz Konforu

Windows sistem tepsisinde (saatin yanında) duran, ekran parlaklığını ve renk filtresini tek tıkla değiştiren hafif bir araç.

## Özellikler

- **Parlaklık:** %100, %80, %60, %40, %20
- **Renk filtreleri:** Normal, Kâğıt, Sepya, Koyu mod, Renkleri ters çevir, Gri tonlama
- **Göz molası hatırlatıcısı (20-20-20):** 20 dakikada bir bildirim gösterir, 20 saniye dolunca kısa ve yumuşak bir bip sesiyle haber verir. Hatırlatıcı ve ses menüden ayrı ayrı açılıp kapatılır; ekran kilitliyken susar.
- Windows ile birlikte başlar ve son ayarları hatırlar.
- Sol ya da sağ tıkla açılan hızlı menü, simgede parlaklık ve filtre göstergesi.
- Windows'un Magnification API'sini kullanır: ekranın üstüne pencere koymaz, neredeyse hiç kaynak harcamaz.

## İndirme (hazır program)

[Releases](https://github.com/berquai/goz-konforu/releases/latest) sayfasından `GozKonforu.exe` dosyasını indirin, kalıcı bir klasöre koyun ve çift tıklayın. Kurulum gerekmez.

İlk açılışta Windows SmartScreen "tanınmayan uygulama" uyarısı gösterebilir: **Ek bilgi → Yine de çalıştır** deyin. Program dijital olarak imzalı olmadığı için bu uyarı normaldir.

## Kaynaktan derleme

1. Bu depodaki dosyaları kalıcı bir klasöre indirin (örnek: `C:\Araçlar\GozKonforu`).
2. `derle.bat` dosyasına çift tıklayın. Windows'un içindeki C# derleyicisi kullanılır, ek kurulum gerekmez.
3. Oluşan `GozKonforu.exe` kendiliğinden açılır.

Gereksinim: Windows 8/10/11, 64 bit.

## Bilinen sınırlar

- Parlaklık yazılımla düşürülür; monitörün arka ışığı değişmez.
- Windows'un kendi "Renk filtreleri" özelliği ya da Büyüteç ile aynı anda kullanılmamalıdır.

## Sürüm geçmişi

- **1.3.2:** İletişim adresi info@berkaycelik.net olarak güncellendi.
- **1.3.1:** Mola sonu sesi tek, kısa ve yumuşak bir bip oldu.
- **1.3:** 20 saniyelik mola bitince sesli uyarı; menüden açılıp kapatılır.
- **1.2:** Hakkında penceresi, MIT lisansı, uygulama simgesi.
- **1.1:** Göz molası hatırlatıcısı (20-20-20).
- **1.0:** Parlaklık seviyeleri ve renk filtreleri (Kâğıt, Sepya, Koyu mod, Ters çevir, Gri tonlama).

## Lisans

[MIT Lisansı](LICENSE) ile dağıtılır.

## Hakkında

Bu uygulama Berkay Çelik tarafından geliştirilmiş ücretsiz bir yazılımdır.
İletişim: info@berkaycelik.net
