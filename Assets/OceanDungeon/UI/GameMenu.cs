using ODS14.Gameplay;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace OceanDungeon.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenu : MonoBehaviour
    {
        public enum SceneMode { MainMenu, Gameplay }
        private enum Page { None, Main, Crew, Pause, Settings, Controls, Credits, ConfirmMenu, ConfirmRestart, ConfirmQuit, Victory, Defeat }

        [Header("Scene configuration")]
        [SerializeField] private SceneMode mode = SceneMode.MainMenu;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string gameplayScene = "WorldTest";
        [TextArea(3, 8)] [SerializeField] private string controls = "WASD / Flechas: mover\nToca las puertas para cambiar de cuarto.\nBusca la salida para bajar de piso.\nESC: pausa.";
        [TextArea(2, 6)] [SerializeField] private string credits = "Game Jam - ODS 14: Vida submarina\nEquipo de desarrollo";
        [Header("Optional: suspend input scripts while paused")]
        [SerializeField] private Behaviour[] disableWhilePaused;
        private readonly List<Behaviour> disabled = new List<Behaviour>();
        private Canvas canvas;
        private RectTransform overlay, panel;
        private Image panelFrame;
        private VerticalLayoutGroup layout;
        private Text status;
        private RawImage animatedCover;
        private CanvasGroup coverButtons;
        private Button firstCoverButton;
        private Texture2D buttonReflection;
        private int coverTick;
        private float coverFrameTime, coverFade;
        private bool coverPresented;
        private Font font;
        private Page page, returnPage;
        private bool ownsPause, loading, ready;
        private float previousTimeScale;
        private const string VolumeKey = "OceanDungeon.Volume";
        private const string FullscreenKey = "OceanDungeon.Fullscreen";
        private const int CoverLastFrame = 63;
        private const int CoverIdleStart = 48;
        private const float CoverFrameDuration = 1f / 12f;
        private const float CoverFadeDuration = .85f;

        private void Start()
        {
            if (mode == SceneMode.MainMenu) Time.timeScale = 1f;
            ApplySavedSettings();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            ready = true;
            Show(mode == SceneMode.MainMenu ? Page.Main : Page.None);
        }

        private void Update()
        {
            if (page == Page.Crew && status != null)
                status.text = Gamepad.all.Count == 0 ? "Conecta un mando para jugar en cooperativo" : "";
            AnimateCover();
            if (!ready || loading || !EscapePressed()) return;
            switch (page)
            {
                case Page.None: if (mode == SceneMode.Gameplay) Pause(); break;
                case Page.Pause: Resume(); break;
                case Page.Crew: case Page.Settings: case Page.Controls: case Page.Credits:
                case Page.ConfirmMenu: case Page.ConfirmRestart: case Page.ConfirmQuit: Show(returnPage); break;
            }
        }

        private void AnimateCover()
        {
            if (mode != SceneMode.MainMenu) return;
            // The first Update can include the scene load. Give the first frame a full interval.
            if (!coverPresented)
            {
                coverPresented = true;
                return;
            }
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, CoverFrameDuration);
            if (animatedCover != null)
            {
                coverFrameTime += elapsed;
                if (coverFrameTime >= CoverFrameDuration)
                {
                    coverFrameTime -= CoverFrameDuration;
                    int idlePeriod = 2 * (CoverLastFrame - CoverIdleStart);
                    coverTick = coverTick == CoverLastFrame + idlePeriod - 1 ? CoverLastFrame : coverTick + 1;
                    int frame = CoverFrame(coverTick);
                    animatedCover.uvRect = new Rect(frame % 8 / 8f, (7 - frame / 8) / 8f, .125f, .125f);
                }
            }
            if (coverButtons == null || coverButtons.interactable ||
                (animatedCover != null && coverTick < CoverLastFrame)) return;

            coverFade = Mathf.Min(CoverFadeDuration, coverFade + elapsed);
            coverButtons.alpha = Mathf.SmoothStep(0f, 1f, coverFade / CoverFadeDuration);
            if (coverFade < CoverFadeDuration) return;
            coverButtons.interactable = coverButtons.blocksRaycasts = true;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstCoverButton.gameObject);
        }

        private static int CoverFrame(int tick)
        {
            if (tick <= CoverLastFrame) return tick;
            int span = CoverLastFrame - CoverIdleStart;
            int offset = (tick - CoverLastFrame) % (span * 2);
            return CoverIdleStart + Mathf.Abs(span - offset);
        }

        private bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            foreach (var pad in Gamepad.all) if (pad.startButton.wasPressedThisFrame ||
                (page != Page.None && pad.buttonEast.wasPressedThisFrame)) return true;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }

        private static void EnsureEventSystem()
        {
            EventSystem system = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (system == null) system = new GameObject("MenuEventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var modern = system.GetComponent<InputSystemUIInputModule>();
            if (modern == null) modern = system.gameObject.AddComponent<InputSystemUIInputModule>();
            foreach (var module in system.GetComponents<BaseInputModule>())
                if (module != modern) module.enabled = false;
            modern.enabled = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            var legacy = system.GetComponent<StandaloneInputModule>();
            if (legacy == null) legacy = system.gameObject.AddComponent<StandaloneInputModule>();
            foreach (var module in system.GetComponents<BaseInputModule>())
                if (module != legacy) module.enabled = false;
            legacy.enabled = true;
#endif
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform r, float padding = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * padding; r.offsetMax = -Vector2.one * padding;
        }

        private void BuildCanvas()
        {
            var root = Rect("GeneratedMenuCanvas", transform);
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<GraphicRaycaster>();
            overlay = Rect("Overlay", root);
            Stretch(overlay);
            overlay.gameObject.AddComponent<Image>().color = mode == SceneMode.MainMenu
                ? new Color(.12f, .12f, .12f, 1f) : new Color(0, 0, 0, .85f);
            if (mode == SceneMode.MainMenu && Resources.Load<Texture2D>("InterfaceArt/Cover") is { } cover &&
                cover.width == 2560 && cover.height == 1440)
            {
                var backdrop = Rect("Main Menu Background", overlay);
                animatedCover = backdrop.gameObject.AddComponent<RawImage>();
                animatedCover.texture = cover;
                animatedCover.uvRect = new Rect(0f, .875f, .125f, .125f);
                animatedCover.raycastTarget = false;
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = 16f / 9f;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            panel = Rect("Panel", overlay);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(480, 590);
            panelFrame = panel.gameObject.AddComponent<Image>();
            panelFrame.sprite = ExpeditionUiArt.PlateSprite;
            panelFrame.type = Image.Type.Sliced;
            panelFrame.raycastTarget = false;
            layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(34, 34, 30, 30);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private Text MakeText(string value, Transform parent, int size, Color color)
        {
            var r = Rect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false; t.text = value;
            return t;
        }

        private static void Height(Component c, float height)
        {
            var e = c.gameObject.AddComponent<LayoutElement>();
            e.minHeight = e.preferredHeight = height; e.flexibleHeight = 0;
        }

        private Text Label(string value, int size = 22, float height = 44)
        {
            var t = MakeText(value, panel, size, size >= 30 ? ExpeditionUiArt.Brass : ExpeditionUiArt.Ivory);
            Height(t, height); return t;
        }

        private Button AddButton(string title, Action click)
        {
            var r = Rect(title, panel);
            var image = r.gameObject.AddComponent<Image>(); image.color = Color.white;
            var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            {
                var colors = button.colors;
                colors.normalColor = ExpeditionUiArt.Ink;
                colors.highlightedColor = colors.selectedColor = new Color(.38f, .33f, .21f);
                colors.pressedColor = new Color(.06f, .19f, .24f);
                button.colors = colors;
            }
            var marker = Rect("Latón", r);
            marker.anchorMin = new Vector2(0, .16f);
            marker.anchorMax = new Vector2(0, .84f);
            marker.offsetMin = new Vector2(5, 0);
            marker.offsetMax = new Vector2(8, 0);
            var inlay = marker.gameObject.AddComponent<Image>();
            inlay.color = ExpeditionUiArt.Brass;
            inlay.raycastTarget = false;
            button.onClick.AddListener(() => { if (!loading) click(); });
            Height(button, page == Page.Crew ? 38 : 49);
            var label = MakeText(title, r, 22, ExpeditionUiArt.Ivory);
            Stretch(label.rectTransform, 5);
            return button;
        }

        private Button AddCoverButton(RectTransform row, string title, Action click, bool primary = false, bool allowWhileLoading = false)
        {
            var rect = Rect(title, row);
            var metrics = rect.gameObject.AddComponent<LayoutElement>();
            metrics.preferredWidth = primary ? 218 : 156;
            var face = rect.gameObject.AddComponent<Image>();
            var edge = rect.gameObject.AddComponent<Outline>();
            edge.effectColor = primary ? ExpeditionUiArt.Brass : new Color(.34f, .51f, .53f);
            edge.effectDistance = new Vector2(2, -2);
            var glow = rect.gameObject.AddComponent<Shadow>();
            glow.effectColor = primary ? new Color(.95f, .67f, .31f, .50f) : new Color(.25f, .63f, .70f, .34f);
            glow.effectDistance = new Vector2(0f, -3f);
            var gloss = Rect("Reflejo", rect);
            gloss.anchorMin = new Vector2(0f, .38f);
            gloss.anchorMax = Vector2.one;
            gloss.offsetMin = new Vector2(2f, 0f);
            gloss.offsetMax = new Vector2(-2f, -2f);
            var reflection = gloss.gameObject.AddComponent<RawImage>();
            if (buttonReflection == null) buttonReflection = CreateButtonReflection();
            reflection.texture = buttonReflection;
            reflection.color = primary ? new Color(1f, .84f, .56f, .45f) : new Color(.70f, .93f, 1f, .30f);
            reflection.raycastTarget = false;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.normalColor = primary ? new Color(.35f, .23f, .13f, .98f) : new Color(.035f, .10f, .13f, .96f);
            colors.highlightedColor = colors.selectedColor = primary ? new Color(.55f, .36f, .19f) : new Color(.15f, .29f, .32f);
            colors.pressedColor = ExpeditionUiArt.Ink;
            button.colors = colors;
            button.onClick.AddListener(() => { if (!loading || allowWhileLoading) click(); });
            var label = MakeText(title, rect, primary ? 21 : 18, ExpeditionUiArt.Ivory);
            label.fontStyle = FontStyle.Bold;
            Stretch(label.rectTransform, 4f);
            return button;
        }

        private static Texture2D CreateButtonReflection()
        {
            const int height = 24;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < height; y++)
                texture.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Pow(y / (height - 1f), 2f)));
            texture.Apply(false, true);
            return texture;
        }

        private Button BuildCoverButtons()
        {
            var row = Rect("Acciones de portada", panel);
            coverButtons = row.gameObject.AddComponent<CanvasGroup>();
            coverFade = 0f;
            coverButtons.alpha = 0f;
            coverButtons.interactable = coverButtons.blocksRaycasts = false;
            Height(row, 48);
            var buttons = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            buttons.spacing = 12f;
            buttons.childAlignment = TextAnchor.MiddleCenter;
            buttons.childControlWidth = buttons.childControlHeight = true;
            buttons.childForceExpandWidth = false;
            if (page == Page.Crew)
            {
                var solo = AddCoverButton(row, "Individual", () => LaunchCrew(false), true);
                AddCoverButton(row, "Cooperativo", () => LaunchCrew(true), true);
                AddCoverButton(row, "Volver", () => Show(Page.Main));
                return solo;
            }
            var first = AddCoverButton(row, "Iniciar partida", () => Open(Page.Crew), true);
            AddCoverButton(row, "Cómo jugar", () => Open(Page.Controls));
            AddCoverButton(row, "Configuración", () => Open(Page.Settings));
            AddCoverButton(row, "Créditos", () => Open(Page.Credits));
            AddCoverButton(row, "Salir", () => Open(Page.ConfirmQuit));
            return first;
        }

        private void VolumeSlider()
        {
            var label = Label("Volumen general: " + Mathf.RoundToInt(AudioListener.volume * 100) + "%");
            var r = Rect("Volume", panel); Height(r, 38);
            var slider = r.gameObject.AddComponent<Slider>();
            var track = Rect("Track", r); track.anchorMin = new Vector2(0, .35f); track.anchorMax = new Vector2(1, .65f);
            track.offsetMin = track.offsetMax = Vector2.zero; track.gameObject.AddComponent<Image>().color = ExpeditionUiArt.Ink;
            var handleArea = Rect("Handle area", r); Stretch(handleArea); handleArea.offsetMin = new Vector2(12, 0); handleArea.offsetMax = new Vector2(-12, 0);
            var handle = Rect("Handle", handleArea); handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(24, 0);
            var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = ExpeditionUiArt.Brass;
            slider.handleRect = handle; slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0; slider.maxValue = 1;
            slider.SetValueWithoutNotify(AudioListener.volume);
            slider.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat(VolumeKey, v); label.text = "Volumen general: " + Mathf.RoundToInt(v * 100) + "%"; });
        }

        private static void ApplySavedSettings()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            if (PlayerPrefs.HasKey(FullscreenKey)) Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        }

        private void Open(Page target)
        {
            returnPage = page;
            Show(target);
        }

        private void Show(Page target)
        {
            if (!ready) return;
            if (page == Page.Settings) PlayerPrefs.Save();
            page = target;
            coverButtons = null;
            firstCoverButton = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            for (int i = panel.childCount - 1; i >= 0; i--)
            {
                var child = panel.GetChild(i).gameObject;
                child.SetActive(false); Destroy(child);
            }
            overlay.gameObject.SetActive(target != Page.None);
            if (target == Page.None) return;
            bool coverPage = target is Page.Main or Page.Crew;
            panelFrame.enabled = !coverPage;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, coverPage ? 0f : .5f);
            panel.anchoredPosition = coverPage ? new Vector2(0, 66) : Vector2.zero;
            panel.sizeDelta = coverPage ? new Vector2(980, 88) : new Vector2(480, 590);
            layout.padding = coverPage ? new RectOffset(0, 0, 0, 0) : new RectOffset(34, 34, 30, 30);
            Button first = null;
            switch (target)
            {
                case Page.Main:
                case Page.Crew:
                    firstCoverButton = BuildCoverButtons();
                    break;
                case Page.Pause:
                    Label("PAUSA", 34, 60);
                    first = AddButton("Continuar", Resume);
                    AddButton("Reiniciar partida", () => Open(Page.ConfirmRestart));
                    AddButton("Configuración", () => Open(Page.Settings));
                    AddButton("Volver al menú", () => Open(Page.ConfirmMenu)); break;
                case Page.Settings:
                    Label("CONFIGURACIÓN", 32, 60); VolumeSlider();
                    bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
                    var full = AddButton("Pantalla completa: " + (fullscreen ? "SI" : "NO"), () => {
                        bool next = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 0;
                        Screen.fullScreen = next; PlayerPrefs.SetInt(FullscreenKey, next ? 1 : 0); PlayerPrefs.Save(); Show(Page.Settings);
                    });
                    first = full; AddButton("Volver", () => Show(returnPage)); break;
                case Page.Controls:
                    Label("CÓMO JUGAR", 32, 60); Label(controls + "\nE · interactuar    Tab · carga\nMando: sticks · mover / apuntar   RT · disparar\nA · interactuar   Y · carga   Start · pausa", 20, 240); first = AddButton("Volver", () => Show(returnPage)); break;
                case Page.Credits:
                    Label("CRÉDITOS", 32, 60); Label(credits, 22, 230); first = AddButton("Volver", () => Show(returnPage)); break;
                case Page.ConfirmMenu:
                case Page.ConfirmRestart:
                case Page.ConfirmQuit:
                    Label(target == Page.ConfirmQuit ? "Cerrar el juego?" : "Perderas la partida actual. Continuar?", 26, 100);
                    first = AddButton("Cancelar", () => Show(returnPage));
                    AddButton("Confirmar", () => { if (target == Page.ConfirmQuit) Quit(); else Load(target == Page.ConfirmMenu ? mainMenuScene : SceneManager.GetActiveScene().name); }); break;
                case Page.Victory: case Page.Defeat:
                    Label(target == Page.Victory ? "EXPEDICIÓN COMPLETADA" : "SEÑAL PERDIDA", 32, 85);
                    first = AddButton("Nueva partida", () => Load(SceneManager.GetActiveScene().name));
                    AddButton("Menú principal", () => Load(mainMenuScene)); break;
            }
            status = Label("", 17, coverPage ? 24 : 55);
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        public void Pause()
        {
            if (!ready || loading || mode != SceneMode.Gameplay || page != Page.None) return;
            Freeze(); Show(Page.Pause);
        }

        public void Resume()
        {
            if (!ready || loading || page != Page.Pause) return;
            Unfreeze(); Show(Page.None);
        }

        private void Freeze()
        {
            if (ownsPause) return;
            previousTimeScale = Time.timeScale; ownsPause = true; Time.timeScale = 0f;
            if (disableWhilePaused == null) return;
            foreach (var b in disableWhilePaused)
            {
                if (b == null || b == this || b is EventSystem || b is BaseInputModule || !b.enabled) continue;
                b.enabled = false; disabled.Add(b);
            }
        }

        private void Unfreeze()
        {
            if (!ownsPause) return;
            Time.timeScale = previousTimeScale; ownsPause = false;
            foreach (var b in disabled) if (b != null) b.enabled = true;
            disabled.Clear();
        }

        public void ShowGameOver() { EndRun(Page.Defeat); }
        public void ShowVictory() { EndRun(Page.Victory); }
        private void EndRun(Page result)
        {
            if (!ready || loading || mode != SceneMode.Gameplay || page == Page.Defeat || page == Page.Victory) return;
            Freeze(); Show(result);
        }

        private void LaunchCrew(bool cooperative)
        {
            var pads = Gamepad.all;
            if (cooperative && pads.Count == 0) return;
            int first = cooperative && pads.Count >= 2 ? pads[0].deviceId : -1;
            int second = cooperative ? pads[first >= 0 ? 1 : 0].deviceId : -1;
            CrewSetup.Select(first, second);
            StartPrologue();
        }

        private void StartPrologue()
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(gameplayScene))
            {
                Load(gameplayScene);
                return;
            }

            loading = true;
            panel.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            var prologue = Rect("Prólogo de Brigada 14", overlay);
            Stretch(prologue);
            var playback = prologue.gameObject.AddComponent<ProloguePlayback>();
            var skipRow = Rect("Omitir prólogo", prologue);
            skipRow.anchorMin = skipRow.anchorMax = new Vector2(1f, 1f);
            skipRow.pivot = new Vector2(1f, 1f);
            skipRow.anchoredPosition = new Vector2(-24f, -24f);
            skipRow.sizeDelta = new Vector2(170f, 48f);
            var skip = AddCoverButton(skipRow, "Omitir", playback.Skip, allowWhileLoading: true);
            Stretch(skip.GetComponent<RectTransform>());
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(skip.gameObject);
            skipRow.SetAsLastSibling();
            playback.Play(() =>
            {
                loading = false;
                Load(gameplayScene);
                if (loading) return;
                Destroy(prologue.gameObject);
                panel.gameObject.SetActive(true);
            });
            skipRow.SetAsLastSibling();
        }

        private void Load(string sceneName)
        {
            if (loading) return;
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Error("Escena no disponible: " + sceneName + ". Revisa Build Profiles."); return;
            }
            PlayerPrefs.Save(); loading = true;
            if (status != null) status.text = "Cargando...";
            try
            {
                // Leave the overlay paused until scene destruction; then restore time for the new run.
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (operation == null) { loading = false; Error("No se pudo cargar la escena."); }
            }
            catch (Exception ex) { loading = false; Error(ex.Message); }
        }

        private void Error(string message)
        {
            if (status != null) status.text = message;
            Debug.LogError(message, this);
        }

        private void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationQuit() { PlayerPrefs.Save(); }
        private void OnDestroy()
        {
            if (buttonReflection != null) Destroy(buttonReflection);
            if (loading) { ownsPause = false; disabled.Clear(); Time.timeScale = 1f; }
            else Unfreeze();
        }
    }
}
