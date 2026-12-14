using UnityEngine;
using UnityEngine.InputSystem;

public class MenuManager : MonoBehaviour
{
    [Header("Painel do Menu")]
    public GameObject painelMenu;

    private bool jogoIniciado;
    private bool jogoPausado;

    void Awake()
    {
        // Limpa pausa que possa ter sobrado de uma sessão anterior.
        Time.timeScale = 1f;
    }

    public bool JogoIniciado => jogoIniciado;

    void Start()
    {
        if (painelMenu == null)
        {
            Debug.LogWarning("MenuManager: 'Painel Menu' está vazio; o jogo vai começar sem menu.", this);
            jogoIniciado = true;
            return;
        }

        Canvas canvas = painelMenu.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvas.gameObject.SetActive(true);
            canvas.enabled = true;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
        }

        painelMenu.SetActive(true);
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (!jogoIniciado || Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // Se a loja ou a seleção de personagens estiver aberta, o Esc
            // pertence a elas: fecha só elas, sem abrir a pausa.
            LojaInteracao loja = FindAnyObjectByType<LojaInteracao>(FindObjectsInactive.Include);
            SelecaoPersonagensUI selecao = FindAnyObjectByType<SelecaoPersonagensUI>(FindObjectsInactive.Include);

            if ((loja != null && loja.EstaAberta) ||
                (selecao != null && selecao.EstaAberta))
                return;

            if (jogoPausado) JogarOuContinuar();
            else Pausar();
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