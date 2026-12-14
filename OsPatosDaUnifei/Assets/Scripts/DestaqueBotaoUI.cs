using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Deixa óbvio qual botão está focado pelo teclado/controle:
/// moldura amarela pulsante, leve aumento e cor de selecionado no próprio botão.
/// </summary>
[DisallowMultipleComponent]
public class DestaqueBotaoUI : MonoBehaviour
{
    private static readonly Color CorDestaque = new Color(1f, 0.84f, 0.22f, 1f);

    private Button botao;
    private RectTransform moldura;
    private readonly Image[] bordas = new Image[4];
    private Vector3 escalaBase = Vector3.one;
    private bool baseCapturada;
    private bool focado;
    private bool pronto;

    private void Awake()
    {
        Preparar();
    }

    private void OnEnable()
    {
        Preparar();
        focado = false;
        AplicarEstado(false);
    }

    private void OnDisable()
    {
        if (baseCapturada) transform.localScale = escalaBase;
        if (moldura != null) moldura.gameObject.SetActive(false);
    }

    public void Preparar()
    {
        if (pronto) return;

        botao = GetComponent<Button>();

        if (!baseCapturada)
        {
            escalaBase = transform.localScale;
            baseCapturada = true;
        }

        if (botao != null)
        {
            // O botão já usa ColorTint; deixamos o estado "Selected" bem diferente
            // do normal e do hover para o teclado/controle.
            ColorBlock cores = botao.colors;
            cores.normalColor = Color.white;
            cores.highlightedColor = new Color(1f, 0.95f, 0.78f, 1f);
            cores.pressedColor = new Color(1f, 0.65f, 0.22f, 1f);
            cores.selectedColor = new Color(1f, 0.86f, 0.32f, 1f);
            cores.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            cores.colorMultiplier = 1f;
            cores.fadeDuration = 0.05f;
            botao.colors = cores;
            botao.transition = Selectable.Transition.ColorTint;
        }

        CriarMoldura();
        pronto = true;

        if (moldura != null) moldura.gameObject.SetActive(false);
    }

    private void CriarMoldura()
    {
        if (moldura != null) return;

        GameObject objeto = new GameObject("DestaqueSelecao", typeof(RectTransform));
        moldura = objeto.GetComponent<RectTransform>();
        moldura.SetParent(transform, false);
        moldura.anchorMin = Vector2.zero;
        moldura.anchorMax = Vector2.one;
        moldura.pivot = new Vector2(0.5f, 0.5f);
        moldura.anchoredPosition = Vector2.zero;

        // Compensa a escala local e o tamanho do botão: a moldura fica grossa
        // o bastante para saltar aos olhos, mas proporcional em botões grandes
        // (menu/pausa) e pequenos (loja).
        float sx = Mathf.Max(0.01f, Mathf.Abs(escalaBase.x));
        float sy = Mathf.Max(0.01f, Mathf.Abs(escalaBase.y));

        RectTransform rtBotao = transform as RectTransform;
        float larguraVisual = rtBotao != null ? rtBotao.rect.width * sx : 80f;
        float alturaVisual = rtBotao != null ? rtBotao.rect.height * sy : 60f;
        float espessuraVisual = Mathf.Clamp(Mathf.Min(larguraVisual, alturaVisual) * 0.09f, 3.5f, 8f);

        float folgaX = espessuraVisual / sx;
        float folgaY = espessuraVisual / sy;
        float espessuraX = espessuraVisual / sx;
        float espessuraY = espessuraVisual / sy;

        moldura.offsetMin = new Vector2(-folgaX, -folgaY);
        moldura.offsetMax = new Vector2(folgaX, folgaY);

        bordas[0] = CriarBorda("BordaSuperior", new Vector2(0f, 1f), new Vector2(1f, 1f),
                               new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, espessuraY));
        bordas[1] = CriarBorda("BordaInferior", new Vector2(0f, 0f), new Vector2(1f, 0f),
                               new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, espessuraY));
        bordas[2] = CriarBorda("BordaEsquerda", new Vector2(0f, 0f), new Vector2(0f, 1f),
                               new Vector2(0f, 0f), Vector2.zero, new Vector2(espessuraX, 0f));
        bordas[3] = CriarBorda("BordaDireita", new Vector2(1f, 0f), new Vector2(1f, 1f),
                               new Vector2(1f, 0f), Vector2.zero, new Vector2(espessuraX, 0f));
    }

    private Image CriarBorda(string nome, Vector2 anchorMin, Vector2 anchorMax,
                             Vector2 pivot, Vector2 anchoredPosition, Vector2 tamanho)
    {
        GameObject objeto = new GameObject(nome, typeof(RectTransform), typeof(Image));
        RectTransform rt = objeto.GetComponent<RectTransform>();
        rt.SetParent(moldura, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = tamanho;

        Image imagem = objeto.GetComponent<Image>();
        imagem.color = CorDestaque;
        imagem.raycastTarget = false;
        return imagem;
    }

    private void Update()
    {
        bool agora = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

        if (agora != focado)
        {
            focado = agora;
            AplicarEstado(focado);
        }

        if (!focado) return;

        float pulso = 0.78f + 0.22f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
        Color cor = CorDestaque;
        cor.a = pulso;

        for (int i = 0; i < bordas.Length; i++)
            if (bordas[i] != null) bordas[i].color = cor;
    }

    private void AplicarEstado(bool ativo)
    {
        if (!baseCapturada)
        {
            escalaBase = transform.localScale;
            baseCapturada = true;
        }

        if (moldura != null) moldura.gameObject.SetActive(ativo);
        transform.localScale = ativo ? escalaBase * 1.07f : escalaBase;
    }
}
