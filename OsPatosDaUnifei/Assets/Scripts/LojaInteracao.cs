using UnityEngine;
using System.Collections.Generic;

public class LojaInteracao : MonoBehaviour
{
    [Header("UI da Loja e HUD")]
    [SerializeField] private GameObject painelLoja;

    [Tooltip("Painéis do HUD que devem sumir enquanto a loja está aberta (Inventário, etc.). " +
             "Não inclua o painel da loja nem o Canvas que o contém.")]
    [SerializeField] private GameObject[] hudsParaEsconder;

    [SerializeField] private GameObject indicadorInteracao;

    [Header("Indicador (E no teclado / Quadrado no controle)")]
    [SerializeField] private Vector3 offsetIndicador = new Vector3(0f, 1.8f, 0f);
    [SerializeField] private float pixelsPorUnidade = 16f;
    [SerializeField] private float amplitudeFlutuar = 0.08f;
    [SerializeField] private float velocidadeFlutuante = 4f;

    [Header("Detecção do Player")]
    [Tooltip("Margem em volta da ZonaLoja para o E aparecer mesmo se o collider do player não encostar exatamente no trigger.")]
    [SerializeField] private float margemDeDeteccao = 1f;

    public bool EstaAberta { get; private set; }

    private bool playerPerto;
    private bool pertoDoTrigger;
    private bool hudsEscondidos;
    private bool[] hudsEstavamAtivos;
    private Vector3 posicaoBaseIndicador;
    private Player player;
    private Collider2D zona;

    private SpriteRenderer spriteIndicador;
    private Sprite spriteIndicadorTeclado;
    private Sprite spriteIndicadorControle;
    private bool indicadorEstaComIconeDeControle;
    private bool indicadorSpriteConfigurado;

    private void Start()
    {
        if (painelLoja != null) painelLoja.SetActive(false);

        if (indicadorInteracao == null)
        {
            indicadorInteracao = ArteProcedural.CriarIndicadorTeclaE(transform, offsetIndicador, pixelsPorUnidade);
        }

        if (indicadorInteracao != null)
        {
            posicaoBaseIndicador = indicadorInteracao.transform.localPosition;
            indicadorInteracao.SetActive(false);
            ConfigurarSpriteIndicador();
        }

        zona = GetComponent<Collider2D>();
        player = FindAnyObjectByType<Player>();
    }

    private void OnDisable()
    {
        // Se a cena for descarregada (ou o objeto desativado) com a loja aberta,
        // o jogo não pode ficar congelado nem com os HUDs escondidos.
        if (!EstaAberta) return;

        EstaAberta = false;
        Time.timeScale = 1f;
        ControlesJogo.BloquearAcoesDeJogoNesteFrame();
        ControlesJogo.LimparSelecao();

        if (painelLoja != null) painelLoja.SetActive(false);

        AlternarHUDs(true);
    }

    private void Update()
    {
        AtualizarIconeIndicador();
        AtualizarDeteccao();

        if (indicadorInteracao != null && indicadorInteracao.activeSelf)
        {
            float deslocamentoY = Mathf.Sin(Time.time * velocidadeFlutuante) * amplitudeFlutuar;
            indicadorInteracao.transform.localPosition = posicaoBaseIndicador + new Vector3(0f, deslocamentoY, 0f);
        }

        // E (teclado) ou Quadrado (controle) abre/fecha a loja.
        if (ControlesJogo.ApertouInteragirLoja())
        {
            if (EstaAberta) FecharLoja();
            else if (playerPerto && Time.timeScale > 0f) AbrirLoja();
        }

        if (!EstaAberta) return;

        SelecaoPersonagensUI selecao = FindAnyObjectByType<SelecaoPersonagensUI>(FindObjectsInactive.Include);
        if (selecao != null && selecao.EstaAberta) return;

        // Esc (teclado) ou Círculo (controle) fecha a loja.
        if (ControlesJogo.ApertouVoltar())
        {
            FecharLoja();
            return;
        }

        // Mantém um botão focado para o controle comprar/navegar com X e D-pad.
        ControlesJogo.GarantirSelecao(painelLoja, "Button1", "Button2", "Button3");
    }

    /// <summary>
    /// Guarda o desenho original (E) e cria o desenho de Quadrado. O indicador
    /// troca sozinho quando um Gamepad é conectado ou desconectado.
    /// </summary>
    private void ConfigurarSpriteIndicador()
    {
        if (indicadorInteracao == null) return;

        spriteIndicador = indicadorInteracao.GetComponentInChildren<SpriteRenderer>(true);
        if (spriteIndicador == null) return;

        spriteIndicadorTeclado = spriteIndicador.sprite;
        spriteIndicadorControle = ArteProcedural.CriarSpriteTeclaQuadrado(pixelsPorUnidade);
        indicadorSpriteConfigurado = true;
        AtualizarIconeIndicador(true);
    }

