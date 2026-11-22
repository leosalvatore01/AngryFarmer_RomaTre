using System.Collections.Generic;
using UnityEngine;

public enum TipoArmaContadino
{
    Zappa,
    Forcone,
    SparaPatate,
    SparaMais
}

public sealed class DefinizioneArmaContadino
{
    public TipoArmaContadino Tipo { get; }
    public string Nome { get; }
    public string Descrizione { get; }
    public int Costo { get; }
    public int BonusDanno { get; }
    public float MoltiplicatoreIntervallo { get; }
    public float Portata { get; }
    public float SemiAngolo { get; }
    public int LimiteBersagli { get; }
    public float Spinta { get; }
    public string RisorsaSprite { get; }
    public int OndataMinima { get; }
    public int ProiettiliPerColpo { get; }
    public bool ADistanza => ProiettiliPerColpo > 0;

    private DefinizioneArmaContadino(TipoArmaContadino tipo, string nome,
        string descrizione, int costo, int bonusDanno, float intervallo,
        float portata, float semiAngolo, int bersagli, float spinta, string sprite,
        int proiettiliPerColpo = 0, int ondataMinima = 2)
    {
        Tipo = tipo;
        Nome = nome;
        Descrizione = descrizione;
        Costo = costo;
        BonusDanno = bonusDanno;
        MoltiplicatoreIntervallo = intervallo;
        Portata = portata;
        SemiAngolo = semiAngolo;
        LimiteBersagli = bersagli;
        Spinta = spinta;
        RisorsaSprite = sprite;
        ProiettiliPerColpo = proiettiliPerColpo;
        OndataMinima = ondataMinima;
    }

    private static readonly DefinizioneArmaContadino[] armi =
    {
        new DefinizioneArmaContadino(TipoArmaContadino.Zappa, "Zappa corta",
            "Spazzata ampia con una lieve spinta.", 0, 0, 1.35f,
            1.5f, 52f, 3, 1.65f, "FarmerZappa-v1"),
        new DefinizioneArmaContadino(TipoArmaContadino.Forcone, "Forcone",
            "Stoccata lunga che attraversa due volpi in fila.", 5, 1, 1.6f,
            2.3f, 16f, 2, 2.05f, "FarmerForcone-v1"),
        new DefinizioneArmaContadino(TipoArmaContadino.SparaPatate, "Spara-patate",
            "Patate rapide e precise. Attiva i bonus dei proiettili.", 7, 0, 1f,
            0f, 0f, 0, 0f, "FarmerWalk-v1", proiettiliPerColpo: 1),
        new DefinizioneArmaContadino(TipoArmaContadino.SparaMais, "Spara-mais",
            "Ventaglio di chicchi a corto raggio. Copre il branco da vicino.",
            9, 0, 2f, 5.5f, 24f, 0, 0f, "FarmerMais-v1",
            proiettiliPerColpo: 5, ondataMinima: 4)
    };

    public static IReadOnlyList<DefinizioneArmaContadino> Tutte => armi;

    public static DefinizioneArmaContadino Ottieni(TipoArmaContadino tipo)
    {
        int indice = (int)tipo;
        return indice >= 0 && indice < armi.Length ? armi[indice] : null;
    }
}

internal sealed class ColpoMischiaContadino
{
    private struct Candidato
    {
        public IDanneggiabile Bersaglio;
        public Component Componente;
        public Vector2 Posizione;
        public float DistanzaQuadrata;
    }

    private readonly List<Collider2D> collisori = new List<Collider2D>();
    private readonly List<Candidato> candidati = new List<Candidato>();
    private readonly HashSet<IDanneggiabile> giaColpiti = new HashSet<IDanneggiabile>();

    public int Esegui(Vector2 origine, Vector2 direzione, DefinizioneArmaContadino arma,
        float semiAngolo, int limiteBersagli, int danno, bool critico, PlayerUpgrades potenziamenti)
    {
        int trovati = Physics2D.OverlapCircle(origine, arma.Portata, ContactFilter2D.noFilter, collisori);
        candidati.Clear();
        giaColpiti.Clear();
        float sogliaAngolo = Mathf.Cos(semiAngolo * Mathf.Deg2Rad);
        for (int i = 0; i < trovati; i++)
        {
            Collider2D collisore = collisori[i];
            if (collisore == null) continue;
            IDanneggiabile bersaglio = collisore.GetComponentInParent<IDanneggiabile>();
            if (!(bersaglio is Component componente) ||
                (bersaglio is EnemyAI volpe && (volpe.IsDead || volpe.StaScavando))) continue;

            Vector2 posizione = collisore.ClosestPoint(origine);
            Vector2 scarto = posizione - origine;
            if (scarto.sqrMagnitude < 0.0001f)
            {
                scarto = (Vector2)componente.transform.position - origine;
            }
            if (scarto.sqrMagnitude > 0.0001f &&
                Vector2.Dot(scarto.normalized, direzione) < sogliaAngolo) continue;

            candidati.Add(new Candidato
            {
                Bersaglio = bersaglio,
                Componente = componente,
                Posizione = posizione,
                DistanzaQuadrata = (posizione - origine).sqrMagnitude
            });
        }

        candidati.Sort(ConfrontaDistanza);
        int colpiti = 0;
        foreach (Candidato candidato in candidati)
        {
            if (colpiti == limiteBersagli) break;
            if (!giaColpiti.Add(candidato.Bersaglio)) continue;
            CombatHitFeedback2D feedback = candidato.Componente.GetComponent<CombatHitFeedback2D>();
            SpriteRenderer renderer = feedback != null ? feedback.RendererSorgente :
                candidato.Componente.GetComponentInChildren<SpriteRenderer>();
            EsitoDanno esito = candidato.Bersaglio.ProvaSubireDanno(danno);
            if (!esito.Applicato) continue;
            colpiti++;

            if (candidato.Bersaglio is EnemyAI volpe && !esito.Ucciso)
            {
                if (potenziamenti != null)
                    potenziamenti.ApplicaControlloMischia(volpe, direzione, arma.Spinta);
                else
                    volpe.ApplicaSpinta(direzione, arma.Spinta);
            }

            DamageNumberFeedback.Mostra(candidato.Posizione,
                esito.DannoApplicato > 0 ? esito.DannoApplicato : danno, critico);
            feedback?.Riproduci(direzione, critico, false, critico);
            CombatFeedbackController.CreaOTrova()?.RegistraImpatto(
                candidato.Posizione, direzione, renderer, critico, false, critico);
        }
        candidati.Clear();
        giaColpiti.Clear();
        collisori.Clear();
        return colpiti;
    }

    private static int ConfrontaDistanza(Candidato a, Candidato b)
    {
        return a.DistanzaQuadrata.CompareTo(b.DistanzaQuadrata);
    }
}
