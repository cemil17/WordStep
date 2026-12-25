---
name: token-diet-and-context
description: WordStep için minimum token tüketimi, hedefli dosya okuma, scoped diff ve sıfır gereksiz çıktı kurallarını zorunlu kılar.
---

## Kurallar
1. **Zero Fluff:** Selamlama, özet, özür veya dolgu cümleleri yazma. Doğrudan kod, diff veya kısa madde işaretli aksiyon ver.
2. **Scoped Edits Only:** Mevcut dosyalarda tüm dosyayı baştan yazma; yalnızca değişen metot, sınıf veya XAML bloğunu çevre bağlamıyla göster.
3. **Targeted Context Reading:** Tüm repoyu tarama. Önce `PROGRESS.md` ve `wordstep-hq/repo-manifest.json` üzerinden ilgili dosyayı bul; yalnızca dokunulacak satır aralığını oku.
4. **Batch Operations:** Birbiriyle ilişkili interface, DTO ve implementasyonları tek yanıtta grupla.
5. **Minimal Comments:** Uzun açıklama paragrafları yerine yalnızca kritik satırlara (örn. Turkish-locale safety, lock/cursor edge-case) tek satırlık yorum ekle.
