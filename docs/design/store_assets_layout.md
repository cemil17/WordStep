# WordStep Mağaza Varlıkları ve Ekran Görüntüsü Yerleşimi (Store Assets Layout)

Bu doküman, WordStep (.NET 10 MAUI) projesinin Google Play Store ve Apple App Store mağaza sayfalarında kullanılacak görsel varlıkların, ikon varyasyonlarının ve ekran görüntüsü (screenshot) akışının standartlarını belirlemek amacıyla Ece (UI/UX Uzmanı) tarafından hazırlanmıştır.

## 1. Uygulama İkonu (App Icon) Tasarım Standartları
- **Konsept:** Modern, minimal, harf blokları ve zeka temalı grid yapısı.
- **Renk Paleti:** Marka kimliğine uygun derin indigo, mor geçişleri ve canlı vurgu renkleri.
- **Çıkış Formatları:** 
  - Android: `mipmap-anydpi-v26` (foreground/background katmanlı SVG/PNG)
  - iOS: `AppIcon.appiconset` (1024x1024 master PNG)

## 2. Mağaza Ekran Görüntüleri Akışı (Store Screenshots)
1. **Ekran 1 (Dashboard):** CEFR Seviye seçimi ve ana arayüz önizlemesi.
2. **Ekran 2 (Gameplay):** Çengel bulmaca/kelime bulmaca tahtası ve interaktif oynanış.
3. **Ekran 3 (Summary):** Bölüm tamamlama, kazanılan puanlar ve tebrik ekranı.
4. **Ekran 4 (Features):** Çoklu dil desteği (6 dil) ve offline oynanabilirlik vurgusu.

## 3. Boyut ve Format Gereksinimleri
- **Google Play:** 1080 x 1920 px (9:16 dikey), PNG formatı.
- **App Store (6.7" ve 6.5"):** 1284 x 2778 px veya 1290 x 2796 px, PNG formatı.
