using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SceneFlowRegressionTests
{
    private const string PercorsoMenu = "Assets/Scenes/MenuIniziale.unity";
    private const string PercorsoGameplay = "Assets/Scenes/SampleScene.unity";
    private string cartellaPlayMode;

    [Test]
    public void ConfigurazioneFlussoScene_HaSceneEControllerRichiesti()
    {
        EditorBuildSettingsScene[] abilitate = EditorBuildSettings.scenes
            .Where(scena => scena.enabled)
            .ToArray();

        Assert.That(abilitate, Has.Length.GreaterThanOrEqualTo(2));
        Assert.That(
            NormalizzaPercorso(abilitate[0].path),
            Is.EqualTo(PercorsoMenu)
        );
        Assert.That(
            NormalizzaPercorso(abilitate[1].path),
            Is.EqualTo(PercorsoGameplay)
        );
        Assert.That(
            MenuInizialeController.NomeScenaMenu,
            Is.EqualTo(Path.GetFileNameWithoutExtension(PercorsoMenu))
        );
        Assert.That(
            MenuInizialeController.NomeScenaGameplay,
            Is.EqualTo(Path.GetFileNameWithoutExtension(PercorsoGameplay))
        );

        VerificaScenaMenu();
        VerificaScenaGameplay();
    }

    [UnityTest]
    public IEnumerator FlussoReale_MenuPartitaGameOverMenu_Completa()
    {
        cartellaPlayMode = Path.Combine(
            Path.GetTempPath(),
            "AngryFarmerPlayModeTests_" +
            Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(cartellaPlayMode);
        SaveService.PreparaRadicePlayModePerTest(cartellaPlayMode);

        yield return new EnterPlayMode();

        SceneManager.LoadScene(MenuInizialeController.NomeScenaMenu);
        yield return AttendiScena(MenuInizialeController.NomeScenaMenu);
        yield return null;

        MenuInizialeController menu =
            UnityEngine.Object.FindFirstObjectByType<
                MenuInizialeController
            >();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.InterfacciaCostruita, Is.True);

        menu.AvviaPartita(DifficoltaPartita.Normale);
        yield return AttendiScena(
            MenuInizialeController.NomeScenaGameplay
        );
        yield return AttendiCondizione(
            () => GameManager.instance != null &&
                  UnityEngine.Object.FindFirstObjectByType<EnemySpawner>() !=
                      null &&
                  UnityEngine.Object.FindFirstObjectByType<ShopInterOndata>(
                      FindObjectsInactive.Include
                  ) != null,
            "inizializzazione dei sistemi della scena"
        );

        GameManager manager =
            UnityEngine.Object.FindFirstObjectByType<GameManager>();
        Assert.That(manager, Is.Not.Null);
        Assert.That(
            UnityEngine.Object.FindFirstObjectByType<PlayerHealth>(),
            Is.Not.Null
        );

        manager.GameOverGiocatore();
        yield return null;

        Assert.That(manager.isGameOver, Is.True);
        Assert.That(
            manager.StatoCorrente,
            Is.EqualTo(StatoPartita.FinePartita)
        );

        string cartellaTelemetria = Path.Combine(
            SaveService.RadicePlayModePerTestAttiva,
            "Telemetry"
        );
        string[] runEsportate = Directory.GetFiles(
            cartellaTelemetria,
            "run_*.json"
        );
        Assert.That(runEsportate, Has.Length.EqualTo(1));
        RunTelemetryData telemetria = JsonUtility.FromJson<RunTelemetryData>(
            File.ReadAllText(runEsportate[0])
        );
        Assert.That(telemetria.conclusa, Is.True);
        Assert.That(telemetria.morteContadino, Is.True);
        Assert.That(telemetria.difficolta, Is.EqualTo("Normale"));
        Assert.That(
            File.Exists(Path.Combine(cartellaTelemetria, "partite.csv")),
            Is.True
        );

        manager.TornaAlMenuPrincipale();
        yield return AttendiScena(MenuInizialeController.NomeScenaMenu);
        yield return null;

        Assert.That(
            UnityEngine.Object.FindFirstObjectByType<
                MenuInizialeController
            >(),
            Is.Not.Null
        );
        Assert.That(
            UnityEngine.Object.FindFirstObjectByType<GameManager>(),
            Is.Null
        );

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RitmoReale_PremioPrimaOndataEBottegaSeguonoLaProgressione()
    {
        cartellaPlayMode = Path.Combine(
            Path.GetTempPath(),
            "AngryFarmerChapterTests_" + Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(cartellaPlayMode);
        SaveService.PreparaRadicePlayModePerTest(cartellaPlayMode);

        yield return new EnterPlayMode();

        SceneManager.LoadScene(MenuInizialeController.NomeScenaMenu);
        yield return AttendiScena(MenuInizialeController.NomeScenaMenu);
        yield return null;

        MenuInizialeController menu =
            UnityEngine.Object.FindFirstObjectByType<
                MenuInizialeController
            >();
        Assert.That(menu, Is.Not.Null);
        menu.AvviaPartita(DifficoltaPartita.Normale);

        yield return AttendiScena(
            MenuInizialeController.NomeScenaGameplay
        );
        yield return AttendiCondizione(
            () => GameManager.instance != null &&
                  UnityEngine.Object.FindFirstObjectByType<EnemySpawner>() !=
                      null &&
                  UnityEngine.Object.FindFirstObjectByType<ShopInterOndata>(
                      FindObjectsInactive.Include
                  ) != null,
            "inizializzazione dei sistemi del test capitoli"
        );

        GameManager manager = GameManager.instance;
        EnemySpawner spawner =
            UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        ShopInterOndata shop =
            UnityEngine.Object.FindFirstObjectByType<ShopInterOndata>(
                FindObjectsInactive.Include
            );
        Assert.That(manager, Is.Not.Null);
        Assert.That(spawner, Is.Not.Null);
        Assert.That(shop, Is.Not.Null);

        yield return AttendiDifficoltaApplicata(spawner);

        ImpostaCampoPrivato(spawner, "budgetMinacciaAttivo", false);
        spawner.ondate = CreaOndateIstantanee(12);
        ImpostaCampoPrivato(spawner, "durataBannerOndata", 0f);
        ImpostaCampoPrivato(spawner, "durataTransizioneBreve", 0.1f);
        ImpostaCampoPrivato(shop, "scelteGratuiteRimaste", 0);

        List<StatoPartita> cambiStato = new List<StatoPartita>();
        manager.StatoPartitaCambiato += cambiStato.Add;

        PlayerShooting contadino = UnityEngine.Object.FindFirstObjectByType<PlayerShooting>();
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.Zappa));
        Assert.That(contadino.ProvaEquipaggiareArma(TipoArmaContadino.SparaPatate), Is.False);

        manager.ContinuaConOndataSuccessiva();
        yield return AttendiShopDopoOndata(manager, 1);
        Assert.That(shop.PremioPrimaOndataAttivo, Is.True);
        manager.ContinuaConOndataSuccessiva();
        Assert.That(manager.StatoCorrente, Is.EqualTo(StatoPartita.Intervallo));
        int dannoPrima = contadino.DannoFinale;
        int monetePrima = manager.monete;
        Premi(shop, "Acquista");
        Assert.That(contadino.DannoFinale, Is.EqualTo(dannoPrima + 1));
        Assert.That(manager.monete, Is.EqualTo(monetePrima));
        Assert.That(shop.ScelteGratuiteRimaste, Is.Zero);
        Assert.That(contadino.ProvaEquipaggiareArma(TipoArmaContadino.Forcone), Is.False);

        manager.ContinuaConOndataSuccessiva();
        yield return AttendiShopDopoOndata(manager, 2);
        Assert.That(cambiStato.Count(x => x == StatoPartita.Transizione), Is.Zero);
        Premi(shop, "ApriBottegaArmi");
        Assert.That(shop.transform.Find("BottegaArmi").gameObject.activeInHierarchy, Is.True);
        manager.ProvaSpendiMonete(manager.monete);
        Assert.That(contadino.ProvaEquipaggiareArma(TipoArmaContadino.SparaPatate), Is.False);
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.Zappa));

        manager.AggiungiMonete(12);
        Button sparaMais = shop.GetComponentsInChildren<Button>()
            .Single(pulsante => pulsante.name == "Equipaggia_SparaMais");
        Assert.That(sparaMais.IsInteractable(), Is.False);
        Assert.That(contadino.ProvaEquipaggiareArma(TipoArmaContadino.SparaMais), Is.False);
        MobileVisualCapture.Salva("bottega-armi-pc", 1600, 900);
        Premi(shop, "Equipaggia_Forcone");
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.Forcone));
        Assert.That(contadino.DannoFinale, Is.EqualTo(dannoPrima + 2));
        Assert.That(manager.monete, Is.EqualTo(7));
        yield return null;
        Premi(shop, "Equipaggia_SparaPatate");
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.SparaPatate));
        Assert.That(contadino.DannoFinale, Is.EqualTo(dannoPrima + 1));
        Assert.That(manager.monete, Is.Zero);
        MethodInfo attacca = typeof(PlayerShooting).GetMethod("Attacca",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(attacca.Invoke(contadino, new object[] { Vector2.right }), Is.EqualTo(true));
        Assert.That(contadino.UltimoNumeroProiettiliCreati, Is.GreaterThan(0));
        Proiettile patata = UnityEngine.Object.FindFirstObjectByType<Proiettile>();
        Assert.That(patata, Is.Not.Null);
        GameplayObjectPool.RilasciaODistruggi(patata.gameObject);

        Premi(shop, "Equipaggia_Forcone");
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.Forcone));
        Assert.That(manager.monete, Is.Zero);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Volpe.prefab");
        Vector3 origine = contadino.transform.position;
        EnemyAI davanti = CreaBersaglio(prefab, origine + Vector3.right * 0.95f);
        EnemyAI dietro = CreaBersaglio(prefab, origine + Vector3.right * 1.9f);
        EnemyAI laterale = CreaBersaglio(prefab, origine + new Vector3(0.9f, 1.2f));
        yield return null;
        Physics2D.SyncTransforms();
        int vitaAttesa = davanti.VitaCorrente - contadino.DannoFinale;
        Assert.That(attacca.Invoke(contadino, new object[] { Vector2.right }), Is.EqualTo(true));
        Assert.That(contadino.UltimoNumeroProiettiliCreati, Is.Zero);
        Assert.That(contadino.UltimoNumeroBersagliMischiaColpiti, Is.EqualTo(2));
        Assert.That(davanti.VitaCorrente, Is.EqualTo(vitaAttesa));
        Assert.That(dietro.VitaCorrente, Is.EqualTo(vitaAttesa));
        Assert.That(laterale.VitaCorrente, Is.EqualTo(8));
        UnityEngine.Object.Destroy(davanti.gameObject);
        UnityEngine.Object.Destroy(dietro.gameObject);
        UnityEngine.Object.Destroy(laterale.gameObject);
        yield return null;

        manager.ContinuaConOndataSuccessiva();
        yield return AttendiShopDopoOndata(manager, 4);
        Assert.That(
            cambiStato.Count(x => x == StatoPartita.Transizione),
            Is.EqualTo(1)
        );

        Premi(shop, "ApriBottegaArmi");
        manager.AggiungiMonete(9);
        int saldoPrimaMais = manager.monete;
        Premi(shop, "Equipaggia_SparaMais");
        Assert.That(contadino.ArmaEquipaggiata, Is.EqualTo(TipoArmaContadino.SparaMais));
        Assert.That(manager.monete, Is.EqualTo(saldoPrimaMais - 9));
        yield return null;
        Assert.That(contadino.transform.Find("Grafica").GetComponent<SpriteRenderer>().sprite.name,
            Does.StartWith("FarmerMais-v1_"));

        Assert.That(attacca.Invoke(contadino, new object[] { Vector2.right }), Is.EqualTo(true));
        Assert.That(contadino.UltimoNumeroProiettiliCreati, Is.EqualTo(5));
        Proiettile[] chicchi = UnityEngine.Object.FindObjectsByType<Proiettile>(FindObjectsSortMode.None);
        Assert.That(chicchi, Has.Length.EqualTo(5));
        float[] angoli = chicchi.Select(colpo => Vector2.SignedAngle(Vector2.right,
            colpo.GetComponent<Rigidbody2D>().linearVelocity)).OrderBy(angolo => angolo).ToArray();
        FieldInfo fineVita = typeof(Proiettile).GetField("tempoFineVita",
            BindingFlags.Instance | BindingFlags.NonPublic);
        for (int i = 0; i < chicchi.Length; i++)
        {
            Assert.That(angoli[i], Is.EqualTo(-24f + i * 12f).Within(0.1f));
            Assert.That(chicchi[i].transform.Find("GraficaProiettile").GetComponent<SpriteRenderer>().sprite.name,
                Is.EqualTo("ChiccoMais"));
            float distanza = ((float)fineVita.GetValue(chicchi[i]) - Time.time) *
                chicchi[i].GetComponent<Rigidbody2D>().linearVelocity.magnitude;
            Assert.That(distanza, Is.EqualTo(5.5f).Within(0.05f));
            GameplayObjectPool.RilasciaODistruggi(chicchi[i].gameObject);
        }

        Premi(shop, "Equipaggia_SparaPatate");
        Assert.That(attacca.Invoke(contadino, new object[] { Vector2.right }), Is.EqualTo(true));
        Assert.That(contadino.UltimoNumeroProiettiliCreati, Is.EqualTo(1));
        patata = UnityEngine.Object.FindFirstObjectByType<Proiettile>();
        Assert.That(patata.transform.Find("GraficaProiettile").GetComponent<SpriteRenderer>().sprite.name,
            Is.Not.EqualTo("ChiccoMais"));
        Assert.That((float)fineVita.GetValue(patata) - Time.time, Is.GreaterThan(1f));
        GameplayObjectPool.RilasciaODistruggi(patata.gameObject);

        Premi(shop, "Equipaggia_SparaMais");
        Assert.That(manager.monete, Is.EqualTo(saldoPrimaMais - 9));
        contadino.AttivaTriploSparo();
        Assert.That(attacca.Invoke(contadino, new object[] { Vector2.right }), Is.EqualTo(true));
        Assert.That(contadino.UltimoNumeroProiettiliCreati, Is.EqualTo(7));
        foreach (Proiettile colpo in UnityEngine.Object.FindObjectsByType<Proiettile>(FindObjectsSortMode.None))
            GameplayObjectPool.RilasciaODistruggi(colpo.gameObject);
        MobileVisualCapture.Salva("bottega-spara-mais-pc", 1600, 900);

        manager.ContinuaConOndataSuccessiva();
        yield return AttendiShopDopoOndata(manager, 7);
        Assert.That(
            cambiStato.Count(x => x == StatoPartita.Transizione),
            Is.EqualTo(3),
            "Dopo le ondate 5 e 6 la run deve ripartire da sola."
        );
        Assert.That(spawner.OttieniAnteprima(4).Elite, Is.True);
        Assert.That(spawner.OttieniAnteprima(9).Boss, Is.True);

        manager.StatoPartitaCambiato -= cambiStato.Add;
        manager.GameOverGiocatore();
        yield return null;
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator RipristinaAmbientePlayMode()
    {
        if (Application.isPlaying)
        {
            yield return new ExitPlayMode();
        }

        string radiceTemporanea =
            SaveService.RadicePlayModePerTestAttiva;
        SaveService.RimuoviRadicePlayModePerTest();
        if (!string.IsNullOrWhiteSpace(radiceTemporanea) &&
            Directory.Exists(radiceTemporanea))
        {
            Directory.Delete(radiceTemporanea, true);
        }
        cartellaPlayMode = null;
    }

    private static void VerificaScenaMenu()
    {
        EseguiConScena(PercorsoMenu, scena =>
        {
            MenuInizialeController controller =
                TrovaComponente<MenuInizialeController>(scena);

            Assert.That(
                controller,
                Is.Not.Null,
                "La scena menu deve contenere MenuInizialeController."
            );
            Assert.That(
                typeof(MenuInizialeController).GetMethod("AvviaPartita"),
                Is.Not.Null
            );
        });
    }

    private static void VerificaScenaGameplay()
    {
        EseguiConScena(PercorsoGameplay, scena =>
        {
            GameManager manager = TrovaComponente<GameManager>(scena);
            EnemySpawner spawner = TrovaComponente<EnemySpawner>(scena);
            PlayerHealth contadino = TrovaComponente<PlayerHealth>(scena);

            Assert.That(manager, Is.Not.Null);
            Assert.That(spawner, Is.Not.Null);
            Assert.That(
                contadino,
                Is.Not.Null,
                "La scena gameplay deve contenere il contadino."
            );
            Assert.That(
                contadino.CompareTag("Player"),
                Is.True,
                "Il contadino deve mantenere il tag Player."
            );
            Assert.That(
                typeof(GameManager).GetMethod("GameOverGiocatore"),
                Is.Not.Null
            );
            Assert.That(
                typeof(GameManager).GetMethod("TornaAlMenuPrincipale"),
                Is.Not.Null
            );
        });
    }

    private static void EseguiConScena(
        string percorso,
        Action<Scene> verifica
    )
    {
        Scene scena = SceneManager.GetSceneByPath(percorso);
        bool apertaDalTest = !scena.IsValid() || !scena.isLoaded;

        if (apertaDalTest)
        {
            scena = EditorSceneManager.OpenScene(
                percorso,
                OpenSceneMode.Additive
            );
        }

        try
        {
            verifica(scena);
        }
        finally
        {
            if (apertaDalTest && scena.IsValid() && scena.isLoaded)
            {
                EditorSceneManager.CloseScene(scena, true);
            }
        }
    }

    private static T TrovaComponente<T>(Scene scena)
        where T : Component
    {
        foreach (GameObject radice in scena.GetRootGameObjects())
        {
            T componente = radice.GetComponentInChildren<T>(true);
            if (componente != null)
            {
                return componente;
            }
        }

        return null;
    }

    private static string NormalizzaPercorso(string percorso)
    {
        return percorso.Replace('\\', '/');
    }

    private static IEnumerator AttendiScena(string nomeScena)
    {
        const float timeout = 10f;
        float inizio = Time.realtimeSinceStartup;

        while (SceneManager.GetActiveScene().name != nomeScena &&
               Time.realtimeSinceStartup - inizio < timeout)
        {
            yield return null;
        }

        Assert.That(
            SceneManager.GetActiveScene().name,
            Is.EqualTo(nomeScena),
            "Timeout durante il caricamento della scena " + nomeScena + "."
        );
    }

    private static IEnumerator AttendiCondizione(
        Func<bool> condizione,
        string descrizione
    )
    {
        const float timeout = 10f;
        float inizio = Time.realtimeSinceStartup;
        while (!condizione() &&
               Time.realtimeSinceStartup - inizio < timeout)
        {
            yield return null;
        }

        Assert.That(
            condizione(),
            Is.True,
            "Timeout durante " + descrizione + "."
        );
    }

    private static IEnumerator AttendiDifficoltaApplicata(
        EnemySpawner spawner
    )
    {
        const float timeout = 10f;
        float inizio = Time.realtimeSinceStartup;
        while (spawner != null &&
               !spawner.DifficoltaApplicata &&
               Time.realtimeSinceStartup - inizio < timeout)
        {
            yield return null;
        }

        Assert.That(spawner, Is.Not.Null);
        Assert.That(
            spawner.DifficoltaApplicata,
            Is.True,
            "Timeout durante l'applicazione della difficolta."
        );
    }

    private static EnemyAI CreaBersaglio(GameObject prefab, Vector3 posizione)
    {
        EnemyAI volpe = UnityEngine.Object.Instantiate(prefab, posizione, Quaternion.identity)
            .GetComponent<EnemyAI>();
        volpe.InizializzaVariante(TipoVolpe.Comune, 8, 0, false);
        volpe.ImpostaControlloEsterno(true);
        return volpe;
    }

    private static void Premi(ShopInterOndata shop, string nome)
    {
        Button pulsante = shop.GetComponentsInChildren<Button>()
            .First(p => p.name == nome && p.IsInteractable());
        pulsante.onClick.Invoke();
    }

    private static IEnumerator AttendiShopDopoOndata(
        GameManager manager,
        int ondaCompletata
    )
    {
        const float timeout = 10f;
        float inizio = Time.realtimeSinceStartup;
        while (manager != null &&
               (manager.OndateCompletate < ondaCompletata ||
                manager.StatoCorrente != StatoPartita.Intervallo) &&
               Time.realtimeSinceStartup - inizio < timeout)
        {
            yield return null;
        }

        Assert.That(manager, Is.Not.Null);
        Assert.That(
            manager.OndateCompletate,
            Is.GreaterThanOrEqualTo(ondaCompletata),
            "Timeout in attesa dell'ondata " + ondaCompletata + "."
        );
        Assert.That(
            manager.StatoCorrente,
            Is.EqualTo(StatoPartita.Intervallo),
            "Lo shop non si e aperto dopo l'ondata " +
            ondaCompletata + "."
        );
    }

    private static Wave[] CreaOndateIstantanee(int quantita)
    {
        Wave[] risultato = new Wave[Mathf.Max(1, quantita)];
        for (int i = 0; i < risultato.Length; i++)
        {
            risultato[i] = new Wave
            {
                nomeOndata = "Test " + (i + 1),
                numeroNemici = 0,
                sequenzaVolpi = Array.Empty<TipoVolpe>(),
                intervalloTraNemici = 0.05f,
                dimensioneMassimaGruppo = 1,
                intervalloTraGruppi = 0.05f,
                numeroMaialiniBonus = 0
            };
        }
        return risultato;
    }

    private static void ImpostaCampoPrivato(
        object destinazione,
        string nomeCampo,
        object valore
    )
    {
        FieldInfo campo = destinazione.GetType().GetField(
            nomeCampo,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        Assert.That(campo, Is.Not.Null, "Campo non trovato: " + nomeCampo);
        campo.SetValue(destinazione, valore);
    }
}
