using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Camara del jugador")]
    public Transform cameraTx;
    [SerializeField] private Canvas canvasPuntero;

    [Header("Configuracion")]
    public float interactDistance = 3f;
    public LayerMask interactableMask = ~0;

    [Header("Input System")]
    public InputAction interactAction = new InputAction("Interact", InputActionType.Button, "<Mouse>/leftButton");

    private Image imagenPuntero;
    private Sprite spritePunto, spriteMano;
    private Texture2D texturaPunto, texturaMano;

    void Reset()
    {
        interactAction = new InputAction("Interact", InputActionType.Button);
        EnsureDefaultBindings();
    }

    void EnsureDefaultBindings()
    {
        if (interactAction.bindings.Count == 0)
        {
            interactAction.AddBinding("<Mouse>/leftButton");
            interactAction.AddBinding("<Gamepad>/buttonWest");
        }
    }

    void OnEnable()
    {
        EnsureDefaultBindings();
        interactAction.performed += OnInteract;
        interactAction.Enable();
    }

    void OnDisable()
    {
        interactAction.performed -= OnInteract;
        interactAction.Disable();
        if (imagenPuntero != null) imagenPuntero.gameObject.SetActive(false);
    }

    void Start()
    {
        if (cameraTx == null && Camera.main != null)
            cameraTx = Camera.main.transform;
        CrearPuntero();
    }

    void Update()
    {
        if (imagenPuntero == null) return;
        bool visible = PuedeInteractuar();
        if (imagenPuntero.gameObject.activeSelf != visible)
            imagenPuntero.gameObject.SetActive(visible);
        if (!visible) return;

        bool apuntando = ObtenerInteractuable() != null;
        Sprite sprite = apuntando ? spriteMano : spritePunto;
        if (imagenPuntero.sprite == sprite) return;
        imagenPuntero.sprite = sprite;
        imagenPuntero.rectTransform.sizeDelta = apuntando ? new Vector2(30f, 30f) : new Vector2(12f, 12f);
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (PuedeInteractuar() &&
            (PlayerController.Instance == null || !PlayerController.Instance.TalkConsumedThisFrame))
            TryInteract();
    }

    void TryInteract()
    {
        ObtenerInteractuable()?.Interact();
    }

    private bool PuedeInteractuar()
    {
        if (cameraTx == null) return false;
        if (Cursor.lockState != CursorLockMode.Locked && Cursor.visible) return false;
        if (PlayerController.Instance != null && PlayerController.Instance.EnViajeAutobomba) return false;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return false;
        MissionManager mision = MissionManager.Instance;
        return mision == null || (!mision.PartidaTerminada &&
               (mision.panelDecisiones == null || !mision.panelDecisiones.activeInHierarchy));
    }

    private IInteractable ObtenerInteractuable()
    {
        if (cameraTx == null) return null;
        Ray ray = new Ray(cameraTx.position, cameraTx.forward);
        return Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactableMask, QueryTriggerInteraction.Ignore)
            ? hit.collider.GetComponentInParent<IInteractable>() : null;
    }

    private void CrearPuntero()
    {
        if (canvasPuntero == null) canvasPuntero = FindAnyObjectByType<Canvas>();
        if (canvasPuntero == null)
        {
            Debug.LogWarning("PlayerInteraction: falta un Canvas para el puntero.", this);
            return;
        }

        GameObject objeto = new GameObject("Puntero interaccion", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        objeto.transform.SetParent(canvasPuntero.transform, false);
        imagenPuntero = objeto.GetComponent<Image>();
        imagenPuntero.raycastTarget = false;
        RectTransform rect = imagenPuntero.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(12f, 12f);
        spritePunto = CrearSprite(false, out texturaPunto);
        spriteMano = CrearSprite(true, out texturaMano);
        imagenPuntero.sprite = spritePunto;
        objeto.SetActive(false);
    }

    // Los dos iconos se generan una sola vez; la mano usa formas redondeadas.
    private static Sprite CrearSprite(bool mano, out Texture2D textura)
    {
        const int tamano = 32;
        bool[,] forma = new bool[tamano, tamano];
        for (int y = 0; y < tamano; y++)
        for (int x = 0; x < tamano; x++)
        {
            if (!mano)
                forma[x, y] = (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) <= 144f;
            else
                forma[x, y] = RectRedondeado(x, y, 13, 5, 23, 18, 3) ||
                              RectRedondeado(x, y, 14, 14, 18, 29, 2) ||
                              RectRedondeado(x, y, 18, 14, 22, 23, 2) ||
                              RectRedondeado(x, y, 22, 12, 26, 21, 2) ||
                              RectRedondeado(x, y, 9, 10, 15, 17, 3) ||
                              RectRedondeado(x, y, 15, 2, 22, 8, 2);
        }

        textura = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        textura.name = mano ? "Puntero mano" : "Puntero punto";
        textura.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[tamano * tamano];
        for (int y = 0; y < tamano; y++)
        for (int x = 0; x < tamano; x++)
        {
            bool borde = false;
            for (int dy = -1; dy <= 1 && !borde; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int px = x + dx, py = y + dy;
                if (px >= 0 && px < tamano && py >= 0 && py < tamano && forma[px, py]) { borde = true; break; }
            }
            pixels[y * tamano + x] = forma[x, y] ? new Color32(255, 255, 255, 255) :
                borde ? new Color32(25, 25, 25, 220) : new Color32(0, 0, 0, 0);
        }
        textura.SetPixels32(pixels);
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f));
    }

    private static bool RectRedondeado(int x, int y, int minX, int minY, int maxX, int maxY, int radio)
    {
        float cx = Mathf.Clamp(x, minX + radio, maxX - radio);
        float cy = Mathf.Clamp(y, minY + radio, maxY - radio);
        float dx = x - cx, dy = y - cy;
        return dx * dx + dy * dy <= radio * radio;
    }

    private void OnDestroy()
    {
        if (imagenPuntero != null) Destroy(imagenPuntero.gameObject);
        if (spritePunto != null) Destroy(spritePunto);
        if (spriteMano != null) Destroy(spriteMano);
        if (texturaPunto != null) Destroy(texturaPunto);
        if (texturaMano != null) Destroy(texturaMano);
    }
}
