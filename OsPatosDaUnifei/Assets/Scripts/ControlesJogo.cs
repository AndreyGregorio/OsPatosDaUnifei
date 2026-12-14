using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Mapeamento central de teclado + controle (Gamepad do Input System).
/// O layout Gamepad vale para o DualSense (PS5): buttonSouth = X,
/// buttonEast = Círculo, buttonWest = Quadrado, buttonNorth = Triângulo,
/// leftShoulder = L1, rightShoulder = R1 e startButton = Options.
/// </summary>
public static class ControlesJogo
{
    private static int frameComAcoesBloqueadas = -1;

    /// <summary>
    /// Evita que o X/Enter/Círculo usado para fechar um menu ou confirmar um
    /// botão seja lido como ação de jogo no mesmo quadro (ex.: jogar comida ao
    /// sair da pausa).
    /// </summary>
    public static void BloquearAcoesDeJogoNesteFrame()
    {
        frameComAcoesBloqueadas = Time.frameCount;
    }

    private static bool AcoesDeJogoLiberadas()
    {
        return Time.frameCount != frameComAcoesBloqueadas;
    }

    /// <summary>Há algum Gamepad conectado (DualSense/PS5, Xbox etc.)?</summary>
    public static bool ControleConectado()
    {
        return Gamepad.all.Count > 0;
    }

    // ------------------------------- Ações de jogo -------------------------------

    /// <summary>F (teclado) ou X/botão sul (controle): jogar comida.</summary>
    public static bool ApertouJogarComida()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.fKey.wasPressedThisFrame;
        bool peloControle = controle != null && controle.buttonSouth.wasPressedThisFrame;

        return peloTeclado || peloControle;
    }

    /// <summary>R (teclado) ou Quadrado/botão oeste (controle): recolher comida jogada.</summary>
    public static bool ApertouRecolherComida()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.rKey.wasPressedThisFrame;
        bool peloControle = controle != null && controle.buttonWest.wasPressedThisFrame;

        return peloTeclado || peloControle;
    }

    /// <summary>E (teclado) ou Quadrado/botão oeste (controle): abrir/fechar a loja.</summary>
    public static bool ApertouInteragirLoja()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.eKey.wasPressedThisFrame;
        bool peloControle = controle != null && controle.buttonWest.wasPressedThisFrame;

        return peloTeclado || peloControle;
    }

    /// <summary>S (teclado) ou Quadrado/botão oeste (controle): recrutar pato na fase do lago.</summary>
    public static bool ApertouRecrutarPato()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.sKey.wasPressedThisFrame;
        bool peloControle = controle != null && controle.buttonWest.wasPressedThisFrame;

        return peloTeclado || peloControle;
    }

    /// <summary>Esc (teclado), Options/Start ou Círculo/botão leste (controle): pausar/retomar.</summary>
    public static bool ApertouPausaOuVoltar()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.escapeKey.wasPressedThisFrame;
        bool peloControle = controle != null &&
                            (controle.startButton.wasPressedThisFrame || controle.buttonEast.wasPressedThisFrame);

        return peloTeclado || peloControle;
    }

    /// <summary>Esc (teclado) ou Círculo/botão leste (controle): voltar/fechar.</summary>
    public static bool ApertouVoltar()
    {
        if (!AcoesDeJogoLiberadas()) return false;

        Keyboard teclado = Keyboard.current;
        Gamepad controle = Gamepad.current;

        bool peloTeclado = teclado != null && teclado.escapeKey.wasPressedThisFrame;
        bool peloControle = controle != null && controle.buttonEast.wasPressedThisFrame;

        return peloTeclado || peloControle;
    }

    /// <summary>L1/R1 trocam o tipo de comida. Retorna -1, 0 ou +1.</summary>
    public static int DirecaoDeTrocaDeComida()
    {
        if (!AcoesDeJogoLiberadas()) return 0;

        Gamepad controle = Gamepad.current;
        if (controle == null) return 0;

        if (controle.leftShoulder.wasPressedThisFrame) return -1;
        if (controle.rightShoulder.wasPressedThisFrame) return 1;
        return 0;
    }

    // ------------------------------- Foco da UI -------------------------------

    private static void PrepararDestaqueDosBotoes(GameObject painel)
    {
        if (painel == null) return;

        Button[] todos = painel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < todos.Length; i++)
        {
            Button botao = todos[i];
            if (botao == null) continue;
            if (botao.GetComponent<DestaqueBotaoUI>() == null)
                botao.gameObject.AddComponent<DestaqueBotaoUI>();
        }
    }

    /// <summary>Seleciona o primeiro botão ativo daquela UI (para o controle navegar).</summary>
    public static void SelecionarBotao(GameObject painel, params string[] nomesPreferidos)
    {
        if (painel == null) return;

        PrepararDestaqueDosBotoes(painel);

        Button[] botoes = painel.GetComponentsInChildren<Button>(false);
        if (botoes == null || botoes.Length == 0) return;

        Button escolhido = null;

        if (nomesPreferidos != null)
        {
            for (int n = 0; n < nomesPreferidos.Length && escolhido == null; n++)
            {
                string prefixo = nomesPreferidos[n];
                if (string.IsNullOrEmpty(prefixo)) continue;

                for (int i = 0; i < botoes.Length; i++)
                {
                    Button botao = botoes[i];
                    if (botao == null || !botao.gameObject.activeInHierarchy || !botao.interactable) continue;

                    if (botao.name.IndexOf(prefixo, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        escolhido = botao;
                        break;
                    }
                }
            }
        }

        if (escolhido == null)
        {
            for (int i = 0; i < botoes.Length; i++)
            {
                Button botao = botoes[i];
                if (botao != null && botao.gameObject.activeInHierarchy && botao.interactable)
                {
                    escolhido = botao;
                    break;
                }
            }
        }

        if (escolhido == null) return;

        EventSystem eventos = EventSystem.current;
        if (eventos == null) eventos = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (eventos != null) eventos.SetSelectedGameObject(escolhido.gameObject);
    }

    /// <summary>Só seleciona se ainda não houver nenhum botão desta UI selecionado.</summary>
    public static void GarantirSelecao(GameObject painel, params string[] nomesPreferidos)
    {
        if (painel == null || !painel.activeInHierarchy) return;

        EventSystem eventos = EventSystem.current;
        if (eventos == null) eventos = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (eventos == null) return;

        GameObject atual = eventos.currentSelectedGameObject;
        if (atual != null && atual.activeInHierarchy && atual.transform.IsChildOf(painel.transform)) return;

        SelecionarBotao(painel, nomesPreferidos);
    }

    public static void LimparSelecao()
    {
        EventSystem eventos = EventSystem.current;
        if (eventos != null) eventos.SetSelectedGameObject(null);
    }

    // ------------------------------- Textos de ajuda -------------------------------

    /// <summary>
    /// Ajusta textos fixos da cena que só citavam o teclado. Os textos gerados
    /// pelo jogo (objetivo da fase, "R pega de volta", etc.) são ajustados no
    /// próprio script que os cria.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AjustarTextosFixos()
    {
        TMP_Text[] textos = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        foreach (TMP_Text texto in textos)
        {
            if (texto == null) continue;

            if (texto.text == "Aperte F para alimentar os patos")
                texto.text = "Aperte F (ou X no controle) para alimentar os patos";
        }
    }
}
