using System;
using System.Linq;
using OceanDungeon.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    internal sealed class CrewWorkshop : MonoBehaviour
    {
        private sealed class Console
        {
            internal LocalPilot Pilot;
            internal ResourceInventory Stock;
            internal PlayerUpgrades Upgrades;
            internal SubmarineVisual Portrait;
            internal PlayerCombat Gun;
            internal int Cursor;
            internal bool Ready;
            internal float NextMove;
            internal string Feedback;
        }

        private Console[] seats;
        private ResourceDefinition[] metals, catalog;
        private ResourceDefinition fuel;
        private UpgradeDefinition[] offers;
        private GameMenu menu;
        private bool restoreMenu;
        private float before;
        private int nextFloor;
        private Action resume;
        private GUIStyle choiceLabel, heading, smallHeading;
        private Sprite backdrop;
        private int Last => metals.Length + offers.Length;

        internal void Configure(LocalPilot first, LocalPilot second, GameMenu gameMenu,
            ResourceDefinition[] materials, ResourceDefinition oil, UpgradeDefinition[] upgrades)
        {
            menu = gameMenu;
            catalog = materials;
            metals = materials.Where(m => m.CanRefine).ToArray();
            offers = upgrades.Where(u => u != null).ToArray();
            fuel = oil;
            seats = new[] { first, second }.Where(p => p != null).Select(p => new Console {
                Pilot = p, Stock = p.GetComponent<ResourceInventory>(), Upgrades = p.GetComponent<PlayerUpgrades>(),
                Portrait = p.GetComponentInChildren<SubmarineVisual>(), Gun = p.GetComponent<PlayerCombat>()
            }).ToArray();
        }
        internal bool Open(int floor, Action continuation)
        {
            if (resume != null) return true;
            before = Time.timeScale;
            Time.timeScale = 0;
            restoreMenu = menu != null && menu.enabled;
            if (restoreMenu) menu.enabled = false;
            resume = continuation;
            nextFloor = floor + 1;
            backdrop = GetComponent<SurfaceRoomArt>()?.WorkshopBackdrop;
            foreach (var seat in seats)
            {
                if (!seat.Pilot.Health.IsAlive) seat.Pilot.Health.Revive();
                seat.Ready = false;
                seat.Cursor = 0;
                seat.Feedback = "";
                seat.NextMove = Time.unscaledTime + .2f;
            }
            return true;
        }
        private void OnDestroy() { if (resume != null) Close(); }
        private void Close()
        {
            resume = null;
            Time.timeScale = before;
            if (restoreMenu && menu != null) menu.enabled = true;
            foreach (var seat in seats)
                if (seat.Gun != null)
                    seat.Gun.SuppressUntilRelease();
        }
        private void Activate(Console seat, int index)
        {
            if (index == Last) seat.Ready = !seat.Ready;
            else if (!seat.Ready)
            {
                bool ok = index < metals.Length ? seat.Stock.TryRefine(metals[index], fuel) :
                    seat.Upgrades.TryPurchase(offers[index - metals.Length]);
                seat.Feedback = ok ? (index < metals.Length ? "Refinado" : "Instalado") : "Compra no disponible";
            }
        }
        private void Update()
        {
            if (resume == null) return;
            foreach (var seat in seats)
            {
                var pad = seat.Pilot.Pad;
                if (pad == null) continue;
                if (pad.buttonEast.wasPressedThisFrame) seat.Ready = false;
                Vector2 direction = pad.dpad.ReadValue() + pad.leftStick.ReadValue();
                int delta = Mathf.Abs(direction.y) > .5f ? (direction.y > 0 ? -2 : 2) :
                    Mathf.Abs(direction.x) > .5f ? (direction.x > 0 ? 1 : -1) : 0;
                if (delta == 0) seat.NextMove = 0;
                else if (Time.unscaledTime >= seat.NextMove)
                {
                    seat.Cursor = Mathf.Clamp(seat.Cursor + delta, 0, Last);
                    seat.NextMove = Time.unscaledTime + .19f;
                }
                if (pad.buttonSouth.wasPressedThisFrame) Activate(seat, seat.Cursor);
            }
            foreach (var seat in seats) if (!seat.Ready) return;
            var callback = resume;
            Close();
            callback();
        }
        private void OnGUI()
        {
            if (resume == null) return;
            var menuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            choiceLabel ??= new GUIStyle(GUI.skin.label) { font = menuFont, alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = true };
            heading ??= new GUIStyle(GUI.skin.label) { font = menuFont, fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            smallHeading ??= new GUIStyle(heading) { fontSize = 13, alignment = TextAnchor.MiddleRight };
            if (backdrop != null)
            {
                ExpeditionUiArt.Fill(new Rect(0,0,Screen.width,Screen.height), ExpeditionUiArt.Ink);
                ExpeditionUiArt.DrawSprite(new Rect(0,0,Screen.width,Screen.height),backdrop);
            }
            float panelWidth = seats.Length == 2 ? 1000f : 510f;
            float scale = Mathf.Min(Screen.width / (panelWidth * 1.07f), Screen.height / 550f);
            var original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - panelWidth*scale)/2,
                (Screen.height - 530*scale)/2), Quaternion.identity, new Vector3(scale,scale,1));
            ExpeditionUiArt.Plate(new Rect(0,0,panelWidth,530));
            GUI.Label(new Rect(28,16,panelWidth - 210,26), $"TALLER  /  PISO {nextFloor:00}", heading);
            int readyCount = 0;
            foreach (var seat in seats) if (seat.Ready) readyCount++;
            GUI.Label(new Rect(panelWidth-185,16,155,26), $"{readyCount}/{seats.Length} LISTOS", smallHeading);
            for (int i=0;i<seats.Length;i++)
            {
                var seat = seats[i];
                GUI.BeginGroup(new Rect(16+i*490,45,478,475));
                ExpeditionUiArt.Plate(new Rect(0,0,478,475));
                var hp = seat.Pilot.Health;
                var gun = seat.Gun;
                GUI.contentColor = i == 1 ? ExpeditionUiArt.Brass : Color.white;
                GUI.Label(new Rect(23,17,430,24), $"JUGADOR {i+1}    /    {(seat.Pilot.UsingPad ? "MANDO" : "TECLADO")}", heading);
                GUI.contentColor = Color.white;
                var portrait = seat.Portrait;
                if (portrait?.WorkshopPortrait != null)
                {
                    Color originalColor = GUI.color;
                    GUI.color = portrait.GetComponent<SpriteRenderer>().color;
                    ExpeditionUiArt.DrawSprite(new Rect(14,40,90,42),portrait.WorkshopPortrait);
                    GUI.color = originalColor;
                }
                GUI.Label(new Rect(115,45,355,30), $"Salud {hp.CurrentHealth}/{hp.MaxHealth}    ·    {gun.ShotsPerSecond:0.#}/s    ·    ×{gun.ProjectilesPerShot}");
                int slot = 0;
                foreach (var resource in catalog)
                    for (int r=0;r<(resource.CanRefine ? 2 : 1);r++)
                    {
                        var icons = GatheringArt.Material(r == 1 ? resource.RefinedSheet : resource.PickupSheet);
                        float x = 15+slot++*63;
                        if (icons.Length > 0) ExpeditionUiArt.DrawSprite(new Rect(x,86,27,24),icons[0]);
                        GUI.Label(new Rect(x+28,88,32,20),seat.Stock.GetQuantity(resource,r == 1).ToString());
                    }
                GUI.Label(new Rect(14,120,455,24),"REFINERÍA    ·    1 crudo + 1 petróleo → 1 refinado");
                for (int n=0;n<metals.Length;n++)
                    Choice(seat,n,new Rect(14+n*225,150,218,36),metals[n].DisplayName);
                GUI.Label(new Rect(14,196,455,24),"MEJORAS");
                for (int n=0;n<offers.Length;n++)
                {
                    var offer=offers[n];
                    int level=seat.Upgrades.GetLevel(offer);
                    var tier=offer.GetTier(level);
                    string details=tier == null ? "Máximo" : string.Join(" · ",tier.Cost.Select(c=>$"{c.Quantity} {c.DisplayName}"));
                    Choice(seat,n+metals.Length,new Rect(14+n%2*225,222+n/2*41,218,39),
                        tier == null ? $"{offer.DisplayName} {level}/{offer.MaxLevel}\nMáximo" :
                        $"{offer.DisplayName} {level}/{offer.MaxLevel}   +{tier.Increase:0.#}\n{details}");
                }
                GUI.Label(new Rect(15,390,450,23),seat.Feedback);
                Choice(seat,Last,new Rect(14,422,445,38),seat.Ready ? "✓ LISTO   ·   Cancelar" : "CONFIRMAR LISTO");
                GUI.EndGroup();
            }
            GUI.matrix = original;
        }
        private void Choice(Console seat,int index,Rect rect,string title)
        {
            bool selected = seat.Pilot.UsingPad ? seat.Cursor == index : rect.Contains(Event.current.mousePosition);
            Color rim = selected || (seat.Ready && index == Last) ? ExpeditionUiArt.Brass : new Color32(78,105,108,255);
            ExpeditionUiArt.Fill(new Rect(rect.x, rect.y + 3, rect.width, rect.height), new Color(.25f, .63f, .70f, .34f));
            ExpeditionUiArt.Fill(rect, rim);
            var face = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4);
            ExpeditionUiArt.Fill(face, selected ? new Color(.15f, .29f, .32f) : new Color(.035f, .10f, .13f, .96f));
            ExpeditionUiArt.Fill(new Rect(face.x, face.y, face.width, face.height * .4f), new Color(.70f, .93f, 1f, .09f));
            GUI.Label(rect,title,choiceLabel);
            if (!seat.Pilot.UsingPad && GUI.Button(rect,GUIContent.none,GUIStyle.none)) Activate(seat,index);
        }
    }
}
