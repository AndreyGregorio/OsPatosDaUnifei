using UnityEngine;
using UnityEngine.InputSystem;

public class MenuManager : MonoBehaviour
{
    [Header("Painel do Menu")]
    public GameObject painelMenu;

    private bool jogoIniciado = false;
    private bool jogoPausado = false;

    void Awake()
    {
        // Se uma sessão anterior ficou pausada (loja/menu), começa limpo.
        // O Start volta a pausar de propósito se o menu existir.
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (painelMenu == null)
        {
            Debug.LogWarning("MenuManager: 'Painel Menu' está vazio; o jogo vai começar sem menu.", this);
            jogoIniciado = true;
            return;
        }

        // Garante que o Canvas do menu esteja ativo e habilitado;
        // senão o jogo fica pausado com o menu invisível.
        Canvas canvasMenu = painelMenu.GetComponentInParent<Canvas>();
        if (canvasMenu != null)
        {
            canvasMenu.gameObject.SetActive(true);
            canvasMenu.enabled = true;
            // Força o menu a renderizar na frente, mesmo que o Canvas tenha
            // sido alterado para outro modo/ordem durante a edição da loja.
            canvasMenu.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasMenu.sortingOrder = 100;
        }

        painelMenu.SetActive(true);
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (!jogoIniciado)
        {
            // Fallback: se o menu inicial não estiver visível por qualquer
            // motivo, as teclas de movimento (ou Enter/Espaço) iniciam o jogo.
            if (Keyboard.current != null &&
                (Keyboard.current.wKey.wasPressedThisFrame ||
                 Keyboard.current.aKey.wasPressedThisFrame ||
                 Keyboard.current.sKey.wasPressedThisFrame ||
                 Keyboard.current.dKey.wasPressedThisFrame ||
                 Keyboard.current.enterKey.wasPressedThisFrame ||
                 Keyboard.current.spaceKey.wasPressedThisFrame))
            {
                JogarOuContinuar();
            }

            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (jogoPausado)
                JogarOuContinuar();
            else
                Pausar();
        }
    }

    public void JogarOuContinuar()
    {
        if (painelMenu != null) painelMenu.SetActive(false);
        Time.timeScale = 1f;
        jogoIniciado = true;
        jogoPausado = false;
    }

    public void Pausar()
    {
        // Sem menu atribuído não dá para pausar: o jogo ficaria parado
        // sem nenhuma tela para o jogador clicar em continuar.
        if (painelMenu == null) return;

        painelMenu.SetActive(true);
        Time.timeScale = 0f;
        jogoPausado = true;
    }

    public void Sair()
    {
        Debug.Log("Fechando o jogo...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}