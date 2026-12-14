using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class InventarioPlayer : MonoBehaviour
{
    public int[] quantidades = new int[3];
    public int capacidadeMaxima = 20;
    public TipoDeComida tipoSelecionado = TipoDeComida.Milho;
    public GameObject comidaPrefab;
    public float distanciaDoArremesso = 4.5f;
    public float distanciaMinimaDoArremesso = 3.5f;
    public float intervaloEntreArremessos = 0.25f;
    public bool paoChamaTodosOsPatos = true;

    [Header("Recolher comida do chão com R")]
    [Tooltip("Raio do R para recolher comida normal do mapa (ComidaMapa).")]
    public float raioDeRecolhimento = 2.8f;

    [Tooltip("De quanto em quanto tempo procura milho normal perto do pé (coleta automática ao passar por perto)")]
    public float intervaloDeChecagem = 0.12f;

    [Tooltip("Apertar R perto de uma comida que você jogou devolve ela para a mochila.")]
    public bool permitirRecolherComidaJogada = true;

    [Tooltip("Raio do R para recolher comida jogada (ComidaPato).")]
    public float raioDeRecolhimentoJogada = 5.5f;

    [Header("Comida jogada com F")]
    [Tooltip("Segundos em que os patos não podem comer a comida recém-jogada, para dar tempo de pegá-la de volta com R.")]
    public float tempoDeProtecaoDaComidaJogada = 0f;

    private Vector2 ultimaDirecao = Vector2.down;
    private float podeJogarEm;
    private float proximaChecagem;
    private Rigidbody2D rb;
    private SpriteRenderer desenho;
    private Collider2D colisor;
    private float proximoAvisoRecolher;
    private float proximoAvisoMochilaCheia;

    public int quantidadeDeComida => QuantidadeDe(tipoSelecionado);

    public int QuantidadeDe(TipoDeComida tipo)
    {
        int indice = (int)tipo;
        if (quantidades == null || indice < 0 || indice >= quantidades.Length) return 0;
        return quantidades[indice];
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        desenho = GetComponent<SpriteRenderer>();
        colisor = GetComponent<Collider2D>();

        if (raioDeRecolhimento <= 0.1f) raioDeRecolhimento = 2.8f;
        if (raioDeRecolhimentoJogada <= 0.1f) raioDeRecolhimentoJogada = 5.5f;
        if (intervaloDeChecagem <= 0.01f) intervaloDeChecagem = 0.12f;

        if (quantidades == null || quantidades.Length < 3)
        {
            int[] novas = new int[3];
            if (quantidades != null)
            {
                for (int i = 0; i < quantidades.Length && i < novas.Length; i++) novas[i] = quantidades[i];
            }
            quantidades = novas;
        }

        if (distanciaDoArremesso < distanciaMinimaDoArremesso)
        {
            Debug.LogWarning($"InventarioPlayer: 'Distancia Do Arremesso' estava em {distanciaDoArremesso}, " +
                             $"que é menor que o corpo do jogador — a comida cairia debaixo dele. " +
                             $"Usei {distanciaMinimaDoArremesso}.", this);
            distanciaDoArremesso = distanciaMinimaDoArremesso;
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
            ultimaDirecao = rb.linearVelocity.normalized;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        if (teclado == null && controle == null) return;

        if (Time.time >= proximaChecagem)
        {
            proximaChecagem = Time.time + Mathf.Max(0.03f, intervaloDeChecagem);
            TentarRecolherPerto();
        }

        if (teclado != null)
        {
            if (teclado.digit1Key.wasPressedThisFrame) Selecionar(TipoDeComida.Milho);
            if (teclado.digit2Key.wasPressedThisFrame) Selecionar(TipoDeComida.Alface);
            if (teclado.digit3Key.wasPressedThisFrame) Selecionar(TipoDeComida.Pao);
        }

        // No controle, L1/R1 trocam o tipo de comida (o teclado continua com 1/2/3).
        int troca = ControlesJogo.DirecaoDeTrocaDeComida();
        if (troca != 0) TrocarTipoSelecionado(troca);

        // F/X e R/Quadrado (teclado ou controle).
        if (ControlesJogo.ApertouJogarComida()) JogarComida();
        if (ControlesJogo.ApertouRecolherComida()) TentarRecolherComR();
    }

    void Selecionar(TipoDeComida tipo)
    {
        if (tipoSelecionado == tipo) return;
        tipoSelecionado = tipo;
        GerenciadorDeAudio.Instancia.TocarMoeda();
        Debug.Log($"Comida selecionada: {ComidaComTipo.NomeDe(tipo)} ({QuantidadeDe(tipo)} na mochila).");
    }

    void TrocarTipoSelecionado(int passo)
    {
        int total = System.Enum.GetValues(typeof(TipoDeComida)).Length;
        int atual = (int)tipoSelecionado;
        int proximo = ((atual + passo) % total + total) % total;
        Selecionar((TipoDeComida)proximo);
    }

    void JogarComida()
    {
        if (Time.time < podeJogarEm) return;

        TipoDeComida tipo = tipoSelecionado;

        if (QuantidadeDe(tipo) <= 0)
        {
            GerenciadorDeAudio.Instancia.TocarErro();
            Debug.Log($"Mochila sem {ComidaComTipo.NomeDe(tipo)}! Pegue comida no mapa " +
                      "(teclas 1, 2 e 3 ou L1/R1 no controle trocam o tipo que você joga).");
            return;
        }

        if (comidaPrefab == null)
        {
            Debug.LogError("InventarioPlayer: arraste o MIlho.prefab no campo 'Comida Prefab' do Inspector.", this);
            return;
        }

        quantidades[(int)tipo]--;
        podeJogarEm = Time.time + intervaloEntreArremessos;

        Vector2 chao = PosicaoDoChao();
        float distancia = Mathf.Max(distanciaDoArremesso, distanciaMinimaDoArremesso);
        Vector2 posicaoDrop = chao + ultimaDirecao * distancia;

        GameObject comidaJogada = Instantiate(comidaPrefab, posicaoDrop, Quaternion.identity);

        comidaJogada.tag = "ComidaPato";

        ComidaComTipo etiqueta = ComidaComTipo.Marcar(comidaJogada, tipo);
        if (etiqueta != null)
            etiqueta.podeSerComidaEm = Time.time + Mathf.Max(0f, tempoDeProtecaoDaComidaJogada);

        bool chamaTodos = paoChamaTodosOsPatos && tipo == TipoDeComida.Pao;
        Pato.ChamarPatos(comidaJogada.transform, chamaTodos);

        if (Time.time >= proximoAvisoRecolher)
        {
            proximoAvisoRecolher = Time.time + 6f;
            NumeroFlutuante.Criar(PosicaoDoChao() + Vector2.up * 3f,
                                  "R ou Quadrado pega de volta",
                                  new Color(1f, 0.92f, 0.45f), 1.5f);
        }

        Debug.Log($"{ComidaComTipo.NomeDe(tipo)} jogado no chão! " +
                  $"Restam {QuantidadeDe(tipo)} na mochila.");
    }

    Vector2 PosicaoDoChao()
    {
        if (desenho != null) return new Vector2(transform.position.x, desenho.bounds.min.y);
        if (colisor != null) return new Vector2(transform.position.x, colisor.bounds.center.y);
        return transform.position;
    }

    void OnTriggerEnter2D(Collider2D outro)
    {
        if (outro == null) return;
        if (!outro.CompareTag("ComidaMapa")) return;

        Recolher(outro);
    }

    void TentarRecolherPerto()
    {
        Vector2 chao = PosicaoDoChao();
        Collider2D[] achados = Physics2D.OverlapCircleAll(chao, raioDeRecolhimento);

        for (int i = 0; i < achados.Length; i++)
        {
            Collider2D achado = achados[i];

            if (achado == null) continue;
            if (!achado.CompareTag("ComidaMapa")) continue;

            Recolher(achado);
        }
    }

    void TentarRecolherComR()
    {
        Vector2 chao = PosicaoDoChao();
        float raio = Mathf.Max(raioDeRecolhimento, raioDeRecolhimentoJogada);
        Collider2D[] achados = Physics2D.OverlapCircleAll(chao, raio);

        Collider2D maisPerto = null;
        float menorDistancia = float.MaxValue;

        for (int i = 0; i < achados.Length; i++)
        {
            Collider2D achado = achados[i];
            if (achado == null || !achado.enabled) continue;

            bool comidaMapa = achado.CompareTag("ComidaMapa");
            bool comidaJogada = achado.CompareTag("ComidaPato");
            if (!comidaMapa && !comidaJogada) continue;
            if (comidaJogada && !permitirRecolherComidaJogada) continue;

            float limite = comidaJogada ? raioDeRecolhimentoJogada : raioDeRecolhimento;
            float distancia = Vector2.Distance(chao, achado.transform.position);
            if (distancia > limite) continue;

            if (distancia < menorDistancia)
            {
                menorDistancia = distancia;
                maisPerto = achado;
            }
        }

        if (maisPerto != null)
        {
            Recolher(maisPerto);
            return;
        }

        NumeroFlutuante.Criar(PosicaoDoChao() + Vector2.up * 2.8f,
                              "Nada para recolher",
                              new Color(0.85f, 0.9f, 1f), 1.4f);
    }

    void Recolher(Collider2D comida)
    {
        if (comida == null) return;
        if (!comida.enabled) return;

        TipoDeComida tipo = ComidaComTipo.TipoDe(comida.gameObject);
        int indice = (int)tipo;

        if (quantidades == null || indice < 0 || indice >= quantidades.Length) return;

        if (quantidades[indice] >= capacidadeMaxima)
        {
            AvisarMochilaCheia(tipo);
            return;
        }

        quantidades[indice]++;
        GerenciadorDeAudio.Instancia.TocarMoeda();

        Vector3 onde = comida.transform.position + Vector3.up * 1.2f;
        NumeroFlutuante.Criar(onde, "+1", ComidaComTipo.CorDe(tipo), 1.5f);

        ComidaComTipo.MarcarComoConsumida(comida.gameObject);
        comida.enabled = false;
        Destroy(comida.gameObject);
    }

    void AvisarMochilaCheia(TipoDeComida tipo)
    {
        if (Time.time < proximoAvisoMochilaCheia) return;
        proximoAvisoMochilaCheia = Time.time + 2.5f;

        GerenciadorDeAudio.Instancia.TocarErro();

        Vector3 onde = PosicaoDoChao() + Vector2.up * 2.6f;
        NumeroFlutuante.Criar(onde, "Mochila cheia!", new Color(1f, 0.85f, 0.35f), 1.8f);

        Debug.Log($"Mochila cheia de {ComidaComTipo.NomeDe(tipo)} ({capacidadeMaxima}). " +
                  "Aperte R (ou Quadrado no controle) para recolher a comida do chão.");
    }
}