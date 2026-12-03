using System.Collections.Concurrent;
using Sdui.Engine.Core.Models;

namespace Sdui.Engine.Core.Services;

public interface IScreenCatalogStore
{
    IReadOnlyCollection<ScreenDefinition> GetAll();
    ScreenDefinition? GetByKey(string screenKey);
    ScreenDefinition Upsert(string screenKey, string title, string description, List<SduiComponent> components);
    ScreenDefinition? Reset(string screenKey);
}

public sealed class InMemoryScreenCatalogStore : IScreenCatalogStore
{
    private readonly ConcurrentDictionary<string, ScreenDefinition> _screens = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryScreenCatalogStore()
    {
        foreach (var preset in CreateDefaultScreens())
        {
            _screens[preset.ScreenKey] = preset;
        }
    }

    public IReadOnlyCollection<ScreenDefinition> GetAll() =>
        _screens.Values.OrderBy(s => s.ScreenKey).ToList();

    public ScreenDefinition? GetByKey(string screenKey) =>
        _screens.TryGetValue(screenKey, out var def) ? def : null;

    public ScreenDefinition Upsert(string screenKey, string title, string description, List<SduiComponent> components)
    {
        var nextRevision = _screens.TryGetValue(screenKey, out var existing) ? existing.Revision + 1 : 1;
        var updated = new ScreenDefinition
        {
            ScreenKey = screenKey,
            Title = title,
            Description = description,
            Revision = nextRevision,
            UpdatedAtUtc = DateTime.UtcNow,
            Components = components
        };

        _screens[screenKey] = updated;
        return updated;
    }

    public ScreenDefinition? Reset(string screenKey)
    {
        var preset = CreateDefaultScreens().FirstOrDefault(s =>
            s.ScreenKey.Equals(screenKey, StringComparison.OrdinalIgnoreCase));

        if (preset == null) return null;

        var nextRevision = _screens.TryGetValue(screenKey, out var existing) ? existing.Revision + 1 : 1;
        var restored = preset with { Revision = nextRevision, UpdatedAtUtc = DateTime.UtcNow };
        _screens[screenKey] = restored;
        return restored;
    }

