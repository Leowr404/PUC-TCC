using DG.Tweening;
using TMPro;
using UnityEngine;

// Canto da HUD de um jogador: crachá, ferramenta na mão e teclas.
// Só lê o PlayerController3D (GetCurrentToolPrefab), não muda nada nele.
public class HUDJogador : MonoBehaviour
{
    public PlayerController3D.PlayerIndex jogador = PlayerController3D.PlayerIndex.Player1;
    [Tooltip("Vazio = procura sozinho o jogador com o mesmo índice")]
    public PlayerController3D alvo;

    [Header("Ferramenta")]
    public GameObject comFerramenta;     // post-it com a ferramenta
    public GameObject semFerramenta;     // post-it "mãos vazias"
    public TMP_Text nomeFerramenta;
    public TMP_Text descricaoFerramenta;
    public RectTransform postIt;         // recebe o "pulo" quando a ferramenta muda

    [Header("Teclas")]
    [Tooltip("Faixa com andar / pular / agachar. Desligue mostrarTeclas para esconder.")]
    public GameObject faixaTeclas;
    public bool mostrarTeclas = true;

    GameObject ultimaFerramenta;
    bool iniciado;

    void Start()
    {
        if (alvo == null) alvo = Procurar(jogador);
        foreach (var d in GetComponentsInChildren<DicaTecla>(true)) d.Definir(jogador, d.acao);
        if (faixaTeclas != null) faixaTeclas.SetActive(mostrarTeclas);
        Atualizar(true);
    }

    void Update()
    {
        if (alvo == null && Time.frameCount % 30 == 0) alvo = Procurar(jogador);
        Atualizar(false);
    }

    void Atualizar(bool forcar)
    {
        var prefab = alvo != null ? alvo.GetCurrentToolPrefab() : null;
        if (!forcar && iniciado && prefab == ultimaFerramenta) return;
        iniciado = true;
        ultimaFerramenta = prefab;

        bool tem = prefab != null;
        if (comFerramenta != null) comFerramenta.SetActive(tem);
        if (semFerramenta != null) semFerramenta.SetActive(!tem);
        if (tem)
        {
            if (nomeFerramenta != null) nomeFerramenta.text = InfoFerramenta.Nome(prefab);
            if (descricaoFerramenta != null) descricaoFerramenta.text = InfoFerramenta.Descricao(prefab);
        }

        if (!forcar && postIt != null)
        {
            postIt.DOKill(true);
            postIt.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f).SetUpdate(true).SetLink(postIt.gameObject);
        }
    }

    public static PlayerController3D Procurar(PlayerController3D.PlayerIndex indice)
    {
        foreach (var p in FindObjectsByType<PlayerController3D>(FindObjectsSortMode.None))
            if (p.playerIndex == indice) return p;
        return null;
    }
}
