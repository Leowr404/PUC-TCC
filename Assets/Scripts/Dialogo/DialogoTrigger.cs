using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Faz uma conversa aparecer. Três jeitos:
// - Ao entrar: um jogador entra no collider (Is Trigger) e a conversa abre sozinha.
// - Ao apertar: aparece "[E] Conversar" em cima do jogador e abre com a tecla de usar dele.
// - Por outro script ou evento: chame Abrir() (ex.: depois de abrir uma porta, pegar uma ferramenta,
//   terminar um puzzle). Nesse modo pode ficar num objeto sem collider; os dois jogadores passam as falas.
// Falas podem disparar eventos pelo nome (lista "Eventos"), ex.: abrir uma porta no meio da conversa.
public class DialogoTrigger : MonoBehaviour
{
    public enum Inicio { AoEntrar, AoApertar, SoPorEvento }

    public Dialogo dialogo;
    public Inicio inicio = Inicio.AoApertar;
    [Tooltip("Depois da primeira vez, não abre mais")]
    public bool umaVez = false;
    [Tooltip("Texto do aviso em cima do jogador (modo Ao apertar)")]
    public string textoAviso = "Conversar";

    [Serializable]
    public class Evento
    {
        public string nome;
        public UnityEvent acao;
    }

    [Header("Eventos")]
    public List<Evento> eventos = new List<Evento>();
    public UnityEvent aoTerminar;

    readonly List<PlayerController3D> dentro = new List<PlayerController3D>();
    bool usado;

    public bool PrecisaApertar => inicio == Inicio.AoApertar;
    public bool Disponivel => dialogo != null && !(umaVez && usado) && !DialogoManager.Aberto;

    void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        var p = other.GetComponentInParent<PlayerController3D>();
        if (p == null || dentro.Contains(p)) return;
        dentro.Add(p);
        if (inicio == Inicio.AoEntrar) Abrir(p);
    }

    void OnTriggerExit(Collider other)
    {
        var p = other.GetComponentInParent<PlayerController3D>();
        if (p != null) dentro.Remove(p);
    }

    void Update()
    {
        if (inicio != Inicio.AoApertar || !Disponivel || PauseManager.Pausado) return;
        dentro.RemoveAll(p => p == null);
        foreach (var p in dentro)
            if (ApertouUsar(p.playerIndex)) { Abrir(p); break; }
    }

    // Para chamar de outro script ou de um evento no Inspector (ex.: OnClick, aoTerminar de outro diálogo).
    // Os dois jogadores podem passar as falas.
    public void Abrir()
    {
        if (!Disponivel || DialogoManager.Instancia == null) return;
        usado = true;
        DialogoManager.Instancia.Iniciar(dialogo, this, null);
    }

    // Abre para um jogador: só ele passa as falas, com a tecla dele.
    public void Abrir(PlayerController3D quem)
    {
        if (quem == null) { Abrir(); return; }
        if (!Disponivel || DialogoManager.Instancia == null) return;
        usado = true;
        DialogoManager.Instancia.Iniciar(dialogo, this, quem.playerIndex);
    }

    // Deixa a conversa abrir de novo (útil com "umaVez" ligado)
    public void Liberar() { usado = false; }

    // chamado pelo DialogoManager
    public void Disparar(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return;
        foreach (var e in eventos)
            if (e != null && string.Equals(e.nome, nome, StringComparison.OrdinalIgnoreCase))
                e.acao?.Invoke();
    }

    public static bool ApertouUsar(PlayerController3D.PlayerIndex j)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        return j == PlayerController3D.PlayerIndex.Player1 ? k.eKey.wasPressedThisFrame : k.rightShiftKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(j == PlayerController3D.PlayerIndex.Player1 ? KeyCode.E : KeyCode.RightShift);
#endif
    }
}
