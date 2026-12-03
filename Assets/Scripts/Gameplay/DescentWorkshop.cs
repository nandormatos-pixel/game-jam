using System;
using System.Collections.Generic;
using OceanDungeon.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DescentWorkshop : MonoBehaviour
    {
        private readonly List<Action> refreshItems = new();
        private PanelSettings panelSettings;
        private GameMenu gameMenu;
        private ResourceInventory inventory;
        private PlayerUpgrades upgrades;
        private PlayerCombat combat;
        private PlayerHealth health;
        private PlayerController movement;
        private Sprite portrait;
        private ResourceDefinition oil;
        private ResourceDefinition[] materials;
        private UpgradeDefinition[] offers;
        private UIDocument document;
        private PanelSettings overlaySettings;
        private Label status;
        private Action continueDescent;
        private float previousTimeScale;
        private bool menuWasEnabled;

        internal void Configure(PanelSettings panel, GameMenu menu, ResourceInventory stock,
            PlayerUpgrades playerUpgrades, PlayerCombat playerCombat, PlayerHealth playerHealth,
            PlayerController playerMovement, ResourceDefinition fuel, ResourceDefinition[] catalog,
            UpgradeDefinition[] availableUpgrades)
        {
            panelSettings = panel;
            gameMenu = menu;
            inventory = stock;
            upgrades = playerUpgrades;
            combat = playerCombat;
            health = playerHealth;
            movement = playerMovement;
            portrait = playerHealth.GetComponentInChildren<SubmarineVisual>()?.WorkshopPortrait;
            oil = fuel;
            materials = catalog;
            offers = availableUpgrades;
        }

        internal bool Open(int previousFloor, Sprite backdrop, Action resume)
        {
            if (panelSettings == null || resume == null || inventory == null || upgrades == null)
                return false;
            if (continueDescent != null)
                return true;

            continueDescent = resume;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            menuWasEnabled = gameMenu != null && gameMenu.enabled;
            if (menuWasEnabled)
                gameMenu.enabled = false;

            if (document == null)
            {
                var screen = new GameObject("Taller entre pisos");
                screen.SetActive(false);
                screen.transform.SetParent(transform, false);
                document = screen.AddComponent<UIDocument>();
                overlaySettings = Instantiate(panelSettings);
                overlaySettings.sortingOrder = 1200f;
                overlaySettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                document.panelSettings = overlaySettings;
            }

            FitPanelToViewport();
            document.gameObject.SetActive(true);
            BuildScreen(previousFloor, backdrop);
            Refresh();
            return true;
        }

        internal void Continue()
        {
            var resume = continueDescent;
            if (resume == null)
                return;
            Close();
            resume();
        }

        private void Close()
        {
            continueDescent = null;
            if (document != null)
                document.gameObject.SetActive(false);
            if (menuWasEnabled && gameMenu != null)
                gameMenu.enabled = true;
            Time.timeScale = previousTimeScale;
            if (combat != null)
                combat.SuppressUntilRelease();
            refreshItems.Clear();
        }

        private void OnDestroy()
        {
            if (continueDescent != null)
                Close();
            if (overlaySettings != null)
                Destroy(overlaySettings);
        }

        private void Update()
        {
            if (continueDescent != null)
                FitPanelToViewport();
        }

        private void FitPanelToViewport()
        {
            int height = overlaySettings.targetTexture != null ? overlaySettings.targetTexture.height : Screen.height;
            int width = overlaySettings.targetTexture != null ? overlaySettings.targetTexture.width : Screen.width;
            float scale = Mathf.Clamp(Mathf.Min(width / 900f, height / 420f), .35f, 1.6f);
            if (!Mathf.Approximately(overlaySettings.scale, scale))
                overlaySettings.scale = scale;
        }

        private void BuildScreen(int previousFloor, Sprite backdrop)
        {
            var root = document.rootVisualElement;
            root.Clear();
            refreshItems.Clear();
            StyleSheet style = Resources.Load<StyleSheet>("Workshop/Workshop");
            if (style != null && !root.styleSheets.Contains(style))
                root.styleSheets.Add(style);
            root.AddToClassList("workshop");
            root.EnableInClassList("workshop--surface", previousFloor == 1);
            root.EnableInClassList("workshop--deep", previousFloor != 1);
            root.UnregisterCallback<GeometryChangedEvent>(ResizeWorkshop);
            root.RegisterCallback<GeometryChangedEvent>(ResizeWorkshop);
            UpdateLayout(root, root.layout.width);

            if (backdrop != null)
                root.Add(Artwork(backdrop, "workshop-backdrop", ScaleMode.ScaleAndCrop));
            root.Add(Box("workshop-shade"));

            var console = Box("workshop-console");
            root.Add(console);
            var header = Box("workshop-header");
            header.Add(Text("Taller", "workshop-title"));
            int nextFloor = previousFloor + 1;
            header.Add(Text($"Piso {nextFloor}", "workshop-next"));
            console.Add(header);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "workshop-scroll" };
            scroll.AddToClassList("workshop-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            console.Add(scroll);

            var columns = Box("workshop-columns");
            scroll.Add(columns);
            var sidebar = Box("workshop-sidebar");
            columns.Add(sidebar);
            BuildInventory(sidebar);
            BuildSubmarine(sidebar);

            var main = Box("workshop-main");
            columns.Add(main);
            BuildRefinery(main);
            BuildUpgrades(main);

            var footer = Box("workshop-footer");
            console.Add(footer);
            status = Text("", "workshop-status");
            status.name = "workshop-status";
            footer.Add(status);
            const string descentText = "Descender";
            var descentPanel = Box("workshop-descend");
            var descend = new Button(Continue) { name = "continue-descent", text = descentText };
            descend.AddToClassList("workshop-descend-hit");
            descend.RegisterCallback<FocusInEvent>(_ => descentPanel.AddToClassList("workshop-descend--focused"));
            descend.RegisterCallback<FocusOutEvent>(_ => descentPanel.RemoveFromClassList("workshop-descend--focused"));
            var caption = Text(descentText, "workshop-descend-label");
            caption.pickingMode = PickingMode.Ignore;
            descentPanel.Add(caption);
            descentPanel.Add(descend);
            footer.Add(descentPanel);
        }

        private static void ResizeWorkshop(GeometryChangedEvent change) =>
            UpdateLayout((VisualElement)change.target, change.newRect.width);

        private static void UpdateLayout(VisualElement root, float width)
        {
            root.EnableInClassList("workshop--stacked", width < 680f);
            root.EnableInClassList("workshop--narrow", width < 380f);
            root.EnableInClassList("workshop--wide", width >= 820f);
        }

        private void BuildInventory(VisualElement sidebar)
        {
            var section = Section(sidebar, "Inventario");
            section.name = "workshop-stock";
            var grid = Box("workshop-grid");
            section.Add(grid);
            foreach (var material in materials)
            {
                AddInventoryItem(grid, material, false);
                if (material.CanRefine)
                    AddInventoryItem(grid, material, true);
            }
        }

        private void AddInventoryItem(VisualElement grid, ResourceDefinition material, bool refined)
        {
            var item = Box("workshop-stock-row");
            item.tooltip = new ResourceAmount(material, 1, refined).DisplayName;
            item.Add(ResourceIcon(material, refined));
            var quantity = Text("", "workshop-number");
            quantity.name = $"stock-{material.name}-{(refined ? "refined" : "raw")}";
            item.Add(quantity);
            grid.Add(item);
            refreshItems.Add(() => quantity.text = inventory.GetQuantity(material, refined).ToString());
        }

        private void BuildSubmarine(VisualElement sidebar)
        {
            var section = Section(sidebar, "Condición del submarino");
            var viewport = Box("workshop-vessel");
            section.Add(viewport);
            if (portrait != null)
                viewport.Add(Artwork(portrait, "workshop-portrait", ScaleMode.ScaleToFit));

            var barrels = Box("workshop-barrels");
            barrels.name = "weapon-preview";
            viewport.Add(barrels);
            var instruments = Box("workshop-grid");
            section.Add(instruments);
            var hull = Metric(instruments, "Salud", GatheringArt.InterfaceIcon(InterfaceIcon.Health));
            var speed = Metric(instruments, "Velocidad de movimiento", GatheringArt.UpgradeIcon(UpgradeEffect.MoveSpeed));
            var rate = Metric(instruments, "Ráfagas por segundo", GatheringArt.UpgradeIcon(UpgradeEffect.FireRate));
            var count = Metric(instruments, "Proyectiles por ráfaga", GatheringArt.UpgradeIcon(UpgradeEffect.ProjectileCount));
            var rail = Box("workshop-health-track");
            var fill = Box("workshop-health-fill");
            rail.Add(fill);
            section.Add(rail);
            refreshItems.Add(() =>
            {
                hull.text = $"{health.CurrentHealth}/{health.MaxHealth}";
                fill.style.width = Length.Percent(100f * health.CurrentHealth / health.MaxHealth);
                speed.text = $"{movement.MaxSpeed:0.##}";
                if (combat == null)
                    return;
                rate.text = $"{combat.ShotsPerSecond:0.##}/s";
                count.text = combat.ProjectilesPerShot.ToString();
                barrels.Clear();
                for (int i = 0; i < combat.ProjectilesPerShot; i++)
                {
                    var barrel = Box("workshop-barrel");
                    barrel.style.backgroundColor = combat.WeaponTint;
                    barrels.Add(barrel);
                }
            });
        }

        private void BuildRefinery(VisualElement main)
        {
            var section = Section(main, "Refinería");
            var grid = Box("workshop-grid");
            section.Add(grid);
            foreach (var metal in materials)
            {
                if (!metal.CanRefine)
                    continue;
                var slot = Box("workshop-refine-slot");
                grid.Add(slot);
                var button = ActionButton("refine-" + metal.name, () =>
                {
                    status.text = inventory.TryRefine(metal, oil)
                        ? "Refinado" : "Faltan materiales";
                    Refresh();
                });
                button.AddToClassList("workshop-recipe");
                var raw = new ResourceAmount(metal, 1);
                var fuel = new ResourceAmount(oil, 1);
                var refined = new ResourceAmount(metal, 1, true);
                var description = $"1 {raw.DisplayName} + 1 {fuel.DisplayName} → 1 {refined.DisplayName}";
                button.Add(ResourceIcon(metal, false));
                button.Add(Text("+", "workshop-recipe-symbol"));
                button.Add(ResourceIcon(oil, false));
                button.Add(Text("→", "workshop-recipe-symbol"));
                button.Add(ResourceIcon(metal, true));
                slot.Add(button);
                var cost = new[] { raw, fuel };
                refreshItems.Add(() =>
                {
                    bool available = inventory.CanAfford(cost);
                    slot.tooltip = button.tooltip = available ? description : $"{description} · Faltan materiales";
                    button.SetEnabled(available);
                });
            }
        }

        private void BuildUpgrades(VisualElement main)
        {
            var section = Section(main, "Mejoras");
            var grid = Box("workshop-grid");
            section.Add(grid);
            foreach (var offer in offers)
            {
                if (offer == null)
                    continue;
                var card = Card(grid, "workshop-upgrade-slot");
                var header = Box("workshop-card-header");
                var badge = Box("workshop-upgrade-badge");
                Sprite icon = GatheringArt.UpgradeIcon(offer.Effect);
                if (icon != null)
                    badge.Add(Artwork(icon, "workshop-upgrade-icon", ScaleMode.ScaleToFit));
                else
                    badge.Add(Text(UpgradeSymbol(offer.Effect), "workshop-upgrade-symbol"));
                header.Add(badge);
                var progress = Box("workshop-upgrade-progress");
                var levelLabel = Text("", "workshop-number");
                progress.Add(levelLabel);
                var effect = Text("", "workshop-increase");
                progress.Add(effect);
                header.Add(progress);
                card.Add(header);
                var costs = Box("workshop-cost");
                card.Add(costs);
                var button = ActionButton("buy-" + offer.name, () =>
                {
                    status.text = upgrades.TryPurchase(offer) ? "Instalada" : "Compra rechazada";
                    Refresh();
                });
                header.Add(button);
                refreshItems.Add(() =>
                {
                    int level = upgrades.GetLevel(offer);
                    var tier = offer.GetTier(level);
                    levelLabel.text = $"{level}/{offer.MaxLevel}";
                    costs.Clear();
                    bool canRepair = offer.Effect != UpgradeEffect.Repair || health.CurrentHealth < health.MaxHealth;
                    if (tier != null)
                    {
                        foreach (var amount in tier.Cost)
                            AddCost(costs, amount);
                    }
                    effect.text = tier == null ? "" : $"+{tier.Increase:0.##}";
                    var affordable = tier != null && inventory.CanAfford(tier.Cost);
                    button.SetEnabled(affordable && canRepair);
                    button.text = tier == null ? "✓" : "+";
                    string action = tier == null ? "Nivel máximo" : !canRepair ? "Salud al máximo"
                        : affordable ? $"Instalar (+{tier.Increase:0.##})" : "Faltan materiales";
                    badge.tooltip = offer.DisplayName;
                    card.tooltip = button.tooltip = $"{offer.DisplayName} · {action}";
                });
            }
        }

        private void AddCost(VisualElement container, ResourceAmount amount)
        {
            if (!amount.IsValid)
                return;
            int available = inventory.GetQuantity(amount.Resource, amount.IsRefined);
            var item = Box("workshop-cost-item");
            item.EnableInClassList("workshop-cost-item--short", available < amount.Quantity);
            item.tooltip = $"{amount.DisplayName} · {available} disponibles";
            item.Add(ResourceIcon(amount.Resource, amount.IsRefined));
            item.Add(Text($"×{amount.Quantity}", "workshop-cost-number"));
            container.Add(item);
        }

        private void Refresh()
        {
            foreach (var update in refreshItems)
                update();
        }

        private static string UpgradeSymbol(UpgradeEffect effect) => effect switch
        {
            UpgradeEffect.Damage => "DMG",
            UpgradeEffect.FireRate => "»»",
            UpgradeEffect.ProjectileCount => "×N",
            UpgradeEffect.ProjectileSpeed => "↗",
            UpgradeEffect.MoveSpeed => "»",
            UpgradeEffect.MaxHealth => "HP",
            UpgradeEffect.Repair => "+",
            _ => "+"
        };

        private static VisualElement Card(VisualElement grid, string style)
        {
            var slot = Box(style);
            var card = Box("workshop-card");
            slot.Add(card);
            grid.Add(slot);
            return card;
        }

        private static VisualElement Section(VisualElement parent, string title)
        {
            var section = Box("workshop-section");
            section.Add(Text(title, "workshop-section-title"));
            parent.Add(section);
            return section;
        }

        private static Label Metric(VisualElement instruments, string label, Sprite icon)
        {
            var row = Box("workshop-metric");
            row.tooltip = label;
            if (icon != null)
                row.Add(Artwork(icon, "workshop-resource-icon", ScaleMode.ScaleToFit));
            else
                row.Add(Text(label, "workshop-metric-label"));
            var value = Text("", "workshop-number");
            row.Add(value);
            instruments.Add(row);
            return value;
        }

        private static Button ActionButton(string name, Action onClick)
        {
            var button = new Button(onClick) { name = name };
            button.AddToClassList("workshop-button");
            return button;
        }

        private static VisualElement ResourceIcon(ResourceDefinition resource, bool refined)
        {
            var frames = GatheringArt.Material(refined ? resource.RefinedSheet : resource.PickupSheet);
            if (frames.Length > 0)
                return Artwork(frames[0], "workshop-resource-icon", ScaleMode.ScaleToFit);
            var swatch = Box("workshop-resource-icon");
            swatch.style.backgroundColor = resource.PickupColor;
            return swatch;
        }

        private static Image Artwork(Sprite sprite, string style, ScaleMode scale)
        {
            var image = new Image { sprite = sprite, scaleMode = scale, pickingMode = PickingMode.Ignore };
            image.AddToClassList(style);
            return image;
        }

        private static VisualElement Box(string style)
        {
            var element = new VisualElement();
            element.AddToClassList(style);
            return element;
        }

        private static Label Text(string content, string style)
        {
            var label = new Label(content) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }
    }
}
