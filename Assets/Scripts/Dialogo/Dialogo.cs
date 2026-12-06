using System;
using System.Collections.Generic;
using UnityEngine;

// Uma conversa: falas em sequência. O jogador aperta a tecla de usar para passar.
// Criar: botão direito no Project > Create > A.L.B.A > Diálogo
[CreateAssetMenu(menuName = "A.L.B.A/Diálogo", fileName = "Novo Dialogo")]
public class Dialogo : ScriptableObject
{
    public List<Fala> falas = new List<Fala>();

    [Serializable]
    public class Fala
    {
        [Tooltip("Nome de quem fala (aparece na etiqueta e embaixo da foto)")]
        public string quem = "[Nome do NPC]";
        public Sprite retrato;
        [TextArea(2, 5)] public string texto = "[Fala]";

        [Tooltip("Evento do DialogoTrigger disparado quando esta fala aparece (vazio = nenhum). Ex.: \"abrir porta\"")]
        public string evento = "";
    }
}
