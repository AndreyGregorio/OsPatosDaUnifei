using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SelecaoPersonagensUI : MonoBehaviour
{
    [Header("Painel e slots")]
    [SerializeField] private GameObject painel;
    [SerializeField] private GameObject[] slots;
    [SerializeField] private Image[] retratos;
    [SerializeField] private Image[] molduras;

    [Header("Textos (opcional)")]
    [SerializeField] private TMP_Text textoNome;
    [SerializeField] private TMP_Text textoAviso;
    private TMP_Text textoDica;
    private Button botaoPadrao;

    // Card de informações (nome/aviso/dicas) criado fora do painel escalado,
    // para o texto ficar legível e com fundo de alto contraste.
    private GameObject painelInfo;
    private const float AlturaInfo = 232f;
    private static readonly Color CorFundoInfo = new Color(1f, 0.92f, 0.78f, 0.98f);
    private static readonly Color CorBordaInfo = new Color(0.30f, 0.16f, 0.08f, 0.98f);
    private static readonly Color CorNomeInfo = new Color(0.23f, 0.12f, 0.06f, 1f);
    private static readonly Color CorAvisoInfo = new Color(0.42f, 0.10f, 0.06f, 1f);
    private static readonly Color CorDicaInfo = new Color(0.28f, 0.17f, 0.09f, 1f);

    [Header("Flash (opcional)")]
    [SerializeField] private Image flash;

    [Header("Cores")]
    [SerializeField] private Color corNormal = Color.white;
    [SerializeField] private Color corSelecionado = new Color(1f, 0.9f, 0.35f);

    // Cinza fixo para personagens ainda não comprados.
    private static readonly Color CorBloqueado = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("Animação")]
    [SerializeField] private float duracaoPop = 0.22f;
    [SerializeField] private float forcaPop = 0.18f;
    [SerializeField] private float esperaAposSelecionar = 0.15f;

    private DadosPersonagem[] personagens;
    private int indice;
    private bool ocupado;
    private bool aberto;
    private bool pausado;
    private float timeScaleAnterior = 1f;

    private void Awake()
    {
        ResolverPainel();
    }

    private void OnEnable()
    {
        ocupado = false;
        PrepararSelecao();
    }

    private void OnDisable()
    {
        aberto = false;

        if (painelInfo != null) painelInfo.SetActive(false);

        if (pausado)
        {
            Time.timeScale = timeScaleAnterior;
            pausado = false;
        }
    }

    private void Update()
    {
        if (!aberto || ocupado) return;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        if (teclado == null && controle == null) return;

        bool esquerda = (teclado != null && (teclado.leftArrowKey.wasPressedThisFrame || teclado.aKey.wasPressedThisFrame)) ||
                        (controle != null && (controle.dpad.left.wasPressedThisFrame || controle.leftStick.left.wasPressedThisFrame));

        bool direita = (teclado != null && (teclado.rightArrowKey.wasPressedThisFrame || teclado.dKey.wasPressedThisFrame)) ||
                       (controle != null && (controle.dpad.right.wasPressedThisFrame || controle.leftStick.right.wasPressedThisFrame));

        bool confirmar = (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame)) ||
                         (controle != null && controle.buttonSouth.wasPressedThisFrame);

        bool fechar = (teclado != null && teclado.escapeKey.wasPressedThisFrame) ||
                      (controle != null && controle.buttonEast.wasPressedThisFrame);

        bool padrao = (teclado != null && teclado.spaceKey.wasPressedThisFrame) ||
                      (controle != null && controle.buttonWest.wasPressedThisFrame);

        if (esquerda) Mover(-1);
        else if (direita) Mover(1);
        else if (confirmar) Confirmar();
        else if (padrao) UsarPersonagemPadrao();
        else if (fechar) Fechar();
    }

    public void Abrir()
    {
        ResolverPainel();

        Debug.Log($"SelecaoPersonagensUI.Abrir: painel={(painel != null ? painel.name : "null")}", this);

        gameObject.SetActive(true);

        // Ativa toda a cadeia de pais (painel pode estar dentro de um objeto desligado).
        Transform atual = painel.transform;
        while (atual != null)
        {
            if (!atual.gameObject.activeSelf) atual.gameObject.SetActive(true);
            atual = atual.parent;
        }

        Canvas canvas = painel.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            // Sem Canvas os Images não aparecem: cria um Canvas de tela.
            canvas = painel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = painel.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = painel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            if (painel.GetComponent<GraphicRaycaster>() == null)
                painel.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvas.gameObject.SetActive(true);
            canvas.overrideSorting = true;
            canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 200);
        }

        painel.SetActive(true);
        painel.transform.SetAsLastSibling();

        aberto = true;

        // A seleção usa o próprio controle (D-pad/X/Círculo). Limpa o foco de
        // botões de menus anteriores para o X não clicar em algo por trás.
        ControlesJogo.LimparSelecao();

        if (!pausado)
        {
            timeScaleAnterior = Time.timeScale;
            Time.timeScale = 0f;
            pausado = true;
        }

        PrepararSelecao();

        if (painelInfo != null)
        {
            painelInfo.SetActive(true);
            painelInfo.transform.SetAsLastSibling();
        }
    }

    public void Fechar()
    {
        aberto = false;

        // O X/Círculo/Quadrado usado para fechar não pode virar ação de jogo
        // nem abrir a pausa no mesmo quadro.
        ControlesJogo.BloquearAcoesDeJogoNesteFrame();
        ControlesJogo.LimparSelecao();

        if (painelInfo != null) painelInfo.SetActive(false);
        if (painel != null) painel.SetActive(false);

        gameObject.SetActive(false);
    }

    /// <summary>Abre se estiver fechada; fecha se estiver aberta.</summary>
    public void Alternar()
    {
        if (aberto) Fechar();
        else Abrir();
    }

    public bool EstaAberta => aberto;

    private void ResolverPainel()
    {
        if (painel != null && painel != gameObject) return;

        Transform filho = transform.Find("SelecaoPanel");
        painel = filho != null ? filho.gameObject : gameObject;
    }

    private void PrepararSelecao()
    {
        CriarTextosSeFaltar();

        personagens = GerenciadorPersonagens.Instancia != null
            ? GerenciadorPersonagens.Instancia.Personagens
            : null;

        indice = 0;

        if (GerenciadorPersonagens.Instancia != null && personagens != null)
        {
            DadosPersonagem selecionado = GerenciadorPersonagens.Instancia.PersonagemSelecionado;

            if (selecionado != null)
            {
                int achado = System.Array.IndexOf(personagens, selecionado);
                if (achado >= 0) indice = achado;
            }
        }

        AtualizarVisual();
    }

    private void CriarTextosSeFaltar()
    {
        if (painel == null) return;

        GarantirPainelInfo();
        if (painelInfo == null) return;

        if (textoNome == null) textoNome = CriarTextoInfo("TextoNomeSelecao");
        if (textoAviso == null) textoAviso = CriarTextoInfo("TextoAvisoSelecao");
        if (textoDica == null) textoDica = CriarTextoInfo("TextoDicaSelecao");

        EstilizarTextoInfo(textoNome, 8f, 58f, 42f, CorNomeInfo, FontStyles.Bold);
        EstilizarTextoInfo(textoAviso, 68f, 36f, 28f, CorAvisoInfo, FontStyles.Bold);
        EstilizarTextoInfo(textoDica, 108f, 30f, 21f, CorDicaInfo, FontStyles.Normal);

        CriarBotaoPadrao();
    }

    /// <summary>
    /// Cria um card de informações (fundo creme + borda escura) no Canvas da
    /// seleção, fora do painel que é escalado. Assim o texto não fica minúsculo
    /// nem precisa ser lido direto sobre o cenário.
    /// </summary>
    private void GarantirPainelInfo()
    {
        if (painelInfo != null) return;
        if (painel == null) return;

        Canvas canvas = painel.GetComponentInParent<Canvas>();
        Transform pai = canvas != null ? canvas.transform : painel.transform;
        if (pai == null) pai = painel.transform;

        GameObject raiz = new GameObject("InfoSelecaoPersonagens", typeof(RectTransform), typeof(Image));
        raiz.transform.SetParent(pai, false);
        raiz.transform.SetAsLastSibling();

        RectTransform rt = raiz.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.15f, 0f);
        rt.anchorMax = new Vector2(0.85f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 10f);
        rt.sizeDelta = new Vector2(0f, AlturaInfo);
        rt.localScale = Vector3.one;

        Image borda = raiz.GetComponent<Image>();
        borda.color = CorBordaInfo;
        borda.raycastTarget = false;

        GameObject fundo = new GameObject("Fundo", typeof(RectTransform), typeof(Image));
        fundo.transform.SetParent(raiz.transform, false);

        RectTransform rtFundo = fundo.GetComponent<RectTransform>();
        rtFundo.anchorMin = Vector2.zero;
        rtFundo.anchorMax = Vector2.one;
        rtFundo.offsetMin = new Vector2(4f, 4f);
        rtFundo.offsetMax = new Vector2(-4f, -4f);

        Image imagemFundo = fundo.GetComponent<Image>();
        imagemFundo.color = CorFundoInfo;
        imagemFundo.raycastTarget = false;

        painelInfo = raiz;
        raiz.SetActive(false);
    }

    private TMP_Text CriarTextoInfo(string nome)
    {
        GameObject objeto = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(painelInfo.transform, false);

        TextMeshProUGUI texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        return texto;
    }

    private void EstilizarTextoInfo(TMP_Text texto, float topo, float altura, float fonte, Color cor, FontStyles estilo)
    {
        if (texto == null || painelInfo == null) return;

        if (texto.transform.parent != painelInfo.transform)
            texto.transform.SetParent(painelInfo.transform, false);

        texto.fontSize = fonte;
        texto.color = cor;
        texto.fontStyle = estilo;
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;

        RectTransform rt = texto.rectTransform;
        rt.anchorMin = new Vector2(0.05f, 1f);
        rt.anchorMax = new Vector2(0.95f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -topo);
        rt.sizeDelta = new Vector2(0f, altura);
        rt.localScale = Vector3.one;
    }

    private void CriarBotaoPadrao()
    {
        if (botaoPadrao != null || painelInfo == null) return;

        GameObject objeto = new GameObject("BotaoPersonagemPadrao", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        objeto.transform.SetParent(painelInfo.transform, false);

        RectTransform rt = objeto.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 10f);
        rt.sizeDelta = new Vector2(620f, 46f);

        Image imagem = objeto.GetComponent<Image>();
        imagem.color = new Color(0.24f, 0.13f, 0.07f, 0.98f);
        imagem.raycastTarget = true;

        GameObject textoObjeto = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textoObjeto.transform.SetParent(objeto.transform, false);

        TextMeshProUGUI texto = textoObjeto.GetComponent<TextMeshProUGUI>();
        texto.text = "Espaço / Quadrado: usar personagem padrão";
        texto.fontSize = 22f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = new Color(1f, 0.96f, 0.86f, 1f);
        texto.raycastTarget = false;

        RectTransform rtTexto = texto.rectTransform;
        rtTexto.anchorMin = Vector2.zero;
        rtTexto.anchorMax = Vector2.one;
        rtTexto.offsetMin = Vector2.zero;
        rtTexto.offsetMax = Vector2.zero;

        botaoPadrao = objeto.GetComponent<Button>();
        botaoPadrao.targetGraphic = imagem;
        botaoPadrao.onClick.AddListener(UsarPersonagemPadrao);
    }

    private void UsarPersonagemPadrao()
    {
        if (GerenciadorPersonagens.Instancia != null)
            GerenciadorPersonagens.Instancia.VoltarAoPersonagemPadrao();

        Fechar();
    }

    private void Mover(int passo)
    {
        if (personagens == null || personagens.Length == 0) return;

        indice = (indice + passo + personagens.Length) % personagens.Length;
        AtualizarVisual();

        if (textoNome == null)
            Debug.Log("Seleção: " + personagens[indice].nome, this);
    }

    private void Confirmar()
    {
        if (personagens == null || personagens.Length == 0) return;
        if (indice < 0 || indice >= personagens.Length) return;

        DadosPersonagem personagem = personagens[indice];
        if (personagem == null || GerenciadorPersonagens.Instancia == null) return;

        if (!GerenciadorPersonagens.Instancia.EstaDesbloqueado(personagem))
        {
            MostrarAviso("Personagem bloqueado. Compre na loja.");
            StartCoroutine(Tremer(RetratoDe(indice)));
            return;
        }

        if (!GerenciadorPersonagens.Instancia.Selecionar(personagem)) return;

        MostrarAviso($"{personagem.nome} selecionado!");
        StartCoroutine(AnimarSelecao());
    }

    private IEnumerator AnimarSelecao()
    {
        ocupado = true;

        Transform alvo = RetratoDe(indice);
        if (alvo != null)
        {
            Vector3 escala = alvo.localScale;
            float t = 0f;

            while (t < duracaoPop)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duracaoPop);
                alvo.localScale = escala * (1f + forcaPop * Mathf.Sin(p * Mathf.PI));
                yield return null;
            }

            alvo.localScale = escala;
        }

        if (flash != null)
        {
            flash.gameObject.SetActive(true);
            Color cor = flash.color;
            float t = 0f;

            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                cor.a = Mathf.Lerp(0.55f, 0f, t / 0.25f);
                flash.color = cor;
                yield return null;
            }

            flash.gameObject.SetActive(false);
        }

        yield return new WaitForSecondsRealtime(esperaAposSelecionar);

        if (GerenciadorPersonagens.Instancia != null)
            GerenciadorPersonagens.Instancia.AnimarTrocaDePersonagem(0.1f);

        Fechar();
    }

    private IEnumerator Tremer(Transform alvo)
    {
        if (alvo == null) yield break;

        Vector3 basePos = alvo.localPosition;
        float t = 0f;

        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            float forca = 1f - t / 0.25f;
            alvo.localPosition = basePos + new Vector3(Mathf.Sin(t * 60f) * 6f * forca, 0f, 0f);
            yield return null;
        }

        alvo.localPosition = basePos;
    }

    private void AtualizarVisual()
    {
        if (personagens == null)
        {
            MostrarAviso("Nenhum personagem cadastrado.");
            return;
        }

        int total = retratos != null ? retratos.Length : 0;

        for (int i = 0; i < total; i++)
        {
            bool tem = i < personagens.Length && personagens[i] != null;
            bool selecionado = tem && i == indice;

            bool liberado = tem && GerenciadorPersonagens.Instancia != null &&
                            GerenciadorPersonagens.Instancia.EstaDesbloqueado(personagens[i]);

            bool destaque = selecionado && liberado;

            if (retratos[i] != null)
            {
                retratos[i].gameObject.SetActive(tem);

                if (tem)
                {
                    retratos[i].sprite = personagens[i].retrato;
                    retratos[i].color = !liberado ? CorBloqueado : (destaque ? corSelecionado : corNormal);
                    retratos[i].transform.localScale = destaque ? Vector3.one * 1.2f : Vector3.one;
                }
            }

            if (molduras != null && i < molduras.Length && molduras[i] != null)
                molduras[i].color = selecionado ? corSelecionado : (tem && !liberado ? CorBloqueado : Color.white);

            if (slots != null && i < slots.Length && slots[i] != null)
            {
                slots[i].SetActive(i < personagens.Length);
                if (i < personagens.Length)
                    slots[i].transform.localScale = destaque ? Vector3.one * 1.08f : Vector3.one;
            }
        }

        if (indice >= 0 && indice < personagens.Length && personagens[indice] != null)
        {
            DadosPersonagem personagem = personagens[indice];

            if (textoNome != null) textoNome.text = personagem.nome;

            bool liberado = GerenciadorPersonagens.Instancia != null &&
                            GerenciadorPersonagens.Instancia.EstaDesbloqueado(personagem);

            if (textoDica != null)
                textoDica.text = "D-Pad/Setas: escolher  |  X/Enter: confirmar  |  Círculo/Esc: fechar";

            MostrarAviso(liberado ? "" : "Personagem bloqueado. Compre na loja.");
        }
    }

    private Transform RetratoDe(int i)
    {
        if (retratos == null || retratos.Length == 0) return null;

        int pos = Mathf.Clamp(i, 0, retratos.Length - 1);
        return retratos[pos] != null ? retratos[pos].transform : null;
    }

    private void MostrarAviso(string mensagem)
    {
        if (textoAviso != null) textoAviso.text = mensagem;
    }
}