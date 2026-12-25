---
name: maui-ui-and-build-guard
description: WordStep .NET 10 MAUI (C# 14 / XAML) arayüz tasarım standartlarını korur ve derleme/çalışma zamanı hatalarını önler.
---

## Tasarım & Tema Kuralları
1. Hardcoded renk (`#HEX`) yerine `Resources/Styles/Colors.xaml` ve `Styles.xaml` içindeki `StaticResource` / `DynamicResource` tokenlarını kullan (Stitch paleti: Primary `#3F51B5`, Accent `#FFB300`, Success `#4CAF50`, Error `#E53935`, Background `#F8F9FA`).
2. Tüm `Padding`, `Margin` ve `Spacing` değerlerinde 4 veya 8'in katlarını (`4, 8, 12, 16, 24`) kullan.
3. SVG ve bayrak ikonlarında (`wordstep_logo.png`, `gb`/`es`/`de`/`fr`/`it`/`pt`) `WidthRequest`/`HeightRequest` ve `Aspect="AspectFit"` tanımla; kapsayıcı içinde `Center` hizala.
4. Sabit genişlikler yerine `Grid` oranlarını (`*`, `Auto`) ve `Border` kapsayıcılarını tercih et.

## XAML, MVVM & C# 14 Kuralları
1. Tüm XAML sayfalarında `x:DataType` ve compiled bindings kullan; yinelenen `x:Name` (`CS0229`) veya fazladan kapanış etiketi (`</ContentPage>`) bırakma.
2. `.xaml.cs` code-behind içinde iş mantığı yazma (yalnızca UI animasyon/focus tetikleyicileri). `CommunityToolkit.Mvvm` (`[ObservableProperty]` partial properties, `[RelayCommand]`) kullan.
3. `HexLanguageSelectorDrawable.cs` gibi dosyalarda `CsWinRT1032` uyarılarını önlemek için somut tip/cast kullan.
4. **Turkish Locale Safety:** Asla `.ToUpper()` / `.ToLower()` kullanma; her zaman `.ToUpperInvariant()` ve `StringComparison.OrdinalIgnoreCase` kullan.
5. **AOT & Async:** JSON serileştirmede `[JsonSerializable]` source generator kullan; SQLite/IO işlemlerinde `ConfigureAwait(false)` uygula.
6. Derleme/test doğrulaması (`dotnet test`, `dotnet publish -f net10.0-android`) yalnızca `lead` rolündeki ajan tarafından görev sonunda tek sefer çalıştırılır.
