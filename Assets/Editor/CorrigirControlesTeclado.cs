#if UNITY_EDITOR
#pragma warning disable 0618
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > A.L.B.A > Corrigir controles (teclado)
//
// Troca o que a UI dos menus mostra de controle (gamepad) pelo teclado compartilhado,
// que é como o jogo funciona hoje:
//  - Tabela "CONTROLES" do Settings (menu principal e pause) com as teclas reais de J1 e J2
//  - Crachás do menu principal: "Conectado / Controle" viram Tibo e Tina no teclado
//  - Dicas das barras inferiores e dos botões Voltar: A -> Enter, B -> Esc, Start -> Esc
//  - Esconde a opção "Vibração do controle"
//
// Pode rodar mais de uma vez (inclusive depois de gerar o menu de novo pelo JSON).
// Mexe na cena aberta e no prefab Assets/UI/Gerado/PauseCanvas.prefab.
public static class CorrigirControlesTeclado
{
    const string PREFAB_PAUSE = "Assets/UI/Gerado/PauseCanvas.prefab";
    const string SPRITE_PILULA = "Assets/UI/Gerado/Sprites/ret_18_18_18_18.png";

    // ação, tecla do Jogador 1, tecla do Jogador 2 (na ordem das linhas da tabela)
    static readonly string[,] Linhas =
    {
        { "Andar",           "A  D", "←  →" },
        { "Pular",           "W",    "↑" },
        { "Agachar",         "S",    "↓" },
        { "Usar / interagir","E",    "Shift dir." },
        { "Mirar o laser",   "W  S", "↑  ↓" },
        { "Reiniciar fase",  "R",    "R" },
        { "Pausar",          "Esc",  "Esc" },
    };

    static readonly Dictionary<string, string> Dicas = new Dictionary<string, string>
    {
        { "A", "Enter" }, { "B", "Esc" }, { "Start", "Esc" },
    };

    static int alteracoes;

