using System;
using UnityEngine;

/// <summary>
/// Gerenciador central do jogo: moedas (persistidas em PlayerPrefs), pontuação,
/// fases, combo e estrelas.
///
/// Singleton "preguiçoso": se nenhuma instância existir na cena, a propriedade
/// <see cref="Instancia"/> cria uma automaticamente.
/// </summary>
[DisallowMultipleComponent]
public class GerenciadorDeJogo : MonoBehaviour
{
    // ================================ SINGLETON ================================

    private static GerenciadorDeJogo instancia;

    public static GerenciadorDeJogo Instancia
    {
        get
        {
            if (instancia != null) return instancia;

            instancia = FindAnyObjectByType<GerenciadorDeJogo>();

            if (instancia == null)
            {
                GameObject objeto = new GameObject("GerenciadorDeJogo (criado automaticamente)");
                instancia = objeto.AddComponent<GerenciadorDeJogo>();
            }

            return instancia;
        }
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;

        // Se quiser que o gerenciador sobreviva à troca de cenas, descomente:
        // if (transform.parent == null) DontDestroyOnLoad(gameObject);

        // Se ainda não existe save, respeita as moedas configuradas no Inspector
        // (útil para testar a loja) e grava; depois o save passa a mandar.
        if (PlayerPrefs.HasKey(CHAVE_MOEDAS))
            moedas = Mathf.Max(0, PlayerPrefs.GetInt(CHAVE_MOEDAS, 0));
        else
            SalvarMoedas();
        estrelasTotais = Mathf.Max(0, PlayerPrefs.GetInt(CHAVE_ESTRELAS_TOTAIS, 0));
    }

