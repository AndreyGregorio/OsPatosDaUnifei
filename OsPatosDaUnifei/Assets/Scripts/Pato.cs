using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Pato : MonoBehaviour
{
    public float velocidade = 3f;
    public string tagDaComida = "ComidaPato";
    public float raioDeVisao = 25f;
    public float raioDeChamado = 40f;
    public float distanciaParaComer = 1.5f;
    public float intervaloBusca = 0.1f;
    public float tempoMaximoEmpacado = 4f;
    public int porcoesNecessarias = 2;
    public int porcoesComidas = 0;
    public bool satisfeito = false;
    public string nomeDaEspecie = "Comum";
    public int pontosPorPorcao = 0;
    public Color corDaEspecie = Color.white;
    public bool fogeDoJogador = false;
    public float distanciaDeFuga = 22f;
    public float tempoDeVida = 0f;
    public bool temComidaFavorita = false;
    public TipoDeComida comidaFavorita = TipoDeComida.Alface;
    public int bonusDaComidaFavorita = 15;
    public Color corDaComidaFavorita = new Color(0.65f, 1f, 0.75f);
    public float tempoMinParado = 3f;
    public float tempoMaxParado = 6f;
    public float tempoCaminhando = 2f;
    public bool pintarQuandoSatisfeito = true;
    public Color corSatisfeito = new Color(1f, 0.93f, 0.55f);
    public bool mostrarFeedback = true;
    public float alturaDoFeedback = 3.2f;
    public float tamanhoDoNumero = 2.6f;
    public bool mostrarIconeDeFome = true;
    public Color corDoNumero = new Color(1f, 0.95f, 0.6f);
    public Color corDoBonus = new Color(0.6f, 1f, 0.6f);
    [SerializeField] private Transform alvoAtual;
    [SerializeField] private bool tagValida = true;

    
    private static readonly List<Pato> todos = new List<Pato>();
    public static IReadOnlyList<Pato> Todos => todos;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Collider2D colisor;
    private Vector2 direcaoMovimento;
    private Transform alvoComida;
    private bool estaComendo;
    private Vector3 escalaOriginal;
    private float tempoEmpacado;
    private float menorDistancia;
    private Transform comidaIgnorada;
    private float ignorarComidaAte;
    private float nascimento;
    private bool foiEmbora;
    private float proximaChecagemDeProximidade;
    private float tempoAmostraDeProgresso;

    // Folga além do collider do pato para considerar a comida "em cima" dele.
    private const float FolgaDoCorpoParaComer = 0.45f;
    // A checagem de progresso é feita em intervalos fixos para não depender do FPS.
    private const float IntervaloDeAmostraDeProgresso = 0.2f;
    private const float DistanciaDeProgressoMinima = 0.1f;
    // Depois de desistir, a comida fica ignorada só por este tempo (nunca para sempre).
    private const float TempoDeIgnorarComida = 3f;

    
    
    
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        colisor = GetComponent<Collider2D>();
        escalaOriginal = transform.localScale;

        // O pato precisa responder ao milho mesmo parado; sem isto o corpo
        // dorme e só acorda quando começa a andar ou é empurrado.
        if (rb != null)
        {
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.WakeUp();
        }
    }

    void OnEnable()
    {
        if (!todos.Contains(this)) todos.Add(this);
    }

    void OnDisable()
    {
        todos.Remove(this);
    }

    void Start()
    {
        nascimento = Time.time;

        AplicarCorDaEspecie();

        
        if (mostrarIconeDeFome) IconeDeFome.CriarEm(this);

        StartCoroutine(RotinaDoPato());
        StartCoroutine(BuscarComidaPeriodicamente());
    }

    public void AplicarCorDaEspecie()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return;

        spriteRenderer.color = corDaEspecie;
    }

    public static void ChamarPatos(Transform comida)
    {
        ChamarPatos(comida, false);
    }

    public static void ChamarPatos(Transform comida, bool chamarTodos)
    {
        if (comida == null) return;

        for (int i = todos.Count - 1; i >= 0; i--)
        {
            Pato pato = todos[i];

            if (pato == null)      
            {
                todos.RemoveAt(i);
                continue;
            }

            pato.ReceberChamado(comida, chamarTodos);
        }
    }

    
    
    
    
    public static bool AlguemQuerComer(Transform comida)
    {
        if (comida == null) return false;

        for (int i = todos.Count - 1; i >= 0; i--)
        {
            Pato pato = todos[i];

            if (pato == null)
            {
                todos.RemoveAt(i);
                continue;
            }

            if (pato.alvoComida == comida) return true;
        }

        return false;
    }

    void ReceberChamado(Transform comida, bool ignorarDistancia)
    {
        if (satisfeito || comida == null) return;
        if (comida == comidaIgnorada && Time.time < ignorarComidaAte) return;
        if (!ComidaComTipo.PodeComer(comida.gameObject)) return;

        // Se a comida caiu em cima/perto do pato, come agora, sem depender de
        // trigger, de física ou de o pato conseguir andar até ela.
        if (ComidaAoAlcance(comida))
        {
            ComerComida(comida);
            return;
        }

        float distancia = Vector2.Distance(PosicaoDoPe(), comida.position);
        if (ignorarDistancia || distancia <= raioDeChamado)
        {
            DefinirAlvo(comida);
        }
    }

    void DefinirAlvo(Transform comida)
    {
        alvoComida = comida;
        alvoAtual = comida;
        tempoEmpacado = 0f;
        tempoAmostraDeProgresso = 0f;
        menorDistancia = float.MaxValue;

        if (rb != null) rb.WakeUp();
    }

    
    
    
    IEnumerator BuscarComidaPeriodicamente()
    {
        var espera = new WaitForSeconds(intervaloBusca);

        while (true)
        {
            if (!satisfeito && alvoComida == null) ProcurarComida();
            yield return espera;
        }
    }

    void ProcurarComida()
    {
        GameObject[] comidas = BuscarComidasComTag();
        if (comidas == null) return;

        float menorDistanciaEncontrada = raioDeVisao;
        Transform maisPerto = null;

        foreach (GameObject comida in comidas)
        {
            if (comida == null) continue;
            if (!ComidaComTipo.PodeComer(comida)) continue;
            if (comida.transform == comidaIgnorada && Time.time < ignorarComidaAte) continue;

            float distancia = Vector2.Distance(PosicaoDoPe(), comida.transform.position);
            if (distancia < menorDistanciaEncontrada)
            {
                menorDistanciaEncontrada = distancia;
                maisPerto = comida.transform;
            }
        }

        // Só troca de alvo se achou alguma comida; antes isto zerava o alvo
        // a cada 0,1 s quando nada era encontrado.
        if (maisPerto != null) DefinirAlvo(maisPerto);
    }

    GameObject[] BuscarComidasComTag()
    {
        if (!tagValida) return null;

        try
        {
            return GameObject.FindGameObjectsWithTag(tagDaComida);
        }
        catch (UnityException)
        {
            tagValida = false;
            Debug.LogError($"Pato: a tag '{tagDaComida}' não existe no projeto. " +
                           "Crie em Edit > Project Settings > Tags and Layers e marque a comida com ela.", this);
            return null;
        }
    }

    // Rede de segurança independente de OnTriggerEnter2D: procura comida
    // encostada no pato (inclusive recém-instanciada em cima dele ou que
    // acabou de sair do tempo de proteção).
    void VerificarComidaProxima()
    {
        if (satisfeito || estaComendo) return;
        if (Time.time < proximaChecagemDeProximidade) return;
        proximaChecagemDeProximidade = Time.time + Mathf.Max(0.02f, intervaloBusca);

        GameObject[] comidas = BuscarComidasComTag();
        if (comidas == null) return;

        Transform maisPerto = null;
        float menorDistanciaEncontrada = float.MaxValue;

        foreach (GameObject comida in comidas)
        {
            if (comida == null) continue;
            if (!ComidaComTipo.PodeComer(comida)) continue;
            if (!ComidaAoAlcance(comida.transform)) continue;

            float distancia = Vector2.Distance(PosicaoDoPe(), comida.transform.position);
            if (distancia < menorDistanciaEncontrada)
            {
                menorDistanciaEncontrada = distancia;
                maisPerto = comida.transform;
            }
        }

        if (maisPerto != null) ComerComida(maisPerto);
    }

    bool ComidaAoAlcance(Transform comida)
    {
        if (comida == null) return false;

        // Distância usada até agora: do pé do pato até a comida.
        if (Vector2.Distance(PosicaoDoPe(), comida.position) <= distanciaParaComer) return true;

        // E também considera comida que está em cima do corpo do pato,
        // mesmo que o centro dela ainda esteja longe do pé.
        if (colisor != null)
        {
            Collider2D colisorComida = comida.GetComponent<Collider2D>();
            if (colisorComida != null)
            {
                Bounds meu = colisor.bounds;
                Bounds dela = colisorComida.bounds;
                bool pertoX = meu.min.x - FolgaDoCorpoParaComer <= dela.max.x &&
                              dela.min.x - FolgaDoCorpoParaComer <= meu.max.x;
                bool pertoY = meu.min.y - FolgaDoCorpoParaComer <= dela.max.y &&
                              dela.min.y - FolgaDoCorpoParaComer <= meu.max.y;
                if (pertoX && pertoY) return true;
            }
        }

        return false;
    }

    
    
    
    IEnumerator RotinaDoPato()
    {
        while (true)
        {
            
            if (alvoComida != null)
            {
                yield return new WaitForSeconds(0.5f);
                continue;
            }

            int acao = Random.Range(0, 2); 

            if (acao == 0)
            {
                direcaoMovimento = Vector2.zero;
                yield return new WaitForSeconds(Random.Range(tempoMinParado, tempoMaxParado));
            }
            else
            {
                float angulo = Random.Range(0f, 360f);
                direcaoMovimento = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)).normalized;
                yield return new WaitForSeconds(tempoCaminhando);
            }
        }
    }

    
    
    
    void Update()
    {
        // Milho que caiu em cima do pato é comido na hora, mesmo sem trigger.
        VerificarComidaProxima();

        if (alvoComida != null)
        {
            Vector2 meuPe = PosicaoDoPe();
            float distancia = Vector2.Distance(meuPe, alvoComida.position);

            if (ComidaAoAlcance(alvoComida))
            {
                ComerAlvo();
            }
            else
            {
                // Avalia o progresso em intervalos fixos. O teste antigo
                // (0,02 por quadro) falhava em FPS alto e marcava o pato como
                // empacado mesmo andando.
                tempoAmostraDeProgresso += Time.deltaTime;
                if (tempoAmostraDeProgresso >= IntervaloDeAmostraDeProgresso)
                {
                    float decorrido = tempoAmostraDeProgresso;
                    tempoAmostraDeProgresso = 0f;

                    if (distancia < menorDistancia - DistanciaDeProgressoMinima)
                    {
                        menorDistancia = distancia;
                        tempoEmpacado = 0f;
                    }
                    else
                    {
                        tempoEmpacado += decorrido;
                    }
                }

                if (tempoEmpacado >= tempoMaximoEmpacado)
                {
                    DesistirDoAlvo();
                }
                else
                {
                    float alturaDoCorpo = transform.position.y - meuPe.y;

                    Vector2 destino = new Vector2(alvoComida.position.x,
                                                  alvoComida.position.y + alturaDoCorpo);

                    direcaoMovimento = (destino - (Vector2)transform.position).normalized;
                }
            }
        }
        else
        {
            alvoComida = null;
            alvoAtual = null;
            tempoEmpacado = 0f;
            tempoAmostraDeProgresso = 0f;
        }

        AtualizarFuga();
        AtualizarTempoDeVida();

        if (animator != null)
        {
            
            animator.SetFloat("Velocidade", direcaoMovimento.sqrMagnitude);

            if (Mathf.Abs(direcaoMovimento.x) > 0.01f)
            {
                animator.SetFloat("MovX", direcaoMovimento.x);
            }
        }
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        if (direcaoMovimento.sqrMagnitude > 0.001f && rb.IsSleeping()) rb.WakeUp();

        rb.linearVelocity = direcaoMovimento * velocidade;
    }

    
    
    
    void AtualizarFuga()
    {
        if (!fogeDoJogador || satisfeito || alvoComida != null) return;

        Player jogador = AcharJogador();
        if (jogador == null) return;

        Vector2 diferenca = (Vector2)transform.position - (Vector2)jogador.transform.position;

        if (diferenca.magnitude > distanciaDeFuga) return;

        direcaoMovimento = diferenca.sqrMagnitude > 0.01f ? diferenca.normalized : Vector2.right;
    }

    void AtualizarTempoDeVida()
    {
        if (tempoDeVida <= 0f || satisfeito || foiEmbora) return;
        if (Time.time - nascimento < tempoDeVida) return;

        IrEmbora();
    }

    void IrEmbora()
    {
        foiEmbora = true;
        satisfeito = true;   

        alvoComida = null;
        alvoAtual = null;

        
        GerenciadorDeJogo.Instancia.RegistrarPatoPerdido();

        ExplosaoDeParticulas.Soltar(transform.position + Vector3.up * alturaDoFeedback,
                                    new Color(1f, 0.85f, 0.35f), 10, 0.9f);
        GerenciadorDeAudio.Instancia.TocarQuack();

        Destroy(gameObject);
    }

    private static Player jogadorCache;

    static Player AcharJogador()
    {
        if (jogadorCache == null) jogadorCache = FindAnyObjectByType<Player>();
        return jogadorCache;
    }

    Vector2 PosicaoDoPe()
    {
        if (spriteRenderer != null)
        {
            return new Vector2(transform.position.x, spriteRenderer.bounds.min.y);
        }

        return transform.position;
    }

    void DesistirDoAlvo()
    {
        if (alvoComida == null) return;

        comidaIgnorada = alvoComida;
        ignorarComidaAte = Time.time + TempoDeIgnorarComida;

        alvoComida = null;
        alvoAtual = null;
        tempoEmpacado = 0f;
        tempoAmostraDeProgresso = 0f;
        menorDistancia = float.MaxValue;
        direcaoMovimento = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Debug.Log("Pato desistiu: não conseguiu chegar no milho (caiu em lugar inalcançável?).");
    }

    
    
    
    void ComerAlvo()
    {
        if (alvoComida == null) return;
        ComerComida(alvoComida);
    }

    void ComerComida(Transform comida)
    {
        if (estaComendo || satisfeito || comida == null) return;

        if (!ComidaComTipo.PodeComer(comida.gameObject))
        {
            if (alvoComida == comida)
            {
                alvoComida = null;
                alvoAtual = null;
            }
            return;
        }

        estaComendo = true;

        try
        {
            if (alvoComida == comida)
            {
                alvoComida = null;
                alvoAtual = null;
            }
            if (alvoAtual == comida) alvoAtual = null;

            Collider2D colisorDaComida = comida.GetComponent<Collider2D>();
            if (colisorDaComida != null) colisorDaComida.enabled = false;

            TipoDeComida tipoDaComida = ComidaComTipo.TipoDe(comida.gameObject);
            bool ehAFavorita = temComidaFavorita && tipoDaComida == comidaFavorita;

            // Marca antes do Destroy: Destroy só remove no fim do quadro, e
            // outro pato (ou o jogador) não pode comer a mesma comida.
            ComidaComTipo.MarcarComoConsumida(comida.gameObject);
            Destroy(comida.gameObject);

            direcaoMovimento = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;

            porcoesComidas++;

            GerenciadorDeJogo gerenciador = GerenciadorDeJogo.Instancia;
            int valorDaPorcao = pontosPorPorcao > 0
                ? pontosPorPorcao
                : (gerenciador != null ? gerenciador.pontosPorPorcao : 0);

            if (ehAFavorita) valorDaPorcao += bonusDaComidaFavorita;

            int ganho = gerenciador != null ? gerenciador.GanharPontos(valorDaPorcao) : valorDaPorcao;

            MostrarFeedback("+" + ganho, ehAFavorita ? corDaComidaFavorita : corDoNumero, 7, false);

            Debug.Log($"{nomeDaEspecie} comeu {ComidaComTipo.NomeDe(tipoDaComida)}: " +
                      $"{porcoesComidas}/{porcoesNecessarias} porções (+{ganho}).");

            if (porcoesComidas >= porcoesNecessarias)
            {
                FicarSatisfeito();
            }
        }
        finally
        {
            // Se algo falhar no meio, o pato não pode ficar travado com
            // estaComendo = true e parar de comer para sempre.
            estaComendo = false;
        }
    }

    void FicarSatisfeito()
    {
        satisfeito = true;
        alvoComida = null;
        alvoAtual = null;
        direcaoMovimento = Vector2.zero;

        if (pintarQuandoSatisfeito && spriteRenderer != null)
        {
            spriteRenderer.color = corSatisfeito;
        }

        
        int ganhoDoBonus = GerenciadorDeJogo.Instancia.RegistrarPatoSatisfeito();

        
        MostrarFeedback("+" + ganhoDoBonus, corDoBonus, 14, true);
    }

    /// <summary>Faz o pato voltar a ficar com fome (usado na fase livre, a cada 60 s).</summary>
    public void VoltarAFicarComFome()
    {
        satisfeito = false;
        foiEmbora = false;
        porcoesComidas = 0;
        alvoComida = null;
        alvoAtual = null;
        comidaIgnorada = null;
        ignorarComidaAte = 0f;
        estaComendo = false;
        tempoEmpacado = 0f;
        tempoAmostraDeProgresso = 0f;
        menorDistancia = float.MaxValue;
        proximaChecagemDeProximidade = 0f;
        direcaoMovimento = Vector2.zero;
        nascimento = Time.time;

        if (rb != null) rb.linearVelocity = Vector2.zero;

        AplicarCorDaEspecie();
    }

    
    
    
    void MostrarFeedback(string texto, Color cor, int quantidadeDeParticulas, bool ehBonus)
    {
        if (!mostrarFeedback) return;

        Vector3 onde = transform.position + Vector3.up * alturaDoFeedback;

        NumeroFlutuante.Criar(onde, texto, cor, ehBonus ? tamanhoDoNumero * 1.5f : tamanhoDoNumero);

        ExplosaoDeParticulas.Soltar(onde, cor,
                                    ehBonus ? quantidadeDeParticulas * 2 : quantidadeDeParticulas,
                                    ehBonus ? 1.3f : 0.8f);

        GerenciadorDeAudio audio = GerenciadorDeAudio.Instancia;
        audio.TocarComer();
        audio.TocarMoeda();
        if (ehBonus) audio.TocarQuack();

        StartCoroutine(Pulinho(ehBonus ? 0.28f : 0.16f));
    }

    IEnumerator Pulinho(float forca)
    {
        const float duracao = 0.22f;

        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duracao;

            float pulso = 1f + forca * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            transform.localScale = escalaOriginal * pulso;

            yield return null;
        }

        transform.localScale = escalaOriginal;
    }

    
    
    void OnTriggerEnter2D(Collider2D outro)
    {
        TentarComerPeloTrigger(outro);
    }

    // OnTriggerStay cobre o caso em que o milho já está sobreposto ao pato:
    // o Enter só acontece uma vez (e pode ter caído durante a proteção da
    // comida). O Stay tenta de novo enquanto houver sobreposição.
    void OnTriggerStay2D(Collider2D outro)
    {
        TentarComerPeloTrigger(outro);
    }

    void TentarComerPeloTrigger(Collider2D outro)
    {
        if (outro == null || satisfeito || estaComendo) return;
        if (!outro.CompareTag(tagDaComida)) return;
        if (!ComidaComTipo.PodeComer(outro.gameObject)) return;

        ComerComida(outro.transform);
    }

    void OnDrawGizmosSelected()
    {
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, raioDeVisao);

        
        Gizmos.color = new Color(0.2f, 0.6f, 1f);
        Gizmos.DrawWireSphere(transform.position, raioDeChamado);

        
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaParaComer);
    }
}
