using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Parte fixa da HUD: tarefa da fase, salário e os atalhos Esc / R no canto.
// Some enquanto o jogo está pausado ou com diálogo aberto.
public class HUDGeral : MonoBehaviour
{
    [Header("Tarefa do dia")]
    public string numeroFase = "FASE 01";
    public string nomeFase = "RECEPÇÃO";
    [TextArea] public string objetivo = "[Objetivo da fase]";
    public TMP_Text txtNumeroFase;
    public TMP_Text txtNomeFase;
    public TMP_Text txtObjetivo;

    [Header("Salário (ScoreManager)")]
    public GameObject contracheque;
    public TMP_Text txtSalario;
    [Tooltip("Objeto antigo de salário da cena. Fica escondido, a HUD mostra no lugar. Vazio = procura pelo nome abaixo.")]
    public GameObject salarioAntigo;
    public string nomeSalarioAntigo = "Score";

    [Header("Atalhos")]
    public Button botaoPausar;
    public Button botaoReiniciar;

    [Header("Esconder quando pausado / em diálogo")]
    public CanvasGroup grupo;

    int ultimoSalario = int.MinValue;

    // outros scripts podem mudar o objetivo durante a fase: FindAnyObjectByType<HUDGeral>()?.DefinirObjetivo("...")
    public void DefinirObjetivo(string texto)
    {
        objetivo = texto;
        if (txtObjetivo != null) txtObjetivo.text = texto;
    }

    void Start()
    {
        if (txtNumeroFase != null) txtNumeroFase.text = numeroFase;
        if (txtNomeFase != null) txtNomeFase.text = nomeFase;
        if (txtObjetivo != null) txtObjetivo.text = objetivo;
        if (salarioAntigo == null && !string.IsNullOrEmpty(nomeSalarioAntigo)) salarioAntigo = GameObject.Find(nomeSalarioAntigo);
        if (salarioAntigo != null && salarioAntigo != gameObject && !salarioAntigo.transform.IsChildOf(transform.root)) salarioAntigo.SetActive(false);
        if (botaoPausar != null) botaoPausar.onClick.AddListener(Pausar);
        if (botaoReiniciar != null) botaoReiniciar.onClick.AddListener(Reiniciar);
        Salario();
    }

    void Update()
    {
        if (grupo != null)
        {
            float a = PauseManager.Pausado || DialogoManager.Aberto ? 0f : 1f;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, a, Time.unscaledDeltaTime * 8f);
            grupo.blocksRaycasts = a > 0.5f;
        }
        Salario();
    }

    void Salario()
    {
        var sm = ScoreManager.Instance;
        if (contracheque != null) contracheque.SetActive(sm != null);
        if (sm == null) return;

        // o ScoreManager pega "o primeiro texto da cena" para escrever o salário,
        // que pode acabar sendo um texto da HUD ou do pause. A HUD assume essa parte.
        if (sm.salaryText != null) sm.salaryText = null;

        if (sm.currentSalary == ultimoSalario) return;
        ultimoSalario = sm.currentSalary;
        if (txtSalario != null) txtSalario.text = "$ " + sm.currentSalary.ToString("N0", new System.Globalization.CultureInfo("pt-BR"));
    }

    void Pausar()
    {
        var pm = FindAnyObjectByType<PauseManager>();
        if (pm != null) pm.Pausar();
    }

    void Reiniciar()
    {
        var lr = FindAnyObjectByType<LevelResetter>();
        if (lr != null) lr.ResetLevel();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
