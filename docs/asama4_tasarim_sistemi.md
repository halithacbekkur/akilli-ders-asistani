# Akıllı Ders ve Devamsızlık Asistanı — Aşama 4 Tasarım Sistemi

Durum: **Kilitlendi** · Skin: **DevExpress WXI (Açık Tema)** · Palet: **Slate & Deep Teal**

## 1. Renk Paleti (Slate & Deep Teal)

| Token | Hex | Kullanım |
|---|---|---|
| `PageBackground` | `#F7F8FA` | Ana sayfa arka planı |
| `Surface` | `#FFFFFF` | Kart, tablo ve üst başlık zemini |
| `SidebarBackground` | `#FFFFFF` | Sol navigasyon menüsü zemini |
| `SurfaceHover` | `#F1F5F9` | İkincil buton / satır vurgu zemini |
| `Border` | `#E5E7EB` | 1px kart, tablo ve ayırıcı kenarlıkları |
| `Primary` | `#0F766E` | Birincil buton ve aktif menü vurgusu |
| `PrimaryHover` | `#115E59` | Birincil buton hover durumu |
| `PrimarySoft` | `#F0FDFA` | Seçili menü / satır yumuşak zemini |
| `TextPrimary` | `#111827` | Ana metin ve başlıklar |
| `TextSecondary` | `#6B7280` | İkincil açıklama ve etiketler |
| `Safe` | `#15803D` / `#ECFDF5` | Güvenli devamsızlık durumu |
| `Warning` | `#B45309` / `#FFFBEB` | Dikkat devamsızlık durumu |
| `Critical` | `#B91C1C` / `#FEF2F2` | Kritik (hak kalmadı) durumu |
| `Exceeded` | `#991B1B` / `#FEE2E2` | Devamsızlık sınırı aşıldı |

## 2. Tipografi

- **Yazı Tipi:** `Segoe UI Variable` (sistemde bulunmazsa `Segoe UI`)
- **Sayfa Başlığı:** `16pt SemiBold`
- **Bölüm Başlığı:** `11.5pt SemiBold`
- **Tablo ve Form Metinleri:** `9.5pt Regular`
- **İkincil Bilgi / Alt Etiket:** `8.5pt Regular`

## 3. Boşluk (8px Tabanlı Grid)

- Dış kenar boşluğu: `16px`
- Elemanlar arası boşluk: `12px`
- Kart içi boşluk: `16px`
- Standart `GridView` satır yüksekliği: `34px`
- Sol `AccordionControl` genişliği: `220px` (sabit)
- Üst başlık yüksekliği: `60px`

## 4. Görsel Dil ve Navigasyon

- Sol `AccordionControl` + sağda `NavigationFrame` (gereksiz geçiş animasyonu kapalı) + sade üst başlık çubuğu.
- Yalnızca tek renk vektörel SVG ikonlar; emoji kullanılmaz.
- Büyük gölgeler, gradientler ve dekoratif grafikler kullanılmaz.
- Tüm değerler `src/AkilliAsistan.Desktop/Theme/` altında merkezi olarak yönetilir.
