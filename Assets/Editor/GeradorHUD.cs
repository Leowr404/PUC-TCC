#if UNITY_EDITOR
#pragma warning disable 0618
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools > A.L.B.A > Gerar HUD e diálogo
//
// Monta o HUDCanvas (HUD dos dois jogadores, avisos de interação e caixa de diálogo),
// salva como prefab em Assets/UI/Gerado/HUDCanvas.prefab e coloca na cena aberta.
// Nas outras fases é só arrastar o prefab. Rodar de novo recria o prefab do zero.
public static class GeradorHUD
{
    const string PASTA = "Assets/UI/Gerado";
    const string PASTA_SPR = "Assets/UI/Gerado/Sprites";
    const string PREFAB = PASTA + "/HUDCanvas.prefab";

    static readonly Color TINTA = Hex("#1A1F29");
    static readonly Color PAPEL = Hex("#F3EFE6");
    static readonly Color AMARELO = Hex("#FFD84D");
    static readonly Color VERMELHO = Hex("#FF4B3E");
    static readonly Color AZUL = Hex("#3FA9F5");
    static readonly Color CARIMBO = Hex("#C0392B");
    static readonly Color CINZA = Hex("#5C584E");
    static readonly Color FAIXA = new Color(0.102f, 0.122f, 0.161f, 0.9f);
    static readonly Color FITA = new Color(0.953f, 0.937f, 0.902f, 0.75f);

    static TMP_FontAsset bri600, bri700, bri800, mono700;

