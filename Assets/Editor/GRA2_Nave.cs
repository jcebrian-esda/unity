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
    static void Tramo(Transform padre, int z, string etq, bool ventanaDer, bool ventanaIzq)
    {
        foreach (int x in new[] { 0, CELDA })
        {
            Poner(SUELO, $"Suelo_{etq}_{x}_{z}", new Vector3(x, 0, z), 0, padre);
            PonerTecho(TECHO, $"Techo_{etq}_{x}_{z}", new Vector3(x, 3, z), padre);
        }
        Poner(ventanaIzq ? VENTANA : M_IZQ, $"MuroIzq_{etq}_{z}", new Vector3(0, 0, z), 180, padre);
        Poner(ventanaDer ? M_VENT : M_DER, $"MuroDer_{etq}_{z}", new Vector3(CELDA, 0, z), 0, padre);
        Poner(ZOCALO, $"ZocIzq_{etq}_{z}", new Vector3(0, 0, z), 180, padre);
        Poner(ZOCALO, $"ZocDer_{etq}_{z}", new Vector3(CELDA, 0, z), 0, padre);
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

    static void Iluminar()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.225f, 0.265f, 0.335f);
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
                new Color(0.62f, 0.78f, 0.94f), 1.6f, 5.2f, 30f, false, raiz);
        }

        // Una clave fria por modulo, sobre su celda central, que es donde
        // estaran los objetos. La luz de atencion sobre cada objeto se anade
        // despues, al encuadrar, no aqui.
        for (int m = 0; m < 4; m++)
        {
            int zc = ZModulo(m) + CELDA;
            GRA2_Planos.Luz($"Clave_M{m + 1}", LightType.Spot,
                new Vector3(1.2f, 2.6f, zc - 1f), new Vector3(42, 20, 0),
                new Color(0.38f, 0.80f, 0.92f), 5.6f, 13f, 66f, true, raiz);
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

        for (int m = 0; m < 4; m++)
        {
            var mod = new GameObject($"Modulo_{m + 1}").transform;
            mod.SetParent(raiz, false);
            int z0 = ZModulo(m);

            for (int k = 0; k < LARGO_MODULO; k++)
            {
                int z = z0 + k * CELDA;
                // La ventana va en la celda del medio de cada modulo.
                bool ventana = (k == 1);
                Tramo(mod, z, $"M{m + 1}", ventana, false);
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
            // Plano, no dividido: un fondo ciego se cierra con pared lisa. La
            // pieza dividida, de canto, se lee como un panel suelto en medio
            // del suelo en vez de como el final del modulo.
            Poner(M_PLANO, $"MuroFondo_M{m + 1}", new Vector3(0, 0, z0 + (LARGO_MODULO - 1) * CELDA), -90, mod);

            if (m < 3)
            {
                int zp = ZPasillo(m);
                var pas = new GameObject($"Pasillo_{m + 1}").transform;
                pas.SetParent(raiz, false);
                // La celda del vano: entre el final del modulo y el pasillo
                // queda un tramo de cuatro unidades que tambien es nave.
                Poner(SUELO, $"SueloVano_{m + 1}", new Vector3(CELDA, 0, zp - CELDA), 0, pas);
                PonerTecho(TECHO, $"TechoVano_{m + 1}", new Vector3(CELDA, 3, zp - CELDA), pas);
                Poner(M_IZQ, $"MuroVanoIzq_{m + 1}", new Vector3(CELDA, 0, zp - CELDA), 180, pas);
                Poner(M_DER, $"MuroVanoDer_{m + 1}", new Vector3(CELDA, 0, zp - CELDA), 0, pas);
                Poner(VANO, $"Vano_{m + 1}", new Vector3(CELDA, 0, zp - 2), 0, pas);
                var hoja = Poner(PUERTA, $"Puerta_{m + 1}", new Vector3(CELDA, 0, zp - 2), 0, pas);
                if (hoja != null) hoja.name = $"Puerta_{m + 1}";   // la mueve la animacion
                Pasillo(pas, zp, m + 1);
            }
            else
            {
                // El ultimo modulo se cierra: de aqui no se sale.
                int zf = z0 + (LARGO_MODULO - 1) * CELDA;
                Poner(M_PLANO, "MuroPopa_0", new Vector3(0, 0, zf), -90, mod);
                Poner(M_PLANO, "MuroPopa_1", new Vector3(CELDA, 0, zf), -90, mod);
            }
        }

        Iluminar();

        if (!AssetDatabase.IsValidFolder("Assets/Escenas"))
            AssetDatabase.CreateFolder("Assets", "Escenas");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ESCENA);
        Debug.Log($"Nave montada: 4 modulos, de z=0 a z={ZModulo(3) + LARGO_MODULO * CELDA}");
    }
}
