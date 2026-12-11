# Akıllı Ders ve Devamsızlık Asistanı

Üniversite öğrencilerinin ders programlarını yönetebileceği, ders öncesi hatırlatmalar alabileceği, ders sonrası tek tıkla yoklama girip devamsızlık haklarını takip edebileceği ve sınav/ödev tarihlerini izleyebileceği masaüstü uygulaması.

## Teknoloji Yığını

- **Masaüstü Arayüz:** C# / .NET 10, Windows Forms, DevExpress
- **Veri Erişimi:** Entity Framework Core (Code-First)
- **Veritabanı:** PostgreSQL (Neon)
- **Yapay Zekâ:** Bulut AI API (ders programı ayrıştırma ve akademik destek)
- **Test:** xUnit

## Katmanlı Mimari

- `src/AkilliAsistan.Core` — Entity sınıfları, enum'lar, arayüzler ve özel istisna sınıfları
- `src/AkilliAsistan.Data` — `AppDbContext`, EF Core konfigürasyonları, migration'lar ve repository yapısı
- `src/AkilliAsistan.Services` — İş kuralları, devamsızlık hesaplayıcı, doğrulama, bildirim ve AI servisleri
- `src/AkilliAsistan.Desktop` — DevExpress tabanlı Windows Forms arayüzü *(Aşama 4'te eklenecek)*
- `tests/AkilliAsistan.Tests` — Birim testleri

## Dokümantasyon

Planlama ve tasarım belgeleri `docs/` klasöründedir:
- `docs/asama0_gereksinim_dokumani.md`
- `docs/asama1_yazilim_mimarisi.md`
- `docs/asama2_veritabani_tasarimi.md`
