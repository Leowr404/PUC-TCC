using UnityEngine;

// Nome e descrição de cada ferramenta, descobertos pelo script que está no prefab.
// Ferramenta nova: acrescente um "case" com o nome da classe dela.
public static class InfoFerramenta
{
    public static string Nome(GameObject prefab)
    {
        switch (Tipo(prefab))
        {
            case "PlungerTool": return "Desentupidor";
            case "ToiletPaperLauncherTool": return "Lança-papel";
            case "PaperClipLauncherTool": return "Lançador de Grampo";
            case "LaserPointer": return "Caneta Laser";
            case null: return null;
        }
        return prefab.name;
    }

    public static string Descricao(GameObject prefab)
    {
        switch (Tipo(prefab))
        {
            case "PlungerTool": return "Gruda e solta caixas e paredes";
            case "ToiletPaperLauncherTool": return "Dispara rolos de papel higiênico";
            case "PaperClipLauncherTool": return "Dispara clipes de papel";
            case "LaserPointer": return "Mira e ativa alvos da mesma cor";
        }
        return "";
    }

    static string Tipo(GameObject prefab)
    {
        if (prefab == null) return null;
        var t = prefab.GetComponentInChildren<BaseTool>(true);
        return t != null ? t.GetType().Name : "";
    }
}