    private void Start()
    {
        // Sincroniza a UI que se inscreveu nos eventos depois do Awake.
        OnMoedasAlteradas?.Invoke(moedas);
        AoMudarPontos?.Invoke(pontosAtuais);
        AoMudarProgresso?.Invoke();
        AoMudarCombo?.Invoke();
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    // ================================== MOEDAS ==================================

    private const string CHAVE_MOEDAS = "Moedas";

    [Header("Moedas")]
    [SerializeField] private int moedas;

    /// <summary>Moedas do jogador. Sempre que muda, dispara <see cref="OnMoedasAlteradas"/>.</summary>
    public int Moedas
    {
        get => moedas;
        private set
        {
            if (moedas == value) return;

            moedas = value;
            OnMoedasAlteradas?.Invoke(moedas);
        }
    }

    /// <summary>Usado pela UI para pintar botões de compra sem tentar gastar de verdade.</summary>
    public bool TemMoedasPara(int valor) => valor <= 0 || moedas >= valor;

    public void AdicionarMoedas(int quantidade)
    {
        if (quantidade <= 0) return;

        Moedas = ParaInteiroSeguro((long)moedas + quantidade);
        SalvarMoedas();
    }

    [ContextMenu("Teste: adicionar 1000 moedas")]
    private void AdicionarMoedasDeTeste()
    {
        AdicionarMoedas(1000);
    }

    [ContextMenu("Teste: salvar moedas do Inspector")]
    private void SalvarMoedasDoInspector()
    {
        Moedas = Mathf.Max(0, moedas);
        SalvarMoedas();
        Debug.Log($"GerenciadorDeJogo: moedas do Inspector salvas = {Moedas}");
    }

    /// <summary>
    /// Tenta pagar <paramref name="valor"/>. Retorna false (e não altera nada)
    /// se o valor for negativo ou se não houver saldo suficiente.
    /// </summary>
    public bool TentarGastarMoedas(int valor)
    {
        if (valor < 0) return false;
        if (valor == 0) return true; // nada a pagar: não suja o save nem dispara evento
        if (moedas < valor) return false;

        Moedas = moedas - valor;
        SalvarMoedas();
        return true;
    }

    private void SalvarMoedas()
    {
        PlayerPrefs.SetInt(CHAVE_MOEDAS, moedas);
        PlayerPrefs.Save();
    }

    // ================================= EVENTOS =================================

    public event Action<int> OnMoedasAlteradas;
    public event Action<int> AoMudarPontos;
    public event Action AoMudarProgresso;
    public event Action AoMudarCombo;
    public event Action AoCompletarFase;
    public event Action AoFalharFase;

    // =============================== CONFIGURAÇÃO ==============================

    [Header("Pontuação")]
    public int pontosPorPorcao = 10;
    public int bonusPorPatoSatisfeito = 25;

    [Header("Combo")]
    public bool usarCombo = true;
    public int patosParaCombo2 = 3;
    public int patosParaCombo3 = 5;
    public float tempoDoCombo = 10f;

    [Header("Cronômetro e estrelas")]
    public bool usarCronometro = true;
    public float tempoTresEstrelasFase1 = 45f;
    public float tempoExtraPorFase = 15f;
    public float folgaParaDuasEstrelas = 1.6f;
    public int pontosPorEstrela = 50;
    public string prefixoDoRecorde = "UnifeiDucks_TempoFase";

    [Header("Estado atual (somente leitura em jogo)")]
    [SerializeField] private int pontosAtuais;
    [SerializeField] private int faseAtual = 1;
    [SerializeField] private int patosSatisfeitos;
    [SerializeField] private int patosPerdidos;
    [SerializeField] private int patosResolvidos;
    [SerializeField] private int patosNaFase;
    [SerializeField] private float tempoDaFase;
    [SerializeField] private int combo;
    [SerializeField] private int multiplicador = 1;
    [SerializeField] private int ultimasEstrelas;
    [SerializeField] private float ultimoTempo;
    [SerializeField] private int ultimoBonusDeTempo;
    [SerializeField] private bool ultimoBateuRecorde;
    [SerializeField] private int estrelasTotais;

    [Header("Fase com tempo (0 = sem limite)")]
    [Tooltip("Tempo máximo para concluir a fase. 0 = só conta o tempo, sem perder.")]
    [SerializeField] private float tempoLimiteDaFase;
    [SerializeField] private float tempoRestanteDaFase;
    [SerializeField] private float metaDeTresEstrelasDaFase;
    [SerializeField] private string objetivoDaFase = "";
    [SerializeField] private bool ultimaFaseFalhou;

    private const string CHAVE_ESTRELAS_TOTAIS = "UnifeiDucks_EstrelasTotais";
    private const string CHAVE_ESTRELAS_FASE = "UnifeiDucks_EstrelasFase";

    private float tempoUltimoCombo;

    // ================================ PROPRIEDADES =============================

    public int PontosAtuais => pontosAtuais;
    public int FaseAtual => faseAtual;
    public int PatosSatisfeitos => patosSatisfeitos;
    public int PatosPerdidos => patosPerdidos;
    public int PatosResolvidos => patosResolvidos;
    public int PatosNaFase => patosNaFase;

    public float TempoDaFase => tempoDaFase;
    public bool FaseEstaRodando { get; private set; }

    public int Combo => combo;
    public int Multiplicador => usarCombo ? multiplicador : 1;

    public float TempoRestanteDoCombo => (usarCombo && combo > 0)
        ? Mathf.Max(0f, tempoDoCombo - (Time.time - tempoUltimoCombo))
        : 0f;

    public int UltimasEstrelas => ultimasEstrelas;
    public float UltimoTempo => ultimoTempo;
    public int UltimoBonusDeTempo => ultimoBonusDeTempo;
    public bool UltimoBateuRecorde => ultimoBateuRecorde;
    public int EstrelasTotais => estrelasTotais;

    public bool TemLimiteDeTempo => tempoLimiteDaFase > 0f;
    public float TempoLimiteDaFase => tempoLimiteDaFase;
    public float TempoRestanteDaFase => tempoRestanteDaFase;
    public string ObjetivoDaFase => objetivoDaFase;
    public bool UltimaFaseFalhou => ultimaFaseFalhou;

    // O tempo só é medido se houver cronômetro ou limite de tempo.
    private bool MedeTempo => usarCronometro || tempoLimiteDaFase > 0f;

    // ================================ CICLO DE VIDA ============================

    private void Update()
    {
        if (FaseEstaRodando)
        {
            // BUGFIX: se a fase tem limite de tempo mas o cronômetro está desligado,
            // o tempo decorrido também precisa ser contado (senão a nota sairia
            // sempre 3 estrelas com tempo 0).
            if (MedeTempo)
            {
                tempoDaFase += Time.deltaTime;
            }

            if (tempoLimiteDaFase > 0f)
            {
                tempoRestanteDaFase = Mathf.Max(0f, tempoRestanteDaFase - Time.deltaTime);

                if (tempoRestanteDaFase <= 0f)
                {
                    FalharFase();
                    return;
                }
            }
        }

        if (!usarCombo || combo <= 0) return;
        if (Time.time - tempoUltimoCombo <= tempoDoCombo) return;

        combo = 0;
        multiplicador = 1;
        AoMudarCombo?.Invoke();
    }

    // ================================= PONTOS ==================================

    /// <summary>
    /// Aplica o multiplicador de combo, soma os pontos e dispara <see cref="AoMudarPontos"/>.
    /// Retorna o ganho efetivo (já com o multiplicador).
    /// </summary>
    public int GanharPontos(int quantidade)
    {
        if (quantidade == 0) return 0;

        int anterior = pontosAtuais;
        long total = (long)anterior + (long)quantidade * Multiplicador;

        pontosAtuais = ParaInteiroSeguro(total);
        AoMudarPontos?.Invoke(pontosAtuais);

        return pontosAtuais - anterior;
    }

    // ================================== FASES ==================================

    public void IniciarFase(int numeroDaFase, int totalDePatos,
                            float tempoLimite = 0f, string objetivo = null,
                            float metaTresEstrelas = 0f)
    {
        faseAtual = Mathf.Max(1, numeroDaFase);
        patosNaFase = Mathf.Max(0, totalDePatos);
        patosSatisfeitos = 0;
        patosPerdidos = 0;
        patosResolvidos = 0;

        tempoDaFase = 0f;
        tempoUltimoCombo = 0f;
        combo = 0;
        multiplicador = 1;
        FaseEstaRodando = true;

        // BUGFIX: limpa o resultado anterior para a UI não mostrar dados velhos.
        ultimasEstrelas = 0;
        ultimoTempo = 0f;
        ultimoBonusDeTempo = 0;
        ultimoBateuRecorde = false;
        ultimaFaseFalhou = false;

        tempoLimiteDaFase = Mathf.Max(0f, tempoLimite);
        tempoRestanteDaFase = tempoLimiteDaFase;
        metaDeTresEstrelasDaFase = Mathf.Max(0f, metaTresEstrelas);
        objetivoDaFase = string.IsNullOrEmpty(objetivo) ? "" : objetivo;

        AoMudarProgresso?.Invoke();
        AoMudarCombo?.Invoke();
    }

    /// <summary>
    /// Registra um pato satisfeito. Retorna os pontos ganhos (bônus + multiplicador).
    /// Ignorado se a fase não estiver rodando.
    /// </summary>
    public int RegistrarPatoSatisfeito()
    {
        if (!FaseEstaRodando) return 0;

        patosSatisfeitos++;
        patosResolvidos++;

        if (usarCombo)
        {
            combo++;
            tempoUltimoCombo = Time.time;
            multiplicador = CalcularMultiplicador(combo);
            AoMudarCombo?.Invoke();
        }

        int ganhoDoBonus = GanharPontos(bonusPorPatoSatisfeito);

        AoMudarProgresso?.Invoke();

        if (patosNaFase > 0 && patosResolvidos >= patosNaFase)
        {
            TerminarFase();
        }

        return ganhoDoBonus;
    }

    /// <summary>
    /// Registra um pato perdido (não conta como satisfeito) e zera o combo.
    /// A fase termina quando todos os patos forem resolvidos.
    /// </summary>
    public void RegistrarPatoPerdido()
    {
        if (!FaseEstaRodando) return;

        patosPerdidos++;
        patosResolvidos++;

        if (usarCombo)
        {
            combo = 0;
            multiplicador = 1;
            AoMudarCombo?.Invoke();
        }

        AoMudarProgresso?.Invoke();

        if (patosNaFase > 0 && patosResolvidos >= patosNaFase)
        {
            TerminarFase();
        }
    }

    private void TerminarFase()
    {
        if (!FaseEstaRodando) return; // impede conclusão dupla (bônus/estrelas repetidos)

        FaseEstaRodando = false;
        ultimaFaseFalhou = false;

        // BUGFIX: o combo não pode atravessar para a próxima fase.
        combo = 0;
        multiplicador = 1;
        AoMudarCombo?.Invoke();

        ultimoTempo = tempoDaFase;
        ultimasEstrelas = CalcularEstrelas(ultimoTempo);

        long bonus = (long)ultimasEstrelas * Mathf.Max(0, pontosPorEstrela);
        ultimoBonusDeTempo = ParaInteiroSeguro(bonus);

        // BUGFIX: sem tempo medido, não existe recorde (antes o recorde era
        // "batido" toda vez com tempo 0).
        if (MedeTempo && ultimoTempo > 0f)
        {
            float recordeAntigo = RecordeDaFase(faseAtual);
            ultimoBateuRecorde = recordeAntigo <= 0f || ultimoTempo < recordeAntigo;

            if (ultimoBateuRecorde)
            {
                PlayerPrefs.SetFloat(prefixoDoRecorde + faseAtual, ultimoTempo);
            }
        }
        else
        {
            ultimoBateuRecorde = false;
        }

        // BUGFIX: guarda apenas o MELHOR resultado de cada fase; repetir uma fase
        // não infla mais o total de estrelas.
        int melhorAnterior = EstrelasDaFase(faseAtual);

        if (ultimasEstrelas > melhorAnterior)
        {
            PlayerPrefs.SetInt(CHAVE_ESTRELAS_FASE + faseAtual, ultimasEstrelas);
            estrelasTotais = Mathf.Max(0, estrelasTotais + ultimasEstrelas - melhorAnterior);
            PlayerPrefs.SetInt(CHAVE_ESTRELAS_TOTAIS, estrelasTotais);
        }

        PlayerPrefs.Save();

        if (ultimoBonusDeTempo > 0)
        {
            GanharPontos(ultimoBonusDeTempo);
        }

        AoMudarProgresso?.Invoke();
        AoCompletarFase?.Invoke();
    }

    public void FalharFase()
    {
        if (!FaseEstaRodando) return;

        FaseEstaRodando = false;
        ultimaFaseFalhou = true;

        combo = 0;
        multiplicador = 1;

        Debug.Log($"GerenciadorDeJogo: fase {faseAtual} falhou (tempo esgotado).");

        GerenciadorDeAudio.Instancia?.TocarErro();

        AoMudarCombo?.Invoke();
        AoMudarProgresso?.Invoke();
        AoFalharFase?.Invoke();
    }

    // ============================ COMBO E ESTRELAS =============================

    private int CalcularMultiplicador(int comboAtual)
    {
        if (comboAtual >= Mathf.Max(2, patosParaCombo3)) return 3;
        if (comboAtual >= Mathf.Max(1, patosParaCombo2)) return 2;
        return 1;
    }

    public int CalcularEstrelas(float tempo) => CalcularEstrelas(tempo, faseAtual);

    /// <summary>Calcula as estrelas de uma fase específica (útil para telas de seleção).</summary>
    public int CalcularEstrelas(float tempo, int fase)
    {
        float meta = TempoParaTresEstrelas(fase);

        if (tempo <= meta) return 3;
        if (tempo <= meta * Mathf.Max(1.01f, folgaParaDuasEstrelas)) return 2;
        return 1;
    }

    public float TempoParaTresEstrelas(int fase)
    {
        // BUGFIX: a meta personalizada vale para a fase atual; para outras fases
        // usa-se a fórmula padrão (antes a meta "vazava" para qualquer fase).
        if (fase == faseAtual && metaDeTresEstrelasDaFase > 0f)
        {
            return metaDeTresEstrelasDaFase;
        }

        float meta = tempoTresEstrelasFase1 + tempoExtraPorFase * Mathf.Max(0, fase - 1);
        return Mathf.Max(0.01f, meta);
    }

    public float RecordeDaFase(int fase)
    {
        return PlayerPrefs.GetFloat(prefixoDoRecorde + fase, 0f);
    }

    /// <summary>Melhor quantidade de estrelas já feita naquela fase (0 a 3).</summary>
    public int EstrelasDaFase(int fase)
    {
        return PlayerPrefs.GetInt(CHAVE_ESTRELAS_FASE + fase, 0);
    }

    // =================================== LOJA ==================================

    /// <summary>
    /// Fecha o HUD da loja e devolve o jogo ao normal.
    /// Use este método no OnClick do botão Sair/Exit da loja.
    /// </summary>
    public void FecharLoja()
    {
        LojaInteracao loja = FindAnyObjectByType<LojaInteracao>(FindObjectsInactive.Include);

        if (loja != null)
        {
            loja.FecharLoja();
            return;
        }

        // Sem o componente da loja, pelo menos evita o jogo ficar pausado.
        Time.timeScale = 1f;
        Debug.LogWarning("GerenciadorDeJogo.FecharLoja: nenhum LojaInteracao encontrado na cena.", this);
    }
    // ================================== APOIO ==================================

    /// <summary>Converte um long para int saturando nos limites (evita overflow).</summary>
    private static int ParaInteiroSeguro(long valor)
    {
        if (valor > int.MaxValue) return int.MaxValue;
        if (valor < int.MinValue) return int.MinValue;
        return (int)valor;
    }
}