#if UNITY_EDITOR
#pragma warning disable 0618
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > A.L.B.A > Créditos e logo PUC Minas
//
// Pedido do orientador. Abra a cena MainMenu e rode. Faz:
//  - Menu principal (primeira tela): logo da PUC Minas num selo de papel no canto superior direito
//    e o rodapé com o nome do orientador.
//  - Tela de Créditos: logo no canto superior direito e o nome do orientador em "Orientação".
// O logo fica sobre uma plaquinha clara porque o "PUC Minas" azul some no fundo escuro;
// assim a marca aparece com as cores originais.
// Rodar de novo substitui o que a ferramenta criou antes. Os nomes ficam nas constantes abaixo.
public static class AdicionarLogoPUC
{
    const string ORIENTADOR = "Prof. Luis Felipe Matsya";
    const string RODAPE_MENU = "v0.1 · TCC Jogos Digitais · PUC Minas · Orientação: " + ORIENTADOR;

    // Créditos por função: coluna da tela (nome do objeto, não muda), título novo e nomes.
    // Use \n para quebrar linha.
    static readonly string[,] Funcoes =
    {
        { "Coluna Programação", "Programação",        "EDUARDO · LEONARDO" },
        { "Coluna Modelagem 3D", "Modelagem 3D",      "MATEUS · PEDRO · PAULO" },
        { "Coluna Game Design", "Game Design",        "LAVÍNIA · FLÁVIA" },
        { "Coluna Level Design", "Concept e Animação", "LAVÍNIA — CONCEPT\nPEDRO — ANIMAÇÃO" },
        { "Coluna Arte / UI", "UI, Som e Gestão",     "LEONARDO — DESIGN DE UI\nFLÁVIA — SOM\nPAULO — GESTÃO" },
        { "Coluna Orientação", "Orientação",          "PROF. LUIS FELIPE MATSYA" },
    };

    const string LOGO = "Assets/UI/Logos/logo_puc_minas.png";
    const string NOME = "Logo PUC Minas";

    [MenuItem("Tools/A.L.B.A/Créditos e logo PUC Minas")]
    static void Executar()
    {
        var sprite = ImportarLogo();
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Créditos PUC", "Não achei " + LOGO + ".\nExtraia o zip de novo na raiz do projeto.", "OK");
            return;
        }

        var log = new System.Text.StringBuilder();

        // ---------- primeira tela (menu principal)
        var menu = PaiDe("Coluna de botões");
        if (menu != null)
        {
            Placa(menu, sprite, new Vector2(-70, -34), new Vector2(130, 176), 4f);
            log.AppendLine("• Menu principal: logo no canto superior direito.");
        }
        else log.AppendLine("• Menu principal: não encontrado nesta cena.");

        int rodape = TrocarTexto(t => t.text.StartsWith("v0.1") && t.text.Contains("TCC"), RODAPE_MENU, true);
        log.AppendLine(rodape > 0 ? "• Rodapé do menu com o orientador." : "• Rodapé do menu: texto \"v0.1 · TCC…\" não encontrado.");

        // ---------- créditos
        var creditos = PaiDe("Grade de créditos");
        if (creditos != null)
        {
            Placa(creditos, sprite, new Vector2(-140, -62), new Vector2(150, 200), 0f);
            log.AppendLine("• Créditos: logo no canto superior direito.");
        }
        else log.AppendLine("• Créditos: tela não encontrada nesta cena.");