    private void AtualizarIconeIndicador(bool forcar = false)
    {
        if (!indicadorSpriteConfigurado || spriteIndicador == null) return;

        bool controle = ControlesJogo.ControleConectado();
        if (!forcar && controle == indicadorEstaComIconeDeControle) return;

        indicadorEstaComIconeDeControle = controle;
        spriteIndicador.sprite = controle ? spriteIndicadorControle : spriteIndicadorTeclado;
    }

    private void AtualizarDeteccao()
    {
        // BUGFIX: a detecção antiga dependia da tag "Player", mas o Player está
        // Untagged, então OnTriggerEnter2D retornava antes de ativar o indicador.
        if (player == null) player = FindAnyObjectByType<Player>();
        if (player == null) return;

        Vector2 posicaoPlayer = player.transform.position;
        bool perto = pertoDoTrigger;

        // Segurança extra: se o collider do Player não encostar no trigger
        // (offset/posição), usa a distância até a ZonaLoja.
        if (!perto && zona != null)
        {
            Vector2 pontoMaisProximo = zona.ClosestPoint(posicaoPlayer);
            perto = Vector2.Distance(posicaoPlayer, pontoMaisProximo) <= margemDeDeteccao;
        }

        if (perto == playerPerto) return;

        playerPerto = perto;
        AtualizarIndicador();
    }

    private void AtualizarIndicador()
    {
        if (indicadorInteracao == null) return;

        bool mostrar = playerPerto && !EstaAberta;

        if (indicadorInteracao.activeSelf != mostrar)
        {
            indicadorInteracao.SetActive(mostrar);
        }
    }

    public void AbrirLoja()
    {
        if (EstaAberta) return;

        // BUGFIX: sem o painel atribuído, Time.timeScale ia para 0 e o jogo
        // congelava sem abrir nenhuma tela (e ainda escondia o HUD).
        if (painelLoja == null)
        {
            Debug.LogWarning("LojaInteracao: o campo 'Painel Loja' está vazio; a loja não pode abrir.", this);
            return;
        }

        PrepararHudsPadrao();

        EstaAberta = true;
        Time.timeScale = 0f;
        ControlesJogo.BloquearAcoesDeJogoNesteFrame();
        painelLoja.SetActive(true);
        AlternarHUDs(false);
        AtualizarIndicador();
        ControlesJogo.SelecionarBotao(painelLoja, "Button1", "Button2", "Button3");
    }

    public void FecharLoja()
    {
        // Sem early-return: o botão EXIT do HUD pode fechar mesmo se a loja
        // tiver sido aberta por outro script.
        EstaAberta = false;
        Time.timeScale = 1f;
        ControlesJogo.BloquearAcoesDeJogoNesteFrame();
        ControlesJogo.LimparSelecao();

        if (painelLoja != null) painelLoja.SetActive(false);
        AlternarHUDs(true);
        AtualizarIndicador();
    }

    private void PrepararHudsPadrao()
    {
        if (hudsParaEsconder != null && hudsParaEsconder.Length > 0) return;

        var lista = new List<GameObject>();


        AdicionarHud(lista, "TextoTempo");

        for (int i = 1; i <= 3; i++)
            AdicionarHud(lista, "EstrelaRelogio" + i);

        hudsParaEsconder = lista.ToArray();
    }

    private static void AdicionarHud(List<GameObject> lista, string nome)
    {
        GameObject objeto = GameObject.Find(nome);
        if (objeto != null) lista.Add(objeto);
    }
    private void AlternarHUDs(bool visivel)
    {
        if (hudsParaEsconder == null || hudsParaEsconder.Length == 0) return;

        if (!visivel)
        {
            // Já estão escondidos: não grava o estado "escondido" por cima do original.
            if (hudsEscondidos) return;

            hudsEstavamAtivos = new bool[hudsParaEsconder.Length];

            for (int i = 0; i < hudsParaEsconder.Length; i++)
            {
                GameObject hud = hudsParaEsconder[i];
                if (hud == null) continue;

                // BUGFIX: guarda como cada HUD estava, para devolver o estado real.
                // Assim um inventário que já estava fechado não abre sozinho.
                hudsEstavamAtivos[i] = hud.activeSelf;
                hud.SetActive(false);
            }

            hudsEscondidos = true;
            return;
        }

        if (!hudsEscondidos) return;

        for (int i = 0; i < hudsParaEsconder.Length; i++)
        {
            GameObject hud = hudsParaEsconder[i];
            if (hud == null) continue;

            bool estavaAtivo = hudsEstavamAtivos != null && i < hudsEstavamAtivos.Length
                ? hudsEstavamAtivos[i]
                : true;

            hud.SetActive(estavaAtivo);
        }

        hudsEscondidos = false;
        hudsEstavamAtivos = null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!EhPlayer(other)) return;

        pertoDoTrigger = true;
        if (player == null) player = other.GetComponentInParent<Player>();
        AtualizarDeteccao();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!EhPlayer(other)) return;

        pertoDoTrigger = false;
        AtualizarDeteccao();
    }

    private static bool EhPlayer(Collider2D other)
    {
        // Aceita tanto a tag "Player" (se você configurar) quanto o componente Player.
        if (other.CompareTag("Player")) return true;

        return other.GetComponentInParent<Player>() != null;
    }
}
