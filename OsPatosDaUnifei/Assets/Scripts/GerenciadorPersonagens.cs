using System;
using UnityEngine;

public class GerenciadorPersonagens : MonoBehaviour
{
    public static GerenciadorPersonagens Instancia { get; private set; }

    [SerializeField] private DadosPersonagem[] personagens;

    public event Action OnPersonagensAtualizados;

    private const string PrefixoDesbloqueado = "Desbloqueado_";

    public DadosPersonagem[] Personagens => personagens;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(this);
            return;
        }

        Instancia = this;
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

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (personagens == null || personagens.Length == 0)
            Debug.LogWarning("GerenciadorPersonagens: arraste os DadosPersonagem no catálogo.", this);
    }
#endif
}