    private static List<ScreenDefinition> CreateDefaultScreens() =>
    [
        new ScreenDefinition
        {
            ScreenKey = "home",
            Title = "Ana Ekran",
            Description = "Platform hedefli, SemVer sürüm korumalı ve A/B kontrollü mobil ana sayfa şeması.",
            Revision = 1,
            Components =
            [
                new BannerComponent
                {
                    Id = "hero_winter_campaign",
                    Title = "Kış Bakım & Kontrol Paketi",
                    Subtitle = "Uygulamayı güncellemeden uzaktan yayınlanan dönemsel kampanya kartı.",
                    Tag = "CANLI KAMPANYA",
                    CtaLabel = "Detayları İncele",
                    ActionUri = "app://campaigns/winter-checkup",
                    Variant = "highlight",
                    RolloutPercentage = 100
                },
                new MetricStripComponent
                {
                    Id = "user_account_metrics",
                    Items =
                    [
                        new MetricItem("Puan Bakiyesi", "1.450", "Aktif"),
                        new MetricItem("Sonraki İşlem", "14 Gün", "Planlı"),
                        new MetricItem("Senkronizasyon", "Anlık", "v2 Motor")
                    ]
                },
                new ActionGridComponent
                {
                    Id = "quick_actions_ios",
                    SectionTitle = "Hızlı İşlemler (iOS)",
                    TargetPlatforms = [MobilePlatform.Ios],
                    Columns = 2,
                    Items =
                    [
                        new ActionTile("act_scan", "Apple Pay ile Öde", "Hızlı temassız işlem", "wallet", "app://payments/apple-pay", "iOS"),
                        new ActionTile("act_history", "İşlem Geçmişi", "Tüm kayıtlı hareketler", "clock", "app://records/history"),
                        new ActionTile("act_widget", "Kilit Ekranı Widget", "Ana ekrana sabitle", "layers", "app://settings/ios-widget"),
                        new ActionTile("act_support", "Canlı Destek", "7/24 temsilci hattı", "message", "app://support/chat")
                    ]
                },
                new ActionGridComponent
                {
                    Id = "quick_actions_android",
                    SectionTitle = "Hızlı İşlemler (Android)",
                    TargetPlatforms = [MobilePlatform.Android],
                    Columns = 2,
                    Items =
                    [
                        new ActionTile("act_gpay", "Google Pay ile Öde", "Tek dokunuşla ödeme", "wallet", "app://payments/google-pay", "Android"),
                        new ActionTile("act_history", "İşlem Geçmişi", "Tüm kayıtlı hareketler", "clock", "app://records/history"),
                        new ActionTile("act_tile", "Hızlı Ayarlar Kartı", "Bildirim paneline ekle", "layers", "app://settings/quick-tile"),
                        new ActionTile("act_support", "Canlı Destek", "7/24 temsilci hattı", "message", "app://support/chat")
                    ]
                },
                new CardListComponent
                {
                    Id = "telemetry_insights_v2",
                    MinVersion = "2.0.0",
                    SectionTitle = "Canlı Telemetri & Analiz (v2.0+)",
                    Items =
                    [
                        new CardRowItem("tel_1", "Çevrimdışı Senkronizasyon Durumu", "Son delta paketi doğrulandı", "0ms gecikme", "app://diagnostics/sync"),
                        new CardRowItem("tel_2", "Bölgesel Maliyet Endeksi", "Haftalık karşılaştırma raporu", "Güncel", "app://analytics/cost-index")
                    ],
                    FallbackComponent = new NoticeComponent
                    {
                        Id = "telemetry_upgrade_notice",
                        Title = "Yeni Telemetri Özellikleri Hazır",
                        Message = "Canlı telemetri kartları v2.0.0 ve üzeri istemcilerle uyumludur. Uygulamanızı mağazadan güncelleyin.",
                        Severity = "warning",
                        ActionLabel = "Mağazaya Git",
                        ActionUri = "app://store/update"
                    }
                }
            ]
        },
        new ScreenDefinition
        {
            ScreenKey = "service_tracker",
            Title = "Servis & Bakım Takibi",
            Description = "A/B Testi (%50 Canary Rollout) ve eski sürüm gizleme kuralları içeren saha ekranı.",
            Revision = 1,
            Components =
            [
                new BannerComponent
                {
                    Id = "ab_canary_discount",
                    ExperimentKey = "service_promo_q4",
                    RolloutPercentage = 50,
                    Title = "Erken Randevu Avantajı (%50 A/B Testi)",
                    Subtitle = "DeviceId hash havuzu %50 eşiğinin altında olan cihazlara gösterilen kontrollü deney.",
                    Tag = "A/B TEST GRUBU A",
                    CtaLabel = "Randevu Planla",
                    ActionUri = "app://service/book?promo=Q4AB",
                    Variant = "highlight"
                },
                new CardListComponent
                {
                    Id = "upcoming_maintenance_list",
                    SectionTitle = "Yaklaşan Periyodik Kontroller",
                    Items =
                    [
                        new CardRowItem("srv_1", "60.000 km Genel Kontrol", "Yetkili Servis Merkezleri", "12 Gün Kaldı", "app://service/detail/60k"),
                        new CardRowItem("srv_2", "Lastik Basınç & Rotasyon", "Mevsimsel geçiş önerisi", "Bekliyor", "app://service/detail/tire"),
                        new CardRowItem("srv_3", "Fren Hidroliği Ölçümü", "Son kontrol: 8 ay önce", "Planlandı", "app://service/detail/brake")
                    ]
                },
                new NoticeComponent
                {
                    Id = "legacy_sync_info",
                    MaxVersion = "1.9.9",
                    Title = "Eski Sürüm Senkronizasyon Modu",
                    Message = "v1.x istemcilerde yerel önbellek 15 dakikada bir güncellenmektedir.",
                    Severity = "info"
                }
            ]
        },
        new ScreenDefinition
        {
            ScreenKey = "membership_paywall",
            Title = "Üyelik & Plan Seçimi",
            Description = "Fiyatlama, paket sırası ve rozetlerin App Store / Google Play onayı olmadan yönetildiği ekran.",
            Revision = 1,
            Components =
            [
                new BannerComponent
                {
                    Id = "paywall_hero",
                    Title = "Pro Üyelik Planı",
                    Subtitle = "Sınırsız bulut yedekleme, çoklu cihaz senkronizasyonu ve öncelikli destek.",
                    Tag = "YILLIK %30 İNDİRİM",
                    CtaLabel = "7 Gün Ücretsiz Dene",
                    ActionUri = "app://billing/subscribe?plan=pro_annual",
                    Variant = "highlight"
                },
                new CardListComponent
                {
                    Id = "plan_comparison_cards",
                    SectionTitle = "Mevcut Paketler",
                    Items =
                    [
                        new CardRowItem("plan_annual", "Yıllık Pro Plan", "Tüm platformlarda tam erişim", "₺499 / yıl", "app://billing/checkout/annual"),
                        new CardRowItem("plan_monthly", "Aylık Standart Plan", "İstediğin zaman iptal et", "₺59 / ay", "app://billing/checkout/monthly")
                    ]
                },
                new NoticeComponent
                {
                    Id = "billing_terms_ios",
                    TargetPlatforms = [MobilePlatform.Ios],
                    Title = "App Store Abonelik Bilgisi",
                    Message = "Ödeme Apple ID hesabınızdan tahsil edilir. Dönem bitiminden 24 saat önce iptal edilebilir.",
                    Severity = "info"
                },
                new NoticeComponent
                {
                    Id = "billing_terms_android",
                    TargetPlatforms = [MobilePlatform.Android],
                    Title = "Google Play Abonelik Bilgisi",
                    Message = "Abonelik Google Play Store üzerinden yönetilir ve istediğiniz an duraklatılabilir.",
                    Severity = "info"
                }
            ]
        }
    ];
}
