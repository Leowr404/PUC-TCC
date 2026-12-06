using DG.Tweening;
using TMPro;
using UnityEngine;

// Balão "[E] Pegar ferramenta" em cima da cabeça do jogador quando ele encosta em algo
// que dá para usar. Segue a mesma prioridade do ExecuteInteract do PlayerController3D.
// Só observa a cena: não chama nada nos objetos.
public class AvisoInteracao : MonoBehaviour
{
    public PlayerController3D.PlayerIndex jogador = PlayerController3D.PlayerIndex.Player1;
    [Tooltip("Vazio = procura sozinho")]
    public PlayerController3D alvo;

    [Header("Peças")]
    public RectTransform balao;      // objeto que vai para cima da cabeça (pivot embaixo, no meio)
    public CanvasGroup grupo;
    public DicaTecla tecla;
    public TMP_Text texto;

    [Header("Ajustes")]
    [Tooltip("Distância acima do topo do personagem, em unidades do mundo")]
    public float acimaDaCabeca = 0.5f;
    [Tooltip("Folga extra na detecção dos objetos ao redor do personagem")]
    public float folga = 0.05f;

    static readonly Collider[] buffer = new Collider[24];

    Collider corpo;
    Canvas canvas;
    bool visivel;
    string ultimoTexto;
    int proximaBusca;

    void Start()
    {
        canvas = GetComponentInParent<Canvas>();
        if (grupo != null) grupo.alpha = 0f;
        if (balao != null) balao.localScale = Vector3.one * 0.8f;
    }

    void LateUpdate()
    {
        if (alvo == null)
        {
            if (Time.frameCount < proximaBusca) return;
            proximaBusca = Time.frameCount + 30;
            alvo = HUDJogador.Procurar(jogador);
            if (alvo == null) { Mostrar(null); return; }
        }
        if (corpo == null) corpo = alvo.GetComponent<Collider>();

        bool teclaFixaE = false;
        string acao = null;
        if (!PauseManager.Pausado && !DialogoManager.Aberto) acao = Descobrir(out teclaFixaE);
        if (acao != null && tecla != null)
            tecla.Definir(jogador, AcaoJogador.Usar);
        if (acao != null && teclaFixaE && tecla != null && tecla.texto != null)
            tecla.texto.text = "E"; // o ButtonTrigger só escuta o E, para os dois jogadores

        Mostrar(acao);
        if (visivel) Posicionar();
    }

    // texto do aviso, ou null se não tem nada por perto
    string Descobrir(out bool teclaFixaE)
    {
        teclaFixaE = false;
        if (corpo == null) return null;
        var b = corpo.bounds;
        int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * folga, buffer, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);

        Toolbox caixa = null; StorageToolbox guarda = null; ConnectedStorageBox ligada = null;
        ButtonTrigger botao = null; DialogoTrigger dialogo = null;
        for (int i = 0; i < n; i++)
        {
            var c = buffer[i];
            if (c == null || !c.isTrigger) continue;
            if (caixa == null) c.TryGetComponent(out caixa);
            if (guarda == null) c.TryGetComponent(out guarda);
            if (ligada == null) c.TryGetComponent(out ligada);
            if (botao == null) c.TryGetComponent(out botao);
            if (dialogo == null) c.TryGetComponent(out dialogo);
        }

        var naMao = alvo.GetCurrentToolPrefab();
        if (caixa != null && caixa.toolPrefab != null)
            return "Pegar " + InfoFerramenta.Nome(caixa.toolPrefab);
        if (guarda != null)
        {
            if (guarda.storedToolPrefab != null) return "Pegar " + InfoFerramenta.Nome(guarda.storedToolPrefab);
            if (naMao != null) return "Guardar " + InfoFerramenta.Nome(naMao);
        }
        if (ligada != null)
        {
            if (ligada.storedToolPrefab != null) return "Pegar " + InfoFerramenta.Nome(ligada.storedToolPrefab);
            if (naMao != null) return "Guardar " + InfoFerramenta.Nome(naMao);
        }
        if (dialogo != null && dialogo.PrecisaApertar && dialogo.Disponivel)
            return dialogo.textoAviso;
        if (botao != null && botao.targetDoor != null)
        {
            teclaFixaE = true;
            return "Apertar botão";
        }
        return null;
    }

    void Mostrar(string acao)
    {
        bool deveMostrar = !string.IsNullOrEmpty(acao);
        if (deveMostrar && texto != null && acao != ultimoTexto) texto.text = acao;
        if (deveMostrar) ultimoTexto = acao;
        if (deveMostrar == visivel) return;
        visivel = deveMostrar;
        if (deveMostrar) Posicionar();

        if (grupo != null)
        {
            grupo.DOKill();
            grupo.DOFade(deveMostrar ? 1f : 0f, 0.12f).SetUpdate(true).SetLink(gameObject);
        }
        if (balao != null)
        {
            balao.DOKill();
            balao.DOScale(deveMostrar ? 1f : 0.8f, 0.18f).SetEase(deveMostrar ? Ease.OutBack : Ease.InQuad).SetUpdate(true).SetLink(gameObject);
        }
    }

    void Posicionar()
    {
        var cam = Camera.main;
        if (cam == null || corpo == null || balao == null || canvas == null) return;
        var b = corpo.bounds;
        Vector3 topo = new Vector3(b.center.x, b.max.y + acimaDaCabeca, b.center.z);
        Vector3 tela = cam.WorldToScreenPoint(topo);
        if (tela.z < 0f) return;

        var area = (RectTransform)canvas.transform;
        var camUI = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, tela, camUI, out Vector2 local))
            balao.anchoredPosition = local;
    }
}
