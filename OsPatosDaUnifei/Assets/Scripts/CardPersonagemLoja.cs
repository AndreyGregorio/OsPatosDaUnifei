using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardPersonagemLoja : MonoBehaviour
{
    [SerializeField] private DadosPersonagem personagem;
    [SerializeField] private Button botaoComprar;

    [Header("Opcional")]
    [SerializeField] private Image imagemRetrato;
    [SerializeField] private TMP_Text textoNome;
    [SerializeField] private TMP_Text textoPreco;
    [SerializeField] private TMP_Text textoBotaoComprar;
    [SerializeField] private Sprite spriteComprado;

    private Sprite spriteOriginalDoBotao;
    private GerenciadorDeJogo gerenciador;

    private void Awake()
    {
        if (botaoComprar == null) botaoComprar = GetComponentInChildren<Button>(true);

        if (botaoComprar != null && botaoComprar.image != null)
            spriteOriginalDoBotao = botaoComprar.image.sprite;
    }

    private void OnEnable()
    {
        if (botaoComprar != null) botaoComprar.onClick.AddListener(Comprar);

        gerenciador = GerenciadorDeJogo.Instancia;
        if (gerenciador != null) gerenciador.OnMoedasAlteradas += AoMudarMoedas;
        if (GerenciadorPersonagens.Instancia != null) GerenciadorPersonagens.Instancia.OnPersonagensAtualizados += Atualizar;

        Atualizar();
    }

    private void OnDisable()
    {
        if (botaoComprar != null) botaoComprar.onClick.RemoveListener(Comprar);

        if (gerenciador != null) gerenciador.OnMoedasAlteradas -= AoMudarMoedas;
        gerenciador = null;
        if (GerenciadorPersonagens.Instancia != null) GerenciadorPersonagens.Instancia.OnPersonagensAtualizados -= Atualizar;
    }

    private void AoMudarMoedas(int _) => Atualizar();

    private void Comprar()
    {
        if (personagem == null || GerenciadorPersonagens.Instancia == null) return;

        GerenciadorPersonagens.Instancia.TentarComprar(personagem);
        Atualizar();
    }

    public void Atualizar()
    {
        if (personagem == null)
        {
            Debug.LogWarning($"CardPersonagemLoja ({name}): arraste um DadosPersonagem no campo Personagem.", this);
            return;
        }

        if (imagemRetrato != null && personagem.retrato != null) imagemRetrato.sprite = personagem.retrato;
        if (textoNome != null) textoNome.text = personagem.nome;
        if (textoPreco != null) textoPreco.text = personagem.preco.ToString();

        bool comprado = GerenciadorPersonagens.Instancia != null &&
                        GerenciadorPersonagens.Instancia.EstaDesbloqueado(personagem);

        int saldo = gerenciador != null ? gerenciador.Moedas : 0;

        if (textoBotaoComprar != null)
        {
            textoBotaoComprar.text = comprado ? "Comprado"
                : saldo >= personagem.preco ? $"Comprar ({personagem.preco})"
                : $"Faltam {personagem.preco - saldo}";
        }

        if (botaoComprar != null)
        {
            botaoComprar.interactable = !comprado;

            if (botaoComprar.image != null)
                botaoComprar.image.sprite = comprado && spriteComprado != null
                    ? spriteComprado
                    : spriteOriginalDoBotao;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (botaoComprar == null) botaoComprar = GetComponentInChildren<Button>(true);
        if (personagem == null)
            Debug.LogWarning($"CardPersonagemLoja ({name}): o campo Personagem está vazio.", this);
    }
#endif
}