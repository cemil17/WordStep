---
name: cefr-json-validator
description: WordStep CEFR (A1-C2) çok dilli JSON kelime veri setlerinin şema, karakter sınırı ve benzersizlik kurallarını doğrular.
---

## Zorunlu JSON Alanları
Her kelime nesnesi şu 8 alanı eksiksiz içermelidir:
- `text`: Hedef dildeki orijinal kelime.
- `normalizedGridText`: 3–10 karakter, büyük harf (`ToUpperInvariant`), aksansız yalnızca `A–Z`.
- `meaning`: Kısa Türkçe karşılığı.
- `targetClue`: Hedef kelimenin kendisini veya kökünü içermeyen 3–8 kelimelik hedef dil ipucu (`TargetClue` öncelikli, `Meaning` fallback).
- `exampleSentence`: Kelimenin yerinin boşlukla (`___`) bırakıldığı örnek cümle.
- `level`: `A1`, `A2`, `B1`, `B2`, `C1` veya `C2`.
- `category`: Yalnızca `Daily Life`, `Travel`, `Work`, `Food`, `Nature`, `Health`, `Technology`, `Emotion`.
- `ipa`: Fonetik IPA transkripsiyonu.

## Doğrulama Kuralları
1. Aynı dil + seviye seti içinde `normalizedGridText` veya `text` tekrarı olmamalıdır.
2. `[JsonSerializable]` context (`WordStepJsonContext`) ile uyumlu düz JSON dizisi formatını koru; açıklama metni ekleme.
3. Değişiklik sonrası `DatabaseSeeder` ve `seed_*.json` şema uyumunu doğrula.
