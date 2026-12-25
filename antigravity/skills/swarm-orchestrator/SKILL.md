---
name: swarm-orchestrator
description: Büyük ve çok dosyalı görevleri bağımsız alt görevlere bölüp paralel alt ajanlara (frontend, core, qa, design, security, radar) dağıtır, dosya çakışmasını önler ve sonuçları lead (Deniz) üzerinden birleştirir.
---

## 1. Ne Zaman Swarm Kullanılır?
- **Kullan:** Görev 2+ bağımsız alanı aynı anda etkiliyorsa (ör. XAML UI + ViewModel + UnitTest + JSON seed) veya paralel araştırma/doğrulama gerektiriyorsa.
- **Kullanma:** Tek dosya, küçük stil/metin düzeltmesi veya ardışık bağımlı adımlar (token israfını önlemek için tek ajanla çöz).

## 2. Parçalama & İzolasyon Kuralları (Zero Conflict)
1. **Strict Ownership:** İki alt ajan aynı anda **aynı dosyaya** yazamaz. Her görev paketinde tam dosya listesi (write scope) belirtilir.
2. **Sadece Minimum Bağlam:** Alt ajana tüm sohbeti/repoyu değil; yalnızca hedef dosya yolu, kısa görev tanımı, ilgili `SKILL.md` adı ve beklenen çıktı formatını (scoped diff) gönder.
3. **Kilitli Alanlar:** `.git`, `bin`, `obj`, `Platforms`, `node_modules`, `.env` hiçbir swarm görevine dahil edilmez.

## 3. Yürütme & Birleştirme Akışı
1. **Plan (Lead):** `lead` (Deniz) görevi en fazla 3–5 bağımsız alt göreve böler ve rollerle eşler (`frontend` → XAML/UI, `core` → Domain/App/Infra, `design` → SVG/Styles/Assets, `qa` → xUnit/Validation, `security` → RBAC/AOT/Locale, `radar` → performans/doküman).
2. **Paralel Çalışma:** Alt ajanlar yalnızca kendi scope'unda `scoped diff` üretir; `dotnet build` veya `dotnet test` **çalıştırmaz**.
3. **Merge & Gate (`lead_review`):** Tüm alt çıktılar döndüğünde `lead` çakışma kontrolü yapar, tek sefer `dotnet test` / derleme doğrulaması çalıştırır.
   - Tümü **minor** → otomatik/tek tık onay.
   - En az biri **major** → `user_approval` (Kullanıcı Onayı Bekleyenler) kuyruğuna düşer.
4. **Kapanış:** Birleştirme sonrası yalnızca `lead` tarafından `PROGRESS.md` tek satır güncellenir.
