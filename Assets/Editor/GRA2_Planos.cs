// Monta los modulos del juego y saca sus planos.
//
// Una sola luz y un solo etalonaje para los cuatro, que es la regla que hace
// que piezas dispares parezcan el mismo sitio. La receta salio del plano de
// prueba del criopod y esta escrita en docs/02-direccion-visual.md del
// repositorio del juego. Si se toca algo aqui, se rehacen los cuatro.
//
// Esto vive en el proyecto y no en una llamada suelta a proposito: el perfil de
// posproceso del criopod se habia quedado sin guardar en disco, asi que la
// receta validada no existia en ninguna parte. Aqui queda en control de
// versiones y se puede repetir.
//
//   GRA2 > Montar los cuatro modulos
//   GRA2 > Renderizar los planos
//   GRA2 > Montar y renderizar

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GRA2_Extensiones
{
    public static void Apoyar2(this GameObject go, float x, float z, float y = 0f)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        go.transform.position += new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
    }
}

public static class GRA2_Planos
{
    const string MEGA = "Assets/Kits/Quaternius/MegaKit/FBX (Unity)/";
    const string ESS  = "Assets/Kits/Quaternius/EssentialsKit/FBX (Unity)/";
    const string ESC  = "Assets/Escenas/";
    const string PERFIL = ESC + "Post_GRA2.asset";

    // Casco
    const string SUELO   = MEGA + "Platforms/Platform_Simple2.fbx";
    const string TECHO   = MEGA + "Platforms/Platform_Metal2.fbx";
    const string M_IZQ   = MEGA + "Walls/WallAstra_Straight_Divided.fbx";
    const string M_DER   = MEGA + "Walls/WallAstra_Straight.fbx";
    const string M_PLANO = MEGA + "Walls/WallAstra_Straight_Flat.fbx";
    const string M_VENT  = MEGA + "Walls/WallAstra_Straight_Window.fbx";
    const string VENTANA = MEGA + "Walls/WallWindow_Straight.fbx";
    const string ZOCALO  = MEGA + "Walls/BottomMetal_Straight.fbx";
    const string CABLES  = MEGA + "Walls/TopCables_Straight_Hanging.fbx";
    const string VANO    = MEGA + "Platforms/Door_Frame_SquareTall.fbx";
    const string COLUMNA = MEGA + "Columns/Column_Pipes.fbx";
    const string PANEL   = MEGA + "Props/Prop_Light_Wide.fbx";

    // Objetos con los que se interactua
    const string COMPUTER = MEGA + "Props/Prop_Computer.fbx";
    const string ACCESO   = MEGA + "Props/Prop_AccessPoint.fbx";
    const string MESA_M   = ESS + "Prop_Desk_Medium.fbx";
    const string MESA_L   = ESS + "Prop_Desk_L.fbx";
    const string TAZA     = ESS + "Prop_Mug.fbx";
    const string SONDA    = ESS + "Prop_SatelliteDish.fbx";
    const string ARCON    = ESS + "Prop_Chest.fbx";
    const string BIDON    = ESS + "Prop_Barrel2_Open.fbx";
    const string TAQUILLA = ESS + "Prop_Locker.fbx";
    const string CAJA     = ESS + "Prop_Crate.fbx";          // la de lona es azul saturada: fuera de paleta
    const string CAJON    = ESS + "Prop_Crate_Large.fbx";
    const string ESTANTE  = ESS + "Prop_Shelves_WideTall.fbx";
    const string SILLA    = ESS + "Prop_Chair.fbx";

    // --- utilidades ---

