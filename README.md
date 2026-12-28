# Akıllı Ders ve Devamsızlık Asistanı (v1.0.0)

Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği Bölümü **YMH219 – Nesne Tabanlı Programlama** dönem projesi.

Üniversite öğrencilerinin ders programlarını yönetebileceği, ders öncesi hatırlatmalar alabileceği, ders sonrası tek tıkla yoklama girip devamsızlık haklarını takip edebileceği, sınav/ödev tarihlerini izleyebileceği, yapay zekâ desteğiyle program aktarabileceği ve tek tıkla profesyonel **A4 PDF akademik durum raporu** üretebileceği masaüstü uygulaması.

## Öğrenci Bilgileri

- **Öğrenci:** 250541608 — Halid HACBEKKUR
- **Proje Yürütücüleri:** Dr. Öğr. Üyesi V. Cem BAYDOĞAN, Arş. Gör. Beyzanur DURMUŞ
- **Tarih:** Aralık 2026

## Teknoloji Yığını

- **Masaüstü Arayüz:** C# / .NET 10, Windows Forms, DevExpress 26.1.7 (WXI, atomik Açık/Koyu tema)
- **Veri Erişimi:** Entity Framework Core 10 (Code-First) + Npgsql
- **Veritabanı:** PostgreSQL (Neon DBaaS, Frankfurt, TLS SSL)
- **PDF Raporlama:** QuestPDF 2026.9.2 (Community)
- **Yapay Zekâ:** Google Gemini API (`gemini-flash-lite-latest`)
- **Güvenlik:** BCrypt.Net-Next, Windows DPAPI (`RememberMeStore`), .NET User Secrets
- **Test:** xUnit (**43/43** geçen birim, güvenlik ve kenar-durum testi)
- **Kurulum Paketi:** Inno Setup 6.7.3 (LZMA2 sıkıştırmalı Windows Setup `.exe`)

## Katmanlı Mimari

- `src/AkilliAsistan.Core` — `BaseEntity` (abstract), Entity sınıfları, enum'lar, arayüzler ve özel istisna sınıfları
- `src/AkilliAsistan.Data` — `AppDbContext`, EF Core Fluent API konfigürasyonları, migration'lar ve generic repository
- `src/AkilliAsistan.Services` — İş kuralları, `AbsenceCalculator`, `AcademicReportPdfService`, `GeminiAiService`, `NotificationCoordinator` ve DTO'lar
- `src/AkilliAsistan.Desktop` — DevExpress WXI tabanlı Windows Forms arayüzü (11 ekran, sistem tepsisi, tek tık PDF dışa aktarma, Profilim sayfası)
- `tests/AkilliAsistan.Tests` — Birim, çok kullanıcılı izolasyon ve kenar-durum testleri (**43/43** passed)

## Teslim Çıktıları

- **Final Proje Raporu (.docx):** `docs/YMH219_Final_Proje_Raporu_250541608_Halid_HACBEKKUR.docx`
- **Final Proje Raporu (.pdf):** `docs/YMH219_Final_Proje_Raporu_250541608_Halid_HACBEKKUR.pdf`
- **Windows Setup Kurulum Dosyası (.exe):** `installer/output/AkilliAsistanSetup.exe` *(gizli anahtar / DB parolası içermez)*
- **Örnek Uygulama PDF Çıktısı:** `docs/ornek_akademik_rapor.pdf`
- **Diyagramlar (Gantt, 5 UML, ER):** `docs/diagrams/`
- **Ekran Görüntüleri (Uygulama & Setup):** `docs/screenshots/`

## Kurulum ve Yapılandırma

1. `installer/output/AkilliAsistanSetup.exe` dosyasını çalıştırıp kurulum sihirbazı adımlarını izleyin.
2. Güvenlik gereği kurulum paketinde veritabanı parolası veya API anahtarı gömülü **değildir**.
3. Kurulum klasöründeki `appsettings.example.json` dosyasını `appsettings.json` olarak kopyalayıp kendi `DefaultConnection` (Neon PostgreSQL) ve isteğe bağlı `Gemini:ApiKey` değerlerinizi girin (veya `DATABASE_URL` / `GEMINI_API_KEY` ortam değişkenlerini tanımlayın).

## Testleri Çalıştırma

```bash
dotnet test --nologo
```
