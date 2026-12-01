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
            Poner(M_IZQ, $"MuroFondo_M{m + 1}", new Vector3(0, 0, z0 + LARGO_MODULO * CELDA), -90, mod);

            if (m < 3)
            {
                int zp = ZPasillo(m);
                var pas = new GameObject($"Pasillo_{m + 1}").transform;
                pas.SetParent(raiz, false);
                Poner(VANO, $"Vano_{m + 1}", new Vector3(CELDA, 0, zp - 2), 0, pas);
                var hoja = Poner(PUERTA, $"Puerta_{m + 1}", new Vector3(CELDA, 0, zp - 2), 0, pas);
                if (hoja != null) hoja.name = $"Puerta_{m + 1}";   // la mueve la animacion
                Pasillo(pas, zp, m + 1);
            }
            else
            {
                // El ultimo modulo se cierra: de aqui no se sale.
                Poner(M_PLANO, "MuroPopa_0", new Vector3(0, 0, z0 + LARGO_MODULO * CELDA), -90, mod);
                Poner(M_PLANO, "MuroPopa_1", new Vector3(CELDA, 0, z0 + LARGO_MODULO * CELDA), -90, mod);
            }
        }

        if (!AssetDatabase.IsValidFolder("Assets/Escenas"))
            AssetDatabase.CreateFolder("Assets", "Escenas");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ESCENA);
        Debug.Log($"Nave montada: 4 modulos, de z=0 a z={ZModulo(3) + LARGO_MODULO * CELDA}");
    }
}
