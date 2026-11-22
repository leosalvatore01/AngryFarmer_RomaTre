using System.Collections;
using System;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerShooting : MonoBehaviour
{
    private const int LimiteChicchiPerColpo = 9;

    public GameObject bulletPrefab;

    [Header("Statistiche di sparo")]
    [FormerlySerializedAs("fireRate")]
    [SerializeField, Min(0.01f)] private float intervalloSparoBase = 0.4f;

    [FormerlySerializedAs("bulletSpeed")]
    [SerializeField, Min(0f)] private float velocitaProiettileBase = 16f;

    [FormerlySerializedAs("dannoProiettile")]
    [SerializeField, Min(1)] private int dannoBase = 1;

    [FormerlySerializedAs("penetrazioneProiettile")]
    [SerializeField, Min(0)] private int penetrazioneBase;

    [Header("Mira")]
    [Min(0f)] public float distanzaMinimaMira = 0.2f;
    [Min(0f)] public float distanzaUscitaProiettile = 0.44f;

    [FormerlySerializedAs("durataDoppioSparo")]
    public float durataTriploSparo = 5f;

    public float IntervalloSparoBase => intervalloSparoBase;
    public float BonusRiduzioneIntervalloSparo =>
        bonusRiduzioneIntervalloSparo;
    public float BonusRiduzioneIntervalloSparoPermanente =>
        bonusRiduzioneIntervalloSparoPermanente;
    public float BonusRiduzioneIntervalloSparoTotale =>
        bonusRiduzioneIntervalloSparo +
        bonusRiduzioneIntervalloSparoPermanente;
    public float IntervalloSparoDopoBonusRun => Mathf.Max(
        intervalloSparoMinimo,
        intervalloSparoBase - bonusRiduzioneIntervalloSparo
    );
    public float MoltiplicatoreIntervalloPermanente
    {
        get
        {
            float spazioBase = Mathf.Max(
                0.0001f,
                intervalloSparoBase - intervalloSparoMinimo
            );
            float intensita =
                bonusRiduzioneIntervalloSparoPermanente / spazioBase;
            return 1f / (1f + Mathf.Max(0f, intensita));
        }
    }
    public float IntervalloSparoFinale => Mathf.Max(
        intervalloSparoMinimo,
        ApplicaBonusPermanenteAIntervallo(
            IntervalloSparoDopoBonusRun
        ) * (effettiTemporanei != null
            ? effettiTemporanei.MoltiplicatoreIntervalloSparo
            : 1f)
    );

    public float VelocitaProiettileBase => velocitaProiettileBase;
    public float BonusVelocitaProiettile => bonusVelocitaProiettile;
    public float VelocitaProiettileFinale => Mathf.Max(
        0f,
        velocitaProiettileBase + bonusVelocitaProiettile
    );

    public int DannoBase => dannoBase;
    public int BonusDanno => bonusDanno;
    public int BonusDannoPermanente => bonusDannoPermanente;
    public int BonusDannoTotale => SommaSicura(
        bonusDanno,
        bonusDannoPermanente,
        0
    );
    public int DannoPrimaFuria => SommaSicura(
        dannoBase,
        BonusDannoTotale,
        1
    );
    public int DannoFinale => CalcolaDannoArma(ArmaEquipaggiata);

    public int CalcolaDannoArma(TipoArmaContadino tipo)
    {
        int danno = SommaSicura(DannoPrimaFuria,
            DefinizioneArmaContadino.Ottieni(tipo).BonusDanno, 1);
        float moltiplicatore = effettiTemporanei != null
            ? effettiTemporanei.MoltiplicatoreDanno
            : 1f;
        double risultato = Math.Ceiling(danno * (double)Mathf.Max(1f, moltiplicatore));
        return risultato >= int.MaxValue ? int.MaxValue : Mathf.Max(1, (int)risultato);
    }

    public float CalcolaIntervalloArma(TipoArmaContadino tipo)
    {
        return IntervalloSparoFinale * DefinizioneArmaContadino.Ottieni(tipo).MoltiplicatoreIntervallo;
    }

    public float PortataBaseProiettile =>
        VelocitaProiettileBase * GameBalanceConfig.Corrente.Giocatore.durataProiettile;

    public TipoArmaContadino ArmaEquipaggiata { get; private set; } = TipoArmaContadino.Zappa;
    public DefinizioneArmaContadino ArmaCorrente => DefinizioneArmaContadino.Ottieni(ArmaEquipaggiata);
    public event Action<TipoArmaContadino> ArmaCambiata;

    public bool PossiedeArma(TipoArmaContadino tipo)
    {
        return DefinizioneArmaContadino.Ottieni(tipo) != null && (armiPossedute & (1 << (int)tipo)) != 0;
    }

    public bool ProvaEquipaggiareArma(TipoArmaContadino tipo)
    {
        GameManager manager = GameManager.instance;
        DefinizioneArmaContadino arma = DefinizioneArmaContadino.Ottieni(tipo);
        if (arma == null || tipo == ArmaEquipaggiata || manager == null ||
            manager.isGameOver || manager.PausaManualeAttiva ||
            manager.StatoCorrente != StatoPartita.Intervallo ||
            manager.OndateCompletate < arma.OndataMinima)
        {
            return false;
        }

        if (!PossiedeArma(tipo) && !manager.ProvaSpendiMonete(arma.Costo)) return false;
        armiPossedute |= 1 << (int)tipo;
        ArmaEquipaggiata = tipo;
        UltimoNumeroProiettiliCreati = 0;
        UltimoNumeroBersagliMischiaColpiti = 0;
        colpiContatiPerRaffica = 0;
        ArmaCambiata?.Invoke(tipo);
        return true;
    }

    public int PenetrazioneBase => penetrazioneBase;
    public int BonusPenetrazione => bonusPenetrazione;
    public int PenetrazioneFinale => SommaSicura(
        penetrazioneBase,
        bonusPenetrazione,
        0
    );

    public float IntervalloSparoMinimo => intervalloSparoMinimo;
    public Vector2 DirezioneMira { get; private set; } = Vector2.down;
    public bool HaDirezioneMira { get; private set; }

    [System.Obsolete("Usa IntervalloSparoFinale.")]
    public float fireRate => IntervalloSparoFinale;
    [System.Obsolete("Usa VelocitaProiettileFinale.")]
    public float bulletSpeed => VelocitaProiettileFinale;
    [System.Obsolete("Usa DannoFinale.")]
    public int dannoProiettile => DannoFinale;
    [System.Obsolete("Usa PenetrazioneFinale.")]
    public int penetrazioneProiettile => PenetrazioneFinale;

    private float bonusRiduzioneIntervalloSparo;
    private float bonusRiduzioneIntervalloSparoPermanente;
    private float bonusVelocitaProiettile;
    private int bonusDanno;
    private int bonusDannoPermanente;
    private int bonusPenetrazione;
    private float intervalloSparoMinimo = 0.12f;
    private float angoloLateraleTriploSparo = 10f;
    private float nextFire;
    private bool triploSparoAttivo;
    private float tempoFineTriploSparo;
    private Coroutine triploSparoRoutine;
    private Camera cameraPrincipale;
    private FarmerInputController input;
    private PlayerVisualController controllerVisivo;
    private PlayerUpgrades potenziamenti;
    private PlayerTemporaryEffects effettiTemporanei;
    private System.Random casualitaBuild;
    private bool attendiRilascioMouse;
    private readonly MobileAutoAim miraAutomatica = new MobileAutoAim();
    private readonly ColpoMischiaContadino colpoMischia = new ColpoMischiaContadino();
    private int armiPossedute = 1 << (int)TipoArmaContadino.Zappa;
    private int colpiContatiPerRaffica;
    private int segnoColpoAggiuntivo = 1;

    public bool InAttesaRilascioMouse => attendiRilascioMouse;
    public int UltimoNumeroProiettiliCreati { get; private set; }
    public int UltimoNumeroBersagliMischiaColpiti { get; private set; }
    public int CriticiGenerati { get; private set; }
    public bool TriploSparoAttivo =>
        triploSparoAttivo && tempoFineTriploSparo > Time.time;
    public float TempoTriploSparoRimasto => TriploSparoAttivo
        ? Mathf.Max(0f, tempoFineTriploSparo - Time.time)
        : 0f;
    public float DurataTriploSparoTotale =>
        Mathf.Max(0f, durataTriploSparo);

    void Awake()
    {
        PlayerBalanceSettings configurazione =
            GameBalanceConfig.Corrente.Giocatore;

        intervalloSparoMinimo = Mathf.Max(
            0.01f,
            configurazione.intervalloSparoMinimo
        );
        intervalloSparoBase = Mathf.Max(
            intervalloSparoMinimo,
            configurazione.intervalloSparo
        );
        velocitaProiettileBase = Mathf.Max(
            0f,
            configurazione.velocitaProiettile
        );
        dannoBase = Mathf.Max(1, configurazione.dannoProiettile);
        penetrazioneBase = Mathf.Max(0, configurazione.penetrazioneProiettile);
        distanzaMinimaMira = Mathf.Max(0f, configurazione.distanzaMinimaMira);
        distanzaUscitaProiettile = Mathf.Max(
            0f,
            configurazione.distanzaUscitaProiettile
        );
        durataTriploSparo = Mathf.Max(
            0f,
            configurazione.durataTriploSparo
        );
        angoloLateraleTriploSparo = Mathf.Clamp(
            configurazione.angoloLateraleTriploSparo,
            0f,
            45f
        );

        cameraPrincipale = Camera.main;
        controllerVisivo = GetComponent<PlayerVisualController>();
        effettiTemporanei =
            PlayerTemporaryEffects.AggiungiOTrova(gameObject);
        potenziamenti = GetComponent<PlayerUpgrades>();
        if (potenziamenti == null)
        {
            potenziamenti = gameObject.AddComponent<PlayerUpgrades>();
        }
        casualitaBuild = new System.Random(
            unchecked(Environment.TickCount ^ GetInstanceID() * 397)
        );
        input = Application.isPlaying
            ? FarmerInputController.CreaOTrova()
            : FarmerInputController.Instance;
    }

    void OnEnable()
    {
        if (input == null && Application.isPlaying)
            input = FarmerInputController.CreaOTrova();
        attendiRilascioMouse = input != null && input.FuocoPremuto;
    }

    void OnDisable()
    {
        if (triploSparoRoutine != null)
        {
            StopCoroutine(triploSparoRoutine);
        }
        AzzeraTriploSparo();
    }

    void Update()
    {
        if (input == null) input = FarmerInputController.CreaOTrova();
        bool miraValida = AggiornaDirezioneMira();

        if (GameManager.instance != null &&
            !GameManager.instance.GameplayAttivo)
        {
            attendiRilascioMouse = input != null && input.FuocoPremuto;
            return;
        }

        if (MobileExperience.Attiva) attendiRilascioMouse = false;
        if (attendiRilascioMouse)
        {
            if (input == null || !input.FuocoPremuto)
            {
                attendiRilascioMouse = false;
            }
            return;
        }

        if (miraValida &&
            (MobileExperience.Attiva ? MobileExperience.GameplayTouchAttivo :
                input != null && input.FuocoPremuto) &&
            Time.time >= nextFire)
        {
            if (Attacca(DirezioneMira))
            {
                nextFire = Time.time + CalcolaIntervalloArma(ArmaEquipaggiata);
            }
        }
    }

    public bool ProvaOttieniDirezioneMira(out Vector2 direzione)
    {
        bool valida = AggiornaDirezioneMira();
        direzione = DirezioneMira;
        return valida;
    }

    bool AggiornaDirezioneMira()
    {
        if (cameraPrincipale == null)
        {
            cameraPrincipale = Camera.main;
        }

        if (cameraPrincipale == null)
        {
            HaDirezioneMira = false;
            return false;
        }

        if (MobileExperience.Attiva)
        {
            Vector2 mira = Vector2.zero;
            float portata = ArmaCorrente.Portata > 0f ? ArmaCorrente.Portata : float.PositiveInfinity;
            HaDirezioneMira = MobileExperience.GameplayTouchAttivo &&
                miraAutomatica.ProvaDirezione(cameraPrincipale, transform.position, out mira, portata);
            if (HaDirezioneMira) DirezioneMira = mira;
            return HaDirezioneMira;
        }

        if (input == null) input = FarmerInputController.CreaOTrova();
        if (input == null || !input.ProvaOttieniDirezioneMira(
            cameraPrincipale,
            transform.position,
            distanzaMinimaMira,
            out Vector2 direzione
        ))
        {
            HaDirezioneMira = false;
            return false;
        }

        DirezioneMira = direzione;
        HaDirezioneMira = true;
        return true;
    }

    private bool Attacca(Vector2 direzione)
    {
        if (direzione.sqrMagnitude < 0.0001f) return false;

        DefinizioneArmaContadino arma = ArmaCorrente;
        if (arma.ADistanza) return Shoot(direzione);

        direzione.Normalize();
        UltimoNumeroProiettiliCreati = 0;
        float semiAngolo = arma.SemiAngolo + (TriploSparoAttivo ? 18f : 0f);
        int limiteBersagli = arma.LimiteBersagli + (TriploSparoAttivo ? 2 : 0);
        bool critico = potenziamenti != null && EstraiProbabilita(potenziamenti.ProbabilitaCritico);
        int danno = critico ? potenziamenti.ApplicaCritico(DannoFinale) : DannoFinale;

        UltimoNumeroBersagliMischiaColpiti = colpoMischia.Esegui(
            transform.position, direzione, arma, semiAngolo, limiteBersagli, danno, critico, potenziamenti);
        if (critico && UltimoNumeroBersagliMischiaColpiti > 0) CriticiGenerati++;

        controllerVisivo?.RiproduciColpoMischia(direzione, arma.Portata, semiAngolo);
        if (UltimoNumeroBersagliMischiaColpiti == 0)
            FarmAudioController.RiproduciInterfaccia(0.38f);
        return true;
    }

    bool Shoot(Vector2 direzione)
    {
        if (bulletPrefab == null)
        {
            Debug.LogError("Prefab del proiettile non assegnato.", this);
            return false;
        }

        direzione.Normalize();

        if (potenziamenti == null)
        {
            potenziamenti = GetComponent<PlayerUpgrades>();
        }

        bool rafficaRaccolto = false;
        if (potenziamenti != null && potenziamenti.HaRafficaRaccolto)
        {
            colpiContatiPerRaffica++;
            if (colpiContatiPerRaffica >=
                potenziamenti.ColpiPerRafficaRaccolto)
            {
                colpiContatiPerRaffica = 0;
                rafficaRaccolto = true;
            }
        }
        int proiettiliBase = ArmaCorrente.ProiettiliPerColpo;
        bool sparaVentaglio = TriploSparoAttivo || rafficaRaccolto;
        bool potente =
            bonusDanno > 0 ||
            sparaVentaglio || proiettiliBase > 1 ||
            (potenziamenti != null &&
             (potenziamenti.OttieniLivello(
                  TipoPotenziamento.PatataGigante
              ) > 0 ||
              potenziamenti.OttieniLivello(
                  TipoPotenziamento.PatataEsplosiva
              ) > 0));
        bool perforante = PenetrazioneFinale > 0;
        UltimoNumeroProiettiliCreati = 0;

        int colpiRaffica = rafficaRaccolto
            ? Mathf.Max(3, potenziamenti.NumeroProiettiliRafficaRaccolto)
            : 3;
        if (proiettiliBase > 1)
        {
            int extraRaffica = sparaVentaglio ? colpiRaffica - 1 : 0;
            int quantita = Mathf.Min(LimiteChicchiPerColpo,
                proiettiliBase + extraRaffica + OttieniColpiAggiuntivi());
            SparaVentaglio(direzione, quantita, ArmaCorrente.SemiAngolo,
                potente, perforante, rafficaRaccolto);
        }
        else if (sparaVentaglio)
        {
            int quantita = Mathf.Clamp(colpiRaffica, 3, 7);
            if (quantita % 2 == 0) quantita--;
            float passoAngolare = Mathf.Clamp(angoloLateraleTriploSparo, 1f, 12f);
            SparaVentaglio(direzione, quantita, (quantita / 2) * passoAngolare,
                potente, perforante, rafficaRaccolto);
        }
        else
        {
            CreateBullet(direzione, potente, perforante);
            int colpiAggiuntivi = OttieniColpiAggiuntivi();
            for (int i = 0; i < colpiAggiuntivi; i++)
            {
                int fasciaLaterale = i / 2 + 1;
                float angolo = Mathf.Clamp(
                    potenziamenti.AngoloColpoAggiuntivo *
                    fasciaLaterale * segnoColpoAggiuntivo,
                    -30f,
                    30f
                );
                segnoColpoAggiuntivo *= -1;
                CreateBullet(
                    Quaternion.Euler(0f, 0f, angolo) * direzione,
                    true,
                    perforante
                );
            }
        }

        if (controllerVisivo != null)
        {
            controllerVisivo.RiproduciFeedbackSparo(
                direzione,
                potente,
                perforante
            );
        }

        CombatFeedbackController.CreaOTrova().RegistraSparo(
            (Vector2)transform.position +
            direzione * distanzaUscitaProiettile,
            direzione,
            potente,
            perforante
        );
        return true;
    }

    private int OttieniColpiAggiuntivi()
    {
        if (potenziamenti == null) return 0;
        return potenziamenti.ColpiAggiuntiviGarantiti +
            (EstraiProbabilita(potenziamenti.ProbabilitaColpoAggiuntivo) ? 1 : 0);
    }

    private void SparaVentaglio(
        Vector2 direzione,
        int numeroProiettili,
        float semiAngolo,
        bool potente,
        bool perforante,
        bool colpoRaffica
    )
    {
        for (int indice = 0; indice < numeroProiettili; indice++)
        {
            float angolo = Mathf.Lerp(-semiAngolo, semiAngolo, indice / (numeroProiettili - 1f));
            Vector2 direzioneColpo = Quaternion.Euler(0f, 0f, angolo) * direzione;
            CreateBullet(
                direzioneColpo,
                potente,
                perforante,
                colpoRaffica
            );
        }
    }

    void CreateBullet(
        Vector2 direzione,
        bool potente,
        bool perforante,
        bool colpoRaffica = false
    )
    {
        bool critico =
            potenziamenti != null &&
            EstraiProbabilita(potenziamenti.ProbabilitaCritico);
        ProfiloProiettileBuild profilo =
            potenziamenti != null
                ? potenziamenti.CreaProfiloProiettile(
                    critico,
                    colpoRaffica
                )
                : new ProfiloProiettileBuild
                {
                    Danno = DannoFinale,
                    Penetrazioni = PenetrazioneFinale,
                    Scala = 1f,
                    MoltiplicatoreVelocita = 1f
                };
        if (critico) CriticiGenerati++;

        float velocita = VelocitaProiettileFinale * Mathf.Max(0.1f, profilo.MoltiplicatoreVelocita);
        if (ArmaEquipaggiata == TipoArmaContadino.SparaMais)
        {
            profilo.ChiccoMais = true;
            profilo.Scala *= 0.62f;
            profilo.DurataVitaMassima = ArmaCorrente.Portata / Mathf.Max(0.1f, velocita);
        }

        float angolo = Mathf.Atan2(direzione.y, direzione.x) * Mathf.Rad2Deg;
        Vector3 posizioneUscita = transform.position +
            (Vector3)(direzione.normalized * distanzaUscitaProiettile);
        GameObject proiettile = GameplayObjectPool.Spawn(
            bulletPrefab,
            posizioneUscita,
            Quaternion.Euler(0f, 0f, angolo),
            GameBalanceConfig.Corrente.Pooling.proiettiliContadino,
            "proiettile_contadino"
        );
        if (proiettile == null) return;

        Proiettile comportamento = proiettile.GetComponent<Proiettile>();
        if (comportamento != null)
        {
            comportamento.InizializzaBuild(
                profilo,
                potente || critico || profilo.Esplosivo,
                perforante
            );
        }

        Rigidbody2D corpo = proiettile.GetComponent<Rigidbody2D>();
        if (corpo != null)
        {
            corpo.linearVelocity = direzione * velocita;
        }
        UltimoNumeroProiettiliCreati++;
        GameManager.instance?.RegistraProiettileSparato();
    }

    private bool EstraiProbabilita(float probabilita)
    {
        if (probabilita <= 0f) return false;
        if (probabilita >= 1f) return true;
        if (casualitaBuild == null)
        {
            casualitaBuild = new System.Random(
                unchecked(Environment.TickCount ^ GetInstanceID() * 397)
            );
        }
        return casualitaBuild.NextDouble() < probabilita;
    }

    public void ImpostaSeedBuildPerTest(int seed)
    {
        casualitaBuild = new System.Random(seed);
        colpiContatiPerRaffica = 0;
        segnoColpoAggiuntivo = 1;
        CriticiGenerati = 0;
    }

    public void AttivaTriploSparo()
    {
        if (triploSparoRoutine != null)
        {
            StopCoroutine(triploSparoRoutine);
            triploSparoRoutine = null;
        }

        float durata = DurataTriploSparoTotale;
        if (durata <= 0f)
        {
            AzzeraTriploSparo();
            return;
        }

        triploSparoAttivo = true;
        tempoFineTriploSparo = Time.time + durata;
        triploSparoRoutine = StartCoroutine(TriploSparoTimer(durata));
    }

    IEnumerator TriploSparoTimer(float durata)
    {
        yield return new WaitForSeconds(durata);
        AzzeraTriploSparo();
    }

    private void AzzeraTriploSparo()
    {
        triploSparoAttivo = false;
        tempoFineTriploSparo = 0f;
        triploSparoRoutine = null;
    }

    public void ImpostaBonusDanno(int valore)
    {
        bonusDanno = Mathf.Max(0, valore);
    }

    public void ImpostaBonusDannoPermanente(int valore)
    {
        bonusDannoPermanente = Mathf.Max(0, valore);
    }

    public void ImpostaBonusRiduzioneIntervalloSparo(float valore)
    {
        bonusRiduzioneIntervalloSparo = Mathf.Max(0f, valore);
    }

    public void ImpostaBonusRiduzioneIntervalloSparoPermanente(float valore)
    {
        bonusRiduzioneIntervalloSparoPermanente = Mathf.Max(0f, valore);
    }

    public float ApplicaBonusPermanenteAIntervallo(
        float intervalloDopoBonusRun
    )
    {
        float intervalloValido = Mathf.Max(
            intervalloSparoMinimo,
            intervalloDopoBonusRun
        );
        float spazioResiduo = Mathf.Max(
            0f,
            intervalloValido - intervalloSparoMinimo
        );
        return intervalloSparoMinimo +
            spazioResiduo * MoltiplicatoreIntervalloPermanente;
    }

    public void ImpostaBonusPenetrazione(int valore)
    {
        bonusPenetrazione = Mathf.Max(0, valore);
    }

    public void ImpostaBonusVelocitaProiettile(float valore)
    {
        bonusVelocitaProiettile = Mathf.Max(0f, valore);
    }

    void OnApplicationFocus(bool attiva)
    {
        if (!attiva)
        {
            attendiRilascioMouse = true;
        }
    }

    [System.Obsolete("Usa ImpostaBonusDanno.")]
    public void AumentaDanno(int quantita)
    {
        ImpostaBonusDanno(SommaSicura(bonusDanno, quantita, 0));
    }

    [System.Obsolete("Usa ImpostaBonusRiduzioneIntervalloSparo.")]
    public void RiduciIntervalloSparo(float quantita)
    {
        ImpostaBonusRiduzioneIntervalloSparo(
            bonusRiduzioneIntervalloSparo + Mathf.Max(0f, quantita)
        );
    }

    [System.Obsolete("Usa ImpostaBonusPenetrazione.")]
    public void AumentaPenetrazione(int quantita)
    {
        ImpostaBonusPenetrazione(
            SommaSicura(bonusPenetrazione, quantita, 0)
        );
    }

    [System.Obsolete("Usa AttivaTriploSparo.")]
    public void AttivaDoppioSparo()
    {
        AttivaTriploSparo();
    }

    private static int SommaSicura(int primo, int secondo, int minimo)
    {
        long somma = (long)primo + Math.Max(0, secondo);
        return (int)Math.Max(minimo, Math.Min(int.MaxValue, somma));
    }
}