        int colunas = 0;
        for (int i = 0; i < Funcoes.GetLength(0); i++)
            if (Funcao(Funcoes[i, 0], Funcoes[i, 1], Funcoes[i, 2])) colunas++;
        log.AppendLine("• Créditos por função: " + colunas + " de " + Funcoes.GetLength(0) + " colunas preenchidas.");


        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Créditos PUC", log + "\nSalve a cena com Ctrl+S.", "OK");
    }

    // ------------------------------------------------------------------ peças

    static Transform PaiDe(string filho)
    {
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == filho && t.gameObject.scene.IsValid()) return t.parent;
        return null;
    }

    static int TrocarTexto(System.Func<TMP_Text, bool> filtro, string novo, bool alargar)
    {
        int n = 0;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t.gameObject.scene.IsValid() || !filtro(t)) continue;
            Undo.RecordObject(t, "Créditos PUC");
            t.text = novo;
            if (alargar)
            {
                var rt = (RectTransform)t.transform;
                Undo.RecordObject(rt, "Créditos PUC");
                float w = t.GetPreferredValues(novo).x + 4f;
                if (w > rt.rect.width) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
                t.enableWordWrapping = false;
            }
            n++;
        }
        return n;
    }

    // troca o título (etiqueta amarela) e os nomes de uma coluna dos créditos
    static bool Funcao(string coluna, string titulo, string nomes)
    {
        Transform col = null;
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == coluna && t.gameObject.scene.IsValid()) { col = t; break; }
        if (col == null) return false;

        foreach (Transform filho in col)
        {
            var img = filho.GetComponent<Image>();
            var tx = filho.GetComponentInChildren<TMP_Text>(true);
            if (tx == null) continue;

            if (img != null && tx.transform != filho)
            {
                // etiqueta: mantém a mesma folga em volta do texto
                var chip = (RectTransform)filho;
                float folga = chip.rect.width - tx.GetPreferredValues(tx.text).x;
                Undo.RecordObject(tx, "Créditos PUC");
                Undo.RecordObject(chip, "Créditos PUC");
                tx.text = titulo;
                var trt = (RectTransform)tx.transform;
                Undo.RecordObject(trt, "Créditos PUC");
                float w = tx.GetPreferredValues(titulo).x;
                trt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(trt.rect.width, w + 2f));
                chip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w + folga);
            }
            else
            {
                // nomes: largura da coluna, várias linhas
                Undo.RecordObject(tx, "Créditos PUC");
                tx.text = nomes;
                tx.enableWordWrapping = true;
                tx.alignment = TextAlignmentOptions.TopLeft;
                var rt = (RectTransform)tx.transform;
                Undo.RecordObject(rt, "Créditos PUC");
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ((RectTransform)col).rect.width);
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(rt.rect.height, tx.GetPreferredValues(nomes, rt.rect.width, 0).y + 4f));
            }
        }
        return true;
    }

    static void Placa(Transform tela, Sprite logo, Vector2 pos, Vector2 tam, float rot)
    {
        var antigo = tela.Find(NOME);
        if (antigo != null) Undo.DestroyObjectImmediate(antigo.gameObject);

        var placa = Novo(NOME, tela);
        Undo.RegisterCreatedObjectUndo(placa, "Créditos PUC");
        var rt = (RectTransform)placa.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(1, 1);
        rt.sizeDelta = tam;
        rt.anchoredPosition = pos;
        rt.localEulerAngles = new Vector3(0, 0, rot);
        placa.transform.SetAsLastSibling(); // por cima do monitor no menu

        var fundo = placa.AddComponent<Image>();
        fundo.color = new Color32(0xF3, 0xEF, 0xE6, 0xFF);
        fundo.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Gerado/Sprites/ret_12_12_12_12.png");
        fundo.type = fundo.sprite != null && fundo.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        fundo.raycastTarget = false;
        var sombra = placa.AddComponent<Shadow>();
        sombra.effectColor = new Color32(0x1A, 0x1F, 0x29, 0xFF);
        sombra.effectDistance = new Vector2(0, -8);

        var img = Novo("Img Logo", placa.transform);
        Esticar((RectTransform)img.transform, 12);
        var li = img.AddComponent<Image>();
        li.sprite = logo;
        li.preserveAspect = true;
        li.raycastTarget = false;

        var borda = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Gerado/Sprites/ret_12_12_12_12_b4.png");
        if (borda != null)
        {
            var b = Novo("Borda", placa.transform);
            Esticar((RectTransform)b.transform, 0);
            var bi = b.AddComponent<Image>();
            bi.sprite = borda; bi.type = Image.Type.Sliced; bi.raycastTarget = false;
            bi.color = new Color32(0x1A, 0x1F, 0x29, 0xFF);
        }
    }

    static Sprite ImportarLogo()
    {
        var ti = AssetImporter.GetAtPath(LOGO) as TextureImporter;
        if (ti == null) return null;
        if (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || !ti.alphaIsTransparency
            || ti.textureCompression != TextureImporterCompression.Uncompressed)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Uncompressed; // sem artefato de compressão
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(LOGO);
    }

    static GameObject Novo(string nome, Transform pai)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(pai, false);
        return go;
    }

    static void Esticar(RectTransform rt, float margem)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margem, margem);
        rt.offsetMax = new Vector2(-margem, -margem);
    }
}
#endif
