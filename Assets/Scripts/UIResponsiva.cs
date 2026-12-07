using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Coloque no objeto Canvas da fase.
[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public class UIResponsiva : MonoBehaviour
{
    [SerializeField] private Vector2 resolucaoBase = new Vector2(1920, 1080);

    private void Awake()
    {
        ConfigurarEscala();
    }

    private void ConfigurarEscala()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = resolucaoBase;
        // Expand: a UI nunca fica cortada, em tela larga ou estreita
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    // Use no editor: botao direito no nome do componente.
    // Prende cada elemento no canto, borda ou centro mais proximo.
    [ContextMenu("Ancorar UI na posicao atual")]
    private void AncorarUI()
    {
        Ancorar((RectTransform)transform);
    }

    private void Ancorar(RectTransform pai)
    {
        foreach (Transform filho in pai)
        {
            RectTransform rect = filho as RectTransform;
            if (rect == null) continue;

            // Paineis esticados ficam como estao; ajusta o que ha dentro
            if (rect.anchorMin != rect.anchorMax)
            {
                Ancorar(rect);
                continue;
            }

            Vector3 centro = pai.InverseTransformPoint(
                rect.TransformPoint(rect.rect.center));
            Vector2 n = Rect.PointToNormalized(pai.rect, centro);
            Vector2 ancora = new Vector2(MaisProximo(n.x), MaisProximo(n.y));

            Vector3 posicao = rect.position;
            Vector2 tamanho = rect.rect.size;

#if UNITY_EDITOR
            Undo.RecordObject(rect, "Ancorar UI");
#endif
            rect.anchorMin = ancora;
            rect.anchorMax = ancora;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tamanho.x);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tamanho.y);
            rect.position = posicao;
        }
    }

    private static float MaisProximo(float v)
    {
        if (v < 0.33f) return 0f;
        if (v > 0.66f) return 1f;
        return 0.5f;
    }
}