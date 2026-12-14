using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Header("Painéis")]
    [Tooltip("Painel do menu inicial (Play/Exit).")]
    public GameObject painelMenu;

    [Tooltip("Painel do menu de pausa (Continuar/Reiniciar/Sair).")]
    public GameObject painelPausa;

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
        if (painelPausa != null) painelPausa.SetActive(false);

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

        // O controle precisa de um botão focado para navegar e confirmar com X.
        ControlesJogo.SelecionarBotao(painelMenu);

        Debug.Log($"MenuManager.Start: timeScale={Time.timeScale}", this);
    }

    void Update()
    {
        if (!jogoIniciado)
        {
            // Mantém o Play focado para teclado (Enter) e controle (X).
            ControlesJogo.GarantirSelecao(painelMenu);
            return;
        }

        // Se a pausa está aberta e o foco se perdeu (ex.: ao fechar a seleção
        // de personagens por cima dela), devolve o foco ao botão da pausa.
        if (jogoPausado)
        {
            SelecaoPersonagensUI selecaoAberta = FindAnyObjectByType<SelecaoPersonagensUI>(FindObjectsInactive.Include);
            if (selecaoAberta == null || !selecaoAberta.EstaAberta)
                ControlesJogo.GarantirSelecao(painelPausa);
        }

        // Esc (teclado), Options/Start ou Círculo (controle).
        if (!ControlesJogo.ApertouPausaOuVoltar()) return;

        // Se a loja ou a seleção de personagens estiver aberta, o Esc/Círculo
        // pertence a elas: fecha só elas, sem abrir a pausa.
        LojaInteracao loja = FindAnyObjectByType<LojaInteracao>(FindObjectsInactive.Include);
        SelecaoPersonagensUI selecao = FindAnyObjectByType<SelecaoPersonagensUI>(FindObjectsInactive.Include);

        if ((loja != null && loja.EstaAberta) ||
            (selecao != null && selecao.EstaAberta))
            return;

        if (jogoPausado) JogarOuContinuar();
        else Pausar();
    }

    public void JogarOuContinuar()
    {
        if (painelMenu != null) painelMenu.SetActive(false);
        if (painelPausa != null) painelPausa.SetActive(false);

        Time.timeScale = 1f;
        jogoIniciado = true;
        jogoPausado = false;

        // O mesmo X/Enter que confirmou o botão não pode virar ação de jogo agora.
        ControlesJogo.BloquearAcoesDeJogoNesteFrame();
        ControlesJogo.LimparSelecao();

        Debug.Log($"MenuManager.JogarOuContinuar: timeScale={Time.timeScale}, painelMenu={(painelMenu != null && painelMenu.activeSelf)}, painelPausa={(painelPausa != null && painelPausa.activeSelf)}", this);
    }

    public void Pausar()
    {
        if (!jogoIniciado) return;

        if (painelPausa == null)
        {
            Debug.LogWarning("MenuManager: 'Painel Pausa' está vazio; não é possível pausar.", this);
            return;
        }

        painelPausa.SetActive(true);
        Time.timeScale = 0f;
        jogoPausado = true;
        ControlesJogo.SelecionarBotao(painelPausa);

        Debug.Log($"MenuManager.Pausar: timeScale={Time.timeScale}", this);
    }

    /// <summary>
    /// Reinicia o jogo do zero: moedas, pontos, estrelas, fases concluídas,
    /// personagens desbloqueados e personagem selecionado.
    /// </summary>
    public void ReiniciarJogo()
    {
        Time.timeScale = 1f;

        PlayerPrefs.DeleteAll();

        if (GerenciadorDeJogo.Instancia != null)
            GerenciadorDeJogo.Instancia.ZerarProgresso();

        PlayerPrefs.Save();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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