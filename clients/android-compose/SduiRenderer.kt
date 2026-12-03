package com.emreslg.sdui.client

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable

// Polymorphic kotlinx.serialization contracts

@Serializable
data class ResolvedScreenResponse(
    val screenKey: String,
    val title: String,
    val schemaRevision: Int,
    val eTag: String,
    val components: List<SduiComponent>
)

@Serializable
sealed interface SduiComponent {
    val id: String
}

@Serializable
@SerialName("banner")
data class BannerComponent(
    override val id: String,
    val title: String,
    val subtitle: String,
    val tag: String? = null,
    val ctaLabel: String? = null,
    val actionUri: String? = null,
    val variant: String = "default"
) : SduiComponent

@Serializable
@SerialName("metric_strip")
data class MetricStripComponent(
    override val id: String,
    val items: List<MetricItem>
) : SduiComponent {
    @Serializable
    data class MetricItem(val label: String, val value: String, val sublabel: String? = null)
}

@Serializable
@SerialName("action_grid")
data class ActionGridComponent(
    override val id: String,
    val sectionTitle: String? = null,
    val columns: Int = 2,
    val items: List<ActionTile>
) : SduiComponent {
    @Serializable
    data class ActionTile(
        val id: String,
        val title: String,
        val subtitle: String,
        val icon: String,
        val actionUri: String,
        val badge: String? = null
    )
}

@Serializable
@SerialName("card_list")
data class CardListComponent(
    override val id: String,
    val sectionTitle: String,
    val items: List<CardRowItem>
) : SduiComponent {
    @Serializable
    data class CardRowItem(
        val id: String,
        val title: String,
        val subtitle: String,
        val meta: String,
        val actionUri: String
    )
}

@Serializable
@SerialName("notice")
data class NoticeComponent(
    override val id: String,
    val title: String,
    val message: String,
    val severity: String = "info",
    val actionLabel: String? = null,
    val actionUri: String? = null
) : SduiComponent

@Serializable
@SerialName("spacer")
data class SpacerComponent(
    override val id: String,
    val heightDp: Int = 12
) : SduiComponent

// Jetpack Compose renderer

@Composable
fun SduiScreenView(
    components: List<SduiComponent>,
    onDeepLink: (String) -> Unit,
    modifier: Modifier = Modifier
) {
    LazyColumn(
        modifier = modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        items(components, key = { it.id }) { component ->
            RenderComponent(component = component, onDeepLink = onDeepLink)
        }
    }
}

@Composable
private fun RenderComponent(
    component: SduiComponent,
    onDeepLink: (String) -> Unit
) {
    when (component) {
        is BannerComponent -> {
            OutlinedCard(
                shape = RoundedCornerShape(12.dp),
                border = BorderStroke(1.dp, MaterialTheme.colorScheme.outlineVariant)
            ) {
                Column(modifier = Modifier.padding(16.dp)) {
                    component.tag?.let { tag ->
                        SuggestionChip(onClick = {}, label = { Text(tag, style = MaterialTheme.typography.labelSmall) })
                        Spacer(Modifier.height(6.dp))
                    }
                    Text(component.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                    Spacer(Modifier.height(4.dp))
                    Text(component.subtitle, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    if (component.ctaLabel != null && component.actionUri != null) {
                        Spacer(Modifier.height(12.dp))
                        Button(onClick = { onDeepLink(component.actionUri) }) {
                            Text(component.ctaLabel)
                        }
                    }
                }
            }
        }

        is MetricStripComponent -> {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                component.items.forEach { item ->
                    OutlinedCard(modifier = Modifier.weight(1f)) {
                        Column(modifier = Modifier.padding(12.dp)) {
                            Text(item.label, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                            Text(item.value, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                            item.sublabel?.let {
                                Text(it, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.outline)
                            }
                        }
                    }
                }
            }
        }

        is ActionGridComponent -> {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                component.sectionTitle?.let {
                    Text(it, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
                component.items.chunked(component.columns.coerceAtLeast(1)).forEach { rowTiles ->
                    Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        rowTiles.forEach { tile ->
                            OutlinedCard(
                                modifier = Modifier
                                    .weight(1f)
                                    .clickable { onDeepLink(tile.actionUri) }
                            ) {
                                Column(modifier = Modifier.padding(12.dp)) {
                                    Row(verticalAlignment = Alignment.CenterVertically) {
                                        Icon(mapMaterialIcon(tile.icon), contentDescription = tile.title, modifier = Modifier.size(18.dp))
                                        Spacer(Modifier.weight(1f))
                                        tile.badge?.let {
                                            Text(it, style = MaterialTheme.typography.labelSmall, fontWeight = FontWeight.Bold)
                                        }
                                    }
                                    Spacer(Modifier.height(8.dp))
                                    Text(tile.title, style = MaterialTheme.typography.bodyMedium, fontWeight = FontWeight.SemiBold)
                                    Text(tile.subtitle, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                                }
                            }
                        }
                    }
                }
            }
        }

        is CardListComponent -> {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(component.sectionTitle, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.onSurfaceVariant)
                OutlinedCard {
                    Column {
                        component.items.forEachIndexed { index, item ->
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .clickable { onDeepLink(item.actionUri) }
                                    .padding(14.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Column(modifier = Modifier.weight(1f)) {
                                    Text(item.title, style = MaterialTheme.typography.bodyMedium, fontWeight = FontWeight.Medium)
                                    Text(item.subtitle, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                                }
                                Text(item.meta, style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
                            }
                            if (index < component.items.lastIndex) {
                                HorizontalDivider()
                            }
                        }
                    }
                }
            }
        }

        is NoticeComponent -> {
            OutlinedCard {
                Column(modifier = Modifier.padding(14.dp)) {
                    Text(component.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                    Spacer(Modifier.height(4.dp))
                    Text(component.message, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
            }
        }

        is SpacerComponent -> {
            Spacer(modifier = Modifier.height(component.heightDp.dp))
        }
    }
}

private fun mapMaterialIcon(key: String): ImageVector = when (key) {
    "wallet" -> Icons.Outlined.AccountBalanceWallet
    "clock" -> Icons.Outlined.Schedule
    "layers" -> Icons.Outlined.Layers
    "message" -> Icons.Outlined.ChatBubbleOutline
    else -> Icons.Outlined.Apps
}