    [MenuItem("Tools/A.L.B.A/Corrigir controles (teclado)")]
    static void Executar()
    {
        alteracoes = 0;
        var log = new List<string>();

        // 1) cena aberta (normalmente a MainMenu)
        var cena = EditorSceneManager.GetActiveScene();
        int antes = alteracoes;
        foreach (var raiz in cena.GetRootGameObjects()) Corrigir(raiz.transform);
        if (alteracoes > antes)
        {
            EditorSceneManager.MarkSceneDirty(cena);
            log.Add("Cena \"" + cena.name + "\": " + (alteracoes - antes) + " ajustes (salve a cena com Ctrl+S).");
        }
        else log.Add("Cena \"" + cena.name + "\": nada para mudar.");

        // 2) prefab do pause
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PAUSE) != null)
        {
            var raiz = PrefabUtility.LoadPrefabContents(PREFAB_PAUSE);
            antes = alteracoes;
            Corrigir(raiz.transform);
            if (alteracoes > antes) PrefabUtility.SaveAsPrefabAsset(raiz, PREFAB_PAUSE);
            PrefabUtility.UnloadPrefabContents(raiz);
            log.Add("PauseCanvas.prefab: " + (alteracoes - antes) + " ajustes (já salvo).");
        }
        else log.Add("Não achei " + PREFAB_PAUSE + ".");

        EditorUtility.DisplayDialog("Controles (teclado)", string.Join("\n", log), "OK");
    }

    static void Corrigir(Transform raiz)
    {
        foreach (var tabela in Todos(raiz).Where(t => t.name == "Tabela de controles").ToList())
            CorrigirTabela(tabela);

        foreach (var cracha in Todos(raiz).Where(t => t.name == "Img JOGADOR 1" || t.name == "Img JOGADOR 2").ToList())
            CorrigirCracha(cracha, cracha.name.EndsWith("1"));

        foreach (var tx in Todos(raiz).Select(t => t.GetComponent<TMP_Text>()).Where(t => t != null).ToList())
        {
            if (!Dicas.ContainsKey(tx.text.Trim())) continue;
            if (Ancestral(tx.transform, "Tabela de controles")) continue;
            var chip = tx.transform.parent as RectTransform;
            if (chip == null || !chip.name.StartsWith("Img ") || chip.GetComponent<Image>() == null) continue;
            Tecla(chip, tx, Dicas[tx.text.Trim()], 12f);
        }

        foreach (var tx in Todos(raiz).Select(t => t.GetComponent<TMP_Text>()).Where(t => t != null && t.text.Contains("Vibração do controle")).ToList())
        {
            var linha = tx.transform.parent;
            if (linha != null && linha.gameObject.activeSelf)
            {
                Undo.RecordObject(linha.gameObject, "Controles teclado");
                linha.gameObject.SetActive(false);
                alteracoes++;
            }
        }
    }

    // ------------------------------------------------------------------ tabela

    static void CorrigirTabela(Transform tabela)
    {
        // cabeçalho
        foreach (Transform c in tabela)
        {
            if (!c.name.StartsWith("Coluna Jogador")) continue;
            bool j1 = c.name.EndsWith("1");
            foreach (Transform f in c)
            {
                var tx = f.GetComponent<TMP_Text>();
                if (tx == null) continue; // a linha com o nome do jogador fica como está
                Texto(tx, j1 ? "Lado esquerdo" : "Lado direito", true);
            }
        }

        // linhas: agrupa as células pela altura e ordena da esquerda para a direita
        var celulas = tabela.Cast<Transform>().Where(t => !t.name.StartsWith("Coluna")).Select(t => (RectTransform)t).ToList();
        var linhas = celulas.GroupBy(r => Mathf.RoundToInt(r.anchoredPosition.y))
            .OrderByDescending(g => g.Key) // y mais alto = mais em cima
            .Select(g => g.OrderBy(r => r.anchoredPosition.x).ToList()).ToList();

        int n = Mathf.Min(linhas.Count, Linhas.GetLength(0));
        RectTransform modelo = null; // rótulo da 1ª linha: os outros copiam a posição (um deles era de 2 linhas)
        for (int i = 0; i < n; i++)
        {
            var l = linhas[i];
            if (l.Count < 3) continue;
            string acao = Linhas[i, 0];

            var rotulo = l[0].GetComponentInChildren<TMP_Text>(true);
            if (rotulo != null)
            {
                Texto(rotulo, acao, false);
                var rr = (RectTransform)rotulo.transform;
                if (modelo == null) modelo = rr;
                else if (rr.anchoredPosition != modelo.anchoredPosition || rr.sizeDelta.y != modelo.sizeDelta.y)
                {
                    Undo.RecordObject(rr, "Controles teclado");
                    rr.anchoredPosition = modelo.anchoredPosition;
                    rr.sizeDelta = new Vector2(Mathf.Max(rr.sizeDelta.x, 190f), modelo.sizeDelta.y);
                    rotulo.alignment = ((TMP_Text)modelo.GetComponent<TMP_Text>()).alignment;
                    rotulo.enableWordWrapping = false;
                    alteracoes++;
                }
            }
            Renomear(l[0], "Img " + acao);
            if (rotulo != null) Renomear(rotulo.transform, "Txt " + acao);

            for (int j = 1; j <= 2; j++)
            {
                var celula = l[j];
                // a tecla é o filho com imagem E texto (a célula também tem a "Linha topo", que é só imagem)
                var chip = celula.Cast<Transform>().FirstOrDefault(t =>
                    t.GetComponent<Image>() != null && t.GetComponentInChildren<TMP_Text>(true) != null) as RectTransform;
                var tx = chip != null ? chip.GetComponentInChildren<TMP_Text>(true) : null;
                if (tx == null) continue;
                string tecla = Linhas[i, j];
                Tecla(chip, tx, tecla, 24f, true);
                Renomear(celula, "Img " + acao + " J" + j);
                Renomear(chip, "Img " + tecla);
                Renomear(tx.transform, "Txt " + tecla);
            }
        }
    }

    // ------------------------------------------------------------------ crachás do menu principal

    static void CorrigirCracha(Transform cracha, bool j1)
    {
        foreach (var tx in cracha.GetComponentsInChildren<TMP_Text>(true))
        {
            switch (tx.transform.name)
            {
                case "Txt Conectado":
                    Texto(tx, j1 ? "Tibo" : "Tina", true);
                    break;
                case "Txt Teclado + mouse":
                case "Txt Controle":
                    Texto(tx, j1 ? "Teclado · W A S D" : "Teclado · setas", true);
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ peças

    // Troca o texto de uma tecla e alarga o "chip" se precisar, empurrando o que vem depois.
    static void Tecla(RectTransform chip, TMP_Text tx, string texto, float folga, bool tabela = false)
    {
        Undo.RecordObject(tx, "Controles teclado");
        Undo.RecordObject(chip, "Controles teclado");
        bool mudou = tx.text != texto;
        tx.text = texto;
        tx.ForceMeshUpdate();
        float largura = tx.GetPreferredValues(texto).x + folga;
        float atual = chip.rect.width;
        float nova = tabela ? largura : Mathf.Max(atual, largura);

        // texto ocupa o chip inteiro, centralizado
        var trt = (RectTransform)tx.transform;
        if (trt.anchorMin != Vector2.zero || trt.anchorMax != Vector2.one || tx.alignment != TextAlignmentOptions.Center)
        {
            Undo.RecordObject(trt, "Controles teclado");
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            tx.alignment = TextAlignmentOptions.Center;
            tx.enableWordWrapping = false;
            mudou = true;
        }

        float dw = nova - atual;
        if (Mathf.Abs(dw) > 0.5f)
        {
            // círculo esticado vira pílula
            var img = chip.GetComponent<Image>();
            if (img != null && img.sprite != null && img.sprite.name.Contains("circulo") && nova > chip.rect.height + 1f)
            {
                var pilula = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PILULA);
                if (pilula != null)
                {
                    Undo.RecordObject(img, "Controles teclado");
                    img.sprite = pilula;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1f;
                }
            }
            Alargar(chip, dw, !tabela);
            mudou = true;
        }
        if (mudou) alteracoes++;
    }

    static void Alargar(RectTransform r, float dw, bool empurrarPai)
    {
        r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, r.rect.width + dw);
        Empurrar(r, dw);
        var pai = r.parent as RectTransform;
        if (!empurrarPai || pai == null) return;
        if (pai.name == "Visual")
        {
            // ícone dentro de um botão (ex.: Voltar): o botão cresce junto
            var botao = pai.parent as RectTransform;
            if (botao != null)
            {
                Undo.RecordObject(botao, "Controles teclado");
                botao.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, botao.rect.width + dw);
            }
            if (Mathf.Approximately(pai.anchorMin.x, pai.anchorMax.x))
            {
                Undo.RecordObject(pai, "Controles teclado");
                pai.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pai.rect.width + dw);
            }
            return;
        }
        if (pai.name.StartsWith("Linha") || pai.name.StartsWith("Dicas"))
        {
            Undo.RecordObject(pai, "Controles teclado");
            pai.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pai.rect.width + dw);
            Empurrar(pai, dw);
        }
    }

    // move para a direita os irmãos que estão à direita de r
    static void Empurrar(RectTransform r, float dw)
    {
        if (r.parent == null) return;
        foreach (Transform t in r.parent)
        {
            var s = t as RectTransform;
            if (s == null || s == r || s.anchoredPosition.x <= r.anchoredPosition.x) continue;
            Undo.RecordObject(s, "Controles teclado");
            s.anchoredPosition += new Vector2(dw, 0f);
        }
    }

    static void Texto(TMP_Text tx, string texto, bool ajustarLargura)
    {
        if (tx.text == texto) return;
        Undo.RecordObject(tx, "Controles teclado");
        tx.text = texto;
        if (ajustarLargura)
        {
            var rt = (RectTransform)tx.transform;
            Undo.RecordObject(rt, "Controles teclado");
            float w = tx.GetPreferredValues(texto).x + 4f;
            if (w > rt.rect.width) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
        }
        alteracoes++;
    }

    static void Renomear(Transform t, string nome)
    {
        if (t.name == nome) return;
        Undo.RecordObject(t.gameObject, "Controles teclado");
        t.name = nome;
    }

    static IEnumerable<Transform> Todos(Transform raiz)
    {
        return raiz.GetComponentsInChildren<Transform>(true);
    }

    static bool Ancestral(Transform t, string nome)
    {
        for (var p = t.parent; p != null; p = p.parent)
            if (p.name == nome) return true;
        return false;
    }
}
#endif
