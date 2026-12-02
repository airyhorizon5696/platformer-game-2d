using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Construit par code : 1 Canvas "menu" (4 boutons) + 4 Canvas "pages" (texte + bouton retour).
/// Les boutons sont des CLONES de ton bouton existant : même image, même cadrage,
/// même police, mêmes sons / animations.
/// Mets ce script sur un objet vide et glisse ton bouton dans "Start Button".
/// </summary>
public class MenuCanvasBuilder : MonoBehaviour
{
    [Header("Ton bouton existant")]
    [SerializeField] private Button startButton;

    [Tooltip("Bouton dont on copie le look (image, cadrage, police, sons). Si vide, on copie Start Button.")]
    [SerializeField] private Button styleTemplate;

    [Tooltip("Coche si ton bouton modèle a des actions dans son OnClick (ex. changer de scène) que tu ne veux PAS copier. " +
             "Attention : si tes sons sont branchés dans ce OnClick, ils seront coupés aussi (utilise alors Click Sound).")]
    [SerializeField] private bool disablePersistentOnClick = false;

    [Tooltip("Optionnel : son joué au clic si tes sons ne sont pas déjà dans le bouton.")]
    [SerializeField] private AudioClip clickSound;

    [Header("Contenu (modifiable dans l'Inspector)")]
    [SerializeField] private string menuTitle = "MENU";
    [SerializeField] private string[] buttonLabels = { "Option 1", "Option 2", "Option 3", "Option 4" };
    [SerializeField, TextArea(3, 10)] private string[] pageTexts =
    {
        "Texte de la page 1",
        "Texte de la page 2",
        "Texte de la page 3",
        "Texte de la page 4"
    };
    [SerializeField] private string backLabel = "Retour";

    [Header("Style")]
    [SerializeField] private Color panelColor = new Color(0.02f, 0.02f, 0.03f, 1f); // presque noir, opaque
    [SerializeField] private float titleFontSize = 80f;
    [SerializeField] private float pageFontSize = 48f;
    [SerializeField] private float buttonGap = 30f;

    private const int Count = 4;

    private Button template;
    private TMP_FontAsset font;
    private Material fontMaterial;
    private Color textColor = Color.white;
    private Vector2 buttonSize = new Vector2(600, 90);
    private Vector2 refRes = new Vector2(1920, 1080);
    private CanvasScaler sourceScaler;
    private AudioSource audioSource;

    private GameObject menuCanvas;
    private readonly GameObject[] pageCanvases = new GameObject[Count];

    private void Awake()
    {
        template = styleTemplate != null ? styleTemplate : startButton;
        if (template == null)
        {
            Debug.LogError("MenuCanvasBuilder : assigne au moins Start Button.", this);
            return;
        }

        ReadStyleFromTemplate();
        EnsureEventSystem();

        if (clickSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        BuildMenu();
        BuildPages();

        if (startButton != null)
            startButton.onClick.AddListener(OpenMenu);
    }

    private void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OpenMenu);
    }

    // ---------- Style copié depuis ton bouton ----------

    private void ReadStyleFromTemplate()
    {
        var label = template.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            font = label.font;
            fontMaterial = label.fontSharedMaterial;
            textColor = label.color;
        }

        var rt = (RectTransform)template.transform;
        if (rt.rect.size.x > 1f && rt.rect.size.y > 1f)
            buttonSize = rt.rect.size;

        sourceScaler = template.GetComponentInParent<CanvasScaler>();
        if (sourceScaler != null && sourceScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            refRes = sourceScaler.referenceResolution;
    }

    // ---------- Navigation ----------

    private void OpenMenu()
    {
        CloseAllPages();
        menuCanvas.SetActive(true);
    }

    private void OpenPage(int index)
    {
        menuCanvas.SetActive(false);
        CloseAllPages();
        pageCanvases[index].SetActive(true);
    }

    private void BackToMenu()
    {
        CloseAllPages();
        menuCanvas.SetActive(true);
    }

    private void CloseAllPages()
    {
        foreach (var p in pageCanvases)
            if (p != null) p.SetActive(false);
    }

    private void PlayClick()
    {
        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);
    }

    // ---------- Construction ----------

    private void BuildMenu()
    {
        menuCanvas = CreateCanvas("Canvas_Menu", 100);
        CreateBackground(menuCanvas.transform);

        float spacing = buttonSize.y + buttonGap;

        CreateText(menuCanvas.transform, menuTitle, titleFontSize,
            new Vector2(0, spacing * 2.5f + 40f), new Vector2(refRes.x * 0.7f, 140));

        for (int i = 0; i < Count; i++)
        {
            int index = i; // capture pour la lambda
            string label = i < buttonLabels.Length ? buttonLabels[i] : "Option " + (i + 1);
            float y = (1.5f - i) * spacing;
            Button b = CreateButton(menuCanvas.transform, label, new Vector2(0, y));
            b.onClick.AddListener(() => OpenPage(index));
        }

        menuCanvas.SetActive(false);
    }

    private void BuildPages()
    {
        for (int i = 0; i < Count; i++)
        {
            GameObject page = CreateCanvas("Canvas_Page_" + (i + 1), 110 + i);
            CreateBackground(page.transform);

            string content = i < pageTexts.Length ? pageTexts[i] : "";
            TextMeshProUGUI t = CreateText(page.transform, content, pageFontSize,
                new Vector2(0, 60), new Vector2(refRes.x * 0.7f, refRes.y * 0.55f));
            t.enableWordWrapping = true;

            float backY = -refRes.y * 0.5f + buttonSize.y * 0.5f + 80f;
            Button back = CreateButton(page.transform, backLabel, new Vector2(0, backY));
            back.onClick.AddListener(BackToMenu);

            page.SetActive(false);
            pageCanvases[i] = page;
        }
    }

    // ---------- Helpers UI ----------

    private GameObject CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = refRes;
        if (sourceScaler != null && sourceScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            scaler.screenMatchMode = sourceScaler.screenMatchMode;
            scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
        }
        else
        {
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        return go;
    }

    private void CreateBackground(Transform parent)
    {
        var go = new GameObject("Background", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.color = panelColor;
        img.raycastTarget = true; // bloque les clics vers ce qui est derrière
    }

    private TextMeshProUGUI CreateText(Transform parent, string content, float fontSize, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        if (fontMaterial != null) tmp.fontSharedMaterial = fontMaterial;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    // Clone ton bouton : image, cadrage, police, sons, animations... tout est gardé.
    private Button CreateButton(Transform parent, string label, Vector2 pos)
    {
        var go = Instantiate(template.gameObject, parent, false);
        go.name = "Button_" + label;
        go.SetActive(true);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = buttonSize;
        rt.anchoredPosition = pos;

        var btn = go.GetComponent<Button>();
        btn.onClick.RemoveAllListeners(); // enlève seulement les listeners créés par code

        if (disablePersistentOnClick)
        {
            int n = btn.onClick.GetPersistentEventCount();
            for (int i = 0; i < n; i++)
                btn.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        btn.interactable = true;
        btn.onClick.AddListener(PlayClick);

        var t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = label;

        return btn;
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }
}