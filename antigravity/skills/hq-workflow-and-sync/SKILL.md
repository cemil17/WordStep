---
name: hq-workflow-and-sync
description: wordstep-hq RBAC yetki sınırlarını, 2 aşamalı onay akışını (lead_review -> user_approval) ve PROGRESS.md senkronizasyonunu yönetir.
---

## Rol & Yetki Sınırları
1. Alt ajanlar (`frontend`, `core`, `qa`, `design`, `security`, `radar`) yalnızca `repo-manifest.json` içinde tanımlı kendi dizinlerinde yazma yapabilir.
2. Kilitli alanlara (`.git`, `bin`, `obj`, `Platforms`, `node_modules`, `.env`) hiçbir ajan dokunamaz.
3. `verify_and_run` ve `verifyBuild` işlemleri yalnızca `role="lead"` yetkisiyle çalıştırılır.

## Onay Akışı
1. **Minor** (tek dosya, metin/stil/küçük UI düzeltmesi): `lead_review` sonrası otomatik veya tek tık onay.
2. **Major** (mimari değişiklik, yeni sayfa, JSON/SQLite şeması, çoklu dosya): `lead_review` → `user_approval` (Kullanıcı Onayı Bekleyenler) kuyruğuna düşer.

## Doküman Senkronizasyonu (`PROGRESS.md`)
1. Her görev/düzeltme bittiğinde `PROGRESS.md` dosyasında tamamlanan maddeyi `[x]` yap ve değiştirilen dosya yolunu yaz.
2. Yeni mimari karar, NuGet paketi veya edge-case varsa tek satır olarak `Rules & Notes` altına ekle.
3. `"Nerede kalmıştık?"` / `"What's next?"` sorusunda `PROGRESS.md`'yi oku, tamamlananları en fazla 3 maddeyle özetle ve sıradaki `[ ]` maddeyi öner.

## Checkpoint & Token Kesintisi Koruması (Kritik)
1. **Atomik Görev:** Büyük işleri tek seferde bitirmeye çalışma; her adımı tek başına derlenip kaydedilebilir küçük parçalara (1–2 dosya) böl.
2. **Anında Kayıt:** Her alt adım tamamlandığında (tüm işin bitmesini beklemeden) `PROGRESS.md` içinde o adımı `[x]` yap ve bir sonraki yarım kalan adımı `[ ] (Devam Ediyor: dosya_adi / metot)` olarak tek satır kaydet.
3. **Kota Eşiği:** Token/limit daralması veya uzun yanıt riski hissedersen yeni koda başlama; önce mevcut durumu `PROGRESS.md` dosyasına yazıp oturumu temiz kapat.