    [MenuItem("Tools/A.L.B.A/Gerar HUD e diálogo")]
    static void Gerar()
    {
        if (File.Exists(PREFAB) && !EditorUtility.DisplayDialog("Gerar HUD",
                "Já existe " + PREFAB + ". Gerar de novo substitui o prefab (ajustes feitos nele se perdem).", "Gerar", "Cancelar"))
            return;

        Directory.CreateDirectory(PASTA_SPR);
        AcharFontes();

        var raiz = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        raiz.layer = 5;
        var canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5; // abaixo do PauseCanvas (10)
        var cs = raiz.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;

        var hud = Esticado("HUD", raiz.transform);
        var geral = hud.AddComponent<HUDGeral>();
        geral.grupo = hud.AddComponent<CanvasGroup>();

        MontarTarefa(hud.transform, geral);
        MontarSalario(hud.transform, geral);
        MontarAtalhos(hud.transform, geral);
        MontarJogador(hud.transform, PlayerController3D.PlayerIndex.Player1);
        MontarJogador(hud.transform, PlayerController3D.PlayerIndex.Player2);

        var avisos = Esticado("Avisos", raiz.transform);
        MontarAviso(avisos.transform, PlayerController3D.PlayerIndex.Player1);
        MontarAviso(avisos.transform, PlayerController3D.PlayerIndex.Player2);

        MontarDialogo(raiz.transform);

        // contornos por cima do que encosta na borda (ex.: cabeçalho colorido do crachá)
        foreach (var b in raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Borda").ToList())
            b.SetAsLastSibling();

        // salva o prefab e deixa uma instância na cena
        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(raiz, PREFAB, InteractionMode.UserAction);
        Undo.RegisterCreatedObjectUndo(raiz, "Gerar HUD");
        GarantirEventSystem();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = raiz;

        EditorUtility.DisplayDialog("HUD gerada",
            "HUDCanvas criado na cena e salvo em " + PREFAB + ".\n\n" +
            "• Nome da fase e objetivo: componente HUDGeral (objeto HUD).\n" +
            "• Nas outras fases, arraste o prefab para a cena.\n" +
            "• Fonte faltando = fonte padrão do TMP.", "OK");
        if (prefab == null) Debug.LogWarning("Não consegui salvar o prefab da HUD.");
    }

    // ------------------------------------------------------------------ topo

    static void MontarTarefa(Transform pai, HUDGeral geral)
    {
        var p = Painel("Tarefa", pai, PAPEL, 6, 4, true);
        Colocar(p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -36), new Vector2(460, 140), -1.5f);
        Fita(p.transform, new Vector2(0.5f, 1f), new Vector2(0, 0), 3f);

        Texto("Txt TAREFA DO DIA", p.transform, "TAREFA DO DIA", mono700, 18, TINTA, TextAlignmentOptions.Left, 2f)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(260, 24));
        geral.txtNumeroFase = Texto("Txt Numero da fase", p.transform, "FASE 01", mono700, 18, CARIMBO, TextAlignmentOptions.Right, 1f)
            .Retangulo(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -22), new Vector2(160, 24));
        var linha = Img("Linha", p.transform, TINTA, null);
        Colocar(linha, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -54), new Vector2(408, 3));
        var caixinha = Img("Caixinha", p.transform, TINTA, Spr(4, 4));
        Colocar(caixinha, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -72), new Vector2(30, 30));
        var obj = Texto("Txt Objetivo", p.transform, "[Objetivo da fase]", bri700, 28, TINTA, TextAlignmentOptions.TopLeft);
        obj.enableWordWrapping = true;
        obj.enableAutoSizing = true; obj.fontSizeMin = 20; obj.fontSizeMax = 28;
        geral.txtObjetivo = obj.Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -68), new Vector2(364, 62));

        // carimbo com o nome da fase
        var carimbo = Img("Carimbo", p.transform, new Color(PAPEL.r, PAPEL.g, PAPEL.b, 0.92f), Spr(6, 0));
        Borda(carimbo.transform, 6, 4, CARIMBO);
        Colocar(carimbo, new Vector2(1, 0), new Vector2(1, 0.5f), new Vector2(18, 0), new Vector2(10, 40), -8f);
        Ajustavel(carimbo, 14, 14, 4, 4, 0);
        geral.txtNomeFase = Texto("Txt Nome da fase", carimbo.transform, "RECEPÇÃO", bri800, 22, CARIMBO, TextAlignmentOptions.Center, 2f);
    }

    static void MontarSalario(Transform pai, HUDGeral geral)
    {
        var p = Painel("Contracheque", pai, PAPEL, 6, 4, true);
        Colocar(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(280, 84), 1f);
        geral.contracheque = p;
        Texto("Txt SALÁRIO", p.transform, "CONTRACHEQUE · SALÁRIO", mono700, 14, CINZA, TextAlignmentOptions.Left, 1f)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -14), new Vector2(240, 18));
        geral.txtSalario = Texto("Txt Salario", p.transform, "$ 1.000", bri800, 36, TINTA, TextAlignmentOptions.Left)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -34), new Vector2(240, 42));
    }

    static void MontarAtalhos(Transform pai, HUDGeral geral)
    {
        var linha = Novo("Atalhos", pai);
        Colocar(linha, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -36), new Vector2(10, 10));
        var h = linha.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 18; h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false; h.childAlignment = TextAnchor.UpperRight;
        Ajustar(linha);

        geral.botaoPausar = Atalho(linha.transform, "Btn Pausar", AcaoJogador.Pausar, "Pausar", AMARELO, 1f);
        geral.botaoReiniciar = Atalho(linha.transform, "Btn Reiniciar", AcaoJogador.Reiniciar, "Reiniciar", PAPEL, -1f);
    }

    static Button Atalho(Transform pai, string nome, AcaoJogador acao, string rotulo, Color cor, float rot)
    {
        var b = Painel(nome, pai, cor, 12, 4, true);
        b.transform.localEulerAngles = new Vector3(0, 0, rot);
        Ajustavel(b, 12, 20, 12, 14, 12);
        Tecla(b.transform, PlayerController3D.PlayerIndex.Player1, acao, 22);
        Texto("Txt " + rotulo, b.transform, rotulo, bri800, 26, TINTA, TextAlignmentOptions.Left);
        var btn = b.AddComponent<Button>();
        btn.targetGraphic = b.GetComponent<Image>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        var cb = btn.colors;
        cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cb.selectedColor = Color.white;
        btn.colors = cb;
        return btn;
    }

    // ------------------------------------------------------------------ canto de cada jogador

    static void MontarJogador(Transform pai, PlayerController3D.PlayerIndex j)
    {
        bool j1 = j == PlayerController3D.PlayerIndex.Player1;
        float lado = j1 ? 1f : -1f;
        Vector2 canto = j1 ? new Vector2(0, 0) : new Vector2(1, 0);
        Color cor = j1 ? VERMELHO : AZUL;

        var grupo = Novo(j1 ? "Jogador 1" : "Jogador 2", pai);
        Colocar(grupo, canto, canto, new Vector2(48 * lado, 36), new Vector2(880, 240));
        var hj = grupo.AddComponent<HUDJogador>();
        hj.jogador = j;

        // crachá
        var cracha = Painel("Cracha", grupo.transform, PAPEL, 14, 4, true);
        Colocar(cracha, canto, canto, Vector2.zero, new Vector2(250, 200), j1 ? -3f : 3f);
        var cab = Img("Cabecalho", cracha.transform, cor, Spr(new[] { 14, 14, 0, 0 }, 0));
        Colocar(cab, new Vector2(0, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 54));
        Esticar(cab, true, false);
        var cabLinha = Img("Linha", cab.transform, TINTA, null);
        Colocar(cabLinha, new Vector2(0, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 4));
        Esticar(cabLinha, true, false);
        var fenda = Img("Fenda", cab.transform, TINTA, Spr(5, 0));
        Colocar(fenda, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 2), new Vector2(36, 10));
        Texto("Txt Jogador", cab.transform, j1 ? "JOGADOR 1" : "JOGADOR 2", mono700, 18, TINTA, TextAlignmentOptions.Center, 1f)
            .Retangulo(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16, 2), new Vector2(170, 24));

        var foto = Img("Retrato", cracha.transform, j1 ? Hex("#FFB3A8") : Hex("#A9D6F7"), Spr(6, 0));
        Borda(foto.transform, 6, 3, TINTA);
        Colocar(foto, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -72), new Vector2(82, 96));
        foto.AddComponent<RectMask2D>();
        var sil = Img("Silhueta", foto.transform, cor, Spr(new[] { 27, 27, 0, 0 }, 0));
        Colocar(sil, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(54, 70));
        var imgRetrato = Img("Img Retrato (coloque o render aqui)", foto.transform, Color.white, null);
        Colocar(imgRetrato, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Esticar(imgRetrato, true, true);
        imgRetrato.GetComponent<Image>().preserveAspect = true;
        imgRetrato.SetActive(false);

        Texto("Txt Nome", cracha.transform, Teclas.Nome(j).ToUpperInvariant(), bri800, 34, TINTA, TextAlignmentOptions.Left)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -84), new Vector2(130, 40));
        Texto("Txt ID", cracha.transform, j1 ? "A.L.B.A · ID 001" : "A.L.B.A · ID 002", mono700, 14, CINZA, TextAlignmentOptions.Left)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -126), new Vector2(130, 20));
        CodigoDeBarras(cracha.transform, new Vector2(112, -152), j1 ? 7 : 13);

        // post-it da ferramenta
        var post = Painel("PostIt", grupo.transform, AMARELO, 2, 4, true);
        Colocar(post, canto, new Vector2(0.5f, 0.5f), new Vector2((272 + 170) * lado, 170), new Vector2(340, 112), j1 ? 2f : -2f);
        Fita(post.transform, new Vector2(0.5f, 1f), new Vector2(0, 0), j1 ? -4f : 4f);
        hj.postIt = (RectTransform)post.transform;

        // tecla de usar (fica à direita nos dois estados)
        var usar = Novo("Usar", post.transform);
        Colocar(usar, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 4), new Vector2(10, 10));
        var v = usar.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8; v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;
        Ajustar(usar);
        Tecla(usar.transform, j, AcaoJogador.Usar, 22);
        Texto("Txt usar", usar.transform, "usar", bri800, 18, TINTA, TextAlignmentOptions.Center);

        float direita = j1 ? 112f : 176f; // espaço da tecla (Shift dir. é mais larga)
        var com = Novo("ComFerramenta", post.transform); Esticar(com, true, true);
        Texto("Txt NA MÃO", com.transform, "NA MÃO", mono700, 15, Hex("#5C4A08"), TextAlignmentOptions.Left, 1f)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -16), new Vector2(160, 20));
        var nome = Texto("Txt Ferramenta", com.transform, "Desentupidor", bri800, 30, TINTA, TextAlignmentOptions.Left);
        nome.enableAutoSizing = true; nome.fontSizeMin = 18; nome.fontSizeMax = 30;
        hj.nomeFerramenta = EsticarLargura(nome, 20, direita, -38, 36);
        var desc = Texto("Txt Descricao", com.transform, "Gruda e solta caixas e paredes", bri600, 16, Hex("#3D3410"), TextAlignmentOptions.TopLeft);
        desc.enableWordWrapping = true; desc.enableAutoSizing = true; desc.fontSizeMin = 12; desc.fontSizeMax = 16;
        hj.descricaoFerramenta = EsticarLargura(desc, 20, direita, -76, 30);
        hj.comFerramenta = com;

        var sem = Novo("SemFerramenta", post.transform); Esticar(sem, true, true);
        Texto("Txt NA MÃO", sem.transform, "NA MÃO", mono700, 15, Hex("#5C4A08"), TextAlignmentOptions.Left, 1f)
            .Retangulo(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -16), new Vector2(160, 20));
        EsticarLargura(Texto("Txt Maos vazias", sem.transform, "Mãos vazias", bri800, 28, TINTA, TextAlignmentOptions.Left), 20, direita, -38, 34);
        var dica = Texto("Txt Dica", sem.transform, "pegue uma na caixa de ferramentas", bri600, 16, Hex("#3D3410"), TextAlignmentOptions.TopLeft);
        dica.enableWordWrapping = true;
        EsticarLargura(dica, 20, direita, -74, 34);
        hj.semFerramenta = sem;
        sem.SetActive(false);

        // faixa de teclas
        var faixa = Img("Teclas", grupo.transform, FAIXA, Spr(12, 0));
        Colocar(faixa, canto, canto, new Vector2(272 * lado, 0), new Vector2(10, 10));
        var h = faixa.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(18, 18, 14, 14); h.spacing = 22;
        h.childAlignment = j1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        Ajustar(faixa);
        ItemTecla(faixa.transform, j, AcaoJogador.Andar, "andar");
        ItemTecla(faixa.transform, j, AcaoJogador.Pular, "pular");
        ItemTecla(faixa.transform, j, AcaoJogador.Agachar, "agachar");
        hj.faixaTeclas = faixa;
    }

    static void ItemTecla(Transform pai, PlayerController3D.PlayerIndex j, AcaoJogador a, string rotulo)
    {
        var g = Novo("Item " + rotulo, pai);
        var h = g.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 10; h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        Tecla(g.transform, j, a, 22);
        Texto("Txt " + rotulo, g.transform, rotulo, bri800, 22, PAPEL, TextAlignmentOptions.Left);
    }

    static void CodigoDeBarras(Transform pai, Vector2 pos, int semente)
    {
        var g = Novo("Codigo de barras", pai);
        Colocar(g, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(120, 18));
        var rnd = new System.Random(semente);
        float x = 0;
        while (x < 116)
        {
            float w = rnd.Next(1, 4) * 1.5f;
            var b = Img("b", g.transform, TINTA, null);
            Colocar(b, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 0), new Vector2(w, 18));
            x += w + rnd.Next(1, 4) * 1.5f;
        }
    }

    // ------------------------------------------------------------------ aviso de interação

    static void MontarAviso(Transform pai, PlayerController3D.PlayerIndex j)
    {
        bool j1 = j == PlayerController3D.PlayerIndex.Player1;
        var raiz = Esticado(j1 ? "Aviso J1" : "Aviso J2", pai);
        var av = raiz.AddComponent<AvisoInteracao>();
        av.jogador = j;
        av.grupo = raiz.AddComponent<CanvasGroup>();
        av.grupo.blocksRaycasts = false; av.grupo.interactable = false;

        var balao = Img("Balao", raiz.transform, PAPEL, Spr(14, 0));
        Borda(balao.transform, 14, 4, TINTA);
        Sombra(balao, j1 ? VERMELHO : AZUL, 8);
        Colocar(balao, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0, -200), new Vector2(10, 10));
        Ajustavel(balao, 14, 22, 12, 16, 14);
        av.balao = (RectTransform)balao.transform;

        var ponta = Img("Ponta", balao.transform, TINTA, Spr(3, 0));
        Colocar(ponta, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(22, 22), 45f);
        ponta.AddComponent<LayoutElement>().ignoreLayout = true;

        av.tecla = Tecla(balao.transform, j, AcaoJogador.Usar, 22);
        av.texto = Texto("Txt Aviso", balao.transform, "Pegar ferramenta", bri800, 26, TINTA, TextAlignmentOptions.Left);
    }

    // ------------------------------------------------------------------ diálogo

    static void MontarDialogo(Transform pai)
    {
        var raiz = Esticado("Dialogo", pai);
        var dm = raiz.AddComponent<DialogoManager>();

        var painel = Esticado("Painel", raiz.transform);
        dm.painel = painel.AddComponent<CanvasGroup>();
        var esc = Img("Escurecer", painel.transform, new Color(0.03f, 0.04f, 0.06f, 0.55f), null);
        Esticar(esc, true, true);

        // foto do NPC presa com fita
        var foto = Painel("Foto", painel.transform, PAPEL, 4, 4, true);
        Colocar(foto, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(280, 500), new Vector2(260, 300), -5f);
        Fita(foto.transform, new Vector2(0.5f, 1f), new Vector2(0, 0), -3f);
        var moldura = Img("Moldura", foto.transform, Hex("#E8C98A"), Spr(2, 0));
        Borda(moldura.transform, 2, 3, TINTA);
        Colocar(moldura, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(228, 220));
        moldura.AddComponent<RectMask2D>();
        var semRet = Texto("Txt Sem retrato", moldura.transform, "retrato\ndo NPC", mono700, 18, Hex("#4A3A1E"), TextAlignmentOptions.Center);
        Esticar(semRet.gameObject, true, true);
        dm.semRetrato = semRet.gameObject;
        var ret = Img("Img Retrato", moldura.transform, Color.white, null);
        Esticar(ret, true, true);
        dm.retrato = ret.GetComponent<Image>();
        dm.retrato.preserveAspect = true;
        var nomeFoto = Texto("Txt Nome na foto", foto.transform, "[Nome do NPC]", bri800, 28, TINTA, TextAlignmentOptions.Center);
        nomeFoto.enableAutoSizing = true; nomeFoto.fontSizeMin = 16; nomeFoto.fontSizeMax = 28;
        nomeFoto.Retangulo(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(228, 44));
        dm.nomeNaFoto = nomeFoto;

        // balão de fala (cresce para cima conforme o conteúdo)
        var caixa = Painel("Caixa", painel.transform, PAPEL, 18, 4, true);
        var crt = (RectTransform)caixa.transform;
        crt.anchorMin = new Vector2(0, 0); crt.anchorMax = new Vector2(1, 0); crt.pivot = new Vector2(0.5f, 0);
        crt.offsetMin = new Vector2(340, 60); crt.offsetMax = new Vector2(-140, 400);
        var vl = caixa.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(110, 40, 30, 30); vl.spacing = 18;
        vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
        var csf = caixa.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        dm.caixa = crt;
        // foto por cima da borda esquerda do balão
        foto.transform.SetAsLastSibling();

        var cab = Novo("Cabecalho", caixa.transform);
        var hc = cab.AddComponent<HorizontalLayoutGroup>();
        hc.spacing = 18; hc.childAlignment = TextAnchor.MiddleLeft;
        hc.childControlWidth = true; hc.childControlHeight = true; hc.childForceExpandWidth = false; hc.childForceExpandHeight = false;

        var etiqueta = Img("Etiqueta", cab.transform, TINTA, Spr(8, 0));
        Ajustavel(etiqueta, 16, 16, 6, 6, 0, false);
        dm.etiquetaNome = Texto("Txt Nome", etiqueta.transform, "[NOME DO NPC]", mono700, 20, AMARELO, TextAlignmentOptions.Left, 1f);

        var espaco = Novo("Espaco", cab.transform);
        espaco.AddComponent<LayoutElement>().flexibleWidth = 1;

        var continuar = Novo("Dica continuar", cab.transform);
        var hf = continuar.AddComponent<HorizontalLayoutGroup>();
        hf.spacing = 8; hf.childAlignment = TextAnchor.MiddleLeft;
        hf.childControlWidth = true; hf.childControlHeight = true; hf.childForceExpandWidth = false; hf.childForceExpandHeight = false;
        var tc = Tecla(continuar.transform, PlayerController3D.PlayerIndex.Player1, AcaoJogador.Confirmar, 20);
        dm.teclaContinuar = tc.texto;
        UnityEngine.Object.DestroyImmediate(tc); // o DialogoManager escreve a tecla de quem abriu a conversa
        Texto("Txt continuar", continuar.transform, "continuar", bri800, 20, TINTA, TextAlignmentOptions.Left);

        var fala = Texto("Txt Fala", caixa.transform, "[Fala]", bri700, 34, TINTA, TextAlignmentOptions.TopLeft);
        fala.enableWordWrapping = true;
        fala.lineSpacing = 4;
        fala.gameObject.AddComponent<LayoutElement>().minHeight = 92;
        dm.texto = fala;

        var cont = Texto("Txt Continuar", caixa.transform, "▼", bri800, 28, TINTA, TextAlignmentOptions.Right);
        cont.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
        cont.gameObject.AddComponent<CanvasGroup>();
        dm.indicadorContinuar = cont.gameObject;
    }

    // ------------------------------------------------------------------ peças

    // tecla de teclado: papel, contorno grosso e sombra dura. Largura se ajusta ao texto.
    static DicaTecla Tecla(Transform pai, PlayerController3D.PlayerIndex j, AcaoJogador a, float tamanho)
    {
        var t = Img("Tecla " + a, pai, PAPEL, Spr(8, 0));
        Borda(t.transform, 8, 3, TINTA);
        Sombra(t, TINTA, 6);
        var h = t.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(12, 12, 6, 6); h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var le = t.AddComponent<LayoutElement>();
        le.minWidth = 50; le.minHeight = 48;
        var tx = Texto("Txt", t.transform, Teclas.Texto(j, a), mono700, tamanho, TINTA, TextAlignmentOptions.Center);
        var d = t.AddComponent<DicaTecla>();
        d.jogador = j; d.acao = a; d.texto = tx;
        return d;
    }

    static GameObject Painel(string nome, Transform pai, Color cor, int raio, int borda, bool sombra)
    {
        var p = Img(nome, pai, cor, Spr(raio, 0));
        if (borda > 0) Borda(p.transform, raio, borda, TINTA);
        if (sombra) Sombra(p, TINTA, 8);
        return p;
    }

    static void Borda(Transform pai, int raio, int largura, Color cor)
    {
        var b = Img("Borda", pai, cor, Spr(raio, largura));
        Esticar(b, true, true);
        b.AddComponent<LayoutElement>().ignoreLayout = true;
        b.transform.SetAsFirstSibling();
    }

    static void Fita(Transform pai, Vector2 ancora, Vector2 pos, float rot)
    {
        var f = Img("Fita", pai, FITA, null);
        Colocar(f, ancora, new Vector2(0.5f, 0.5f), pos, new Vector2(110, 34), rot);
        f.AddComponent<LayoutElement>().ignoreLayout = true;
    }

    static void Sombra(GameObject go, Color cor, float dist)
    {
        var s = go.AddComponent<Shadow>();
        s.effectColor = cor;
        s.effectDistance = new Vector2(0, -dist);
        s.useGraphicAlpha = true;
    }

    // painel que cresce com o conteúdo (HorizontalLayoutGroup + ContentSizeFitter)
    static void Ajustavel(GameObject go, int esq, int dir, int cima, int baixo, float espaco, bool ajustar = true)
    {
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(esq, dir, cima, baixo); h.spacing = espaco;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        if (ajustar) Ajustar(go);
    }

    static void Ajustar(GameObject go)
    {
        var f = go.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static GameObject Novo(string nome, Transform pai)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(pai, false);
        return go;
    }

    static GameObject Esticado(string nome, Transform pai)
    {
        var go = Novo(nome, pai);
        Esticar(go, true, true);
        return go;
    }

    static GameObject Img(string nome, Transform pai, Color cor, Sprite sp)
    {
        var go = Novo(nome, pai);
        var i = go.AddComponent<Image>();
        i.color = cor;
        i.sprite = sp;
        i.type = sp != null && sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        i.pixelsPerUnitMultiplier = 1f;
        i.raycastTarget = false;
        return go;
    }

    static void Colocar(GameObject go, Vector2 ancora, Vector2 pivo, Vector2 pos, Vector2 tam, float rot = 0f)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancora;
        rt.pivot = pivo;
        rt.sizeDelta = tam;
        rt.anchoredPosition = pos;
        rt.localEulerAngles = new Vector3(0, 0, rot);
    }

    static void Esticar(GameObject go, bool horizontal, bool vertical)
    {
        var rt = (RectTransform)go.transform;
        var min = rt.anchorMin; var max = rt.anchorMax;
        if (horizontal) { min.x = 0; max.x = 1; }
        if (vertical) { min.y = 0; max.y = 1; }
        rt.anchorMin = min; rt.anchorMax = max;
        var omin = rt.offsetMin; var omax = rt.offsetMax;
        if (horizontal) { omin.x = 0; omax.x = 0; }
        if (vertical) { omin.y = 0; omax.y = 0; }
        rt.offsetMin = omin; rt.offsetMax = omax;
    }

    // texto que vai da margem esquerda até "direita" px antes da borda direita, numa altura fixa
    static TMP_Text EsticarLargura(TMP_Text t, float esq, float direita, float y, float alt)
    {
        var rt = (RectTransform)t.transform;
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0, 1);
        rt.offsetMin = new Vector2(esq, y - alt);
        rt.offsetMax = new Vector2(-direita, y);
        return t;
    }

    static TextMeshProUGUI Texto(string nome, Transform pai, string texto, TMP_FontAsset fonte, float tamanho, Color cor,
        TextAlignmentOptions alin, float espacamento = 0f)
    {
        var go = Novo(nome, pai);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (fonte != null) t.font = fonte;
        t.text = texto;
        t.fontSize = tamanho;
        t.color = cor;
        t.alignment = alin;
        t.characterSpacing = espacamento;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // ------------------------------------------------------------------ sprites (mesmos nomes/arquivos do GeradorMenuJSON)

    static Sprite Spr(int raio, int borda) { return Spr(new[] { raio, raio, raio, raio }, borda); }

    static Sprite Spr(int[] r, int borda)
    {
        if (borda == 0 && r.All(v => v == 0)) return null;
        string nome = "ret_" + r[0] + "_" + r[1] + "_" + r[2] + "_" + r[3] + (borda > 0 ? "_b" + borda : "");
        int m = Mathf.Max(r.Max(), borda) + 1;
        int W = 2 * m + 2, H = 2 * m + 2;
        return CarregarOuCriar(nome, new Vector4(m, m, m, m), () =>
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            float hw = W / 2f, hh = H / 2f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float cx = x + 0.5f - hw, cy = y + 0.5f - hh;
                    float rr = cx >= 0f ? (cy >= 0f ? r[1] : r[2]) : (cy >= 0f ? r[0] : r[3]);
                    float qx = Mathf.Abs(cx) - hw + rr, qy = Mathf.Abs(cy) - hh + rr;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (borda > 0) a *= Mathf.Clamp01(0.5f + d + borda);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        });
    }

    static Sprite Circulo()
    {
        return CarregarOuCriar("circulo", Vector4.zero, () =>
        {
            const int TAM = 64;
            var tex = new Texture2D(TAM, TAM, TextureFormat.RGBA32, false);
            var px = new Color32[TAM * TAM];
            for (int y = 0; y < TAM; y++)
                for (int x = 0; x < TAM; x++)
                {
                    float dx = x + 0.5f - TAM / 2f, dy = y + 0.5f - TAM / 2f;
                    float a = Mathf.Clamp01(TAM / 2f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * TAM + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        });
    }

    static Sprite CarregarOuCriar(string nome, Vector4 borda, Func<Texture2D> gerar)
    {
        string caminho = PASTA_SPR + "/" + nome + ".png";
        if (!File.Exists(caminho))
        {
            var tex = gerar();
            File.WriteAllBytes(caminho, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = borda;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    // ------------------------------------------------------------------ utilidades

    static void AcharFontes()
    {
        var todas = AssetDatabase.FindAssets("t:TMP_FontAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(f => f != null).ToList();
        Func<string, string, TMP_FontAsset> achar = (familia, peso) => todas.FirstOrDefault(f =>
        {
            string n = f.name.ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
            if (!n.Contains(familia)) return false;
            if (peso == "bold") return n.Contains("bold") && !n.Contains("extrabold") && !n.Contains("semibold");
            return n.Contains(peso);
        });
        bri800 = achar("bricolage", "extrabold");
        bri700 = achar("bricolage", "bold") ?? bri800;
        bri600 = achar("bricolage", "semibold") ?? bri700;
        mono700 = achar("jetbrains", "bold");
        if (bri800 == null) bri800 = bri700;
    }

    static void GarantirEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
        Undo.RegisterCreatedObjectUndo(go, "EventSystem");
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }
}

static class ExtensoesGeradorHUD
{
    public static TextMeshProUGUI Retangulo(this TextMeshProUGUI t, Vector2 ancora, Vector2 pivo, Vector2 pos, Vector2 tam)
    {
        var rt = (RectTransform)t.transform;
        rt.anchorMin = rt.anchorMax = ancora;
        rt.pivot = pivo;
        rt.sizeDelta = tam;
        rt.anchoredPosition = pos;
        return t;
    }
}
#endif
