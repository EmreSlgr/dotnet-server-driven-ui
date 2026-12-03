import Foundation
import SwiftUI

// MARK: - 1. Network Client with ETag & Capability Negotiation Headers

@MainActor
final class SduiClient: ObservableObject {
    @Published var screen: ResolvedScreenResponse?
    @Published var isLoading = false
    @Published var errorMessage: String?

    private let baseURL: URL
    private let session: URLSession
    private var cachedETags: [String: String] = [:]
    private var cachedPayloads: [String: ResolvedScreenResponse] = [:]

    init(baseURL: URL, session: URLSession = .shared) {
        self.baseURL = baseURL
        self.session = session
    }

    func fetchScreen(key: String, appVersion: String, deviceId: String, locale: String = "tr") async {
        isLoading = true
        defer { isLoading = false }

        let url = baseURL.appendingPathComponent("api/v1/screens/\(key)")
        var request = URLRequest(url: url)
        request.httpMethod = "GET"
        request.setValue("ios", forHTTPHeaderField: "X-Platform")
        request.setValue(appVersion, forHTTPHeaderField: "X-App-Version")
        request.setValue(deviceId, forHTTPHeaderField: "X-Device-Id")
        request.setValue(locale, forHTTPHeaderField: "X-Locale")

        // Bandwidth Optimization: Send cached ETag via If-None-Match
        if let etag = cachedETags[key] {
            request.setValue(etag, forHTTPHeaderField: "If-None-Match")
        }

        do {
            let (data, response) = try await session.data(for: request)
            guard let httpResponse = response as? HTTPURLResponse else { return }

            if httpResponse.statusCode == 304, let cached = cachedPayloads[key] {
                self.screen = cached
                return
            }

            guard (200...299).contains(httpResponse.statusCode) else {
                errorMessage = "HTTP \(httpResponse.statusCode)"
                return
            }

            let decoder = JSONDecoder()
            decoder.dateDecodingStrategy = .iso8601
            let decoded = try decoder.decode(ResolvedScreenResponse.self, from: data)

            if let newETag = httpResponse.value(forHTTPHeaderField: "ETag") {
                cachedETags[key] = newETag
            }
            cachedPayloads[key] = decoded
            self.screen = decoded
        } catch {
            errorMessage = error.localizedDescription
        }
    }
}

// MARK: - 2. Polymorphic Codable Contracts

struct ResolvedScreenResponse: Codable {
    let screenKey: String
    let title: String
    let schemaRevision: Int
    let eTag: String
    let components: [SduiComponent]
}

enum SduiComponent: Codable, Identifiable {
    case banner(BannerPayload)
    case metricStrip(MetricStripPayload)
    case actionGrid(ActionGridPayload)
    case cardList(CardListPayload)
    case notice(NoticePayload)
    case spacer(SpacerPayload)
    case unknown(id: String)

    var id: String {
        switch self {
        case .banner(let p): return p.id
        case .metricStrip(let p): return p.id
        case .actionGrid(let p): return p.id
        case .cardList(let p): return p.id
        case .notice(let p): return p.id
        case .spacer(let p): return p.id
        case .unknown(let id): return id
        }
    }

    private enum CodingKeys: String, CodingKey {
        case type, id
    }

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        let type = try container.decode(String.self, forKey: .type)
        let id = (try? container.decode(String.self, forKey: .id)) ?? UUID().uuidString

        switch type {
        case "banner": self = .banner(try BannerPayload(from: decoder))
        case "metric_strip": self = .metricStrip(try MetricStripPayload(from: decoder))
        case "action_grid": self = .actionGrid(try ActionGridPayload(from: decoder))
        case "card_list": self = .cardList(try CardListPayload(from: decoder))
        case "notice": self = .notice(try NoticePayload(from: decoder))
        case "spacer": self = .spacer(try SpacerPayload(from: decoder))
        default: self = .unknown(id: id) // Forward-compatibility guard
        }
    }

    func encode(to encoder: Encoder) throws {}
}

struct BannerPayload: Codable {
    let id, title, subtitle, variant: String
    let tag, ctaLabel, actionUri: String?
}

struct MetricStripPayload: Codable {
    let id: String
    let items: [MetricItem]
    struct MetricItem: Codable {
        let label, value: String
        let sublabel: String?
    }
}

struct ActionGridPayload: Codable {
    let id: String
    let sectionTitle: String?
    let columns: Int
    let items: [ActionTile]
    struct ActionTile: Codable, Identifiable {
        let id, title, subtitle, icon, actionUri: String
        let badge: String?
    }
}

struct CardListPayload: Codable {
    let id, sectionTitle: String
    let items: [CardRow]
    struct CardRow: Codable, Identifiable {
        let id, title, subtitle, meta, actionUri: String
    }
}

struct NoticePayload: Codable {
    let id, title, message, severity: String
    let actionLabel, actionUri: String?
}

