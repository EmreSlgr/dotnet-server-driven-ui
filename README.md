# Server-Driven UI (SDUI) Engine — .NET 10, SwiftUI & Jetpack Compose

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![iOS](https://img.shields.io/badge/iOS-SwiftUI-000000?logo=apple&logoColor=white)](clients/ios-swiftui/SduiRenderer.swift)
[![Android](https://img.shields.io/badge/Android-Jetpack%20Compose-3DDC84?logo=android&logoColor=white)](clients/android-compose/SduiRenderer.kt)
[![Tests](https://img.shields.io/badge/Tests-9%20Passing%20(xUnit)-success)](#unit-tests)
[![License](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

Language: [English](#english) | [Türkçe](#turkce)

---

<a name="english"></a>
## English

A Server-Driven UI (SDUI) engine built with **.NET 10**, paired with native **SwiftUI (iOS)** and **Jetpack Compose (Android)** client renderers and a browser-based preview simulator.

The engine decouples mobile screen layouts, campaign banners, A/B experiments, and paywall configurations from App Store and Google Play release cycles by resolving version-aware JSON component trees on the backend.

### Request Resolution Flow

```mermaid
sequenceDiagram
    autonumber
    actor Mobile as iOS (SwiftUI) / Android (Compose)
    participant API as .NET 10 SDUI API
    participant Resolver as ScreenResolver
    participant Store as ScreenCatalogStore

    Mobile->>API: GET /api/v1/screens/home (X-Platform, X-App-Version, X-Device-Id, If-None-Match)
    API->>Store: Load screen blueprint
    API->>Resolver: Resolve(blueprint, clientContext)
    Resolver->>Resolver: 1. Filter by TargetPlatform (iOS / Android)
    Resolver->>Resolver: 2. Validate SemVer bounds & substitute FallbackComponent if needed
    Resolver->>Resolver: 3. Evaluate deterministic SHA-256 rollout bucket (DeviceId % 100)
    Resolver->>Resolver: 4. Strip server metadata & compute payload ETag
    alt ETag matches If-None-Match
        API-->>Mobile: 304 Not Modified
    else New or modified layout
        API-->>Mobile: 200 OK (Polymorphic JSON + ETag)
        Mobile->>Mobile: Decode typed nodes and render native UI
    end
```

### Core Features

- **Polymorphic Wire Schema (`type` discriminator):** `System.Text.Json` `[JsonPolymorphic]` contracts mapped directly to Swift `Codable` (`enum SduiComponent`) and Kotlin `kotlinx.serialization` (`sealed interface SduiComponent`).
- **SemVer Negotiation & Fallbacks:** Components requiring `minVersion: "2.0.0"` are automatically downgraded to a backward-compatible `fallbackComponent` for `1.x` clients to prevent runtime decoding errors.
- **Platform Targeting (`X-Platform`):** Render platform-specific components (e.g., Apple Pay / Lock-Screen Widgets for `ios`, Google Pay / Quick Tiles for `android`).
- **Deterministic A/B Rollouts:** SHA-256 hashing over `experimentKey:deviceId` assigns consistent buckets (`0..99`) across requests.
- **HTTP `ETag` & `304 Not Modified`:** Avoids resending unchanged UI payloads over mobile networks.
- **Live Preview Studio:** Served at `http://localhost:5077/` to test platform switching, SemVer fallback behavior, `If-None-Match` caching, and live Over-The-Air (OTA) schema updates.

### Repository Structure

```text
├── src/
│   ├── Sdui.Engine.Core/         # Polymorphic contracts, SemVer parser, rollout evaluator, screen resolver
│   └── Sdui.Engine.Api/          # ASP.NET Core Web API, ETag handling, Swagger, web preview studio
├── clients/
│   ├── ios-swiftui/              # SwiftUI ViewBuilder renderer and ETag-aware URLSession client
│   └── android-compose/          # Jetpack Compose renderer and kotlinx.serialization contracts
└── tests/
    └── Sdui.Engine.Tests/        # xUnit + FluentAssertions test suite
```

### Unit Tests

```bash
dotnet test
```

```text
Passed! - Failed: 0, Passed: 9, Skipped: 0, Total: 9
```

### Running Locally

```bash
dotnet build
dotnet run --project src/Sdui.Engine.Api
```

- **Live Preview Studio:** `http://localhost:5077/`
- **Swagger / OpenAPI:** `http://localhost:5077/swagger`

---

<a name="turkce"></a>
## Türkçe

**.NET 10** ile geliştirilmiş, **SwiftUI (iOS)** ve **Jetpack Compose (Android)** istemci kodlarını ve tarayıcı tabanlı canlı önizleme simülatörünü içeren **Server-Driven UI (SDUI)** motoru.

Bu mimari sayesinde kampanya alanları, ana ekran bileşen sıralaması, %50 A/B testleri ve abonelik ekranları; **App Store veya Google Play güncelleme onayı beklemeden** doğrudan backend üzerinden yönetilebilir.

### Temel Özellikler

- **Polimorfik JSON Sözleşmesi:** `System.Text.Json` `[JsonPolymorphic]` yapısı; iOS tarafında `Swift Codable` (`clients/ios-swiftui/SduiRenderer.swift`), Android tarafında `kotlinx.serialization` (`clients/android-compose/SduiRenderer.kt`) ile tip güvenli şekilde çözümlenir.
- **SemVer Sürüm Koruması & Fallback:** Backend'de `minVersion: "2.0.0"` ile işaretlenen bir bileşen, eski `v1.5.0` istemcilere gönderilmez; yerine tanımlanan geriye dönük uyumlu `Notice` bileşeni dönülür.
- **Platform Bazlı Hedefleme (`X-Platform`):** Örneğin Apple Pay / iOS Widget kartları yalnızca `ios` cihazlara, Google Pay / Hızlı Ayar kartları yalnızca `android` cihazlara iletilir.
- **Deterministik %50 A/B Dağıtımı:** `SHA256(experimentKey:deviceId)` hesaplaması ile aynı cihaz her istekte aynı test grubunda kalır.
- **HTTP `ETag` & `304 Not Modified`:** Ekran şeması değişmediğinde `304 Not Modified` dönülerek mobil veri trafiği azaltılır.
- **Canlı Önizleme Stüdyosu:** `http://localhost:5077/` adresinden iOS/Android görünümü, sürüm geçişleri, `If-None-Match` testi ve canlı şema güncellemeleri test edilebilir.

### Kurulum ve Çalıştırma

```bash
dotnet test
dotnet run --project src/Sdui.Engine.Api
```

- **Canlı Önizleme Stüdyosu:** `http://localhost:5077/`
- **Swagger / OpenAPI:** `http://localhost:5077/swagger`

VS Code üzerinden `F5` ile Debug modunda da başlatabilirsiniz.

---

## Author

**Emre Salgır** — Software Developer  
[GitHub](https://github.com/EmreSlgr) • [LinkedIn](https://www.linkedin.com/in/emre-salg%C4%B1r-a98b21174/)
