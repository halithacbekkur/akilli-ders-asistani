# Akıllı Ders ve Devamsızlık Asistanı — Aşama 2 Veritabanı Tasarımı

Durum: **Onay bekliyor** · Veritabanı: **Neon PostgreSQL (Frankfurt)** · ORM: **Entity Framework Core (Npgsql)**

> [!NOTE]
> Bu aşamada Neon üzerinde henüz hiçbir tablo veya migration oluşturulmamıştır. Onayından sonra Aşama 3'te EF Core Code-First migration ile uygulanacaktır.

## 1. ER Diyagramı

```mermaid
erDiagram
    USERS ||--o{ COURSES : "sahiptir"
    USERS ||--o{ ATTENDANCE_RECORDS : "kaydeder"
    USERS ||--o{ EXAMS : "ekler"
    USERS ||--o{ ASSIGNMENTS : "ekler"
    USERS ||--o{ NOTIFICATION_LOGS : "alir"
    COURSES ||--o{ SCHEDULE_SLOTS : "programlanir"
    COURSES ||--o{ ATTENDANCE_RECORDS : "ait"
    COURSES ||--o{ EXAMS : "baglanabilir"
    COURSES ||--o{ ASSIGNMENTS : "baglanabilir"
    SCHEDULE_SLOTS ||--o{ ATTENDANCE_RECORDS : "oturum"
    SCHEDULE_SLOTS ||--o{ NOTIFICATION_LOGS : "tetikler"

    USERS {
        int id PK
        varchar full_name
        varchar email UK
        varchar password_hash
        int default_reminder_minutes
        timestamptz created_at
        timestamptz updated_at
    }

    COURSES {
        int id PK
        int user_id FK
        varchar name
        varchar code
        varchar instructor
        smallint max_absence_percent
        smallint total_sessions
        timestamptz created_at
        timestamptz updated_at
    }

    SCHEDULE_SLOTS {
        int id PK
        int course_id FK
        smallint day_of_week
        time start_time
        time end_time
        varchar classroom
        int reminder_minutes_before
        timestamptz created_at
        timestamptz updated_at
    }

    ATTENDANCE_RECORDS {
        int id PK
        int user_id FK
        int course_id FK
        int schedule_slot_id FK
        date session_date
        smallint status
        varchar note
        timestamptz created_at
        timestamptz updated_at
    }

    EXAMS {
        int id PK
        int user_id FK
        int course_id FK
        varchar title
        timestamptz exam_date
        varchar location
        varchar notes
        timestamptz created_at
        timestamptz updated_at
    }

    ASSIGNMENTS {
        int id PK
        int user_id FK
        int course_id FK
        varchar title
        varchar description
        timestamptz due_date
        boolean is_completed
        timestamptz created_at
        timestamptz updated_at
    }

    NOTIFICATION_LOGS {
        int id PK
        int user_id FK
        int schedule_slot_id FK
        smallint notification_type
        date target_date
        timestamptz sent_at
    }
```

## 2. Tabloların Amacı ve Yapısı

### 2.1 `users` — Öğrenci Hesapları
- **Neden gerekli?** Çok kullanıcılı yapıda kimlik doğrulama, veri izolasyonu ve varsayılan hatırlatma ayarını saklamak için.
- **Sütunlar:** `id` (PK, Identity), `full_name` (`varchar(100)`, NOT NULL), `email` (`varchar(150)`, NOT NULL, UNIQUE), `password_hash` (`varchar(255)`, NOT NULL), `default_reminder_minutes` (`integer`, NOT NULL, default `60`, `CHECK >= 0`), `created_at`, `updated_at` (`timestamptz`).

### 2.2 `courses` — Dersler
- **Neden gerekli?** Öğrencinin aldığı dersleri, hoca bilgisini ve devamsızlık sınırı kurallarını tutar.
- **Sütunlar:** `id` (PK), `user_id` (FK → `users.id`, `ON DELETE CASCADE`), `name` (`varchar(120)`, NOT NULL), `code` (`varchar(30)`, NULL), `instructor` (`varchar(100)`, NULL), `max_absence_percent` (`smallint`, NOT NULL, default `30`, `CHECK 0..100`), `total_sessions` (`smallint`, NOT NULL, default `14`, `CHECK > 0`), `created_at`, `updated_at`.

### 2.3 `schedule_slots` — Haftalık Ders Programı Oturumları
- **Neden gerekli?** Bir dersin haftada birden fazla günü/saati olabilir. Her oturumun sınıfını ve **oturuma özel hatırlatma süresini** ayrı tutar.
- **Sütunlar:** `id` (PK), `course_id` (FK → `courses.id`, `ON DELETE CASCADE`), `day_of_week` (`smallint`, NOT NULL, `CHECK 1..7`), `start_time` (`time`, NOT NULL), `end_time` (`time`, NOT NULL, `CHECK end_time > start_time`), `classroom` (`varchar(80)`, NULL), `reminder_minutes_before` (`integer`, NULL, `CHECK >= 0`), `created_at`, `updated_at`.
- **Not:** `reminder_minutes_before` boş (`NULL`) ise `users.default_reminder_minutes` kullanılır; dolu ise o oturuma özel süre geçerli olur.