struct SpacerPayload: Codable {
    let id: String
    let heightDp: Int
}

// MARK: - 3. Recursive SwiftUI ViewBuilder Renderer

struct SduiScreenView: View {
    let components: [SduiComponent]
    let onDeepLink: (String) -> Void

    var body: some View {
        ScrollView {
            LazyVStack(spacing: 14) {
                ForEach(components) { component in
                    renderComponent(component)
                }
            }
            .padding(16)
        }
        .background(Color(.systemGroupedBackground))
    }

    @ViewBuilder
    private func renderComponent(_ component: SduiComponent) -> some View {
        switch component {
        case .banner(let banner):
            VStack(alignment: .leading, spacing: 8) {
                if let tag = banner.tag {
                    Text(tag)
                        .font(.caption2.weight(.semibold))
                        .padding(.horizontal, 8).padding(.vertical, 3)
                        .background(Color.primary.opacity(0.08))
                        .cornerRadius(4)
                }
                Text(banner.title).font(.headline)
                Text(banner.subtitle).font(.subheadline).foregroundStyle(.secondary)
                if let cta = banner.ctaLabel, let uri = banner.actionUri {
                    Button(cta) { onDeepLink(uri) }
                        .buttonStyle(.borderedProminent)
                        .padding(.top, 4)
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(16)
            .background(Color(.secondarySystemGroupedBackground))
            .cornerRadius(12)

        case .metricStrip(let strip):
            HStack(spacing: 10) {
                ForEach(strip.items, id: \.label) { item in
                    VStack(alignment: .leading, spacing: 4) {
                        Text(item.label).font(.caption).foregroundStyle(.secondary)
                        Text(item.value).font(.title3.weight(.bold))
                        if let sub = item.sublabel {
                            Text(sub).font(.caption2).foregroundStyle(.tertiary)
                        }
                    }
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .padding(12)
                    .background(Color(.secondarySystemGroupedBackground))
                    .cornerRadius(10)
                }
            }

        case .actionGrid(let grid):
            VStack(alignment: .leading, spacing: 10) {
                if let header = grid.sectionTitle {
                    Text(header).font(.subheadline.weight(.semibold)).foregroundStyle(.secondary)
                }
                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 10), count: max(1, grid.columns)), spacing: 10) {
                    ForEach(grid.items) { tile in
                        Button { onDeepLink(tile.actionUri) } label: {
                            VStack(alignment: .leading, spacing: 6) {
                                HStack {
                                    Image(systemName: mapSfSymbol(tile.icon))
                                    Spacer()
                                    if let badge = tile.badge {
                                        Text(badge).font(.caption2.weight(.bold))
                                    }
                                }
                                Text(tile.title).font(.subheadline.weight(.semibold))
                                Text(tile.subtitle).font(.caption).foregroundStyle(.secondary)
                            }
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .padding(12)
                            .background(Color(.secondarySystemGroupedBackground))
                            .cornerRadius(10)
                        }
                        .buttonStyle(.plain)
                    }
                }
            }

        case .cardList(let list):
            VStack(alignment: .leading, spacing: 8) {
                Text(list.sectionTitle).font(.subheadline.weight(.semibold)).foregroundStyle(.secondary)
                VStack(spacing: 0) {
                    ForEach(list.items) { row in
                        Button { onDeepLink(row.actionUri) } label: {
                            HStack {
                                VStack(alignment: .leading, spacing: 2) {
                                    Text(row.title).font(.subheadline.weight(.medium))
                                    Text(row.subtitle).font(.caption).foregroundStyle(.secondary)
                                }
                                Spacer()
                                Text(row.meta).font(.caption.weight(.semibold)).foregroundStyle(.secondary)
                            }
                            .padding(14)
                        }
                        .buttonStyle(.plain)
                        Divider()
                    }
                }
                .background(Color(.secondarySystemGroupedBackground))
                .cornerRadius(12)
            }

        case .notice(let notice):
            HStack(alignment: .top, spacing: 10) {
                Image(systemName: notice.severity == "warning" ? "exclamationmark.triangle" : "info.circle")
                VStack(alignment: .leading, spacing: 4) {
                    Text(notice.title).font(.subheadline.weight(.semibold))
                    Text(notice.message).font(.caption).foregroundStyle(.secondary)
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(14)
            .background(Color(.secondarySystemGroupedBackground))
            .cornerRadius(10)

        case .spacer(let spacer):
            Spacer().frame(height: CGFloat(spacer.heightDp))

        case .unknown:
            EmptyView()
        }
    }

    private func mapSfSymbol(_ key: String) -> String {
        switch key {
        case "wallet": return "creditcard"
        case "clock": return "clock"
        case "layers": return "square.stack.3d.up"
        case "message": return "message"
        default: return "app"
        }
    }
}
