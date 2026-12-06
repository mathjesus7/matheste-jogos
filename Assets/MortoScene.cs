using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Coloque em um objeto vazio na cena "morto".
public class MortoScene : MonoBehaviour
{
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private float autoReturnDelay = 3f;   // 0 = so volta com tecla/botao
    [SerializeField] private float minWaitForKey = 0.5f;   // evita pular sem querer

    private float timer;
    private bool loading;

    private void Start()
    {
        Time.timeScale = 1f;
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;

        if (autoReturnDelay > 0f && timer >= autoReturnDelay)
            GoToMenu();

        if (timer >= minWaitForKey && Keyboard.current != null &&
            Keyboard.current.anyKey.wasPressedThisFrame)
            GoToMenu();
    }

    // Tambem pode ser ligado ao OnClick de um botao da UI.
    public void GoToMenu()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadScene(menuSceneName);
    }
}