### 2.4 `attendance_records` — Yoklama Kayıtları
- **Neden gerekli?** Her ders oturumu için öğrencinin derse gidip gitmediğini veya dersin iptal/muaf olduğunu saklar. Her `Absent` kaydı 1 devamsızlık sayılır.
- **Sütunlar:** `id` (PK), `user_id` (FK → `users.id`, `ON DELETE CASCADE`), `course_id` (FK → `courses.id`, `ON DELETE CASCADE`), `schedule_slot_id` (FK → `schedule_slots.id`, `ON DELETE SET NULL`), `session_date` (`date`, NOT NULL), `status` (`smallint`, NOT NULL: `1=Attended`, `2=Absent`, `3=CancelledOrExempt`), `note` (`varchar(250)`, NULL), `created_at`, `updated_at`.
- **Önemli tasarım kararı:** `schedule_slot_id` için `ON DELETE SET NULL` kullanıldı; böylece dönem içinde ders saati değişse veya slot silinse bile geçmiş yoklama kayıtları kaybolmaz.

### 2.5 `exams` — Sınavlar
- **Neden gerekli?** Sınav tarihlerini ve yaklaşan sınav hatırlatmalarını yönetmek için.
- **Sütunlar:** `id` (PK), `user_id` (FK → `users.id`, `ON DELETE CASCADE`), `course_id` (FK → `courses.id`, `ON DELETE SET NULL`, NULL), `title` (`varchar(150)`, NOT NULL), `exam_date` (`timestamptz`, NOT NULL), `location` (`varchar(100)`, NULL), `notes` (`varchar(300)`, NULL), `created_at`, `updated_at`.
- **Not:** `course_id` opsiyoneldir; öğrenci isterse derse bağlar, isterse genel sınav/etkinlik olarak ekler.

### 2.6 `assignments` — Ödev ve Görevler
- **Neden gerekli?** Teslim tarihi yaklaşan ödev ve genel görevlerin takibi için.
- **Sütunlar:** `id` (PK), `user_id` (FK → `users.id`, `ON DELETE CASCADE`), `course_id` (FK → `courses.id`, `ON DELETE SET NULL`, NULL), `title` (`varchar(150)`, NOT NULL), `description` (`varchar(500)`, NULL), `due_date` (`timestamptz`, NOT NULL), `is_completed` (`boolean`, NOT NULL, default `false`), `created_at`, `updated_at`.

### 2.7 `notification_logs` — Bildirim Geçmişi
- **Neden gerekli?** Arka plan zamanlayıcısının aynı gün aynı ders için "1 saat sonra dersin var" veya "derse gittin mi?" bildirimini tekrar tekrar göndermesini engellemek için.
- **Sütunlar:** `id` (PK), `user_id` (FK → `users.id`, `ON DELETE CASCADE`), `schedule_slot_id` (FK → `schedule_slots.id`, `ON DELETE CASCADE`, NULL), `notification_type` (`smallint`, NOT NULL: `1=PreClass`, `2=PostClass`, `3=Exam`), `target_date` (`date`, NOT NULL), `sent_at` (`timestamptz`, NOT NULL).

## 3. İndeksler ve Kısıtlamalar (Performans & Bütünlük)

| Tablo | İndeks / Kısıtlama | Amaç |
|---|---|---|
| `users` | `UNIQUE (email)` | Aynı e-posta ile çift kayıt önlenir, giriş sorgusu hızlanır. |
| `courses` | `INDEX (user_id)` | Öğrencinin derslerini hızlı listeleme. |
| `schedule_slots` | `INDEX (course_id, day_of_week, start_time)` | Haftalık program ve bildirim zamanlayıcısı sorguları için. |
| `attendance_records` | `UNIQUE (schedule_slot_id, session_date)` (slot NULL değilken) | Aynı oturum ve gün için çift yoklama kaydını engeller. |
| `attendance_records` | `INDEX (user_id, course_id, session_date)` | Devamsızlık toplamı ve girilmemiş yoklama hesabı için. |
| `exams` | `INDEX (user_id, exam_date)` | Yaklaşan sınavların hızlı sıralanması. |
| `assignments` | `INDEX (user_id, is_completed, due_date)` | Tamamlanmamış ödevlerin teslim tarihine göre listelenmesi. |
| `notification_logs` | `UNIQUE (user_id, schedule_slot_id, notification_type, target_date)` | Aynı bildirimin günde birden fazla gönderilmesini engeller. |

## 4. Normalizasyon Değerlendirmesi (3NF)

- **1NF:** Tüm sütunlar atomiktir (tekrar eden grup veya virgülle ayrılmış liste yoktur).
- **2NF:** Tüm tablolarda tekil surrogate PK (`id`) kullanıldığı için kısmi bağımlılık yoktur.
- **3NF:** Geçişli bağımlılıklar ayrılmıştır (ör. ders adı ve devamsızlık yüzdesi `schedule_slots` veya `attendance_records` içinde tekrarlanmaz, `courses` tablosunda tutulur).
- **Bilinçli istisna:** `attendance_records` içinde `course_id` tutuldu (`schedule_slot_id` üzerinden de ulaşılabilirdi), çünkü bir program slotu silindiğinde (`ON DELETE SET NULL`) yoklamanın hangi derse ait olduğu bilgisinin korunması gerekir.
