// La nave entera en una sola escena.
//
// Hasta ahora cada modulo era una escena de Unity distinta. Eso no causaba el
// fundido a negro entre salas (eso lo pone el navegador), pero si impedia lo
// unico que no se puede fingir: que la camara cruce una puerta y que por el
// vano se vea ya el modulo siguiente. Para eso los dos modulos tienen que
// existir en el mismo espacio.
//
// Este archivo NO toca GRA2_Planos.cs. Construye su propia escena, con su
// propio menu, para que el juego siga sirviendo los renders actuales mientras
// esto se termina. El cambio se hace de golpe cuando este completa.
//
//   GRA2/Nave/1 Montar la nave entera
//
// Geometria: cuatro modulos en linea, unidos por pasillos cortos. Cada celda
// mide 4 unidades, que es lo que mide una pieza del kit.
//
//   modulo 1  z =  0 .. 8      pasillo  z = 12 .. 16
//   modulo 2  z = 20 .. 28     pasillo  z = 32 .. 36
//   modulo 3  z = 40 .. 48     pasillo  z = 52 .. 56
//   modulo 4  z = 60 .. 68
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GRA2_Nave
{
    const string MEGA = "Assets/Kits/Quaternius/MegaKit/FBX (Unity)/";
    const string ESENCIAL = "Assets/Kits/Quaternius/EssentialsKit/FBX (Unity)/";

    const string SUELO   = MEGA + "Platforms/Platform_Simple2.fbx";
    const string TECHO   = MEGA + "Platforms/Platform_Metal2.fbx";
    const string M_IZQ   = MEGA + "Walls/WallAstra_Straight_Divided.fbx";
    const string M_DER   = MEGA + "Walls/WallAstra_Straight.fbx";
    const string M_PLANO = MEGA + "Walls/WallAstra_Straight_Flat.fbx";
    const string M_VENT  = MEGA + "Walls/WallAstra_Straight_Window.fbx";
    const string VENTANA = MEGA + "Walls/WallWindow_Straight.fbx";
    const string ZOCALO  = MEGA + "Walls/BottomMetal_Straight.fbx";
    const string VANO    = MEGA + "Platforms/Door_Frame_SquareTall.fbx";
    // La puerta es panel y marco por separado, asi que abrirla es mover el
    // panel dentro de su marco. No hay que modelar nada.
    const string PUERTA  = MEGA + "Platforms/Door_DarkMetal.fbx";

    const string ESCENA = "Assets/Escenas/Nave.unity";

    // Cada modulo ocupa tres celdas de suelo y su pasillo de salida otras dos.
    const int CELDA = 4;
    const int LARGO_MODULO = 3;     // celdas
    const int LARGO_PASILLO = 2;    // celdas
    const int PASO = (LARGO_MODULO + LARGO_PASILLO) * CELDA;   // 20

    public static int ZModulo(int i) => i * PASO;                       // z del inicio
    public static int ZPasillo(int i) => ZModulo(i) + LARGO_MODULO * CELDA;

    static GameObject Poner(string ruta, string nombre, Vector3 pos, float giroY, Transform padre)
    {
        var fuente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (fuente == null) { Debug.LogError("No encuentro " + ruta); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(fuente, padre);
        go.name = nombre;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, giroY, 0);
        return go;
    }

    // El techo se gira sobre X, no sobre Y.
    //
    // Un plano horizontal girado 180 sobre su propio eje vertical sigue mirando
    // hacia ARRIBA: desde dentro de la nave se ve su cara trasera, que no se
    // dibuja. Asi estaba desde el principio en GRA2_Planos.cs, de modo que el
    // techo nunca ha existido para el jugador y el tercio superior negro de los
    // planos era literalmente la nada. Los plafones que se anadieron el 30 de
    // noviembre para "iluminar el techo" estaban iluminando un agujero.
    static GameObject PonerTecho(string ruta, string nombre, Vector3 pos, Transform padre)
    {
        var go = Poner(ruta, nombre, pos, 0, padre);
        if (go != null) go.transform.rotation = Quaternion.Euler(180f, 0f, 0f);
        return go;
    }

    // Un tramo recto: suelo, techo, muros y zocalos, en las dos columnas.
    //
    // Las piezas de ventana llevan el nombre que les da el plano, porque ese
    // nombre ES el identificador del punto interactuable: "ventana2" o
    // "capsulas4" no son decoracion, son objetos que el jugador pulsa.
    static void Tramo(Transform padre, int z, string etq, string ventanaDer, string ventanaIzq)
    {
        foreach (int x in new[] { 0, CELDA })
        {
            Poner(SUELO, $"Suelo_{etq}_{x}_{z}", new Vector3(x, 0, z), 0, padre);
            PonerTecho(TECHO, $"Techo_{etq}_{x}_{z}", new Vector3(x, 3, z), padre);
        }
        bool vi = ventanaIzq != null, vd = ventanaDer != null;
        Poner(vi ? VENTANA : M_IZQ, vi ? ventanaIzq : $"MuroIzq_{etq}_{z}", new Vector3(0, 0, z), 180, padre);
        Poner(vd ? M_VENT : M_DER, vd ? ventanaDer : $"MuroDer_{etq}_{z}", new Vector3(CELDA, 0, z), 0, padre);
        Poner(ZOCALO, $"ZocIzq_{etq}_{z}", new Vector3(0, 0, z), 180, padre);
        Poner(ZOCALO, $"ZocDer_{etq}_{z}", new Vector3(CELDA, 0, z), 0, padre);
    }

    // --- la puerta ---
    //
    // El panel mide 4,05 de alto y el techo esta a 3. Subiendolo 3 metros queda
    // entero por encima del techo, invisible desde dentro, sin modelar nada y
    // sin atravesar ninguna pared. Una compuerta que se retrae hacia arriba.
    //
    // Hacen falta DOS hojas: el panel mide 2,11 de ancho y el hueco del marco
    // es mas ancho, asi que una sola dejaba rendija a cada lado y por ella se
    // veia el pasillo con la puerta supuestamente cerrada. Dos hojas que se
    // juntan en el centro lo cubren, y subir es mejor que correr a los lados
    // porque hacia los lados se saldrian del marco y asomarian en la sala.
    //
    // El pivote del FBX esta 1,05 a la izquierda de la malla, asi que para
    // dejar una malla centrada en X hay que colocarla en X menos 1,05.
    public const float PUERTA_DESCENTRE = 1.05f;
    public const float PUERTA_ANCHO = 2.11f;
    public const float PUERTA_RECORRIDO = 3.0f;

    static void PonerPuerta(int n, float x, float z, Transform padre)
    {
        float centroIzq = x - PUERTA_ANCHO / 2f;
        float centroDer = x + PUERTA_ANCHO / 2f;
        Poner(PUERTA, $"Puerta_{n}_izq", new Vector3(centroIzq - PUERTA_DESCENTRE, 0, z), 0, padre);
        Poner(PUERTA, $"Puerta_{n}_der", new Vector3(centroDer - PUERTA_DESCENTRE, 0, z), 0, padre);
    }

    // t = 0 cerrada, t = 1 abierta del todo. Las dos hojas suben a la vez.
    public static void AbrirPuerta(int n, float t)
    {
        float y = PUERTA_RECORRIDO * Mathf.Clamp01(t);
        foreach (var lado in new[] { "izq", "der" })
        {
            var hoja = GameObject.Find($"Puerta_{n}_{lado}");
            if (hoja == null) { Debug.LogWarning($"No hay Puerta_{n}_{lado}"); continue; }
            var p = hoja.transform.position;
            hoja.transform.position = new Vector3(p.x, y, p.z);
        }
    }

    // El pasillo entre dos modulos: mas estrecho, solo la columna derecha.
    static void Pasillo(Transform padre, int z, int n)
    {
        for (int k = 0; k < LARGO_PASILLO; k++)
        {
            int zz = z + k * CELDA;
            Poner(SUELO, $"SueloPas_{n}_{zz}", new Vector3(CELDA, 0, zz), 0, padre);
            PonerTecho(TECHO, $"TechoPas_{n}_{zz}", new Vector3(CELDA, 3, zz), padre);
            Poner(M_IZQ, $"MuroPasIzq_{n}_{zz}", new Vector3(CELDA, 0, zz), 180, padre);
            Poner(M_DER, $"MuroPasDer_{n}_{zz}", new Vector3(CELDA, 0, zz), 0, padre);
        }
    }


    // --- luz ---
    //
    // Los mismos valores que GRA2_Planos, medidos sobre sus renders, pero
    // extendidos a los 72 metros de nave. Se reusan sus metodos en vez de
    // copiarlos: si manana se retoca la exposicion, se retoca en un sitio.

    static void Iluminar(GRA2_Planos.Plano[] planes)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        // Un 15% por encima del valor de GRA2_Planos, y los plafones a 2.0 en
        // vez de 1.6. Motivo: en los planos viejos entraba por el vano una luz
        // de 20 desde el pasillo, y aqui la puerta cerrada la tapa. Antes que
        // colar luz a traves de una puerta cerrada, se sube la del propio
        // modulo. Medido sobre la sala comun: 31,9 -> 35,3 de media, mediana
        // de 27 a 30, y 24 pixeles quemados de 57600, que son las propias
        // bombillas. Subir solo los plafones a 2,2 daba 33,7 y mas quemados.
        RenderSettings.ambientLight = new Color(0.26f, 0.305f, 0.385f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.008f;
        RenderSettings.fogColor = new Color(0.04f, 0.055f, 0.08f);

        var raiz = new GameObject("Luces").transform;

        // Las dos direccionales son globales: una sola vez para toda la nave.
        GRA2_Planos.Luz("Relleno", LightType.Directional, Vector3.zero, new Vector3(50, -160, 0),
            new Color(0.20f, 0.26f, 0.38f), 1.10f, 10f, 30f, false, raiz);
        GRA2_Planos.Luz("Contra", LightType.Directional, Vector3.zero, new Vector3(35, 25, 0),
            new Color(0.16f, 0.21f, 0.33f), 0.50f, 10f, 30f, false, raiz);

        // Plafones de techo cada celda, de proa a popa. En los modulos van
        // centrados entre las dos columnas; en los pasillos, sobre la unica
        // columna que hay. Son la luz que hace que el techo exista: hasta el
        // 1 de diciembre el techo miraba al reves y no se veia, asi que estos
        // plafones estaban iluminando un agujero.
        int fin = ZModulo(3) + (LARGO_MODULO - 1) * CELDA;
        for (int z = 0; z <= fin; z += CELDA)
        {
            bool enPasillo = true;
            for (int m = 0; m < 4; m++)
            {
                int z0 = ZModulo(m);
                if (z >= z0 && z <= z0 + (LARGO_MODULO - 1) * CELDA) { enPasillo = false; break; }
            }
            GRA2_Planos.Luz("Plafon_" + z, LightType.Point,
                new Vector3(enPasillo ? CELDA : 2f, 2.86f, z), Vector3.zero,
                new Color(0.62f, 0.78f, 0.94f), 2.0f, 5.2f, 30f, false, raiz);
        }

        // La clave de cada modulo es la que ya estaba medida sobre sus renders,
        // desplazada a su z. No se inventa una nueva: si estos valores cambian,
        // cambian en GRA2_Planos y aqui llegan solos.
        for (int m = 0; m < planes.Length; m++)
        {
            var dz = new Vector3(0, 0, ZModulo(m));
            GRA2_Planos.Luz($"Clave_M{m + 1}", LightType.Spot,
                planes[m].clavePos + dz, planes[m].claveGiro,
                new Color(0.38f, 0.80f, 0.92f), 5.6f, 13f, 66f, true, raiz);
            if (planes[m].alarma)
                GRA2_Planos.Luz($"Alarma_M{m + 1}", LightType.Point,
                    new Vector3(-1.2f, 2.35f, 6) + dz, Vector3.zero,
                    new Color(0.96f, 0.60f, 0.14f), 1.1f, 4.2f, 30f, false, raiz);
        }

        // Cada vano iluminado por detras: sin espacio iluminado al otro lado,
        // una puerta abierta es un agujero negro y no una promesa de seguir.
        for (int m = 0; m < 3; m++)
        {
            int zp = ZPasillo(m);
            GRA2_Planos.Luz($"Umbral_{m + 1}", LightType.Point,
                new Vector3(CELDA, 1.6f, zp + CELDA), Vector3.zero,
                new Color(0.58f, 0.80f, 0.96f), 5f, 6.5f, 30f, false, raiz);
        }

        GRA2_Planos.PostProceso(GRA2_Planos.Perfil());
        GRA2_Planos.Camara(new Vector3(CELDA, 1.62f, ZModulo(0) - 1f), new Vector3(2, 0, 0));
    }

    [MenuItem("GRA2/Nave/1 Montar la nave entera")]
    public static void Montar()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var raiz = new GameObject("Nave").transform;

        var planes = GRA2_Planos.Planos();

        for (int m = 0; m < 4; m++)
        {
            var mod = new GameObject($"Modulo_{m + 1}").transform;
            mod.SetParent(raiz, false);
            int z0 = ZModulo(m);

            var plan = planes[m];
            int celdaVentana = plan.celdaVentana == 0 ? CELDA : plan.celdaVentana;

            for (int k = 0; k < LARGO_MODULO; k++)
            {
                int z = z0 + k * CELDA;
                bool esta = (k * CELDA) == celdaVentana;
                Tramo(mod, z, $"M{m + 1}",
                      esta ? plan.ventanaDer : null,
                      esta ? plan.ventanaIzq : null);
            }

            // Muro trasero solo en el primer modulo: en los demas, por detras
            // esta el pasillo del que se viene.
            if (m == 0)
            {
                Poner(M_PLANO, "MuroProa_0", new Vector3(0, 0, z0), 90, mod);
                Poner(M_PLANO, "MuroProa_1", new Vector3(CELDA, 0, z0), 90, mod);
            }
            // Muro de fondo a la izquierda: el paso sigue por la derecha.
            //
            // Va en la ULTIMA celda construida, no una celda mas alla. Una pieza
            // de muro girada -90 cierra en el borde lejano de su celda, asi que
            // puesta en z0+12 cerraba en z0+16 y dejaba el lateral izquierdo
            // abierto al vacio entre el modulo y el pasillo.
            // La misma pieza que usa GRA2_Planos, y por el mismo motivo. Se
            // probo con la lisa (M_PLANO) y salio peor: las paredes del kit
            // estan abocinadas, asi que puesta de traves se inclina hacia la
            // camara y se lee como un panel cayendose en medio de la sala.
            Poner(M_IZQ, $"MuroFondo_M{m + 1}", new Vector3(0, 0, z0 + (LARGO_MODULO - 1) * CELDA), -90, mod);

            if (m < 3)
            {
                int zp = ZPasillo(m);
                var pas = new GameObject($"Pasillo_{m + 1}").transform;
                pas.SetParent(raiz, false);
                // No hay celda del vano, aunque lo parezca: una celda puesta
                // en z cubre de z-2 a z+2, asi que el modulo acaba justo en
                // z0+10 y el pasillo empieza ahi mismo. Se construyo una
                // "celda del vano" de mas y su muro izquierdo se plantaba
                // dentro de la sala, inclinado, como un panel cayendose.
                // El marco lleva el id del guion ("puerta1"...), porque ese
                // nombre es el identificador del punto interactuable.
                Poner(VANO, plan.puertaId ?? $"Vano_{m + 1}", new Vector3(CELDA, 0, zp - 2), 0, pas);
                PonerPuerta(m + 1, CELDA, zp - 2, pas);
                Pasillo(pas, zp, m + 1);
            }
            else
            {
                // El ultimo modulo se cierra: de aqui no se sale.
                int zf = z0 + (LARGO_MODULO - 1) * CELDA;
                Poner(M_IZQ, "MuroPopa_0", new Vector3(0, 0, zf), -90, mod);
                Poner(M_IZQ, "MuroPopa_1", new Vector3(CELDA, 0, zf), -90, mod);
            }
        }

        // Los objetos de cada modulo, tal como los escribe GRA2_Planos, pero
        // colgados de un transform que ya esta en su z. Sus posiciones locales
        // no cambian, asi que no hay que tocar ni una coordenada de los props.
        for (int m = 0; m < 4; m++)
        {
            var hueco = new GameObject($"Objetos_M{m + 1}").transform;
            hueco.SetParent(raiz, false);
            // Primero en el origen y luego desplazado, en este orden: Poner()
            // fija la posicion DEL MUNDO, no la local, asi que si el padre ya
            // estuviera en su z los props se la saltarian y los cuatro modulos
            // acabarian apilados en el primero. Creado el contenido con el
            // padre en cero, moverlo se lleva a los hijos con el.
            planes[m].contenido(hueco);
            hueco.localPosition = new Vector3(0, 0, ZModulo(m));
        }

        Iluminar(planes);

        if (!AssetDatabase.IsValidFolder("Assets/Escenas"))
            AssetDatabase.CreateFolder("Assets", "Escenas");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ESCENA);
        Debug.Log($"Nave montada: 4 modulos, de z=0 a z={ZModulo(3) + LARGO_MODULO * CELDA}");
    }

    // --- render ---
    //
    // Produce exactamente los mismos nombres de archivo que GRA2_Planos, para
    // que el juego no se entere del cambio de tuberia: mismo plano general,
    // mismos primeros planos, mismos fotogramas de recorrido, mismo transito.
    // Lo unico que cambia es de donde salen, y que ahora al cruzar un vano se
    // ve de verdad el modulo siguiente, porque esta ahi.

    [MenuItem("GRA2/Nave/2 Renderizar desde la nave")]
    public static void Renderizar()
    {
        if (GameObject.Find("Nave") == null) Montar();
        var planes = GRA2_Planos.Planos();
        var cam = Camera.main;

        for (int m = 0; m < planes.Length; m++)
        {
            var p = planes[m];
            var dz = new Vector3(0, 0, ZModulo(m));
            GRA2_Planos.DZ = dz;

            // La luz de atencion del modulo: una sola, la que el plano pedia,
            // y se quita al terminar para que no ilumine al vecino.
            GRA2_Planos.Atencion(p.atencion + dz);

            cam.transform.position = p.camPos + dz;
            cam.transform.rotation = Quaternion.Euler(p.camGiro);
            GRA2_Planos.Render(p.png);

            // El transito es la toma de cruzar el vano, asi que la puerta tiene
            // que estar abierta: con ella cerrada la camara miraba un panel y
            // los tres planos de transito salian negros (3,5 sobre 255).
            AbrirPuerta(m + 1, 1f);
            GRA2_Planos.RenderTransito(p, cam);
            AbrirPuerta(m + 1, 0f);

            var objetos = GameObject.Find($"Objetos_M{m + 1}");
            var vano = p.puertaId != null ? GameObject.Find(p.puertaId) : null;
            cam.transform.position = p.camPos + dz;
            cam.transform.rotation = Quaternion.Euler(p.camGiro);
            GRA2_Planos.RenderCerca(p, cam, objetos.transform,
                                    vano != null ? vano.transform : null);

            cam.transform.position = p.camPos + dz;
            cam.transform.rotation = Quaternion.Euler(p.camGiro);
            RenderPuerta(p, cam, m);

            var at = GameObject.Find("Atencion");
            if (at != null) Object.DestroyImmediate(at);
        }
        GRA2_Planos.DZ = Vector3.zero;
        Debug.Log("Nave renderizada: " + planes.Length + " modulos");
    }

    // Los fotogramas de la puerta abriendose. Se encuadran desde el mismo sitio
    // que el primer plano de la puerta, para que el juego pase del uno a los
    // otros sin salto: la camara no se mueve, se mueve la puerta.
    //
    // No se incluye la cerrada: esa ya es el primer plano.
    public static readonly float[] APERTURAS = { 0.35f, 0.70f, 1f };

    public static string NombreAbre(string png, string id, float t) =>
        System.IO.Path.GetFileNameWithoutExtension(png) + "__" + id
        + "__abre" + Mathf.RoundToInt(t * 100) + ".png";

    static void RenderPuerta(GRA2_Planos.Plano p, Camera cam, int m)
    {
        if (p.puertaId == null) return;
        var marco = GameObject.Find(p.puertaId);
        if (marco == null) { Debug.LogWarning("Sin marco " + p.puertaId); return; }

        var origen = cam.transform.position;
        var pos = GRA2_Planos.PosicionCerca(cam, origen, marco, out var destino, out var dir, out var d);
        cam.transform.position = pos;
        cam.transform.LookAt(destino);

        foreach (var t in APERTURAS)
        {
            AbrirPuerta(m + 1, t);
            var luz = GRA2_Planos.LuzCerca(cam, destino, dir, d, 13f);
            GRA2_Planos.Render(NombreAbre(p.png, p.puertaId, t));
            Object.DestroyImmediate(luz);
        }
        AbrirPuerta(m + 1, 0f);     // se queda cerrada para el resto de tomas

        cam.transform.position = origen;
        cam.transform.rotation = Quaternion.Euler(p.camGiro);
    }

    [MenuItem("GRA2/Nave/3 Exportar los puntos")]
    public static void ExportarPuntos()
    {
        if (GameObject.Find("Nave") == null) Montar();
        var planes = GRA2_Planos.Planos();
        var cam = Camera.main;
        var texto = new System.Text.StringBuilder();
        texto.Append("{\n  \"nota\": \"Generado por GRA2_Nave.ExportarPuntos. No editar a mano.\",\n  \"salas\": {\n");

        for (int m = 0; m < planes.Length; m++)
        {
            var p = planes[m];
            cam.transform.position = p.camPos + new Vector3(0, 0, ZModulo(m));
            cam.transform.rotation = Quaternion.Euler(p.camGiro);

            texto.Append("    \"" + p.escena + "\": {\n");
            var lineas = new List<string>();
            var objetos = GameObject.Find($"Objetos_M{m + 1}");
            foreach (Transform h in objetos.transform)
            {
                if (h.name.Length == 0 || char.IsUpper(h.name[0])) continue;
                var l = GRA2_Planos.Punto(cam, h.gameObject, h.name,
                                          GRA2_Planos.NombreCerca(p.png, h.name));
                if (l != null) lineas.Add(l);
            }
            // Las piezas de ventana con nombre de guion viven en el casco, no
            // entre los objetos: hay que buscarlas aparte.
            foreach (var id in new[] { p.ventanaDer, p.ventanaIzq })
            {
                if (id == null) continue;
                var g = GameObject.Find(id);
                if (g == null) { Debug.LogWarning("No encuentro " + id); continue; }
                var l = GRA2_Planos.Punto(cam, g, id, GRA2_Planos.NombreCerca(p.png, id));
                if (l != null) lineas.Add(l);
            }
            if (p.puertaId != null)
            {
                var g = GameObject.Find(p.puertaId);
                if (g != null)
                {
                    var l = GRA2_Planos.Punto(cam, g, p.puertaId,
                                              GRA2_Planos.NombreCerca(p.png, p.puertaId));
                    if (l != null) lineas.Add(ConApertura(l, p));
                }
            }
            texto.Append(string.Join(",\n", lineas));
            texto.Append("\n    }" + (m < planes.Length - 1 ? "," : "") + "\n");
        }
        texto.Append("  }\n}\n");

        var ruta = System.IO.Path.GetFullPath(
            System.IO.Path.Combine(GRA2_Planos.CarpetaSalida(), "..", "..", "src", "escenas", "puntos.json"));
        System.IO.File.WriteAllText(ruta, texto.ToString());
        Debug.Log("Puntos de la nave en " + ruta);
    }

    // Mete el array "abre" dentro de la ficha que ya ha escrito Punto, justo
    // antes de su llave de cierre. Es coser sobre lo cosido, si, pero la
    // alternativa era duplicar el calculo del recuadro entero para anadir
    // tres rutas.
    static string ConApertura(string linea, GRA2_Planos.Plano p)
    {
        int cierre = linea.LastIndexOf('}');
        if (cierre < 0) return linea;
        var rutas = new List<string>();
        foreach (var t in APERTURAS)
        {
            var png = NombreAbre(p.png, p.puertaId, t);
            rutas.Add("\"assets/render/" + png.Substring(0, png.Length - 4) + ".webp\"");
        }
        return linea.Substring(0, cierre).TrimEnd()
             + ",\n        \"abre\": [\n          " + string.Join(",\n          ", rutas)
             + "\n        ]\n      }" + linea.Substring(cierre + 1);
    }

    [MenuItem("GRA2/Nave/4 Montar, renderizar y exportar")]
    public static void Todo() { Montar(); Renderizar(); ExportarPuntos(); }
}
