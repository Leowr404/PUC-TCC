using TMPro;
using UnityEngine;

// Mostra a tecla de uma ação para um jogador (ex.: J2 + Usar = "Shift dir.").
// Fica no objeto da tecla; o texto vem de Teclas.cs.
public class DicaTecla : MonoBehaviour
{
    public PlayerController3D.PlayerIndex jogador = PlayerController3D.PlayerIndex.Player1;
    public AcaoJogador acao = AcaoJogador.Usar;
    public TMP_Text texto;

    void OnEnable() { Atualizar(); }

    public void Atualizar()
    {
        if (texto == null) texto = GetComponentInChildren<TMP_Text>(true);
        if (texto != null) texto.text = Teclas.Texto(jogador, acao);
    }

    public void Definir(PlayerController3D.PlayerIndex j, AcaoJogador a)
    {
        jogador = j;
        acao = a;
        Atualizar();
    }
}
