using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class ShopInterOndata : MonoBehaviour
{
    private const int NumeroScelteIniziali = 2;
    private static readonly TipoPotenziamento[] OfferteSupporto =
    {
        TipoPotenziamento.Movimento,
        TipoPotenziamento.SaluteMassima
    };
    private static readonly Color32 ColoreVelo =
        FarmPixelUI.ColoreVeloFlat;
    private static readonly Color32 ColorePannello =
        FarmPixelUI.ColorePannelloFlat;
    private static readonly Color32 ColoreCarta =
        FarmPixelUI.ColoreCartaFlat;
    private static readonly Color32 ColoreCartaDisabilitata =
        FarmPixelUI.ColoreCartaDisabilitataFlat;
    private static readonly Color32 ColoreBordoPannello =
        FarmPixelUI.ColoreBordoFlat;
    private static readonly Color32 TestoChiaro =
        FarmPixelUI.TestoChiaroFlat;
    private static readonly Color32 TestoTitolo =
        FarmPixelUI.TestoTitoloFlat;
    private static readonly Color32 TestoMeta =
        FarmPixelUI.TestoMetaFlat;
    private static readonly Color32 TestoConfronto =
        FarmPixelUI.TestoConfrontoFlat;
    private static readonly Color32 TestoBuild =
        FarmPixelUI.TestoConfrontoFlat;
    private static readonly Color32 TestoPulsante =
        FarmPixelUI.TestoPulsanteFlat;
    private static readonly Color32 TestoErrorePulsante =
        new Color32(118, 30, 28, 255);
    private static readonly Color32 ColorePulsanteOro =
        FarmPixelUI.ColorePulsanteOroFlat;
    private static readonly Color32 ColorePulsanteVerde =
        FarmPixelUI.ColorePulsanteVerdeFlat;
    private static readonly Color32 ColorePulsanteViola =
        FarmPixelUI.ColorePulsanteViolaFlat;
    private static readonly Color32 ColorePulsanteNeutro =
        FarmPixelUI.ColorePulsanteNeutroFlat;

    private sealed class CartaOfferta
    {
        public GameObject radice;
        public Image sfondo;
        public Image fasciaPercorso;
        public Outline bordo;
        public TMP_Text testoPercorso;
        public TMP_Text testoTitolo;
        public TMP_Text testoDescrizione;
        public TMP_Text testoConfronto;
        public TMP_Text testoStato;
        public Image iconaPotenziamento;
        public Button pulsante;
        public TMP_Text testoPulsante;
        public Image iconaCosto;
        public TipoPotenziamento tipo;
        public bool valida;
        public bool acquistata;
    }

    private readonly List<CartaOfferta> carte =
        new List<CartaOfferta>();
    private readonly List<TipoPotenziamento> offerteCorrenti =
        new List<TipoPotenziamento>();

    private sealed class CartaArma
    {
        public DefinizioneArmaContadino Arma;
        public TMP_Text Statistiche;
        public TMP_Text Etichetta;
        public Button Pulsante;
    }

    private readonly List<CartaArma> carteArmi = new List<CartaArma>();
    private GameObject pannelloRiepilogo;
    private GameObject pannelloBottega;
    private GameObject pannelloArmi;
    private Button pulsanteArmi;
    private Button pulsanteArmiRiepilogo;
    private Button pulsanteRiepilogoAvanti;
    private TMP_Text testoMoneteArmi;
    private TMP_Text testoArmaInUso;
    private PlayerShooting sparo;
    private TMP_Text testoRiepilogo;
    private TMP_Text testoAnteprimaRiepilogo;
    private TMP_Text testoAnteprimaBottega;
    private TMP_Text testoMoneteRiepilogo;
    private TMP_Text testoMoneteBottega;
    private TMP_Text testoBuildRiepilogo;
    private TMP_Text testoBuildBottega;
    private TMP_Text testoMessaggioBottega;
    private TMP_Text titoloBottega;
    private TMP_Text testoAvviaBottega;
    private TMP_Text testoReroll;
    private TMP_Text testoCura;
    private Button pulsanteReroll;
    private Button pulsanteCura;
    private Button pulsanteAvviaBottega;
    private Button pulsanteIndietroBottega;
    private Button pulsanteShopPermanente;
    private Image iconaCostoReroll;
    private Image iconaCostoCura;
    private Image iconaMoneteBottega;
    private TMP_FontAsset fontInterfaccia;
    private PlayerUpgrades potenziamenti;
    private GeneratoreOfferteBuild generatore;
    private AnteprimaOndata anteprimaCorrente;
    private int ondaCompletataCorrente;
    private int numeroReroll;
    private int acquistiIntervallo;
    private bool costruito;
    private bool preparazioneIniziale;
    private bool premioPrimaOndata;
    private bool transizioneSceltaIniziale;
    private int scelteGratuiteRimaste;
    private PercorsoBuild? percorsoPreferito;
    private ArchetipoBuild? archetipoPreferito;

    public IReadOnlyList<TipoPotenziamento> OfferteCorrenti =>
        offerteCorrenti;
    public int NumeroReroll => numeroReroll;
    public int AcquistiIntervallo => acquistiIntervallo;
    public bool PreparazioneInizialeAttiva => preparazioneIniziale;
    public int ScelteGratuiteRimaste => scelteGratuiteRimaste;
    public bool PremioPrimaOndataAttivo => premioPrimaOndata;
    public bool SceltaGratuitaInSospeso => SceltaGratuita && scelteGratuiteRimaste > 0;
    private bool SceltaGratuita => preparazioneIniziale || premioPrimaOndata;
    private bool BottegaArmiDisponibile => !SceltaGratuita && ondaCompletataCorrente >= 2 && sparo != null;
    public PercorsoBuild? PercorsoPreferito => percorsoPreferito;
    public ArchetipoBuild? ArchetipoPreferito => archetipoPreferito;
    private bool FaseSceltaArchetipo =>
        preparazioneIniziale &&
        scelteGratuiteRimaste == NumeroScelteIniziali &&
        !transizioneSceltaIniziale;
    public int CostoRerollCorrente
    {
        get
        {
            ShopBalanceSettings config = GameBalanceConfig.Corrente.Shop;
            return Mathf.Max(
                0,
                config.costoRerollBase +
                numeroReroll * config.incrementoCostoReroll
            );
        }
    }

    public static ShopInterOndata CreaOTrova()
    {
        GameObject interfaccia = GameObject.Find("Interfaccia");
        if (interfaccia == null)
        {
            Debug.LogError(
                "L'oggetto Interfaccia non è presente: shop non creato."
            );
            return null;
        }

        ShopInterOndata esistente =
            interfaccia.GetComponentInChildren<ShopInterOndata>(true);
        if (esistente != null) return esistente;

        GameObject overlay = new GameObject(
            "IntervalloTraOndate",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        overlay.transform.SetParent(interfaccia.transform, false);
        return overlay.AddComponent<ShopInterOndata>();
    }

    void Awake()
    {
        generatore = new GeneratoreOfferteBuild(
            unchecked(Environment.TickCount ^ GetInstanceID() * 48611)
        );
        CostruisciInterfaccia();
    }

    void OnEnable()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.MoneteCambiate += MoneteAggiornate;
        }
        AggiornaInterfaccia();
    }

    void OnDisable()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.MoneteCambiate -= MoneteAggiornate;
        }
    }

    void Update()
    {
        if (GameManager.instance == null ||
            GameManager.instance.PausaManualeAttiva ||
            ShopPermanentePrePartita.ApertoGlobale ||
            GameManager.instance.StatoCorrente != StatoPartita.Intervallo)
        {
            return;
        }

        FarmerInputController input = FarmerInputController.CreaOTrova();
        GameObject selezionato = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;
        if (input.SchemaCorrente == SchemaInputContadino.Gamepad &&
            selezionato != null && selezionato.activeInHierarchy &&
            selezionato.TryGetComponent(out Button pulsante) && pulsante.IsInteractable())
        {
            return;
        }
        if (input.ConfermaPremutaQuestoFrame)
        {
            AvviaOndataSuccessiva();
        }
    }

    public void Mostra(int ondaCompletata, int totaleOndate)
    {
        Mostra(ondaCompletata, totaleOndate, default);
    }

    public void Mostra(
        int ondaCompletata,
        int totaleOndate,
        AnteprimaOndata prossimaOnda
    )
    {
        if (!costruito) CostruisciInterfaccia();

        preparazioneIniziale = false;
        premioPrimaOndata = false;
        transizioneSceltaIniziale = false;
        scelteGratuiteRimaste = 0;
        PreparaPotenziamentiGiocatore();
        AggiornaPercorsoPreferitoDaBuild();
        ondaCompletataCorrente = Mathf.Max(1, ondaCompletata);
        anteprimaCorrente = prossimaOnda;
        numeroReroll = 0;
        acquistiIntervallo = 0;
        GeneraOfferte(null);

        int bonus = GameManager.instance != null
            ? GameManager.instance.UltimoBonusCompletamento
            : 0;
        int bonusPermanente = GameManager.instance != null
            ? GameManager.instance.UltimoBonusPermanente
            : 0;
        testoRiepilogo.text =
            "Ondata " + ondaCompletata +
            " superata  -  +" + bonus +
            (bonus == 1 ? " moneta" : " monete") +
            "\n+" + bonusPermanente +
            (bonusPermanente == 1
                ? " gettone permanente salvato"
                : " gettoni permanenti salvati");
        string anteprima = FormattaAnteprima(prossimaOnda);
        testoAnteprimaRiepilogo.text = anteprima;
        testoAnteprimaBottega.text = anteprima;
        testoMessaggioBottega.text =
            "Usa le monete per prepararti alla prossima ondata.";

        pannelloRiepilogo.SetActive(true);
        pannelloBottega.SetActive(false);
        pannelloArmi.SetActive(false);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        AggiornaInterfaccia();
        SelezionaPerGamepad(BottegaArmiDisponibile ? pulsanteArmiRiepilogo : pulsanteRiepilogoAvanti);
        FarmAudioController.RiproduciSuccesso(0.8f);
    }

    public void MostraPreparazioneIniziale(AnteprimaOndata primaOnda)
    {
        if (!costruito) CostruisciInterfaccia();

        PreparaPotenziamentiGiocatore();
        preparazioneIniziale = true;
        premioPrimaOndata = false;
        transizioneSceltaIniziale = false;
        scelteGratuiteRimaste = NumeroScelteIniziali;
        percorsoPreferito = null;
        archetipoPreferito = null;
        ondaCompletataCorrente = 0;
        anteprimaCorrente = primaOnda;
        numeroReroll = 0;
        acquistiIntervallo = 0;
        ImpostaOfferte(CatalogoArchetipiBuild.PotenziamentiIniziali);

        if (titoloBottega != null)
            titoloBottega.text = "SCEGLI IL TUO ARCHETIPO";
        testoAnteprimaBottega.text = FormattaAnteprima(primaOnda);
        testoMessaggioBottega.text =
            "Scegli uno stile iniziale: orienta lo shop, ma non blocca " +
            "nessun power-up.";
        pannelloRiepilogo.SetActive(false);
        pannelloArmi.SetActive(false);
        pannelloBottega.SetActive(true);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        AggiornaInterfaccia();
        SelezionaPerGamepad(carte[0].pulsante);
        FarmAudioController.RiproduciInterfaccia();
    }

    public void MostraPremioPrimaOndata(AnteprimaOndata prossimaOnda)
    {
        if (!costruito) CostruisciInterfaccia();

        PreparaPotenziamentiGiocatore();
        preparazioneIniziale = false;
        premioPrimaOndata = true;
        transizioneSceltaIniziale = false;
        scelteGratuiteRimaste = 1;
        ondaCompletataCorrente = 1;
        anteprimaCorrente = prossimaOnda;
        ImpostaOfferte(new[] { TipoPotenziamento.Danno, TipoPotenziamento.Cadenza });
        testoAnteprimaBottega.text = FormattaAnteprima(prossimaOnda);
        testoMessaggioBottega.text = "Scegli un bonus gratis. Ti segue quando cambi arma.";
        pannelloRiepilogo.SetActive(false);
        pannelloArmi.SetActive(false);
        pannelloBottega.SetActive(true);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        AggiornaInterfaccia();
        SelezionaPerGamepad(carte[0].pulsante);
        FarmAudioController.RiproduciSuccesso(0.8f);
    }

    private static void SelezionaPerGamepad(Button pulsante)
    {
        if (pulsante != null && FarmerInputController.Instance != null &&
            FarmerInputController.Instance.SchemaCorrente == SchemaInputContadino.Gamepad)
            pulsante.Select();
    }

    public void Nascondi()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    public void ImpostaSeedOffertePerTest(int seed)
    {
        if (generatore == null)
        {
            generatore = new GeneratoreOfferteBuild(seed);
        }
        else
        {
            generatore.ImpostaSeed(seed);
        }
    }

    public void RigeneraOffertePerTest(int ondaCompletata, int monete)
    {
        PreparaPotenziamentiGiocatore();
        ondaCompletataCorrente = Mathf.Max(1, ondaCompletata);
        GeneraOfferte(null, monete);
        AggiornaInterfaccia();
    }

    void ApriBottega()
    {
        PreparaPotenziamentiGiocatore();
        pannelloRiepilogo.SetActive(false);
        pannelloArmi.SetActive(false);
        pannelloBottega.SetActive(true);
        FarmAudioController.RiproduciInterfaccia();
        SelezionaPerGamepad(carte[0].pulsante);
        testoMessaggioBottega.text =
            "Le offerte acquistate durano per tutta la partita.";
        AggiornaInterfaccia();
    }

    void TornaAlRiepilogo()
    {
        if (SceltaGratuita) return;

        pannelloBottega.SetActive(false);
        pannelloArmi.SetActive(false);
        pannelloRiepilogo.SetActive(true);
        SelezionaPerGamepad(BottegaArmiDisponibile ? pulsanteArmiRiepilogo : pulsanteRiepilogoAvanti);
        FarmAudioController.RiproduciInterfaccia();
        AggiornaInterfaccia();
    }

    void AvviaOndataSuccessiva()
    {
        if (SceltaGratuitaInSospeso)
        {
            testoMessaggioBottega.text =
                "Completa prima le " + scelteGratuiteRimaste +
                (scelteGratuiteRimaste == 1
                    ? " scelta gratuita."
                    : " scelte gratuite.");
            return;
        }

        if (GameManager.instance != null)
        {
            FarmAudioController.RiproduciInterfaccia();
            GameManager.instance.ContinuaConOndataSuccessiva();
            if (GameManager.instance.PreparazioneInizialeCompletata)
                preparazioneIniziale = false;
        }
    }

    void Reroll()
    {
        if (GameManager.instance == null) return;
        if (SceltaGratuita)
        {
            testoMessaggioBottega.text =
                "Le scelte gratuite sono garantite.";
            return;
        }

        int costo = CostoRerollCorrente;
        if (!GameManager.instance.ProvaSpendiMonete(costo))
        {
            int mancanti = Mathf.Max(0, costo - GameManager.instance.monete);
            testoMessaggioBottega.text =
                "Servono ancora " + mancanti +
                " monete per cambiare le offerte.";
            return;
        }

        List<TipoPotenziamento> precedenti =
            new List<TipoPotenziamento>(offerteCorrenti);
        numeroReroll++;
        RunTelemetryController.Corrente?.RegistraReroll(costo);
        FarmAudioController.RiproduciAcquisto(0.82f);
        GeneraOfferte(precedenti);
        testoMessaggioBottega.text =
            "Offerte aggiornate: il tuo archetipo influenza le probabilita, " +
            "ma tutte le build restano disponibili. " +
            "Il prossimo reroll costa " +
            CostoRerollCorrente + " monete.";
        AggiornaInterfaccia();
    }

    void AcquistaCarta(int indice)
    {
        if (indice < 0 || indice >= carte.Count) return;
        if (SceltaGratuita &&
            (scelteGratuiteRimaste <= 0 || transizioneSceltaIniziale))
        {
            return;
        }

        CartaOfferta carta = carte[indice];
        if (!carta.valida || carta.acquistata || potenziamenti == null)
        {
            return;
        }

        string messaggio;
        bool acquistato = SceltaGratuita
            ? potenziamenti.ProvaApplicareGratis(carta.tipo, out messaggio)
            : potenziamenti.ProvaAcquistare(carta.tipo, out messaggio);
        if (acquistato)
        {
            FarmAudioController.RiproduciAcquisto();
            carta.acquistata = true;
            acquistiIntervallo++;
            if (preparazioneIniziale)
            {
                GestisciSceltaIniziale(carta.tipo);
            }
            else if (premioPrimaOndata)
            {
                scelteGratuiteRimaste = 0;
                testoMessaggioBottega.text = potenziamenti.OttieniTitolo(carta.tipo) + " aggiunto alla build.";
            }
            else
            {
                AggiornaPercorsoPreferitoDaBuild();
                testoMessaggioBottega.text =
                    messaggio + "  " +
                    potenziamenti.OttieniTitolo(carta.tipo);
            }
        }
        else
        {
            testoMessaggioBottega.text = messaggio;
        }
        AggiornaInterfaccia();
        if (acquistato && premioPrimaOndata) SelezionaPerGamepad(pulsanteAvviaBottega);
    }

    void AcquistaCura()
    {
        if (potenziamenti == null) return;
        if (SceltaGratuita)
        {
            testoMessaggioBottega.text =
                "La cura sarà disponibile in bottega.";
            return;
        }
        string messaggio;
        bool acquistato = potenziamenti.ProvaAcquistare(
            TipoPotenziamento.Cura,
            out messaggio
        );
        testoMessaggioBottega.text = acquistato
            ? messaggio + "  Rimedio della nonna"
            : messaggio;
        if (acquistato)
        {
            FarmAudioController.RiproduciAcquisto();
        }
        AggiornaInterfaccia();
    }

    void GeneraOfferte(
        ICollection<TipoPotenziamento> precedenti,
        int? moneteForzate = null
    )
    {
        offerteCorrenti.Clear();
        if (potenziamenti == null || generatore == null) return;

        ShopBalanceSettings config = GameBalanceConfig.Corrente.Shop;
        int monete = moneteForzate ??
            (GameManager.instance != null ? GameManager.instance.monete : 0);
        List<TipoPotenziamento> nuove = generatore.Genera(
            potenziamenti,
            ondaCompletataCorrente,
            monete,
            Mathf.Clamp(config.numeroOfferte, 3, 4),
            precedenti,
            percorsoPreferito,
            true,
            archetipoPreferito
        );
        offerteCorrenti.AddRange(nuove);

        for (int i = 0; i < carte.Count; i++)
        {
            CartaOfferta carta = carte[i];
            carta.acquistata = false;
            carta.valida = i < offerteCorrenti.Count;
            carta.radice.SetActive(carta.valida);
            if (carta.valida) carta.tipo = offerteCorrenti[i];
        }
    }

    void ImpostaOfferte(IReadOnlyList<TipoPotenziamento> nuove)
    {
        offerteCorrenti.Clear();
        if (nuove != null)
        {
            for (int i = 0; i < nuove.Count; i++)
                offerteCorrenti.Add(nuove[i]);
        }

        for (int i = 0; i < carte.Count; i++)
        {
            CartaOfferta carta = carte[i];
            carta.acquistata = false;
            carta.valida = i < offerteCorrenti.Count;
            carta.radice.SetActive(carta.valida);
            if (carta.valida) carta.tipo = offerteCorrenti[i];
        }
    }

    void GestisciSceltaIniziale(TipoPotenziamento tipo)
    {
        if (scelteGratuiteRimaste == NumeroScelteIniziali)
        {
            DefinizioneArchetipoBuild definizione =
                CatalogoArchetipiBuild.TrovaDaPotenziamento(tipo);
            if (definizione != null)
            {
                archetipoPreferito = definizione.Tipo;
                percorsoPreferito = definizione.PercorsoPrincipale;
                potenziamenti?.ProvaImpostaArchetipoIniziale(
                    definizione.Tipo
                );
            }
        }

        scelteGratuiteRimaste = Mathf.Max(0, scelteGratuiteRimaste - 1);
        if (scelteGratuiteRimaste == 1)
        {
            transizioneSceltaIniziale = true;
            testoMessaggioBottega.text =
                "Archetipo " +
                (archetipoPreferito.HasValue
                    ? CatalogoArchetipiBuild
                        .Ottieni(archetipoPreferito.Value).Nome
                    : "SCELTO") +
                ": ora aggiungi gratuitamente un supporto.";
            StartCoroutine(MostraSupportiNelFrameSuccessivo());
        }
        else
        {
            testoMessaggioBottega.text =
                "Preparazione completa. Puoi iniziare l'ondata 1.";
        }
    }

    IEnumerator MostraSupportiNelFrameSuccessivo()
    {
        yield return null;
        if (!preparazioneIniziale || scelteGratuiteRimaste != 1)
        {
            transizioneSceltaIniziale = false;
            yield break;
        }

        ImpostaOfferte(OfferteSupporto);
        transizioneSceltaIniziale = false;
        AggiornaInterfaccia();
    }

    void AggiornaPercorsoPreferitoDaBuild()
    {
        if (potenziamenti == null) return;

        if (potenziamenti.HaArchetipoIniziale)
        {
            archetipoPreferito = potenziamenti.ArchetipoIniziale;
            percorsoPreferito = potenziamenti
                .DefinizioneArchetipoIniziale.PercorsoPrincipale;
            return;
        }

        PercorsoBuild[] percorsi =
        {
            PercorsoBuild.Raffica,
            PercorsoBuild.Artiglieria,
            PercorsoBuild.Perforazione,
            PercorsoBuild.Controllo
        };
        int puntiMigliori = percorsoPreferito.HasValue
            ? potenziamenti.OttieniPuntiPercorso(percorsoPreferito.Value)
            : 0;
        for (int i = 0; i < percorsi.Length; i++)
        {
            int punti = potenziamenti.OttieniPuntiPercorso(percorsi[i]);
            if (punti > puntiMigliori)
            {
                puntiMigliori = punti;
                percorsoPreferito = percorsi[i];
            }
        }
    }

    static string FormattaAnteprima(AnteprimaOndata anteprima)
    {
        if (!anteprima.Valida)
        {
            return "PROSSIMA ONDATA PRONTA";
        }

        string gruppi = anteprima.NumeroGruppi == 1
            ? "1 GRUPPO"
            : anteprima.NumeroGruppi + " GRUPPI";
        string bonusMaialini = anteprima.NumeroMaialini > 0
            ? "\nBONUS: " + anteprima.NumeroMaialini +
              (anteprima.NumeroMaialini == 1
                  ? " MAIALINO"
                  : " MAIALINI") +
              "  |  " + anteprima.VitaMaialino + " VITA  |  +" +
              anteprima.MoneteMaialino + " MONETE CIASCUNO"
            : string.Empty;
        string tipoIncontro = anteprima.Boss
            ? "  |  SFIDA BOSS"
            : anteprima.Elite
                ? "  |  INCONTRO ELITE"
                : string.Empty;
        string minaccia = anteprima.BudgetMinaccia > 0
            ? "  |  MINACCIA " + anteprima.MinacciaUsata + "/" +
              anteprima.BudgetMinaccia + "  |  MAX " +
              anteprima.LimiteNemiciContemporanei + " IN CAMPO"
            : string.Empty;

        return
            "CAPITOLO " + anteprima.NumeroCapitolo + "  |  ONDATA " +
            anteprima.PosizioneNelCapitolo + "/" +
            anteprima.Ritmo.OndePerCapitolo + tipoIncontro + minaccia +
            "\nONDATA " + anteprima.Indice + "  |  " +
            anteprima.Nome.ToUpperInvariant() +
            "\n" + anteprima.NumeroVolpi + " VOLPI  |  " + gruppi +
            "  |  TIPI: " + anteprima.Composizione.FormattaCompatta() +
            bonusMaialini;
    }

    void PreparaPotenziamentiGiocatore()
    {
        if (potenziamenti != null) return;

        GameObject giocatore = GameObject.FindGameObjectWithTag("Player");
        if (giocatore == null) return;

        sparo = giocatore.GetComponent<PlayerShooting>();
        potenziamenti = giocatore.GetComponent<PlayerUpgrades>();
        if (potenziamenti == null)
        {
            potenziamenti = giocatore.AddComponent<PlayerUpgrades>();
        }
    }

    void MoneteAggiornate(int nuovaQuantita)
    {
        AggiornaInterfaccia();
    }

    void AggiornaInterfaccia()
    {
        int monete = GameManager.instance != null
            ? GameManager.instance.monete
            : 0;
        string testoMonete = "MONETE  " + monete;

        if (titoloBottega != null)
        {
            titoloBottega.text = FaseSceltaArchetipo
                ? "SCEGLI IL TUO ARCHETIPO"
                : preparazioneIniziale
                    ? "SCEGLI UN SUPPORTO GRATIS"
                    : premioPrimaOndata ? "PREMIO DELLA PRIMA ONDATA" : "BOTTEGA DELLE BUILD";
        }
        if (testoMoneteRiepilogo != null)
        {
            testoMoneteRiepilogo.text = testoMonete;
        }
        if (testoMoneteBottega != null)
        {
            testoMoneteBottega.text = FaseSceltaArchetipo
                ? "4 STILI  •  NESSUN POWER-UP BLOCCATO"
                : preparazioneIniziale
                    ? "SUPPORTO GRATIS  •  1 SCELTA"
                    : premioPrimaOndata ? "PREMIO GRATUITO" : testoMonete;
            if (MobileExperience.Attiva && preparazioneIniziale)
                testoMoneteBottega.text = FaseSceltaArchetipo ? "4 STILI DISPONIBILI" : "1 SUPPORTO GRATIS";
        }
        if (iconaMoneteBottega != null)
            iconaMoneteBottega.enabled = !SceltaGratuita;
        if (pulsanteArmi != null) pulsanteArmi.gameObject.SetActive(BottegaArmiDisponibile);
        if (pulsanteArmiRiepilogo != null) pulsanteArmiRiepilogo.gameObject.SetActive(BottegaArmiDisponibile);
        if (pannelloArmi != null && pannelloArmi.activeSelf) AggiornaBottegaArmi(monete);

        string build = potenziamenti != null
            ? "BUILD:  " + potenziamenti.DescriviBuildCompatta()
            : "BUILD:  NON DISPONIBILE";
        if (testoBuildRiepilogo != null) testoBuildRiepilogo.text = build;
        if (testoBuildBottega != null) testoBuildBottega.text = build;

        for (int i = 0; i < carte.Count; i++)
        {
            AggiornaCarta(carte[i], monete);
        }

        if (SceltaGratuita)
        {
            if (testoReroll != null)
            {
                testoReroll.text = "SCELTE GARANTITE";
                testoReroll.color = TestoPulsante;
            }
            if (pulsanteReroll != null) pulsanteReroll.interactable = false;
            if (iconaCostoReroll != null) iconaCostoReroll.enabled = false;

            if (testoCura != null)
            {
                testoCura.text = "CURA TRA LE ONDATE";
                testoCura.color = TestoPulsante;
            }
            if (pulsanteCura != null) pulsanteCura.interactable = false;
            if (iconaCostoCura != null) iconaCostoCura.enabled = false;
        }
        else
        {
            int costoReroll = CostoRerollCorrente;
            int moneteMancantiReroll = Mathf.Max(0, costoReroll - monete);
            bool rerollAcquistabile = moneteMancantiReroll == 0;
            if (testoReroll != null)
            {
                testoReroll.text = rerollAcquistabile
                    ? "CAMBIA  |  " + EtichettaMonete(costoReroll)
                    : "MANCANO " + moneteMancantiReroll;
                testoReroll.color = rerollAcquistabile
                    ? TestoPulsante
                    : TestoErrorePulsante;
            }
            if (pulsanteReroll != null)
                pulsanteReroll.interactable = rerollAcquistabile;
            if (iconaCostoReroll != null) iconaCostoReroll.enabled = true;

            if (potenziamenti != null && testoCura != null)
            {
                bool disponibile =
                    potenziamenti.PuoAcquistare(TipoPotenziamento.Cura);
                int costo = potenziamenti.OttieniCosto(TipoPotenziamento.Cura);
                int moneteMancantiCura = Mathf.Max(0, costo - monete);
                bool curaAcquistabile =
                    disponibile && moneteMancantiCura == 0;
                testoCura.text = !disponibile
                    ? "SALUTE PIENA"
                    : (curaAcquistabile
                        ? "CURA  |  " + EtichettaMonete(costo)
                        : "MANCANO " + moneteMancantiCura);
                testoCura.color = disponibile && !curaAcquistabile
                    ? TestoErrorePulsante
                    : TestoPulsante;
                pulsanteCura.interactable = curaAcquistabile;
                if (iconaCostoCura != null)
                    iconaCostoCura.enabled = disponibile;
            }
        }

        if (pulsanteIndietroBottega != null)
            pulsanteIndietroBottega.gameObject.SetActive(!SceltaGratuita);
        if (pulsanteCura != null) pulsanteCura.gameObject.SetActive(!premioPrimaOndata);
        if (pulsanteReroll != null) pulsanteReroll.gameObject.SetActive(!premioPrimaOndata);
        if (pulsanteShopPermanente != null)
            pulsanteShopPermanente.gameObject.SetActive(preparazioneIniziale);
        if (pulsanteAvviaBottega != null)
        {
            pulsanteAvviaBottega.interactable =
                !SceltaGratuitaInSospeso;
        }
        if (testoAvviaBottega != null)
        {
            testoAvviaBottega.text = SceltaGratuitaInSospeso
                ? "SCEGLI ANCORA  " + scelteGratuiteRimaste
                : SceltaGratuita
                    ? "INIZIA ONDATA " + (ondaCompletataCorrente + 1) + "  [SPAZIO]"
                    : "PARTI SUBITO  [SPAZIO]";
            if (MobileExperience.Attiva)
                testoAvviaBottega.text = testoAvviaBottega.text.Replace("[SPAZIO]", "");
            testoAvviaBottega.color =
                !SceltaGratuitaInSospeso
                    ? TestoPulsante
                    : TestoMeta;
        }
    }

    void AggiornaCarta(CartaOfferta carta, int monete)
    {
        if (carta == null || !carta.valida)
        {
            if (carta != null) carta.radice.SetActive(false);
            return;
        }
        carta.radice.SetActive(true);

        DefinizionePotenziamentoBuild definizione =
            CatalogoPotenziamentiBuild.Ottieni(carta.tipo);
        if (definizione == null || potenziamenti == null)
        {
            carta.pulsante.interactable = false;
            return;
        }

        DefinizioneArchetipoBuild archetipo = FaseSceltaArchetipo
            ? CatalogoArchetipiBuild.TrovaDaPotenziamento(carta.tipo)
            : null;
        PercorsoBuild percorsoVisualizzato = archetipo != null
            ? archetipo.PercorsoPrincipale
            : definizione.Percorso;
        Color colorePercorso =
            CatalogoPotenziamentiBuild.ColorePercorso(percorsoVisualizzato);
        Color coloreRarita =
            CatalogoPotenziamentiBuild.ColoreRarita(definizione.Rarita);
        carta.fasciaPercorso.color = colorePercorso;
        carta.bordo.effectColor = new Color(
            coloreRarita.r,
            coloreRarita.g,
            coloreRarita.b,
            0.86f
        );
        carta.testoPercorso.color = TestoMeta;
        if (archetipo != null)
        {
            carta.testoPercorso.text =
                "ARCHETIPO  •  " +
                CatalogoPotenziamentiBuild.NomePercorso(
                    archetipo.PercorsoPrincipale
                );
            carta.testoTitolo.text = archetipo.Nome;
            carta.testoDescrizione.text =
                "STILE: " + archetipo.StileGioco;
            carta.testoConfronto.text =
                "SINERGIE: " + archetipo.EtichettaSinergie;
            carta.testoStato.text =
                "BONUS INIZIALE: " + archetipo.BonusIniziale +
                (archetipo.PotenziamentoIniziale == TipoPotenziamento.PatataGigante
                    ? " (A DISTANZA)" : string.Empty);
            if (carta.iconaPotenziamento != null)
            {
                carta.iconaPotenziamento.sprite =
                    FarmPixelUI.OttieniIcona(archetipo.Icona);
                carta.iconaPotenziamento.enabled =
                    carta.iconaPotenziamento.sprite != null;
            }
        }
        else
        {
            carta.testoPercorso.text =
                CatalogoPotenziamentiBuild.NomePercorso(
                    definizione.Percorso
                ) +
                "  •  " +
                CatalogoPotenziamentiBuild.NomeCategoria(
                    definizione.Categoria
                ) +
                "  •  " +
                CatalogoPotenziamentiBuild.NomeRarita(definizione.Rarita);
            carta.testoTitolo.text = potenziamenti.OttieniTitolo(carta.tipo);
            carta.testoDescrizione.text =
                potenziamenti.OttieniDescrizione(carta.tipo);
            carta.testoConfronto.text =
                potenziamenti.OttieniBonusProssimoLivello(carta.tipo);
            carta.testoStato.text = potenziamenti.OttieniStato(carta.tipo);
            if (carta.iconaPotenziamento != null)
            {
                carta.iconaPotenziamento.sprite =
                    PowerUpIconCatalog.OttieniSprite(carta.tipo);
                carta.iconaPotenziamento.enabled =
                    carta.iconaPotenziamento.sprite != null;
            }
        }

        bool disponibile = potenziamenti.PuoAcquistare(carta.tipo);
        int costo = potenziamenti.OttieniCosto(carta.tipo);
        if (carta.acquistata)
        {
            carta.testoPulsante.text = "ACQUISTATO";
            carta.testoPulsante.color = TestoPulsante;
            carta.pulsante.interactable = false;
            carta.iconaCosto.enabled = false;
            ImpostaCartaAttenuata(carta, true);
        }
        else if (preparazioneIniziale && transizioneSceltaIniziale)
        {
            carta.testoPulsante.text = "PROSSIMA SCELTA";
            carta.testoPulsante.color = TestoPulsante;
            carta.pulsante.interactable = false;
            carta.iconaCosto.enabled = false;
            ImpostaCartaAttenuata(carta, true);
        }
        else if (SceltaGratuita && scelteGratuiteRimaste == 0)
        {
            carta.testoPulsante.text = "COMPLETATO";
            carta.testoPulsante.color = TestoPulsante;
            carta.pulsante.interactable = false;
            carta.iconaCosto.enabled = false;
            ImpostaCartaAttenuata(carta, true);
        }
        else if (!disponibile)
        {
            carta.testoPulsante.text = "NON DISPONIBILE";
            carta.testoPulsante.color = TestoPulsante;
            carta.pulsante.interactable = false;
            carta.iconaCosto.enabled = false;
            ImpostaCartaAttenuata(carta, true);
        }
        else if (SceltaGratuita)
        {
            carta.testoPulsante.text = FaseSceltaArchetipo
                ? "SCEGLI"
                : "GRATIS";
            carta.testoPulsante.color = TestoPulsante;
            carta.pulsante.interactable = true;
            carta.iconaCosto.enabled = false;
            ImpostaCartaAttenuata(carta, false);
        }
        else
        {
            int moneteMancanti = Mathf.Max(0, costo - monete);
            bool acquistabile = moneteMancanti == 0;
            carta.testoPulsante.text = acquistabile
                ? EtichettaMonete(costo)
                : "MANCANO " + moneteMancanti;
            carta.testoPulsante.color = acquistabile
                ? TestoPulsante
                : TestoErrorePulsante;
            carta.pulsante.interactable = acquistabile;
            carta.iconaCosto.enabled = true;
            ImpostaCartaAttenuata(carta, !acquistabile);
        }
    }

    static void ImpostaCartaAttenuata(CartaOfferta carta, bool attenuata)
    {
        if (carta == null) return;

        carta.sfondo.color = attenuata
            ? ColoreCartaDisabilitata
            : ColoreCarta;
        carta.testoTitolo.color = attenuata ? TestoMeta : TestoTitolo;
        carta.testoDescrizione.color = attenuata ? TestoMeta : TestoChiaro;
        carta.testoConfronto.color = attenuata ? TestoMeta : TestoConfronto;

        if (carta.iconaPotenziamento != null)
        {
            carta.iconaPotenziamento.color = attenuata
                ? new Color(1f, 1f, 1f, 0.42f)
                : Color.white;
        }

        if (carta.fasciaPercorso != null)
        {
            Color coloreFascia = carta.fasciaPercorso.color;
            coloreFascia.a = attenuata ? 0.38f : 1f;
            carta.fasciaPercorso.color = coloreFascia;
        }
    }

    static string EtichettaMonete(int quantita)
    {
        return quantita + (quantita == 1 ? " MONETA" : " MONETE");
    }

    void CostruisciInterfaccia()
    {
        if (costruito) return;
        costruito = true;

        TMP_Text testoHUD = GameManager.TrovaTestoInterfaccia("OndataText");
        if (testoHUD != null) fontInterfaccia = testoHUD.font;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image velo = GetComponent<Image>();
        velo.color = ColoreVelo;
        velo.raycastTarget = true;

        pannelloRiepilogo = CreaPannello(
            "RiepilogoOndata",
            transform,
            new Vector2(900f, 640f),
            ColorePannello
        );
        CostruisciRiepilogo(pannelloRiepilogo.transform);

        pannelloBottega = CreaPannello(
            "BottegaBuild",
            transform,
            MobileExperience.Attiva ? new Vector2(1480, 1020) : new Vector2(1220f, 980f),
            ColorePannello
        );
        CostruisciBottega(pannelloBottega.transform);

        pannelloArmi = CreaPannello("BottegaArmi", transform,
            MobileExperience.Attiva ? new Vector2(1320f, 840f) : new Vector2(1160f, 760f),
            ColorePannello);
        CostruisciBottegaArmi(pannelloArmi.transform);

        pannelloRiepilogo.SetActive(true);
        pannelloBottega.SetActive(false);
        pannelloArmi.SetActive(false);
        gameObject.SetActive(false);
    }

    void CostruisciRiepilogo(Transform parent)
    {
        FarmPixelUI.AggiungiIcona(
            parent,
            "IconaBottega",
            FarmPixelIcon.Bottega,
            new Vector2(-342f, 250f),
            new Vector2(58f, 58f)
        );

        CreaTesto(
            "Titolo",
            parent,
            "ONDATA COMPLETATA",
            new Vector2(0f, 250f),
            new Vector2(800f, 64f),
            42f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );

        testoRiepilogo = CreaTesto(
            "Riepilogo",
            parent,
            string.Empty,
            new Vector2(0f, 170f),
            new Vector2(800f, 88f),
            22f,
            TestoChiaro,
            FontStyles.Normal,
            TextAlignmentOptions.Center
        );
        testoRiepilogo.overflowMode = TextOverflowModes.Overflow;

        testoAnteprimaRiepilogo = CreaTesto(
            "AnteprimaProssimaOnda",
            parent,
            string.Empty,
            new Vector2(0f, 66f),
            new Vector2(810f, 108f),
            19f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testoAnteprimaRiepilogo.overflowMode = TextOverflowModes.Overflow;

        testoMoneteRiepilogo = CreaTesto(
            "Monete",
            parent,
            "MONETE  0",
            new Vector2(0f, -24f),
            new Vector2(400f, 46f),
            28f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        FarmPixelUI.AggiungiIcona(
            parent,
            "IconaMonete",
            FarmPixelIcon.Moneta,
            new Vector2(-125f, -24f),
            new Vector2(34f, 34f)
        );

        testoBuildRiepilogo = CreaTesto(
            "BuildCorrente",
            parent,
            "BUILD: NESSUNA BUILD",
            new Vector2(0f, -76f),
            new Vector2(810f, 42f),
            19f,
            TestoBuild,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testoBuildRiepilogo.overflowMode = TextOverflowModes.Overflow;

        CreaTesto(
            "Suggerimento",
            parent,
            MobileExperience.Attiva ? "Solo le monete si spendono. Tocca per proseguire." :
                "Solo le monete si spendono. Spazio: riparti subito.",
            new Vector2(0f, -128f),
            new Vector2(790f, 44f),
            20f,
            TestoMeta,
            FontStyles.Normal,
            TextAlignmentOptions.Center
        );

        CreaPulsante("ApriBottega", parent, "POTENZIAMENTI",
            new Vector2(-270f, -224f), new Vector2(248f, 66f),
            ColorePulsanteNeutro, ApriBottega);
        pulsanteArmiRiepilogo = CreaPulsante("ApriBottegaArmi", parent, "ARMI",
            new Vector2(0f, -224f), new Vector2(248f, 66f),
            ColorePulsanteOro, ApriBottegaArmi);
        pulsanteRiepilogoAvanti = CreaPulsante("OndataSuccessiva", parent, "PROSEGUI  [SPAZIO]",
            new Vector2(270f, -224f), new Vector2(248f, 66f),
            ColorePulsanteVerde, AvviaOndataSuccessiva);
    }

    void CostruisciBottega(Transform parent)
    {
        FarmPixelUI.AggiungiIcona(
            parent,
            "IconaBottega",
            FarmPixelIcon.Bottega,
            new Vector2(-425f, 442f),
            new Vector2(52f, 52f)
        );

        titoloBottega = CreaTesto(
            "Titolo",
            parent,
            "BOTTEGA DELLE BUILD",
            new Vector2(0f, 442f),
            new Vector2(760f, 54f),
            37f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );

        testoMoneteBottega = CreaTesto(
            "Monete",
            parent,
            "MONETE  0",
            new Vector2(430f, 442f),
            new Vector2(340f, 48f),
            23f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        iconaMoneteBottega = FarmPixelUI.AggiungiIcona(
            parent,
            "IconaMonete",
            FarmPixelIcon.Moneta,
            new Vector2(275f, 442f),
            new Vector2(34f, 34f)
        );

        testoBuildBottega = CreaTesto(
            "BuildCorrente",
            parent,
            "BUILD: NESSUNA BUILD",
            new Vector2(0f, 395f),
            new Vector2(1040f, 32f),
            20f,
            TestoBuild,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testoBuildBottega.overflowMode = TextOverflowModes.Overflow;

        float[] posizioniY = { 308f, 175f, 42f, -91f };
        for (int i = 0; i < posizioniY.Length; i++)
        {
            CreaCartaOfferta(parent, i, posizioniY[i]);
        }

        pulsanteCura = CreaPulsante(
            "Cura",
            parent,
            "CURA  |  2 MONETE",
            new Vector2(-315f, -224f),
            new Vector2(310f, 60f),
            ColorePulsanteVerde,
            AcquistaCura
        );
        testoCura = pulsanteCura.GetComponentInChildren<TMP_Text>();
        iconaCostoCura = FarmPixelUI.AggiungiIcona(
            pulsanteCura.transform,
            "IconaCosto",
            FarmPixelIcon.Cura,
            new Vector2(-122f, 0f),
            new Vector2(27f, 27f)
        );
        if (testoCura != null)
        {
            testoCura.rectTransform.anchoredPosition = new Vector2(16f, 0f);
            testoCura.rectTransform.sizeDelta = new Vector2(246f, 44f);
        }

        pulsanteReroll = CreaPulsante(
            "Reroll",
            parent,
            "CAMBIA  |  1 MONETA",
            new Vector2(5f, -224f),
            new Vector2(310f, 60f),
            ColorePulsanteViola,
            Reroll
        );
        testoReroll = pulsanteReroll.GetComponentInChildren<TMP_Text>();
        pulsanteArmi = CreaPulsante("VediArmi", parent, "ARMI",
            new Vector2(325f, -224f), new Vector2(310f, 60f),
            ColorePulsanteOro, ApriBottegaArmi);

        iconaCostoReroll = FarmPixelUI.AggiungiIcona(
            pulsanteReroll.transform,
            "IconaCosto",
            FarmPixelIcon.Moneta,
            new Vector2(-122f, 0f),
            new Vector2(27f, 27f)
        );
        if (testoReroll != null)
        {
            testoReroll.rectTransform.anchoredPosition = new Vector2(16f, 0f);
            testoReroll.rectTransform.sizeDelta = new Vector2(246f, 44f);
        }

        CreaTesto(
            "EtichettaServizi",
            parent,
            "SERVIZI DELLA BOTTEGA",
            new Vector2(-155f, -177f),
            new Vector2(620f, 28f),
            18f,
            TestoMeta,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );

        testoMessaggioBottega = CreaTesto(
            "Messaggio",
            parent,
            string.Empty,
            new Vector2(0f, -276f),
            new Vector2(1060f, 40f),
            20f,
            TestoChiaro,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testoMessaggioBottega.overflowMode = TextOverflowModes.Overflow;
        if (MobileExperience.Attiva)
        {
            parent.Find("EtichettaServizi").gameObject.SetActive(false);
            testoMessaggioBottega.rectTransform.anchoredPosition = new Vector2(0, -289);
            testoMessaggioBottega.rectTransform.sizeDelta = new Vector2(1060, 28);
        }

        testoAnteprimaBottega = CreaTesto(
            "AnteprimaProssimaOnda",
            parent,
            string.Empty,
            new Vector2(0f, -350f),
            new Vector2(1080f, 100f),
            20f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testoAnteprimaBottega.overflowMode = TextOverflowModes.Overflow;

        pulsanteIndietroBottega = CreaPulsante(
            "Indietro",
            parent,
            "INDIETRO",
            new Vector2(-215f, -449f),
            new Vector2(360f, 60f),
            ColorePulsanteNeutro,
            TornaAlRiepilogo
        );
        pulsanteShopPermanente = CreaPulsante(
            "MiglioramentiPermanenti",
            parent,
            "MIGLIORAMENTI PERMANENTI",
            new Vector2(-215f, -449f),
            new Vector2(360f, 60f),
            ColorePulsanteOro,
            ApriShopPermanente
        );
        pulsanteShopPermanente.gameObject.SetActive(false);
        pulsanteAvviaBottega = CreaPulsante(
            "OndataSuccessiva",
            parent,
            "PARTI SUBITO  [SPAZIO]",
            new Vector2(215f, -449f),
            new Vector2(360f, 60f),
            ColorePulsanteVerde,
            AvviaOndataSuccessiva
        );
        testoAvviaBottega =
            pulsanteAvviaBottega.GetComponentInChildren<TMP_Text>();
        if (MobileExperience.Attiva)
        {
            titoloBottega.rectTransform.anchoredPosition = new Vector2(-145, 442);
            titoloBottega.rectTransform.sizeDelta = new Vector2(850, 56);
            testoMoneteBottega.rectTransform.anchoredPosition = new Vector2(505, 442);
            testoMoneteBottega.rectTransform.sizeDelta = new Vector2(390, 50);
        }
    }

    private void ApriBottegaArmi()
    {
        if (!BottegaArmiDisponibile) return;

        pannelloRiepilogo.SetActive(false);
        pannelloBottega.SetActive(false);
        pannelloArmi.SetActive(true);
        AggiornaInterfaccia();
        CartaArma primaOfferta = carteArmi.Find(carta => carta.Pulsante.interactable);
        if (primaOfferta != null) SelezionaPerGamepad(primaOfferta.Pulsante);
        FarmAudioController.RiproduciInterfaccia();
    }

    private void CostruisciBottegaArmi(Transform parent)
    {
        CreaTesto("Titolo", parent, "BOTTEGA DELLE ARMI",
            new Vector2(-150f, 315f), new Vector2(720f, 54f),
            36f, TestoTitolo, FontStyles.Bold, TextAlignmentOptions.Center);
        testoMoneteArmi = CreaTesto("MoneteArmi", parent, string.Empty,
            new Vector2(395f, 315f), new Vector2(280f, 48f),
            23f, TestoTitolo, FontStyles.Bold, TextAlignmentOptions.Center);
        testoArmaInUso = CreaTesto("ArmaInUso", parent, string.Empty,
            new Vector2(0f, 252f), new Vector2(1050f, 44f),
            21f, TestoConfronto, FontStyles.Bold, TextAlignmentOptions.Center);

        foreach (DefinizioneArmaContadino arma in DefinizioneArmaContadino.Tutte)
        {
            GameObject riga = CreaPannello("CartaArma_" + arma.Tipo, parent,
                new Vector2(1100f, 100f), ColoreCarta);
            riga.GetComponent<RectTransform>().anchoredPosition =
                new Vector2(0f, 175f - carteArmi.Count * 106f);

            Image ritratto = new GameObject("Ritratto", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            ritratto.transform.SetParent(riga.transform, false);
            ritratto.rectTransform.anchoredPosition = new Vector2(-484f, 0f);
            ritratto.rectTransform.sizeDelta = new Vector2(100f, 100f);
            ritratto.raycastTarget = false;
            ritratto.preserveAspect = true;
            Sprite[] frame = Resources.LoadAll<Sprite>(arma.RisorsaSprite);
            ritratto.sprite = Array.Find(frame,
                sprite => sprite.name.EndsWith("_4", StringComparison.Ordinal));
            ritratto.enabled = ritratto.sprite != null;

            CreaTesto("Nome", riga.transform, arma.Nome.ToUpperInvariant(),
                new Vector2(-243f, 22f), new Vector2(340f, 40f),
                26f, TestoTitolo, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            CreaTesto("Descrizione", riga.transform, arma.Descrizione,
                new Vector2(-243f, -21f), new Vector2(340f, 48f),
                18f, TestoChiaro, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            TMP_Text statistiche = CreaTesto("StatisticheArma", riga.transform, string.Empty,
                new Vector2(103f, 0f), new Vector2(306f, 78f),
                20f, TestoConfronto, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

            Button pulsante = CreaPulsante("Equipaggia_" + arma.Tipo, riga.transform, string.Empty,
                new Vector2(396f, 0f), new Vector2(246f, 63f), ColorePulsanteOro,
                () => AcquistaArma(arma.Tipo));
            carteArmi.Add(new CartaArma
            {
                Arma = arma,
                Statistiche = statistiche,
                Etichetta = pulsante.GetComponentInChildren<TMP_Text>(),
                Pulsante = pulsante
            });
        }

        CreaPulsante("ArmiIndietro", parent, "INDIETRO",
            new Vector2(-370f, -287f), new Vector2(280f, 64f),
            ColorePulsanteNeutro, TornaAlRiepilogo);
        CreaPulsante("ArmiPotenziamenti", parent, "POTENZIAMENTI",
            new Vector2(-43f, -287f), new Vector2(320f, 64f),
            ColorePulsanteNeutro, ApriBottega);
        CreaPulsante("ArmiProsegui", parent, "PROSSIMA ONDATA  [SPAZIO]",
            new Vector2(315f, -287f), new Vector2(348f, 64f),
            ColorePulsanteVerde, AvviaOndataSuccessiva);
    }

    private void AggiornaBottegaArmi(int monete)
    {
        if (sparo == null) return;

        testoMoneteArmi.text = "MONETE  " + monete;
        testoArmaInUso.text = "IN USO  •  " + sparo.ArmaCorrente.Nome.ToUpperInvariant();
        foreach (CartaArma carta in carteArmi)
        {
            DefinizioneArmaContadino arma = carta.Arma;
            bool inUso = sparo.ArmaEquipaggiata == arma.Tipo;
            bool posseduta = sparo.PossiedeArma(arma.Tipo);
            bool disponibile = ondaCompletataCorrente >= arma.OndataMinima;
            bool acquistabile = monete >= arma.Costo;
            string portata = arma.ProiettiliPerColpo > 1
                ? $"PORTATA {arma.Portata:0.#}   •   {arma.ProiettiliPerColpo} CHICCHI"
                : arma.ADistanza ? $"PORTATA BASE {sparo.PortataBaseProiettile:0.#}"
                : $"PORTATA {arma.Portata:0.#}   •   MAX {arma.LimiteBersagli}";
            carta.Statistiche.text = $"DANNO {sparo.CalcolaDannoArma(arma.Tipo)}   •   " +
                $"OGNI {sparo.CalcolaIntervalloArma(arma.Tipo):0.00} S\n" + portata;
            carta.Pulsante.interactable = disponibile && !inUso && (posseduta || acquistabile);
            carta.Etichetta.text = !disponibile ? "DOPO ONDATA " + arma.OndataMinima :
                inUso ? "EQUIPAGGIATA" : posseduta ? "EQUIPAGGIA" :
                acquistabile ? "COMPRA  " + EtichettaMonete(arma.Costo) :
                "MANCANO " + EtichettaMonete(arma.Costo - monete);
        }
    }

    private void AcquistaArma(TipoArmaContadino tipo)
    {
        if (!pannelloArmi.activeSelf || !BottegaArmiDisponibile) return;

        if (sparo.ProvaEquipaggiareArma(tipo))
        {
            FarmAudioController.RiproduciAcquisto();
        }
        AggiornaInterfaccia();
    }

    void ApriShopPermanente()
    {
        if (!preparazioneIniziale ||
            GameManager.instance == null)
        {
            return;
        }
        GameManager.instance.ApriShopPermanente();
    }

    void CreaCartaOfferta(Transform parent, int indice, float posizioneY)
    {
        GameObject radice = CreaPannello(
            "Offerta_" + (indice + 1),
            parent,
            new Vector2(1080f, 124f),
            ColoreCarta,
            new Vector2(0f, posizioneY),
            false
        );
        Image sfondo = radice.GetComponent<Image>();
        Outline bordo = radice.GetComponent<Outline>();
        bordo.enabled = true;
        bordo.effectDistance = new Vector2(2f, -2f);

        GameObject fascia = new GameObject(
            "FasciaPercorso",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        fascia.transform.SetParent(radice.transform, false);
        RectTransform fasciaRect = fascia.GetComponent<RectTransform>();
        fasciaRect.anchorMin = new Vector2(0f, 0f);
        fasciaRect.anchorMax = new Vector2(0f, 1f);
        fasciaRect.pivot = new Vector2(0f, 0.5f);
        fasciaRect.anchoredPosition = Vector2.zero;
        fasciaRect.sizeDelta = new Vector2(12f, 0f);
        Image fasciaImmagine = fascia.GetComponent<Image>();
        fasciaImmagine.color = Color.white;
        fasciaImmagine.raycastTarget = false;

        TMP_Text percorso = CreaTesto(
            "PercorsoRarita",
            radice.transform,
            string.Empty,
            new Vector2(-240f, 45f),
            new Vector2(370f, 27f),
            18f,
            Color.white,
            FontStyles.Bold,
            TextAlignmentOptions.MidlineLeft
        );

        GameObject oggettoIcona = new GameObject(
            "IconaPotenziamento",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        oggettoIcona.transform.SetParent(radice.transform, false);
        RectTransform iconaRect = oggettoIcona.GetComponent<RectTransform>();
        iconaRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconaRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconaRect.pivot = new Vector2(0.5f, 0.5f);
        iconaRect.anchoredPosition = new Vector2(-480f, 0f);
        iconaRect.sizeDelta = new Vector2(76f, 76f);
        Image iconaPotenziamento = oggettoIcona.GetComponent<Image>();
        iconaPotenziamento.preserveAspect = true;
        iconaPotenziamento.raycastTarget = false;

        TMP_Text titolo = CreaTesto(
            "Titolo",
            radice.transform,
            string.Empty,
            new Vector2(-235f, 13f),
            new Vector2(380f, 32f),
            22f,
            TestoTitolo,
            FontStyles.Bold,
            TextAlignmentOptions.MidlineLeft
        );
        TMP_Text descrizione = CreaTesto(
            "Descrizione",
            radice.transform,
            string.Empty,
            new Vector2(-210f, -30f),
            new Vector2(430f, 49f),
            19f,
            TestoChiaro,
            FontStyles.Normal,
            TextAlignmentOptions.MidlineLeft
        );
        descrizione.overflowMode = TextOverflowModes.Overflow;
        TMP_Text confronto = CreaTesto(
            "Confronto",
            radice.transform,
            string.Empty,
            new Vector2(145f, 21f),
            new Vector2(370f, 34f),
            20f,
            TestoConfronto,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        confronto.enableAutoSizing = true;
        confronto.fontSizeMin = 18f;
        confronto.fontSizeMax = 20f;
        TMP_Text stato = CreaTesto(
            "Stato",
            radice.transform,
            string.Empty,
            new Vector2(145f, -25f),
            new Vector2(260f, 30f),
            18f,
            TestoMeta,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );

        int indiceCatturato = indice;
        Button pulsante = CreaPulsante(
            "Acquista",
            radice.transform,
            "--",
            new Vector2(430f, 0f),
            new Vector2(200f, 58f),
            ColorePulsanteOro,
            () => AcquistaCarta(indiceCatturato)
        );
        if (MobileExperience.Attiva)
        {
            radice.AddComponent<MobileCardPurchase>().Pulsante = pulsante;
            ((RectTransform)radice.transform).sizeDelta = new Vector2(1360, 124);
            iconaRect.anchoredPosition = new Vector2(-620, 0);
            percorso.rectTransform.anchoredPosition = new Vector2(-325, 45);
            percorso.rectTransform.sizeDelta = new Vector2(480, 27);
            titolo.rectTransform.anchoredPosition = new Vector2(-305, 13);
            titolo.rectTransform.sizeDelta = new Vector2(520, 32);
            descrizione.rectTransform.anchoredPosition = new Vector2(-305, -30);
            descrizione.rectTransform.sizeDelta = new Vector2(520, 49);
            confronto.rectTransform.anchoredPosition = new Vector2(220, 27);
            confronto.rectTransform.sizeDelta = new Vector2(430, 56);
            confronto.textWrappingMode = TextWrappingModes.Normal;
            stato.rectTransform.anchoredPosition = new Vector2(220, -31);
            stato.rectTransform.sizeDelta = new Vector2(430, 40);
            stato.textWrappingMode = TextWrappingModes.Normal;
            ((RectTransform)pulsante.transform).anchoredPosition = new Vector2(565, 0);
        }
        Image iconaCosto = FarmPixelUI.AggiungiIcona(
            pulsante.transform,
            "IconaCosto",
            FarmPixelIcon.Moneta,
            new Vector2(-67f, 0f),
            new Vector2(25f, 25f)
        );
        TMP_Text testoCosto = pulsante.GetComponentInChildren<TMP_Text>();
        if (testoCosto != null)
        {
            testoCosto.rectTransform.anchoredPosition = new Vector2(15f, 0f);
            testoCosto.rectTransform.sizeDelta = new Vector2(150f, 44f);
        }

        carte.Add(new CartaOfferta
        {
            radice = radice,
            sfondo = sfondo,
            fasciaPercorso = fasciaImmagine,
            bordo = bordo,
            testoPercorso = percorso,
            testoTitolo = titolo,
            testoDescrizione = descrizione,
            testoConfronto = confronto,
            testoStato = stato,
            iconaPotenziamento = iconaPotenziamento,
            pulsante = pulsante,
            testoPulsante = testoCosto,
            iconaCosto = iconaCosto
        });
    }

    GameObject CreaPannello(
        string nome,
        Transform parent,
        Vector2 dimensioni,
        Color colore,
        Vector2? posizione = null,
        bool bordoMarcato = true
    )
    {
        GameObject oggetto = new GameObject(
            nome,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Outline)
        );
        oggetto.transform.SetParent(parent, false);

        RectTransform rect = oggetto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posizione ?? Vector2.zero;
        rect.sizeDelta = dimensioni;

        Image immagine = oggetto.GetComponent<Image>();
        immagine.sprite = null;
        immagine.type = Image.Type.Simple;
        immagine.color = colore;
        immagine.raycastTarget = true;

        Outline bordo = oggetto.GetComponent<Outline>();
        bordo.effectColor = ColoreBordoPannello;
        bordo.effectDistance = bordoMarcato
            ? new Vector2(2f, 2f)
            : new Vector2(1f, 1f);
        bordo.useGraphicAlpha = true;
        return oggetto;
    }

    TMP_Text CreaTesto(
        string nome,
        Transform parent,
        string contenuto,
        Vector2 posizione,
        Vector2 dimensioni,
        float dimensioneFont,
        Color colore,
        FontStyles stile,
        TextAlignmentOptions allineamento
    )
    {
        GameObject oggetto = new GameObject(
            nome,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        oggetto.transform.SetParent(parent, false);

        RectTransform rect = oggetto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posizione;
        rect.sizeDelta = dimensioni;

        TextMeshProUGUI testo = oggetto.GetComponent<TextMeshProUGUI>();
        if (fontInterfaccia != null) testo.font = fontInterfaccia;
        testo.text = contenuto;
        testo.fontSize = dimensioneFont;
        testo.fontStyle = stile;
        testo.alignment = allineamento;
        testo.color = colore;
        testo.textWrappingMode = TextWrappingModes.Normal;
        testo.overflowMode = TextOverflowModes.Ellipsis;
        testo.raycastTarget = false;
        TMP_FontAsset fontPixel = FarmPixelUI.FontInterfaccia;
        if (fontPixel != null) testo.font = fontPixel;
        testo.color = colore;
        testo.extraPadding = true;
        testo.outlineColor = Color.clear;
        testo.outlineWidth = 0f;

        Shadow ombraTesto = testo.GetComponent<Shadow>();
        if (ombraTesto != null) ombraTesto.enabled = false;
        return testo;
    }

    Button CreaPulsante(
        string nome,
        Transform parent,
        string etichetta,
        Vector2 posizione,
        Vector2 dimensioni,
        Color colore,
        UnityEngine.Events.UnityAction azione
    )
    {
        if (MobileExperience.Attiva)
        {
            dimensioni.y = Mathf.Max(dimensioni.y, 96f);
            etichetta = etichetta.Replace("[SPAZIO]", "").Replace("[ESC]", "");
        }
        GameObject oggetto = new GameObject(
            nome,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(Outline)
        );
        oggetto.transform.SetParent(parent, false);

        RectTransform rect = oggetto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posizione;
        rect.sizeDelta = dimensioni;

        Image immagine = oggetto.GetComponent<Image>();
        immagine.sprite = null;
        immagine.type = Image.Type.Simple;
        immagine.color = colore;

        Outline bordo = oggetto.GetComponent<Outline>();
        bordo.enabled = false;

        Button pulsante = oggetto.GetComponent<Button>();
        pulsante.targetGraphic = immagine;
        ColorBlock colori = pulsante.colors;
        colori.normalColor = Color.white;
        colori.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
        colori.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
        colori.selectedColor = Color.white;
        colori.disabledColor = new Color(0.48f, 0.48f, 0.48f, 0.82f);
        colori.colorMultiplier = 1f;
        colori.fadeDuration = 0.06f;
        pulsante.colors = colori;
        pulsante.onClick.AddListener(azione);

        TMP_Text testo = CreaTesto(
            "Testo",
            oggetto.transform,
            etichetta,
            Vector2.zero,
            dimensioni - new Vector2(16f, 10f),
            20f,
            TestoPulsante,
            FontStyles.Bold,
            TextAlignmentOptions.Center
        );
        testo.textWrappingMode = TextWrappingModes.NoWrap;
        return pulsante;
    }
}
