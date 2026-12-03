using System;
using System.Collections.Generic;
using ODS14.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace ODS14.GameplayTest
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ResourceUpgradeTest : MonoBehaviour
    {
        [Serializable]
        private struct SpawnPoint
        {
            public string id;
            public Vector2 position;
        }

        [SerializeField] private PlayerUpgrades player;
        [SerializeField] private ResourcePickup pickupPrefab;
        [SerializeField] private FloorResourceProfile floor;
        [SerializeField] private SpawnPoint[] pickups;
        [SerializeField] private ResourceDefinition[] resources;
        [SerializeField] private UpgradeDefinition[] upgrades;

        private readonly ResourceSpawnState spawns = new();
        private ResourceInventory inventory;
        private PlayerController movement;
        private PlayerCombat combat;
        private PlayerHealth health;
        private Label[] balances;
        private Label stats;
        private Label impact;
        private Label feedback;
        private Label[] upgradeTitles;
        private Label[] upgradeCosts;
        private Button[] purchaseButtons;
        private long totalImpact;

        private void Start()
        {
            inventory = player.GetComponent<ResourceInventory>();
            movement = player.GetComponent<PlayerController>();
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<PlayerHealth>();
            inventory.Consumed += AddImpact;
            inventory.Extracted += AddExtractionImpact;

            health.TakeDamage(30);
            foreach (var spawn in pickups)
            {
                var key = new ResourceSpawnKey("floor-01", "test-room", spawn.id);
                spawns.TrySpawn(key, floor, pickupPrefab, spawn.position, transform);
            }

            var events = new GameObject("Shop Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            var input = events.GetComponent<InputSystemUIInputModule>();
            input.actionsAsset = InputSystem.actions;

            CreatePanel();
            RefreshPanel();
        }

        private void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.Consumed -= AddImpact;
                inventory.Extracted -= AddExtractionImpact;
            }
        }

        private void AddImpact(ResourceAmount amount) => totalImpact += amount.Impact;
        private void AddExtractionImpact(ResourceAmount amount) => totalImpact += amount.ExtractionImpact;

        private void CreatePanel()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            var panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = Length.Percent(62);
            panel.style.right = 0;
            panel.style.top = 0;
            panel.style.bottom = 0;
            panel.style.backgroundColor = ExpeditionUiArt.Ink;
            panel.style.borderLeftWidth = 3;
            panel.style.borderLeftColor = ExpeditionUiArt.Brass;
            panel.style.color = ExpeditionUiArt.Ivory;
            panel.style.fontSize = 13;
            panel.style.paddingLeft = 10;
            panel.style.paddingRight = 10;
            panel.style.paddingBottom = 8;
            root.Add(panel);

            AddHeading(panel, "Inventario");
            var inventoryGrid = new VisualElement();
            inventoryGrid.style.flexDirection = FlexDirection.Row;
            inventoryGrid.style.flexWrap = Wrap.Wrap;
            panel.Add(inventoryGrid);
            balances = new Label[resources.Length];
            for (int i = 0; i < resources.Length; i++)
            {
                balances[i] = new Label();
                balances[i].style.color = resources[i].PickupColor;
                balances[i].style.width = Length.Percent(50);
                balances[i].style.marginLeft = 0;
                balances[i].style.marginRight = 0;
                balances[i].style.whiteSpace = WhiteSpace.Normal;
                inventoryGrid.Add(balances[i]);
            }

            AddHeading(panel, "Submarino");
            stats = new Label();
            stats.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(stats);
            impact = new Label();
            panel.Add(impact);

            AddHeading(panel, "Mejoras");
            feedback = new Label { name = "purchase-feedback" };
            feedback.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(feedback);
            var offers = new ScrollView { name = "upgrade-offers" };
            offers.style.flexGrow = 1;
            panel.Add(offers);
            if (floor.TryGetContents("oil", out var fuel))
                foreach (var material in resources)
                {
                    if (!material.CanRefine) continue;
                    var metal = material;
                    offers.Add(new Button(() =>
                    {
                        feedback.text = inventory.TryRefine(metal, fuel.Resource)
                            ? $"{metal.DisplayName} refinado." : "Falta metal crudo o petróleo.";
                        RefreshPanel();
                    }) { text = $"Refinar {metal.DisplayName} (1 petróleo)" });
                }
            upgradeTitles = new Label[upgrades.Length];
            upgradeCosts = new Label[upgrades.Length];
            purchaseButtons = new Button[upgrades.Length];
            for (int i = 0; i < upgrades.Length; i++)
            {
                var upgrade = upgrades[i];
                upgradeTitles[i] = new Label();
                upgradeTitles[i].style.marginTop = 6;
                offers.Add(upgradeTitles[i]);
                upgradeCosts[i] = new Label();
                upgradeCosts[i].style.whiteSpace = WhiteSpace.Normal;
                offers.Add(upgradeCosts[i]);
                purchaseButtons[i] = new Button(() => Purchase(upgrade)) { name = $"purchase-{i}" };
                purchaseButtons[i].style.height = 26;
                purchaseButtons[i].style.backgroundColor = ExpeditionUiArt.Ink;
                purchaseButtons[i].style.color = ExpeditionUiArt.Brass;
                offers.Add(purchaseButtons[i]);
            }
        }

        private static void AddHeading(VisualElement panel, string title)
        {
            var heading = new Label(title);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 6;
            panel.Add(heading);
        }

        private void Purchase(UpgradeDefinition upgrade)
        {
            feedback.text = player.TryPurchase(upgrade)
                ? $"{upgrade.DisplayName}: compra exitosa."
                : $"{upgrade.DisplayName}: compra rechazada.";
            RefreshPanel();
        }

        private void Update() => RefreshPanel();

        private void RefreshPanel()
        {
            for (int i = 0; i < resources.Length; i++)
            {
                var resource = resources[i];
                balances[i].text = $"{resource.DisplayName}: {inventory.GetQuantity(resource)}";
                if (resource.CanRefine)
                    balances[i].text += $" crudo / {inventory.GetQuantity(resource, true)} ref.";
            }

            stats.text = $"Salud {health.CurrentHealth}/{health.MaxHealth} · Daño {combat.Damage}\n" +
                $"Cadencia {combat.ShotsPerSecond:0.##}/s · Movimiento {movement.MaxSpeed:0.##}\n" +
                $"Proyectiles {combat.ProjectilesPerShot}/ráfaga · Velocidad {combat.ProjectileSpeed:0.##}";
            impact.text = $"Impacto acumulado: {totalImpact}";

            var costs = new List<string>();
            for (int i = 0; i < upgrades.Length; i++)
            {
                var upgrade = upgrades[i];
                int level = player.GetLevel(upgrade);
                var tier = upgrade.GetTier(level);
                upgradeTitles[i].text = $"{upgrade.DisplayName} ({level}/{upgrade.MaxLevel})";
                upgradeCosts[i].style.display = tier == null ? DisplayStyle.None : DisplayStyle.Flex;
                purchaseButtons[i].style.display = tier == null ? DisplayStyle.None : DisplayStyle.Flex;
                if (tier == null)
                    continue;

                costs.Clear();
                long purchaseImpact = 0;
                foreach (var cost in tier.Cost)
                {
                    string name = cost.Resource != null ? cost.DisplayName : "Material sin asignar";
                    costs.Add($"{name} {cost.Quantity}/{inventory.GetQuantity(cost.Resource, cost.IsRefined)}");
                    purchaseImpact += cost.Impact;
                }

                string price = costs.Count > 0 ? string.Join(", ", costs) : "gratis";
                upgradeCosts[i].text = $"Costo/disponible: {price} · Impacto +{purchaseImpact}";
                purchaseButtons[i].text = $"Comprar (+{tier.Increase:0.##})";
            }
        }
    }
}
