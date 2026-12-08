
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

// Coloque em um objeto vazio na cena do JOGO.
// Para matar o jogador: MortoScene.Instance.Morrer();
public class MortoScene : MonoBehaviour
{
    public static MortoScene Instance { get; private set; }

    [Header("Reinicio")]
    [SerializeField] private float autoReturnDelay = 4f;
    [SerializeField] private float minWaitForKey = 0.5f;

    [Header("Camera lenta")]
    [SerializeField] private float slowTimeScale = 0.2f;
    [SerializeField] private float slowDuration = 1.5f;

    [Header("Visual")]
    [SerializeField] private string texto = "MORTO";
    [SerializeField] private Color corTexto = new Color(0.75f, 0.08f, 0.08f);
    [SerializeField] private TMP_FontAsset fonte;
    [SerializeField] private float zoomFinal = 1.15f;

    [Header("Sons")]
    [SerializeField] private AudioClip somMorte;
    [SerializeField] private AudioClip somTela;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private AudioSource audioSource;

    private RawImage foto;
    private Image faixa, flash, fade;
    private TextMeshProUGUI titulo;
    private Texture2D textura;

    private float fixedDeltaOriginal;
    private bool morto, loading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        fixedDeltaOriginal = Time.fixedDeltaTime;
        Time.timeScale = 1f;
    }

    public void Morrer()
    {
        if (morto || loading)
            return;

        morto = true;

        CriarUI();
        StartCoroutine(Sequencia());
    }

    private IEnumerator Sequencia()
    {
        // 1. Camera lenta
        Time.timeScale = slowTimeScale;
        Time.fixedDeltaTime = fixedDeltaOriginal * slowTimeScale;

        TocarSom(somMorte, "Som Morte");

        yield return new WaitForSecondsRealtime(slowDuration);

        // 2. Captura a tela
        yield return new WaitForEndOfFrame();

        textura = ScreenCapture.CaptureScreenshotAsTexture();

        Color32[] pixels = textura.GetPixels32();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];

            byte cinza = (byte)(
                ((p.r * 30 + p.g * 59 + p.b * 11) / 100) * 0.8f
            );

            pixels[i] = new Color32(cinza, cinza, cinza, 255);
        }

        textura.SetPixels32(pixels);
        textura.Apply();

        foto.texture = textura;
        foto.enabled = true;

        Time.timeScale = 0f;

        // 3. Flash, faixa, texto e zoom
        TocarSom(somTela, "Som Tela");

        float t = 0f;

        while (true)
        {
            t += Time.unscaledDeltaTime;

            SetAlpha(flash, Mathf.Lerp(0.8f, 0f, t / 0.3f));
            SetAlpha(faixa, Mathf.Lerp(0f, 0.65f, t / 0.25f));

            titulo.alpha = Mathf.Clamp01(t / 0.15f);

            titulo.rectTransform.localScale =
                Vector3.one * Mathf.Lerp(1.6f, 1f, t / 0.25f);

            foto.rectTransform.localScale =
                Vector3.one * Mathf.Lerp(1f, zoomFinal, t / 5f);

            bool apertou =
                (Keyboard.current != null &&
                 Keyboard.current.anyKey.wasPressedThisFrame) ||
                (Gamepad.current != null &&
                 Gamepad.current.buttonSouth.wasPressedThisFrame);

            if (t >= minWaitForKey && apertou)
                break;

            if (autoReturnDelay > 0f && t >= autoReturnDelay)
                break;

            yield return null;
        }

        ReiniciarFase();
    }

    private void TocarSom(AudioClip clip, string campo)
    {
        if (clip == null)
        {
            Debug.LogWarning(
                "MortoScene: o campo '" + campo + "' esta vazio."
            );

            return;
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.ignoreListenerPause = true;
        }

        audioSource.PlayOneShot(clip, volume);
    }

    public void ReiniciarFase()
    {
        if (loading)
            return;

        loading = true;

        StopAllCoroutines();

        StartCoroutine(FadeECarregar());
    }

    private IEnumerator FadeECarregar()
    {
        if (fade != null)
        {
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                SetAlpha(fade, t / 0.8f);
                yield return null;
            }

            SetAlpha(fade, 1f);
        }

        Debug.Log("Cutscene finalizada. Voltando ao checkpoint.");

        RestaurarTempo();

        // Retorna ao último checkpoint.
        // Recupera moedas, portas e posição de chegada.
        PortaController.ReiniciarDoCheckpoint();
    }

    private void CriarUI()
    {
        var obj = new GameObject(
            "CanvasMorto",
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        obj.transform.SetParent(transform, false);

        var canvas = obj.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = obj.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        foto = Criar<RawImage>(
            "Foto", obj.transform,
            Vector2.zero, Vector2.one
        );

        foto.enabled = false;

        faixa = Criar<Image>(
            "Faixa", obj.transform,
            new Vector2(0f, 0.39f),
            new Vector2(1f, 0.61f)
        );

        faixa.color = Color.clear;

        titulo = Criar<TextMeshProUGUI>(
            "Titulo", obj.transform,
            Vector2.zero, Vector2.one
        );

        if (fonte != null)
            titulo.font = fonte;

        titulo.text = texto;
        titulo.fontSize = 170;
        titulo.fontStyle = FontStyles.Bold;
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.color = corTexto;
        titulo.alpha = 0f;

        flash = Criar<Image>(
            "Flash", obj.transform,
            Vector2.zero, Vector2.one
        );

        flash.color = new Color(1f, 1f, 1f, 0f);

        fade = Criar<Image>(
            "Fade", obj.transform,
            Vector2.zero, Vector2.one
        );

        fade.color = Color.clear;
    }

    private static T Criar<T>(
        string nome,
        Transform pai,
        Vector2 min,
        Vector2 max
    ) where T : Graphic
    {
        var obj = new GameObject(nome, typeof(RectTransform));

        obj.transform.SetParent(pai, false);

        var rect = (RectTransform)obj.transform;

        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        return obj.AddComponent<T>();
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color;
        c.a = Mathf.Clamp01(a);
        g.color = c;
    }

    private void RestaurarTempo()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = fixedDeltaOriginal;
    }

    private void OnDestroy()
    {
        RestaurarTempo();

        if (Instance == this)
            Instance = null;

        if (textura != null)
            Destroy(textura);
    }
}
