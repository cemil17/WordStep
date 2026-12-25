# WordStep - Play Store & App Store Tasarım Varlıkları Kılavuzu

Bu doküman, WordStep .NET 10 MAUI kelime oyunu projesi için mağaza varlıklarının (Store Assets) standartlarını belirler.

## 1. Logo Varyasyonları
- **Ana Simge (App Icon):** 512x512 px PNG, şeffaf olmayan arka plan, Material 3 renk paleti.
- **Adaptif İkon (Android):** Foreground (300x300 px) ve Background (512x512 px) katmanları.

## 2. Ekran Görüntüleri (Screenshots)
### Google Play Store (Minimum 2, Önerilen 4-8)
- Çözünürlük: 1080 x 1920 px (9:16 Dikey)
- İçerikler:
  1. Ana Ekran / Dashboard (design/01_dashboard.html tabanlı)
  2. Bulmaca Çözme Ekranı (design/02_gameplay.html tabanlı)
  3. Bölüm Özeti ve Skor Ekranı (design/03_summary.html tabanlı)

### Apple App Store (iPhone 6.7" ve 6.5")
- Çözünürlük: 1290 x 2796 px
- Odak Alanı: Üst %80 görsel, alt %20 pazarlama metni (Metinler 6 dilde localization destekli olacak).
