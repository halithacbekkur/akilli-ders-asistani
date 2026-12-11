# Akıllı Ders ve Devamsızlık Asistanı — Aşama 0 Gereksinim Dokümanı

Durum: **Onay bekliyor** · Tarih: 11.12.2026 · Teslim: 20.12.2026 (yaklaşık 9 gün)

## 1. Proje vizyonu

Üniversite öğrencisinin ders programını girmesini, her ders sonrası tek tıkla yoklama vermesini ve devamsızlık hakkını otomatik izlemesini sağlayan masaüstü asistanı. Ders öncesinde saat ve sınıf bilgisiyle hatırlatma yapar. Sınav ve ödev tarihlerini de takip eder. Yapay zekâ, programın hızlıca girilmesine yardım eder.

**Kullanıcı kitlesi:** Birden fazla öğrenci. E-posta ve şifreyle kayıt ve giriş. Her öğrenci yalnızca kendi verisini görür.

## 2. Kullanıcı senaryoları

| # | Senaryo |
|---|---|
| S1 | Öğrenci kayıt olur ve giriş yapar. |
| S2 | Öğrenci derslerini girer: ad, hoca, devamsızlık sınırı (%), dönemdeki toplam ders sayısı. |
| S3 | Öğrenci haftalık programı girer: ders, gün, başlangıç ve bitiş saati, sınıf. Bunu elle yapar ya da yapay zekâ ile ekran görüntüsü veya metinden aktarır ve kontrol edip onaylar. |
| S4 | Ders başlamadan X dakika önce (öğrenci ayarlar) bildirim gelir: "1 saat sonra NTP dersin var, A Blok 306." |
| S5 | Ders bitince bildirim gelir: "NTP dersine gittin mi?" Öğrenci Evet veya Hayır der. |
| S6 | Hayır cevabı 1 devamsızlık olarak kaydedilir. Ders kaç saat olursa olsun 1 sayılır. |
| S7 | Öğrenci her dersin kalan devamsızlık hakkını ve risk durumunu görür. |
| S8 | Uygulama kapalıyken kaçırılan yoklamalar, uygulama açılınca "yoklaması girilmemiş dersler" listesinde çıkar. |
| S9 | Öğrenci sınav ekler (ders, tarih, saat, yer). Yaklaşan sınavlar hatırlatılır. |
| S10 | Öğrenci ödev/görev ekler (ders, başlık, son tarih, durum). Yaklaşan teslimler görünür. |

## 3. Fonksiyonel gereksinimler

Öncelik: P0 = olmazsa olmaz, P1 = MVP'de olacak, P2 = zaman kalırsa.

| Kod | Gereksinim | Öncelik |
|---|---|---|
| F1 | Kayıt, giriş, çıkış. Parola hash'li saklanır. | P0 |
| F2 | Ders CRUD (ad, hoca, devamsızlık sınırı %, toplam ders sayısı). | P0 |
| F3 | Haftalık program CRUD (gün, saat, sınıf). | P0 |
| F4 | Yoklama: Evet/Hayır kaydı, düzeltme imkânı. | P0 |
| F5 | Devamsızlık hesabı: izin verilen = toplam ders × sınır %, kalan hak, risk durumu. | P0 |
| F6 | Ders öncesi masaüstü bildirimi (süre ayarlanabilir). | P0 |
| F7 | Ders sonrası yoklama bildirimi (Evet/Hayır). | P0 |
| F8 | Girilmemiş yoklamalar listesi (uygulama açılışında). | P0 |
| F9 | Sınav takvimi: CRUD, yaklaşan sınav listesi ve hatırlatma. | P1 |
| F10 | Ödev/görev: CRUD, durum (bekliyor/tamamlandı), yaklaşan teslimler. | P1 |
| F11 | Dashboard: bugünün dersleri, riskli dersler, yaklaşan sınav ve ödevler. | P1 |
| F12 | Yapay zekâ ile program aktarma (görüntü veya metinden ayrıştırma, kullanıcı onayı ile). | P1 (föyde +10 puan) |
| F13 | Dışa aktarma: devamsızlık raporu (Excel veya PDF). | P2 |
| F14 | Yapay zekâ ile devamsızlık riski yorumu. | P2 |
| F15 | Telefona bildirim (Telegram botu). Barındırma kararı gerektirir. | Faz 2 |

## 4. Fonksiyonel olmayan gereksinimler

- **Güvenlik:** Parolalar hash'li saklanır. Bağlantı dizesi ve API anahtarları repoya girmez (ortam değişkeni / user-secrets). Kullanıcı verisi kullanıcıya göre izole edilir.
- **Mimari:** Katmanlı yapı (arayüz, iş mantığı, veri erişimi). Bildirim servisi interface arkasında olur, ileride bulut sürümü eklenebilir.
- **Doğruluk:** Devamsızlık hesabı birim testle doğrulanır.
- **Kullanılabilirlik:** Tutarlı, sade, kurumsal DevExpress arayüzü. Tasarım sistemi onayı Aşama 4'te alınır.
- **Dayanıklılık:** Ağ hatasında anlaşılır mesaj. Hata mesajlarında gizli bilgi sızmaz.
- **Sürüm kontrolü:** GitHub'da düzenli, anlamlı commit geçmişi ve README.

## 5. Teknik çerçeve (ön karar, Aşama 1'de netleşecek)

- C# / .NET, Windows Forms, DevExpress (30 günlük deneme süresi göz önünde tutulacak).
- Entity Framework Core, Neon PostgreSQL (Frankfurt).
- Mimari seçeneği C: Core / Data / Services / WinForms projeleri. Web API şimdilik yok, ileride eklenebilir.
- Bildirim: Faz 1'de uygulama sistem tepsisinde açık kalır (kabul edildi).

## 6. MVP kapsamı ve zaman planı

**MVP:** F1–F12. Hedef süre 9 günün çoğu, son 2 gün rapor, README ve demo.

> [!WARNING]
> Sınav ve ödev takibinin MVP'ye alınması riski artırıyor. Bir şey yetişmezse ilk önce F12 (yapay zekâ) ve F11 (dashboard) sadeleştirilir, F1–F8 çekirdeği korunur. Bu kararı gelişme sırasında birlikte veririz.

## 7. Faz 2 ve gelecek özellikler

Telegram ile telefon bildirimi, 7/24 bulut servisi (AWS Lambda gibi seçenekler, koşulları o zaman doğrulanacak), çalışma planı, akademik istatistikler, yapay zekâ asistan sohbeti.

## 8. Açık konular

1. Yapay zekâ sağlayıcısı (öneri: Gemini, görüntüden program ayrıştırma). Aşama 6 öncesi netleşecek.
2. Barındırma platformu: Faz 2'de.
3. Konunun sınıf listesine yazılması (aynı konu en fazla 3 kişi).
4. Akademik dürüstlük gereği: yapay zekâ araçlarının kullanımı raporda belirtilecek.
