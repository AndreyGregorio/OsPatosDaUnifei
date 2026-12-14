using UnityEngine;
using UnityEngine.U2D.Animation;

[CreateAssetMenu(fileName = "NovoPersonagem", menuName = "UnifeiDucks/Personagem")]
public class DadosPersonagem : ScriptableObject
{
    [Tooltip("ID único, sem espaços (ex.: harvey, robin).")]
    public string id;

    public string nome;

    [Min(0)]
    [Tooltip("0 = personagem inicial, já desbloqueado.")]
    public int preco;

    public Sprite retrato;

    [Tooltip("Opcional: visual usado quando o jogador equipar este personagem.")]
    public RuntimeAnimatorController animatorController;

    [Tooltip("Sprite Library deste personagem (opcional, para trocar só os sprites).")]
    public SpriteLibraryAsset spriteLibrary;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(nome)) nome = name;
        if (string.IsNullOrWhiteSpace(id)) id = name.ToLowerInvariant().Replace(' ', '_');
    }
#endif
}