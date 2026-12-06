using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Mostra as conversas (Dialogo) na tela. Um por cena, dentro da HUD.
// Enquanto está aberto: o tempo para, os jogadores ficam parados e a HUD some.
// Passar fala: tecla de usar de quem abriu (J1: E · J2: Shift dir.). Aberto por evento: qualquer um dos dois.
// Apertar enquanto o texto ainda está aparecendo completa a frase.
public class DialogoManager : MonoBehaviour
{
    public static DialogoManager Instancia { get; private set; }
    public static bool Aberto { get; private set; }

    [Header("Peças")]
    public CanvasGroup painel;
    public RectTransform caixa;            // balão de fala (recebe a animação de entrada)
    public Image retrato;
    public GameObject semRetrato;          // placeholder quando a fala não tem retrato
    public TMP_Text nomeNaFoto;
    public TMP_Text etiquetaNome;
    public TMP_Text texto;
    public GameObject indicadorContinuar;  // setinha que pisca quando a frase terminou
    public TMP_Text teclaContinuar;        // texto da tecla na dica "continuar"

    [Header("Ritmo")]
    public float letrasPorSegundo = 45f;

    Dialogo atual;
    DialogoTrigger origem;
    PlayerController3D.PlayerIndex? quem;  // null = qualquer jogador
    int indice;
    bool digitando;
    int frameAbertura;
    Coroutine digitacao;
    readonly List<PlayerController3D> congelados = new List<PlayerController3D>();

    void Awake()
    {
        Instancia = this;
        if (painel != null) { painel.alpha = 0f; painel.blocksRaycasts = false; painel.gameObject.SetActive(false); }
    }

    void OnDestroy()
    {
        if (Instancia == this) { Instancia = null; Aberto = false; }
    }

    // ------------------------------------------------------------------ abrir / fechar

    public void Iniciar(Dialogo d, DialogoTrigger de, PlayerController3D.PlayerIndex? jogador)
    {
        if (d == null || d.falas.Count == 0 || Aberto) return;
        atual = d; origem = de; quem = jogador;
        Aberto = true;
        frameAbertura = Time.frameCount;

        // para tudo e segura os jogadores (eles leem o teclado direto, então andariam/pulariam por baixo)
        Time.timeScale = 0f;
        congelados.Clear();
        foreach (var p in FindObjectsByType<PlayerController3D>(FindObjectsSortMode.None))
            if (p.enabled) { p.enabled = false; congelados.Add(p); }

        if (teclaContinuar != null)
            teclaContinuar.text = quem.HasValue ? Teclas.Texto(quem.Value, AcaoJogador.Confirmar) : "E / Shift dir.";

        painel.gameObject.SetActive(true);
        painel.blocksRaycasts = true;
        painel.DOKill();
        painel.DOFade(1f, 0.18f).SetUpdate(true).SetLink(gameObject);
        if (caixa != null)
        {
            caixa.DOKill();
            caixa.localScale = Vector3.one * 0.92f;
            caixa.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
        MostrarFala(0);
    }

    public void Encerrar()
    {
        if (!Aberto) return;
        Aberto = false;
        if (digitacao != null) StopCoroutine(digitacao);
        foreach (var p in congelados) if (p != null) p.enabled = true;
        congelados.Clear();
        if (!PauseManager.Pausado) Time.timeScale = 1f;

        var de = origem;
        atual = null; origem = null;
        painel.blocksRaycasts = false;
        painel.DOKill();
        painel.DOFade(0f, 0.15f).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => { if (!Aberto) painel.gameObject.SetActive(false); });
        if (de != null) de.aoTerminar?.Invoke();
    }

    // ------------------------------------------------------------------ falas

    void MostrarFala(int i)
    {
        if (atual == null || i < 0 || i >= atual.falas.Count) { Encerrar(); return; }
        indice = i;
        var f = atual.falas[i];

        if (etiquetaNome != null) etiquetaNome.text = f.quem.ToUpperInvariant();
        if (nomeNaFoto != null) nomeNaFoto.text = f.quem;
        if (retrato != null) { retrato.sprite = f.retrato; retrato.enabled = f.retrato != null; }
        if (semRetrato != null) semRetrato.SetActive(f.retrato == null);
        if (indicadorContinuar != null) indicadorContinuar.SetActive(false);

        if (origem != null) origem.Disparar(f.evento);

        if (digitacao != null) StopCoroutine(digitacao);
        digitacao = StartCoroutine(Digitar(f.texto));
    }

    IEnumerator Digitar(string t)
    {
        digitando = true;
        texto.text = t;
        texto.maxVisibleCharacters = 0;
        texto.ForceMeshUpdate();
        int total = texto.textInfo.characterCount;
        float visiveis = 0f;
        while (visiveis < total)
        {
            visiveis += letrasPorSegundo * Time.unscaledDeltaTime;
            texto.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(visiveis));
            yield return null;
        }
        TerminarDigitacao();
    }

    void TerminarDigitacao()
    {
        if (digitacao != null) { StopCoroutine(digitacao); digitacao = null; }
        digitando = false;
        texto.maxVisibleCharacters = 99999;
        if (indicadorContinuar != null)
        {
            indicadorContinuar.SetActive(true);
            var cg = indicadorContinuar.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOKill();
                cg.alpha = 1f;
                cg.DOFade(0.25f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(cg.gameObject);
            }
        }
    }

    // ------------------------------------------------------------------ entrada

    void Update()
    {
        if (!Aberto) return;
        if (!PauseManager.Pausado) Time.timeScale = 0f; // o pause pode ter soltado o tempo
        if (PauseManager.Pausado || Time.frameCount == frameAbertura || atual == null) return;

        if (Confirmou())
        {
            if (digitando) { TerminarDigitacao(); return; }
            AudioManager.instancia?.TocarClique();
            MostrarFala(indice + 1);
        }
    }

    bool Confirmou()
    {
        bool j1 = !quem.HasValue || quem.Value == PlayerController3D.PlayerIndex.Player1;
        bool j2 = !quem.HasValue || quem.Value == PlayerController3D.PlayerIndex.Player2;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        return (j1 && k.eKey.wasPressedThisFrame) || (j2 && k.rightShiftKey.wasPressedThisFrame);
#else
        return (j1 && Input.GetKeyDown(KeyCode.E)) || (j2 && Input.GetKeyDown(KeyCode.RightShift));
#endif
    }
}