    static GameObject Poner(string ruta, string nombre, Vector3 pos, float giroY, Transform padre)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null) { Debug.LogError("No esta el asset: " + ruta); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, giroY, 0);
        return go;
    }

    public static Bounds Caja(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    // Deja un objeto apoyado encima de otro. Las alturas se miden, no se
    // adivinan: los pivotes del kit no estan donde uno esperaria.
    static void Encima(GameObject obj, GameObject soporte, float dx, float dz)
    {
        var s = Caja(soporte);
        var o = Caja(obj);
        float subir = s.max.y - o.min.y;
        obj.transform.position += new Vector3(s.center.x - o.center.x + dx, subir, s.center.z - o.center.z + dz);
    }

    // Escala y apoya midiendo, no a ojo. Los dos kits no comparten escala: el
    // plato de la antena mide 5,79 de alto y el arcon 1,84 de ancho, asi que
    // puestos tal cual uno es una antena de verdad y el otro un contenedor.
    static void Escalar(GameObject go, float s) { go.transform.localScale = Vector3.one * s; }

    // Deja el objeto con su caja apoyada en y, centrada en (x,z).
    static void Apoyar(GameObject go, float x, float z, float y = 0f)
    {
        var b = Caja(go);
        go.transform.position += new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
    }

    public static Light Luz(string nombre, LightType tipo, Vector3 pos, Vector3 giro, Color color,
                     float intensidad, float rango, float angulo, bool sombras, Transform padre)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(giro);
        var l = go.AddComponent<Light>();
        l.type = tipo; l.color = color; l.intensity = intensidad;
        l.range = rango; l.spotAngle = angulo;
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    // --- posproceso ---
    //
    // El tonemapping no es acabado, es requisito: sin el, URP recorta a color
    // plano todo valor por encima de 1 y la imagen no tiene tonos intermedios.

    public static VolumeProfile Perfil()
    {
        var antiguo = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PERFIL);
        if (antiguo != null) AssetDatabase.DeleteAsset(PERFIL);

        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, PERFIL);

        var tm = perfil.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);

        var ca = perfil.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.32f);    // sube el conjunto; el suelo lo sube el ambiente, no esto
        ca.contrast.Override(16f);
        ca.saturation.Override(-6f);

        var bl = perfil.Add<Bloom>(true);
        bl.threshold.Override(1.05f);   // solo emisivos
        bl.intensity.Override(0.55f);
        bl.scatter.Override(0.68f);

        var vi = perfil.Add<Vignette>(true);
        vi.intensity.Override(0.20f);   // 0.38 hundia justo las esquinas donde van los rotulos
        vi.smoothness.Override(0.45f);

        var fg = perfil.Add<FilmGrain>(true);
        fg.type.Override(FilmGrainLookup.Medium1);
        fg.intensity.Override(0.16f);
        fg.response.Override(0.8f);

        var ab = perfil.Add<ChromaticAberration>(true);
        ab.intensity.Override(0.07f);

        var df = perfil.Add<DepthOfField>(true);
        df.mode.Override(DepthOfFieldMode.Gaussian);
        df.gaussianStart.Override(13f);
        df.gaussianEnd.Override(26f);

        foreach (var c in perfil.components)
        {
            c.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, perfil);
        }
        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();
        return perfil;
    }

    // --- el casco, igual en los cuatro modulos: es la misma nave ---

    static Transform Casco(string ventanaDerecha, string ventanaIzquierda, int celdaVentana)
    {
        var raiz = new GameObject("Modulo").transform;
        for (int z = 0; z <= 8; z += 4)
            foreach (int x in new[] { 0, 4 })
            {
                Poner(SUELO, "Suelo_" + x + "_" + z, new Vector3(x, 0, z), 0, raiz);
                // 180 sobre X, no sobre Y: un plano horizontal girado sobre su
                // eje vertical sigue mirando hacia arriba, y desde dentro se ve
                // su cara trasera, que no se dibuja. El techo llevaba desde el
                // principio sin existir, y el tercio superior negro de los
                // planos era la nada. Los plafones iluminaban un agujero.
                Poner(TECHO, "Techo_" + x + "_" + z, new Vector3(x, 3, z), 0, raiz)
                    .transform.rotation = Quaternion.Euler(180f, 0f, 0f);
            }
        for (int z = 0; z <= 8; z += 4)
        {
            bool vi = ventanaIzquierda != null && z == celdaVentana, vd = ventanaDerecha != null && z == celdaVentana;
            Poner(vi ? VENTANA : M_IZQ, vi ? ventanaIzquierda : "MuroIzq_" + z, new Vector3(0, 0, z), 180, raiz);
            Poner(vd ? M_VENT : M_DER, vd ? ventanaDerecha : "MuroDer_" + z, new Vector3(4, 0, z), 0, raiz);
            Poner(ZOCALO, "ZocIzq_" + z, new Vector3(0, 0, z), 180, raiz);
            Poner(ZOCALO, "ZocDer_" + z, new Vector3(4, 0, z), 0, raiz);
        }
        Poner(M_PLANO, "MuroTrasero0", new Vector3(0, 0, 0), 90, raiz);
        Poner(M_PLANO, "MuroTrasero1", new Vector3(4, 0, 0), 90, raiz);
        Poner(M_IZQ, "MuroFondo", new Vector3(0, 0, 8), -90, raiz);

        // El pasillo que sigue tras el vano. Sin espacio construido e iluminado
        // detras, un vano es un agujero negro.
        foreach (int z in new[] { 12, 16 })
        {
            Poner(SUELO, "SueloMas_" + z, new Vector3(4, 0, z), 0, raiz);
            Poner(TECHO, "TechoMas_" + z, new Vector3(4, 3, z), 0, raiz)
                .transform.rotation = Quaternion.Euler(180f, 0f, 0f);
            Poner(M_IZQ, "MuroMasIzq_" + z, new Vector3(4, 0, z), 180, raiz);
            Poner(M_DER, "MuroMasDer_" + z, new Vector3(4, 0, z), 0, raiz);
        }
        Poner(M_IZQ, "MuroMasFondo", new Vector3(4, 0, 16), -90, raiz);
        Poner(VANO, "VanoFondo", new Vector3(4, 0, 10), 0, raiz);
        Poner(CABLES, "Cables", new Vector3(0, 0, 4), 180, raiz);
        Poner(COLUMNA, "Columna", new Vector3(-1.1f, 0, 7), 0, raiz);
        Poner(PANEL, "PanelPared", new Vector3(-1.45f, 2.3f, 6), 0, raiz);
        return raiz;
    }

    // --- luz: la del criopod, medida de su escena ---

    static void Luces(Vector3 claveEn, Vector3 claveGiro, bool alarma)
    {
        var raiz = new GameObject("Luces").transform;
        Luz("Clave_Fria", LightType.Spot, claveEn, claveGiro,
            new Color(0.38f, 0.80f, 0.92f), 5.6f, 13f, 66f, true, raiz);
        Luz("Luz_Vano", LightType.Spot, new Vector3(4, 2.2f, 13), new Vector3(14, 180, 0),
            new Color(0.60f, 0.80f, 0.95f), 20f, 16f, 95f, true, raiz);
        Luz("Relleno", LightType.Directional, Vector3.zero, new Vector3(50, -160, 0),
            new Color(0.20f, 0.26f, 0.38f), 1.10f, 10f, 30f, false, raiz);
        Luz("Contra", LightType.Directional, Vector3.zero, new Vector3(35, 25, 0),
            new Color(0.16f, 0.21f, 0.33f), 0.50f, 10f, 30f, false, raiz);
        Luz("Luz_Umbral", LightType.Point, new Vector3(4, 1.5f, 10.9f), Vector3.zero,
            new Color(0.58f, 0.80f, 0.96f), 5f, 6.5f, 30f, false, raiz);
        if (alarma)
            Luz("Alarma_Ambar", LightType.Point, new Vector3(-1.2f, 2.35f, 6), Vector3.zero,
                new Color(0.96f, 0.60f, 0.14f), 1.1f, 4.2f, 30f, false, raiz);

        // Plafones. El tercio de arriba del cuadro salia negro: el techo esta
        // construido, pero ninguna luz le daba. Y un pasillo sin ninguna luz a
        // la vista no se lee como un pasillo, se lee como un error.
        foreach (int z in new[] { 0, 4, 8, 12, 16 })
            Luz("Plafon_" + z, LightType.Point, new Vector3(z > 8 ? 4f : 2f, 2.86f, z),
                Vector3.zero, new Color(0.62f, 0.78f, 0.94f), 1.6f, 5.2f, 30f, false, raiz);
    }

    // Lo mas brillante del cuadro tiene que ser aquello a lo que quieres que
    // mire el participante. Esto es esa luz: estrecha, sobre el objeto que
    // abre las preguntas.
    public static void Atencion(Vector3 sobre, float intensidad = 14f)
    {
        var raiz = GameObject.Find("Luces").transform;
        var go = new GameObject("Atencion");
        go.transform.SetParent(raiz, false);
        go.transform.position = sobre + new Vector3(-0.3f, 2.1f, -1.1f);
        go.transform.LookAt(sobre);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.color = new Color(0.52f, 0.84f, 0.95f);
        l.intensity = intensidad; l.range = 7f; l.spotAngle = 44f; l.innerSpotAngle = 12f;
        l.shadows = LightShadows.Soft;
    }

    public static void Camara(Vector3 pos, Vector3 giro)
    {
        var go = new GameObject("Camara");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(giro);
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 48f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.025f, 0.035f, 0.055f, 1f);
        c.nearClipPlane = 0.08f;
        var d = c.GetUniversalAdditionalCameraData();
        d.renderPostProcessing = true;
        d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        d.antialiasingQuality = AntialiasingQuality.High;
        go.tag = "MainCamera";
    }

    public static void PostProceso(VolumeProfile perfil)
    {
        var go = new GameObject("PostProceso");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 1;
        v.sharedProfile = perfil;
    }

    // --- los modulos ---

    // Medidas reales del kit, tomadas de la escena y no a ojo:
    //   Mesa 2.84 x 0.94   Silla 1.64 alto   Taquilla 0.98 x 2.67
    //   Arcon 1.84 x 1.47  Antena 5.79 alto  Taza 0.18   Ordenador 1.59 alto
    //   AccessPoint: su geometria esta 1.11 por encima del pivote
    // El modulo va de x -2.2 (muro izquierdo) a x 6.25 (muro derecho).

    // Medidas reales del kit, tomadas de la escena y no a ojo:
    //   Mesa 2.84 x 0.94   Silla 1.64 alto   Taquilla 0.98 x 2.67
    //   Arcon 1.84 x 1.47  Antena 5.79 alto  Taza 0.18   Ordenador 1.59 alto
    //   AccessPoint: su geometria esta 1.11 por encima del pivote
    // El modulo va de x -2.2 (muro izquierdo) a x 6.25 (muro derecho). Nada
    // interactuable por delante de z = 4.5: mas cerca tapa el resto del cuadro.

    static void Modulo1_Criogenizacion(Transform raiz)
    {
        // El terminal de registro: la torre del kit, en el suelo, bien a la vista.
        Poner(COMPUTER, "terminal", Vector3.zero, 18, raiz).Apoyar2(1.0f, 5.4f);
        Poner(MESA_M, "mesa1", Vector3.zero, -6, raiz).Apoyar2(3.9f, 6.9f);
        Poner(ACCESO, "diario1", Vector3.zero, 0, raiz).Apoyar2(5.95f, 8.2f, 1.35f);
        Poner(BIDON, "Bidon", Vector3.zero, 15, raiz).Apoyar2(-1.3f, 4.4f);
    }

    static void Modulo2_SalaComun(Transform raiz)
    {
        Poner(ESTANTE, "Estanteria", Vector3.zero, 90, raiz).Apoyar2(-1.85f, 7.6f);

        var mesa = Poner(MESA_M, "Mesa", Vector3.zero, 0, raiz);
        Apoyar(mesa, 1.9f, 6.0f);

        // Los tres efectos personales. Siluetas muy distintas entre si, que es
        // el requisito: el participante elige entre ellos de un vistazo.
        var taza = Poner(TAZA, "taza", Vector3.zero, 18, raiz);
        Encima(taza, mesa, -1.0f, -0.12f);

        var sonda = Poner(SONDA, "maqueta", Vector3.zero, -25, raiz);
        Escalar(sonda, 0.11f);                  // de antena de verdad a maqueta
        Encima(sonda, mesa, 0.2f, 0f);

        var arcon = Poner(ARCON, "arcon", Vector3.zero, 14, raiz);
        Escalar(arcon, 0.62f);
        Apoyar(arcon, 4.3f, 6.6f);              // en el suelo: encima no cabe

        Poner(ACCESO, "diario2", Vector3.zero, 0, raiz).Apoyar2(5.95f, 8.4f, 1.35f);
    }

    static void Modulo3_Laboratorio(Transform raiz)
    {
        var banco = Poner(MESA_L, "banco", Vector3.zero, 0, raiz);
        Apoyar(banco, 1.3f, 6.6f);
        var pieza = Poner(COMPUTER, "Instrumental", Vector3.zero, -12, raiz);
        Escalar(pieza, 0.42f);
        Encima(pieza, banco, 0.35f, 0.25f);

        Poner(BIDON, "muestras", Vector3.zero, 22, raiz).Apoyar2(4.2f, 5.9f);
        Poner(ACCESO, "diario3", Vector3.zero, 0, raiz).Apoyar2(5.95f, 8.4f, 1.35f);
        Poner(ESTANTE, "Estanteria", Vector3.zero, 90, raiz).Apoyar2(-1.85f, 8.2f);
    }

    static void Modulo4_Camarote(Transform raiz)
    {
        Poner(TAQUILLA, "taquilla", Vector3.zero, 90, raiz).Apoyar2(5.9f, 7.2f);

        // El ordenador del kit mide 1.59 de alto: es una torre, no un portatil.
        // Va en el suelo y se lee como terminal, igual que en el modulo 1.
        Poner(COMPUTER, "registro_turnos", Vector3.zero, 24, raiz).Apoyar2(-0.4f, 6.2f);

        var caja = Poner(CAJA, "pertenencias", Vector3.zero, -22, raiz);
        Apoyar(caja, 2.6f, 6.8f);
        var caja2 = Poner(CAJA, "Pertenencias_2", Vector3.zero, 8, raiz);
        Escalar(caja2, 0.8f);
        Apoyar(caja2, 3.5f, 7.8f);

        Poner(ACCESO, "puerta4", Vector3.zero, 0, raiz).Apoyar2(5.95f, 9.4f, 1.35f);  // la salida es un terminal
    }

    // --- montaje ---

    public struct Plano
    {
        public string escena, png;
        public Vector3 camPos, camGiro, clavePos, claveGiro, atencion;
        public string ventanaDer, ventanaIzq, puertaId;
        public int celdaVentana;
        public bool alarma;
        public System.Action<Transform> contenido;
    }

    public static Plano[] Planos()
    {
        return new[]
        {
            new Plano {
                escena = "01_criogenizacion", png = "criogenizacion.png",
                camPos = new Vector3(1.45f, 1.36f, 0.6f), camGiro = new Vector3(2.5f, 5f, 0),
                clavePos = new Vector3(2.2f, 2.65f, 2.2f), claveGiro = new Vector3(46f, -8f, 0),
                atencion = new Vector3(1.0f, 1.0f, 5.4f),
                ventanaDer = null, ventanaIzq = null, alarma = true, puertaId = "puerta1",
                contenido = Modulo1_Criogenizacion },
            new Plano {
                escena = "02_sala_comun", png = "sala_comun.png",
                camPos = new Vector3(1.45f, 1.62f, 0.6f), camGiro = new Vector3(3f, 6f, 0),
                clavePos = new Vector3(2.4f, 2.7f, 2.4f), claveGiro = new Vector3(42f, -4f, 0),
                atencion = new Vector3(2.3f, 1.0f, 5.6f),
                ventanaDer = "ventana2", ventanaIzq = null, alarma = false, puertaId = "puerta2",
                contenido = Modulo2_SalaComun },
            new Plano {
                escena = "03_laboratorio", png = "laboratorio.png",
                camPos = new Vector3(1.6f, 1.62f, 0.8f), camGiro = new Vector3(3f, 9f, 0),
                clavePos = new Vector3(2.0f, 2.7f, 3.2f), claveGiro = new Vector3(45f, 2f, 0),
                atencion = new Vector3(1.5f, 1.0f, 6.3f),
                ventanaDer = null, ventanaIzq = null, alarma = false, puertaId = "puerta3",
                contenido = Modulo3_Laboratorio },
            new Plano {
                escena = "04_camarote", png = "camarote.png",
                camPos = new Vector3(1.5f, 1.6f, 0.7f), camGiro = new Vector3(2.5f, 10f, 0),
                clavePos = new Vector3(5.6f, 2.7f, 3.0f), claveGiro = new Vector3(44f, 14f, 0),
                atencion = new Vector3(5.6f, 1.4f, 7.0f),
                ventanaDer = null, ventanaIzq = "capsulas4", celdaVentana = 8, alarma = false, puertaId = null,
                contenido = Modulo4_Camarote },
        };
    }

    [MenuItem("GRA2/Montar los cuatro modulos")]
    public static void Montar()
    {
        var perfil = Perfil();
        foreach (var p in Planos())
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = Casco(p.ventanaDer, p.ventanaIzq, p.celdaVentana == 0 ? 4 : p.celdaVentana);
            p.contenido(raiz);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.225f, 0.265f, 0.335f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.008f;   // 0.028 se comia el plano entero
            RenderSettings.fogColor = new Color(0.04f, 0.055f, 0.08f);
            Luces(p.clavePos, p.claveGiro, p.alarma);
            Atencion(p.atencion);
            Camara(p.camPos, p.camGiro);
            PostProceso(perfil);
            var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(escena, ESC + p.escena + ".unity");
            Debug.Log("Montado " + p.escena);
        }
        AssetDatabase.Refresh();
    }

    public static string CarpetaSalida()
    {
        var assets = new DirectoryInfo(Application.dataPath);           // .../GRA2/Assets
        var casa = assets.Parent.Parent.Parent.FullName;                 // /Users/<usuario>
        var ruta = Path.Combine(casa, "GRATest", "assets", "render");
        Directory.CreateDirectory(ruta);
        return ruta;
    }

    // Render a una ruta y un tamaño cualesquiera, sin escribir en consola.
    //
    // Lo usa la secuencia de recorrido, que saca cientos de fotogramas: a
    // 1920x1080 serian gigabytes de intermedios y un log por cada uno. El
    // video se encoda despues desde esos fotogramas y se borran.
    public static void RenderA(string rutaCompleta, int ancho, int alto)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("Sin camara para " + rutaCompleta); return; }
        var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        var antes = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        var activa = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
        tex.Apply();
        RenderTexture.active = activa;
        cam.targetTexture = antes;
        Directory.CreateDirectory(Path.GetDirectoryName(rutaCompleta));
        File.WriteAllBytes(rutaCompleta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
    }

    public static void Render(string png)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("Sin camara en " + png); return; }
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        var antes = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        var activa = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = activa;
        cam.targetTexture = antes;
        var ruta = Path.Combine(CarpetaSalida(), png);
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
        Debug.Log("Render en " + ruta);
    }

    // Donde cae cada objeto dentro del plano, en coordenadas de 0 a 1.
    //
    // Esto es lo que permite que el participante pulse sobre el objeto en la
    // imagen en vez de sobre una lista. Lo calcula la camara que ha hecho el
    // render, asi que el punto cae exactamente donde esta la cosa; a ojo seria
    // falso en cuanto se moviese un prop.
    [MenuItem("GRA2/Exportar los puntos interactuables")]
    public static void ExportarPuntos()
    {
        var texto = new System.Text.StringBuilder();
        texto.Append("{\n  \"nota\": \"Generado por GRA2_Planos.ExportarPuntos. No editar a mano.\",\n  \"salas\": {\n");
        var planos = Planos();
        for (int i = 0; i < planos.Length; i++)
        {
            var p = planos[i];
            EditorSceneManager.OpenScene(ESC + p.escena + ".unity");
            var cam = Camera.main;
            texto.Append("    \"" + p.escena + "\": {\n");
            var raiz = GameObject.Find("Modulo").transform;
            var lineas = new System.Collections.Generic.List<string>();
            foreach (Transform h in raiz)
            {
                // Solo los que llevan por nombre un id del guion: los del casco
                // empiezan por mayuscula y no son interactuables.
                if (h.name.Length == 0 || char.IsUpper(h.name[0])) continue;
                var l = Punto(cam, h.gameObject, h.name, NombreCerca(p.png, h.name));
                if (l != null) lineas.Add(l);
            }
            var vano = raiz.Find("VanoFondo");
            if (vano != null && p.puertaId != null) {
                var lp = Punto(cam, vano.gameObject, p.puertaId, NombreCerca(p.png, p.puertaId));
                if (lp != null) lineas.Add(lp);
            }
            texto.Append(string.Join(",\n", lineas));
            texto.Append("\n    }" + (i < planos.Length - 1 ? "," : "") + "\n");
        }
        texto.Append("  }\n}\n");
        var ruta = Path.Combine(CarpetaSalida(), "..", "..", "src", "escenas", "puntos.json");
        ruta = Path.GetFullPath(ruta);
        File.WriteAllText(ruta, texto.ToString());
        Debug.Log("Puntos en " + ruta);
    }

    // Punto de un objeto dentro del plano, en coordenadas de 0 a 1.
    //
    // No vale con proyectar el centro: un muro con ventana tiene el centro
    // fuera de cuadro y el punto acababa pegado al borde, con el rotulo medio
    // cortado. Se proyectan las ocho esquinas de la caja, se recorta contra el
    // cuadro y el punto es el centro de lo que queda dentro.
    public static string Punto(Camera cam, GameObject go, string id, string cerca,
                               bool avisar = true)
    {
        var b = Caja(go);
        float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
        bool alguno = false;
        for (int i = 0; i < 8; i++)
        {
            var esquina = new Vector3(
                (i & 1) == 0 ? b.min.x : b.max.x,
                (i & 2) == 0 ? b.min.y : b.max.y,
                (i & 4) == 0 ? b.min.z : b.max.z);
            var v = cam.WorldToViewportPoint(esquina);
            if (v.z <= 0) continue;                       // detras de la camara
            alguno = true;
            x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x);
            y0 = Mathf.Min(y0, 1f - v.y); y1 = Mathf.Max(y1, 1f - v.y);
        }
        if (!alguno) { if (avisar) Debug.LogWarning("Fuera de cuadro: " + id); return null; }

        float vx0 = Mathf.Max(0f, x0), vx1 = Mathf.Min(1f, x1);
        float vy0 = Mathf.Max(0f, y0), vy1 = Mathf.Min(1f, y1);
        if (vx1 <= vx0 || vy1 <= vy0) { if (avisar) Debug.LogWarning("No se ve en el plano: " + id); return null; }

        float cx = (vx0 + vx1) / 2f, cy = (vy0 + vy1) / 2f;
        float ancho = Mathf.Clamp(vx1 - vx0, 0.04f, 0.5f);
        float alto = Mathf.Clamp(vy1 - vy0, 0.04f, 0.5f);
        // Margen para que el rotulo no nazca pegado al borde del marco
        cx = Mathf.Clamp(cx, 0.07f, 0.93f);
        cy = Mathf.Clamp(cy, 0.08f, 0.90f);
        // "pasos" son los fotogramas del recorrido hasta el objeto, en orden.
        // El juego los pasa durante el viaje; si faltan, se queda el
        // acercamiento por CSS de siempre y no se rompe nada.
        var pasos = string.Join(", ", System.Array.ConvertAll(PASOS,
            t => $"\"assets/render/{Servida(NombrePaso(cerca, t))}\""));
        return $"      \"{id}\": {{ \"x\": {cx:F4}, \"y\": {cy:F4}, \"ancho\": {ancho:F4}, \"alto\": {alto:F4}, \"cerca\": \"assets/render/{Servida(cerca)}\", \"pasos\": [{pasos}] }}";
    }

    // --- Planos cortos: a donde se llega al acercarse a un objeto ---
    //
    // El participante pulsa un objeto y se desplaza hasta el. Para que haya a
    // donde ir hace falta una segunda imagen de cada objeto, tomada desde
    // cerca. La camara viaja en linea recta desde donde estaba, a la altura de
    // los ojos, y se detiene a la distancia que encuadra el objeto.
    public static void RenderCerca(Plano p, Camera cam, Transform raiz, Transform vanoExplicito = null)
    {
        var origen = cam.transform.position;
        foreach (Transform h in raiz)
        {
            if (h.name.Length == 0 || char.IsUpper(h.name[0])) continue;
            Acercar(p, cam, origen, h.gameObject, h.name);
        }
        var vano = vanoExplicito != null ? vanoExplicito : raiz.Find("VanoFondo");
        if (vano != null && p.puertaId != null) Acercar(p, cam, origen, vano.gameObject, p.puertaId);
        cam.transform.position = origen;
        cam.transform.rotation = Quaternion.Euler(p.camGiro);
    }

    // Donde se planta la camara para mirar un objeto de cerca. Lo usa tanto el
    // primer plano como los fotogramas de la puerta abriendose, para que los
    // segundos encajen con el primero y no haya salto al pasar de uno a otro.
    public static Vector3 PosicionCerca(Camera cam, Vector3 origen, GameObject go,
                                        out Vector3 destino, out Vector3 dir, out float d)
    {
        var b = Caja(go);
        destino = b.center;
        // Distancia a la que el objeto llena casi el alto del cuadro.
        //
        // Estaba en 1.9 y Jorge lo dijo al jugarlo: "da la sensacion de que no
        // se acerca lo suficiente". Era cierto; con 1.9 el objeto ocupaba algo
        // mas de media pantalla y parecia que uno se quedaba a medio camino.
        // Con 1.3 se planta delante de la cosa, que es lo que uno hace cuando
        // va a mirar algo de cerca.
        //
        // El minimo baja de 1.35 a 1.0 por lo mismo, pero no mas: por debajo
        // la camara empieza a meterse dentro de los objetos pequeños.
        float tam = Mathf.Max(b.size.x, b.size.y, b.size.z);
        d = Mathf.Max(1.0f, (tam * 0.5f) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.3f);
        dir = destino - origen; dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        dir.Normalize();
        var pos = destino - dir * d;
        pos.y = Mathf.Clamp(destino.y + 0.35f, 1.1f, 2.0f);
        return pos;
    }

    public static GameObject LuzCerca(Camera cam, Vector3 destino, Vector3 dir, float d, float intensidad)
    {
        return LuzInspeccion(cam, destino, dir, d, intensidad);
    }

    static void Acercar(Plano p, Camera cam, Vector3 origen, GameObject go, string id)
    {
        var pos = PosicionCerca(cam, origen, go, out var destino, out var dir, out var d);
        foreach (var t in PASOS)
        {
            cam.transform.position = Vector3.Lerp(origen, pos, t);
            cam.transform.LookAt(destino);
            // La lampara va subiendo por el camino en vez de encenderse de
            // golpe al llegar: al cuadrado, asi que casi no se nota al salir.
            var fp = LuzInspeccion(cam, destino, dir, d, 13f * t * t);
            Render(NombrePaso(p.png, id, t));
            Object.DestroyImmediate(fp);
        }

        cam.transform.position = pos;
        cam.transform.LookAt(destino);

        var fin = LuzInspeccion(cam, destino, dir, d, 13f);
        Render(NombreCerca(p.png, id));
        Object.DestroyImmediate(fin);
    }

    // Repartidos como la curva de entrada del navegador, no a intervalos
    // iguales: el salto grande se notaba justo al arrancar, que es el que mas
    // se ve. Cada paso de mas son 19 imagenes y algo menos de 2 MB; el numero
    // es una perilla, y esta es la perilla.
    static readonly float[] PASOS = { 0.14f, 0.38f, 0.68f };

    static GameObject LuzInspeccion(Camera cam, Vector3 destino, Vector3 dir, float d, float intensidad)
    {
        var go = new GameObject("Luz_Inspeccion");
        go.transform.position = cam.transform.position + Vector3.up * 0.9f
                              + cam.transform.right * 0.7f - dir * 0.2f;
        go.transform.LookAt(destino);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.color = new Color(0.72f, 0.88f, 0.98f);
        l.intensity = intensidad; l.range = d + 3f;
        l.spotAngle = 58f; l.innerSpotAngle = 16f;
        l.shadows = LightShadows.Soft;
        return go;
    }

    static string NombrePaso(string png, string id, float t)
    {
        return NombrePaso(NombreCerca(png, id), t);
    }

    static string NombrePaso(string cerca, float t)
    {
        return Path.GetFileNameWithoutExtension(cerca)
             + "__paso" + Mathf.RoundToInt(t * 100) + ".png";
    }

    // El plano de transito: lo que se ve al cruzar la puerta, desde dentro del
    // pasillo. Su unica funcion es que se perciba que uno se ha movido de sitio;
    // sin el, cambiar de modulo es cambiar de imagen y no se siente como andar.
    // Desplazamiento en z del modulo que se esta encuadrando. Es cero cuando
    // cada modulo vive en su propia escena, y el z del modulo cuando todos
    // viven juntos en la escena de GRA2_Nave. Solo afecta a lo que se coloca
    // por coordenadas del plano (camaras y luces de encuadre); los objetos ya
    // estan donde estan y se encuadran por su caja, no por su numero.
    public static Vector3 DZ = Vector3.zero;

    public static void RenderTransito(Plano p, Camera cam)
    {
        if (p.puertaId == null) return;
        var antes = cam.transform.position;
        var giro = cam.transform.rotation;

        // Luz propia del pasillo, solo para este plano: la del vano apunta hacia
        // la sala, asi que desde aqui se le ve la espalda y el fondo queda negro.
        var foco = new GameObject("Luz_Pasillo_Transito");
        foco.transform.position = new Vector3(4f, 2.75f, 15.2f) + DZ;
        foco.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
        var l = foco.AddComponent<Light>();
        l.type = LightType.Spot; l.color = new Color(0.58f, 0.82f, 0.96f);
        l.intensity = 9f; l.range = 9f; l.spotAngle = 80f; l.innerSpotAngle = 20f;
        l.shadows = LightShadows.Soft;

        var relleno = new GameObject("Relleno_Pasillo_Transito");
        relleno.transform.position = new Vector3(4f, 2.4f, 12f) + DZ;
        var l2 = relleno.AddComponent<Light>();
        l2.type = LightType.Point; l2.color = new Color(0.42f, 0.6f, 0.78f);
        l2.intensity = 2.2f; l2.range = 6f;

        // Desde justo antes del vano: el marco entra en cuadro y encuadra el
        // pasillo, que es lo que hace que se lea como cruzar una puerta.
        cam.transform.position = new Vector3(4f, 1.62f, 9.1f) + DZ;
        cam.transform.rotation = Quaternion.Euler(1.5f, 0f, 0f);
        Render(Path.GetFileNameWithoutExtension(p.png) + "__transito.png");

        Object.DestroyImmediate(foco);
        Object.DestroyImmediate(relleno);
        cam.transform.position = antes;
        cam.transform.rotation = giro;
    }

    // Unity escribe PNG, que es lo que sabe escribir; el juego pide WebP, que
    // es dieciocho veces mas ligero. tools/comprimir.py hace la conversion
    // despues de renderizar. Lo que va al JSON es siempre la ruta servida.
    static string Servida(string archivo)
    {
        return archivo.EndsWith(".png") ? archivo.Substring(0, archivo.Length - 4) + ".webp" : archivo;
    }

    public static string NombreCerca(string png, string id)
    {
        return Path.GetFileNameWithoutExtension(png) + "__" + id + ".png";
    }

    [MenuItem("GRA2/Renderizar los planos")]
    public static void Renderizar()
    {
        foreach (var p in Planos())
        {
            EditorSceneManager.OpenScene(ESC + p.escena + ".unity");
            Render(p.png);
            RenderTransito(p, Camera.main);
            RenderCerca(p, Camera.main, GameObject.Find("Modulo").transform);
        }
    }

    [MenuItem("GRA2/Montar y renderizar")]
    public static void Todo() { Montar(); Renderizar(); ExportarPuntos(); }
}
