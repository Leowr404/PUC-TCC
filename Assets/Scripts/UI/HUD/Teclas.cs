// Ações que aparecem nas dicas de tecla da HUD, do aviso de interação e do diálogo.
public enum AcaoJogador { Andar, Pular, Agachar, Usar, Mirar, Pausar, Reiniciar, Confirmar }

// Texto da tecla de cada ação para cada jogador.
// Hoje os dois jogadores dividem o teclado (igual ao PlayerController3D).
// Quando o jogo tiver controle, é só este arquivo que muda: as dicas leem tudo daqui.
public static class Teclas
{
    public static string Texto(PlayerController3D.PlayerIndex jogador, AcaoJogador acao)
    {
        bool j1 = jogador == PlayerController3D.PlayerIndex.Player1;
        switch (acao)
        {
            case AcaoJogador.Andar: return j1 ? "A  D" : "←  →";
            case AcaoJogador.Pular: return j1 ? "W" : "↑";
            case AcaoJogador.Agachar: return j1 ? "S" : "↓";
            case AcaoJogador.Usar: return j1 ? "E" : "Shift dir.";
            case AcaoJogador.Mirar: return j1 ? "W  S" : "↑  ↓";
            case AcaoJogador.Confirmar: return j1 ? "E" : "Shift dir.";
            case AcaoJogador.Pausar: return "Esc";
            case AcaoJogador.Reiniciar: return "R";
        }
        return "?";
    }

    public static string Nome(PlayerController3D.PlayerIndex jogador)
    {
        return jogador == PlayerController3D.PlayerIndex.Player1 ? "Tibo" : "Tina";
    }
}
