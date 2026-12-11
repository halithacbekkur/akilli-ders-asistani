# Akıllı Ders ve Devamsızlık Asistanı — Aşama 1 Yazılım Mimarisi

Durum: **Onaylandı** · Tarih: 11.12.2026 · Hedef Klasör: `c:\Users\halid\OneDrive\PROJE\NTP dönem proje`

## 1. Mimari Yaklaşım (Seçenek C — Modüler Katmanlı Mimari)

```text
[ AkilliAsistan.Desktop (WinForms + DevExpress) ]
                        │
                        ▼  (DTO & Interface üzerinden)
[ AkilliAsistan.Services (İş Mantığı, Doğrulama, Bildirim, AI) ]
                        │
                        ▼  (Repository / DbContext)
[ AkilliAsistan.Data (EF Core + Npgsql) ] ──────► [ Neon PostgreSQL (Frankfurt) ]
                        ▲
                        │  (Ortak Entity, Enum, İstisna ve Arayüzler)
[ AkilliAsistan.Core (Domain & Contracts) ]
```

- UI doğrudan veritabanına erişmez; tüm kurallar `Services` katmanında çalışır.
- İleride Faz 2'de 7/24 bulut bildirimi veya Web API eklenirse `Core`, `Data` ve `Services` projeleri değişmeden yeniden kullanılabilir.

## 2. Solution ve Proje Yapısı

| Proje | Tür | Sorumluluk |
|---|---|---|
| `AkilliAsistan.Core` | Class Library | `BaseEntity` (abstract), Entity sınıfları, Enum'lar, arayüzler (`INotificationChannel`, `IAiScheduleParser` vb.), özel istisnalar (`DomainException`, `ValidationException`) |
| `AkilliAsistan.Data` | Class Library | `AppDbContext` (EF Core + Npgsql), `IEntityTypeConfiguration<T>` sınıfları, Migration'lar, Generic Repository |
| `AkilliAsistan.Services` | Class Library | İş mantığı servisleri, devamsızlık hesaplayıcı, `DesktopNotificationChannel`, Gemini AI program ayrıştırıcı, DTO'lar ve doğrulama |
| `AkilliAsistan.Desktop` | WinForms App (DevExpress) | Giriş/Kayıt, Ana kabuk (`RibbonControl` / `NavigationFrame`), sistem tepsisi (`NotifyIcon`), zamanlayıcı ve modül ekranları |
| `AkilliAsistan.Tests` | xUnit Test Project | Devamsızlık hesabı ve iş kuralları için birim testleri |

## 3. Güvenlik ve Hata Yönetimi

- **Bağlantı ve Anahtarlar:** Neon PostgreSQL connection string ve Gemini API anahtarı `user-secrets` veya ortam değişkeni ile tutulur; GitHub'a yüklenmez.
- **Parola Güvenliği:** `BCrypt.Net-Next` ile tuzlanıp hash'lenir.
- **Veri İzolasyonu:** Tüm sorgular aktif kullanıcının `UserId` bilgisine göre filtrelenir.
- **Hata Yönetimi:** Merkezi istisna yakalama ile ağ/veritabanı hataları sade Türkçe mesajlara çevrilir; teknik detay veya bağlantı dizesi sızdırılmaz.
