using System;
using System.Collections;
using UnityEngine.U2D.Animation;
using UnityEngine;

public class GerenciadorPersonagens : MonoBehaviour
{
    public static GerenciadorPersonagens Instancia { get; private set; }

    [SerializeField] private DadosPersonagem[] personagens;

    public event Action OnPersonagensAtualizados;

    private const string PrefixoDesbloqueado = "Desbloqueado_";
    private const string ChaveSelecionado = "PersonagemSelecionado";
    private const string IdPadrao = "padrao";

    [Tooltip("Controller original do Player (usado pelo botão 'personagem padrão').")]
    [SerializeField] private RuntimeAnimatorController controllerPadrao;

    [Tooltip("Sprite Library original do Player.")]
    [SerializeField] private SpriteLibraryAsset spriteLibraryPadrao;

    public DadosPersonagem[] Personagens => personagens;

    public bool EstaNoPadrao => PlayerPrefs.GetString(ChaveSelecionado, "") == IdPadrao;

    public DadosPersonagem PersonagemSelecionado
    {
        get
        {
            string id = PlayerPrefs.GetString(ChaveSelecionado, "");
            if (string.IsNullOrEmpty(id) || personagens == null) return null;

            for (int i = 0; i < personagens.Length; i++)
                if (personagens[i] != null && personagens[i].id == id)
                    return personagens[i];

            return null;
        }
    }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(this);
            return;
        }

        Instancia = this;
        if (controllerPadrao == null) CapturarControllerPadrao();
    }

    private void Start()
    {
        AplicarSelecionado();
    }

    public bool EstaDesbloqueado(DadosPersonagem personagem)
    {
        return personagem != null &&
               (personagem.preco <= 0 || PlayerPrefs.GetInt(PrefixoDesbloqueado + personagem.id, 0) == 1);
    }

    public bool TentarComprar(DadosPersonagem personagem)
    {
        if (personagem == null || EstaDesbloqueado(personagem)) return false;

        if (GerenciadorDeJogo.Instancia == null)
        {
            Debug.LogWarning("GerenciadorPersonagens: GerenciadorDeJogo não encontrado.", this);
            return false;
        }

        if (!GerenciadorDeJogo.Instancia.TentarGastarMoedas(personagem.preco))
        {
            Debug.Log($"Moedas insuficientes para comprar {personagem.nome}.");
            return false;
        }

        PlayerPrefs.SetInt(PrefixoDesbloqueado + personagem.id, 1);
        PlayerPrefs.Save();

        OnPersonagensAtualizados?.Invoke();
        return true;
    }

    public bool Selecionar(DadosPersonagem personagem)
    {
        if (personagem == null || !EstaDesbloqueado(personagem)) return false;

        PlayerPrefs.SetString(ChaveSelecionado, personagem.id);
        PlayerPrefs.Save();

        AplicarNoPlayer(personagem);
        OnPersonagensAtualizados?.Invoke();
        return true;
    }

    public void AplicarSelecionado()
    {
        if (EstaNoPadrao)
        {
            AplicarController(controllerPadrao);
            return;
        }

        DadosPersonagem personagem = PersonagemSelecionado;

        if (personagem == null || !EstaDesbloqueado(personagem))
            personagem = PrimeiroDesbloqueado();

        if (personagem != null) AplicarNoPlayer(personagem);
    }

    /// <summary>Volta ao visual original do Player e salva essa escolha.</summary>
    public void VoltarAoPersonagemPadrao()
    {
        PlayerPrefs.SetString(ChaveSelecionado, IdPadrao);
        PlayerPrefs.Save();

        if (controllerPadrao == null) CapturarControllerPadrao();

        AplicarController(controllerPadrao);

        Player jogador = FindAnyObjectByType<Player>();
        if (jogador != null) AplicarSpriteLibrary(jogador, spriteLibraryPadrao);

        OnPersonagensAtualizados?.Invoke();
        AnimarTrocaDePersonagem(0.1f);
        Debug.Log("GerenciadorPersonagens: voltou ao personagem padrão.", this);
    }

    private void AplicarController(RuntimeAnimatorController controller)
    {
        if (controller == null) return;

        Player jogador = FindAnyObjectByType<Player>();
        if (jogador == null) return;

        Animator animator = jogador.GetComponentInChildren<Animator>(true);
        if (animator != null) animator.runtimeAnimatorController = controller;
    }

    private void CapturarControllerPadrao()
    {
        Player jogador = FindAnyObjectByType<Player>();
        if (jogador == null) return;

        Animator animator = jogador.GetComponentInChildren<Animator>(true);
        if (animator != null) controllerPadrao = animator.runtimeAnimatorController;
    }

    public void AnimarTrocaDePersonagem(float atraso = 0.15f)
    {
        Player jogador = FindAnyObjectByType<Player>();
        if (jogador != null) StartCoroutine(PopDoPlayer(jogador.transform, atraso));
    }

    private DadosPersonagem PrimeiroDesbloqueado()
    {
        if (personagens == null) return null;

        for (int i = 0; i < personagens.Length; i++)
            if (personagens[i] != null && EstaDesbloqueado(personagens[i]))
                return personagens[i];

        return null;
    }

    private void AplicarNoPlayer(DadosPersonagem personagem)
    {
        if (personagem == null) return;

        Player jogador = FindAnyObjectByType<Player>();
        if (jogador == null) return;

        Animator animator = jogador.GetComponentInChildren<Animator>(true);

        if (animator != null && personagem.animatorController != null)
            animator.runtimeAnimatorController = personagem.animatorController;

        AplicarSpriteLibrary(jogador, personagem.spriteLibrary);
    }

    private void AplicarSpriteLibrary(Player jogador, SpriteLibraryAsset asset)
    {
        if (jogador == null || asset == null) return;

        SpriteLibrary library = jogador.GetComponentInChildren<SpriteLibrary>(true);
        if (library == null) library = jogador.gameObject.AddComponent<SpriteLibrary>();

        library.spriteLibraryAsset = asset;

        SpriteResolver resolver = jogador.GetComponentInChildren<SpriteResolver>(true);
        if (resolver != null) resolver.SetCategoryAndLabel("Personagens", "IdleDown");
    }

    private IEnumerator PopDoPlayer(Transform alvo, float atraso)
    {
        if (atraso > 0f) yield return new WaitForSecondsRealtime(atraso);

        Vector3 escalaOriginal = alvo.localScale;
        const float duracao = 0.25f;
        float t = 0f;

        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracao);
            alvo.localScale = escalaOriginal * (1f + 0.12f * Mathf.Sin(p * Mathf.PI));
            yield return null;
        }

        alvo.localScale = escalaOriginal;
    }

#if UNITY_EDITOR
    [ContextMenu("Teste: apagar TODOS os saves")]
    private void ApagarTodosOsSaves()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        if (GerenciadorDeJogo.Instancia != null)
            GerenciadorDeJogo.Instancia.ZerarProgresso();

        OnPersonagensAtualizados?.Invoke();
        Debug.Log("GerenciadorPersonagens: TODOS os saves apagados.", this);
    }

    [ContextMenu("Teste: resetar personagens desbloqueados")]
    private void ResetarDesbloqueados()
    {
        if (personagens != null)
        {
            foreach (DadosPersonagem personagem in personagens)
            {
                if (personagem != null && !string.IsNullOrEmpty(personagem.id))
                    PlayerPrefs.DeleteKey("Desbloqueado_" + personagem.id);
            }
        }

        PlayerPrefs.DeleteKey("PersonagemSelecionado");
        PlayerPrefs.Save();
        OnPersonagensAtualizados?.Invoke();
        Debug.Log("GerenciadorPersonagens: desbloqueios resetados.", this);
    }

    private void OnValidate()
    {
        if (personagens == null || personagens.Length == 0)
            Debug.LogWarning("GerenciadorPersonagens: arraste os DadosPersonagem no catálogo.", this);
    }
#endif
}