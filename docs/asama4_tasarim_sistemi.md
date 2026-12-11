# Akıllı Ders ve Devamsızlık Asistanı — Aşama 4 Tasarım Sistemi (v2 — Açık & Koyu Tema)

Durum: **Onaylandı** · Tema: **Çift Tema (Açık + Koyu, Tek Tıkla Geçiş)** · Skin: **DevExpress WXI** · Palet: **Deep Teal & Obsidian Slate**

## 1. Renk Paletleri

| Token | Açık Tema | Koyu Tema | Kullanım |
|---|---|---|---|
| `PageBackground` | `#F3F6F6` | `#081214` | Ana sayfa zemini |
| `Surface` | `#FFFFFF` | `#101C1F` | Kart ve tablo zemini |
| `SurfaceSubtle` | `#F8FAFA` | `#16262A` | İkincil vurgu ve hover |
| `Border` | `#E2E8F0` | `#1E3237` | 1px kenarlık ve ayırıcılar |
| `SidebarBackground` | `#0B3B3C` | `#07191B` | Koyu petrol yeşili sol menü |
| `SidebarActiveBack` | `#FFFFFF` | `#114B4B` | Aktif menü yuvarlak hapı |
| `Primary` | `#0F766E` | `#14B8A6` | Ana vurgu, halka ve aksiyonlar |
| `TextPrimary` | `#0F172A` | `#F1F5F9` | Ana başlık ve metinler |
| `TextSecondary` | `#64748B` | `#94A3B8` | Alt başlık ve açıklamalar |
| `Safe` | `#15803D` / `#E6F6EC` | `#34D399` / `#0F2E22` | Güvenli / Tamamlandı |
| `Warning` | `#B45309` / `#FEF3C7` | `#FBBF24` / `#33220B` | Dikkat / Yaklaşıyor |
| `Critical` | `#B91C1C` / `#FEE2E2` | `#F87171` / `#351418` | Kritik / Acil sınav |
| `Info` | `#0369A1` / `#E0F2FE` | `#60A5FA` / `#0F2537` | Planlı / Bilgi rozeti |

## 2. Tipografi & Boşluk

- **Font:** `Segoe UI Variable` (bulunamazsa `Segoe UI`)
- **Ölçek:** Sayfa başlığı `16pt SemiBold`, Bölüm başlığı `11.5pt SemiBold`, Gövde/Tablo `9.5pt Regular`, İkincil `8.5pt Regular`, KPI değeri `20pt SemiBold`
- **Boşluk (8px grid):** Dış kenar `16px`, eleman arası `12px`, kart içi `16px`, standart tablo satırı `34px`, sol menü `236px`, üst başlık `72px`
- **Görsel Dil:** Tek renk SVG ikonlar, emoji yok, büyük gölge/gradient yok. Dashboard'da dikey zaman çizelgesi, dairesel devam oranı halkası ve 7 günlük özet şeridi; yönetim ekranlarında DevExpress `GridControl`.
