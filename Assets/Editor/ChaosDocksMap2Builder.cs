using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generador automático del Mapa 2 ("Chaos Docks") siguiendo GUIA_DISENO_MAPAS.md.
/// Uso en Unity: menú superior CAOS Cleaners -> Construir Mapa 2 (Chaos Docks).
/// </summary>
public static class ChaosDocksMap2Builder
{
    private const string RutaEscenaMapa2 = "Assets/Scenes/map_2.unity";
    private const string CarpetaMateriales = "Assets/Scenes/Materials/Map2";
    private const string NombreRaizMapa = "--- CHAOS_DOCKS_MAP2 ---";

    private const string RutaPrefabRecicladora = "Assets/PreFabs/Recicladora.prefab";
    private const string RutaPrefabBasuraPeq = "Assets/PreFabs/BottleTrash_SMALL.prefab";
    private const string RutaPrefabBasuraMed = "Assets/PreFabs/MidTrash_.prefab";
    private const string RutaPrefabBasuraXL = "Assets/PreFabs/Big_TrashBag.prefab";

    [MenuItem("CAOS Cleaners/Construir Mapa 2 (Chaos Docks)")]
    public static void ConstruirMapa2()
    {
        Scene escenaActiva = SceneManager.GetActiveScene();
        if (escenaActiva.path != RutaEscenaMapa2)
        {
            bool abrir = EditorUtility.DisplayDialog(
                "Abrir escena map_2",
                $"La escena actual es '{escenaActiva.name}'.\n¿Quieres abrir '{RutaEscenaMapa2}' antes de construir Chaos Docks?",
                "Abrir map_2",
                "Construir en escena actual"
            );

            if (abrir)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                escenaActiva = EditorSceneManager.OpenScene(RutaEscenaMapa2, OpenSceneMode.Single);
            }
        }

        AsegurarCarpeta(CarpetaMateriales);

        // Limpiar construcción previa del generador si se vuelve a ejecutar
        GameObject previo = GameObject.Find(NombreRaizMapa);
        if (previo != null)
        {
            Undo.DestroyObjectImmediate(previo);
        }

        DesactivarPlaceholdersAntiguos();

        GameObject root = new GameObject(NombreRaizMapa);
        Undo.RegisterCreatedObjectUndo(root, "Construir Chaos Docks (Mapa 2)");

        // Materiales del muelle limpio (azules/aqua + detalles amarillos de seguridad)
        Material matMuelle = CrearOGuardarMaterial("Mat_Muelle_ConcretoAzul", new Color(0.16f, 0.27f, 0.37f), 0.12f, 0.35f);
        Material matCubierta = CrearOGuardarMaterial("Mat_Muelle_PasarelaMetal", new Color(0.24f, 0.38f, 0.49f), 0.45f, 0.55f);
        Material matPuenteCentral = CrearOGuardarMaterial("Mat_Puente_Central", new Color(0.20f, 0.48f, 0.62f), 0.35f, 0.50f);
        Material matPuenteEstrecho = CrearOGuardarMaterial("Mat_Puente_Estrecho", new Color(0.14f, 0.56f, 0.66f), 0.30f, 0.45f);
        Material matSeguridad = CrearOGuardarMaterial("Mat_Amarillo_Seguridad", new Color(0.98f, 0.76f, 0.12f), 0.15f, 0.40f);
        Material matAgua = CrearOGuardarMaterial("Mat_Canal_Agua", new Color(0.06f, 0.52f, 0.68f, 0.85f), 0.10f, 0.88f, transparente: true);
        Material matJabon = CrearOGuardarMaterial("Mat_Zona_Jabon", new Color(0.62f, 0.94f, 1.0f, 0.78f), 0.05f, 0.92f, transparente: true);
        Material matContenedorNaranja = CrearOGuardarMaterial("Mat_Contenedor_Naranja", new Color(0.92f, 0.42f, 0.14f), 0.25f, 0.35f);
        Material matContenedorTeal = CrearOGuardarMaterial("Mat_Contenedor_Teal", new Color(0.10f, 0.68f, 0.64f), 0.25f, 0.35f);

        PhysicsMaterial physJabon = CrearOGuardarPhysicsMaterial("Phys_Jabon_Deslizante", 0.05f, 0.05f);

        // 1. DOS MUELLES PRINCIPALES (Oeste X=-14, Este X=+14; cada uno 20 x 1.2 x 34 -> superficie Y=0)
        Transform grpMuelles = CrearGrupo(root.transform, "01_Muelles_Y_Puentes");
        CrearBloque("Muelle_Oeste", grpMuelles, new Vector3(-14f, -0.6f, 0f), new Vector3(20f, 1.2f, 34f), matMuelle);
        CrearBloque("Muelle_Este", grpMuelles, new Vector3(14f, -0.6f, 0f), new Vector3(20f, 1.2f, 34f), matMuelle);

        // Bandas amarillas de precaución en los bordes del canal
        CrearBloque("BordeSeguridad_Oeste", grpMuelles, new Vector3(-4.25f, 0.02f, 0f), new Vector3(0.5f, 0.05f, 34f), matSeguridad, conCollider: false);
        CrearBloque("BordeSeguridad_Este", grpMuelles, new Vector3(4.25f, 0.02f, 0f), new Vector3(0.5f, 0.05f, 34f), matSeguridad, conCollider: false);

        // 2. TRES PUENTES SOBRE EL CANAL (hueco entre X=-4 y X=+4 -> longitud 8.4m)
        // Puente Central ancho (~4.8m) donde aparece la Chatarra XL
        CrearBloque("Puente_Central_XL", grpMuelles, new Vector3(0f, -0.3f, 0f), new Vector3(8.4f, 0.6f, 4.8f), matPuenteCentral);
        CrearBloque("Puente_Central_FranjaN", grpMuelles, new Vector3(0f, 0.02f, 2.25f), new Vector3(8.2f, 0.04f, 0.22f), matSeguridad, conCollider: false);
        CrearBloque("Puente_Central_FranjaS", grpMuelles, new Vector3(0f, 0.02f, -2.25f), new Vector3(8.2f, 0.04f, 0.22f), matSeguridad, conCollider: false);

        // Zona de Jabón / Hielo en el centro del Puente Central (derrapes tácticos)
        GameObject zonaJabon = CrearBloque("Zona_Jabon_PuenteCentral", grpMuelles, new Vector3(0f, 0.015f, 0f), new Vector3(4.2f, 0.03f, 3.6f), matJabon);
        BoxCollider colJabon = zonaJabon.GetComponent<BoxCollider>();
        if (colJabon != null) colJabon.material = physJabon;

        // Puentes Norte y Sur estrechos (~2.4m, sin barandilla para riesgo de Parry -> DeadZone)
        CrearBloque("Puente_Norte_Estrecho", grpMuelles, new Vector3(0f, -0.3f, 11.5f), new Vector3(8.4f, 0.6f, 2.4f), matPuenteEstrecho);
        CrearBloque("Puente_Sur_Estrecho", grpMuelles, new Vector3(0f, -0.3f, -11.5f), new Vector3(8.4f, 0.6f, 2.4f), matPuenteEstrecho);

        // 3. CANAL CENTRAL Y DEADZONE
        Transform grpCanal = CrearGrupo(root.transform, "02_Canal_Y_DeadZone");
        CrearBloque("Agua_Canal", grpCanal, new Vector3(0f, -1.8f, 0f), new Vector3(80f, 0.2f, 68f), matAgua, conCollider: false);

        GameObject deadZoneObj = new GameObject("DeadZone_Canal_Y_Bordes");
        deadZoneObj.transform.SetParent(grpCanal, false);
        deadZoneObj.transform.position = new Vector3(0f, -3.5f, 0f);
        BoxCollider dzCol = deadZoneObj.AddComponent<BoxCollider>();
        dzCol.isTrigger = true;
        dzCol.size = new Vector3(90f, 3f, 75f);
        deadZoneObj.AddComponent<DeadZone>();

        // 4. BARANDILLAS PARCIALES Y DECORACIÓN PORTUARIA (sin bloquear los puentes ni el canal)
        Transform grpDeco = CrearGrupo(root.transform, "03_Decoracion_Portuaria");
        // Contenedores en esquinas exteriores libres para dar silueta sin tapar recicladoras
        CrearBloque("Contenedor_OesteSur", grpDeco, new Vector3(-21.8f, 1.1f, -14.2f), new Vector3(3.6f, 2.2f, 5.2f), matContenedorNaranja);
        CrearBloque("Contenedor_EsteNorte", grpDeco, new Vector3(21.8f, 1.1f, 14.2f), new Vector3(3.6f, 2.2f, 5.2f), matContenedorTeal);

        // Topes bajos en bordes exteriores (dejan los bordes centrales Norte/Sur abiertos para peligro extra)
        CrearBloque("Muro_Oeste_ExteriorN", grpDeco, new Vector3(-23.6f, 0.45f, 9f), new Vector3(0.7f, 0.9f, 15f), matCubierta);
        CrearBloque("Muro_Oeste_ExteriorS", grpDeco, new Vector3(-23.6f, 0.45f, -9f), new Vector3(0.7f, 0.9f, 15f), matCubierta);
        CrearBloque("Muro_Este_ExteriorN", grpDeco, new Vector3(23.6f, 0.45f, 9f), new Vector3(0.7f, 0.9f, 15f), matCubierta);
        CrearBloque("Muro_Este_ExteriorS", grpDeco, new Vector3(23.6f, 0.45f, -9f), new Vector3(0.7f, 0.9f, 15f), matCubierta);

        // 5. DOS RECICLADORAS EN ESQUINAS OPUESTAS
        Transform grpRecicladoras = CrearGrupo(root.transform, "04_Recicladoras");
        ColocarOReposicionarRecicladoras(grpRecicladoras, new Vector3(-18.2f, 0.05f, 11.8f), new Vector3(18.2f, 0.05f, -11.8f));

        // 6. SPAWNERS DE CHATARRA (Pequeña, Mediana y XL en Puente Central)
        Transform grpSpawners = CrearGrupo(root.transform, "05_Trash_Spawners");
        GameObject prefabPeq = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraPeq);
        GameObject prefabMed = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraMed);
        GameObject prefabXL = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraXL);

        // Chatarra pequeña cerca de los spawns en ambos muelles (Req 0)
        CrearTrashSpawner("Spawner_Peq_Oeste", grpSpawners, new Vector3(-12.5f, 0.8f, 0f), new Vector3(9f, 1f, 14f),
            prefabPeq, intervalo: 1.2f, limite: 8, inicial: 4);
        CrearTrashSpawner("Spawner_Peq_Este", grpSpawners, new Vector3(12.5f, 0.8f, 0f), new Vector3(9f, 1f, 14f),
            prefabPeq, intervalo: 1.2f, limite: 8, inicial: 4);

        // Chatarra mediana en extremos libres opuestos a cada recicladora (Req 20)
        CrearTrashSpawner("Spawner_Med_OesteSur", grpSpawners, new Vector3(-14.5f, 0.8f, -11.5f), new Vector3(7f, 1f, 6f),
            prefabMed, intervalo: 2.5f, limite: 4, inicial: 2);
        CrearTrashSpawner("Spawner_Med_EsteNorte", grpSpawners, new Vector3(14.5f, 0.8f, 11.5f), new Vector3(7f, 1f, 6f),
            prefabMed, intervalo: 2.5f, limite: 4, inicial: 2);

        // Chatarra XL en el Puente Central (Req 40, zona más disputada)
        CrearTrashSpawner("Spawner_XL_PuenteCentral", grpSpawners, new Vector3(0f, 0.9f, 0f), new Vector3(3.6f, 1f, 2.2f),
            prefabXL, intervalo: 5.0f, limite: 2, inicial: 1);

        // 7. SPAWNS DE JUGADORES (P1 y P3 en Muelle Oeste; P2 y P4 en Muelle Este)
        Transform grpSpawns = CrearGrupo(root.transform, "06_Player_Spawns");
        Vector3[] posicionesSpawn =
        {
            new Vector3(-10.5f, 0.6f,  4.5f), // P1 (Oeste Norte)
            new Vector3( 10.5f, 0.6f,  4.5f), // P2 (Este Norte)
            new Vector3(-10.5f, 0.6f, -4.5f), // P3 (Oeste Sur)
            new Vector3( 10.5f, 0.6f, -4.5f)  // P4 (Este Sur)
        };
        Quaternion[] rotacionesSpawn =
        {
            Quaternion.Euler(0f, 90f, 0f),
            Quaternion.Euler(0f, -90f, 0f),
            Quaternion.Euler(0f, 90f, 0f),
            Quaternion.Euler(0f, -90f, 0f)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject marker = new GameObject($"Spawn_P{i + 1}");
            marker.transform.SetParent(grpSpawns, false);
            marker.transform.SetPositionAndRotation(posicionesSpawn[i], rotacionesSpawn[i]);
        }

        ReposicionarJugadoresEnEscena(posicionesSpawn, rotacionesSpawn);

        // 8. AJUSTAR DYNAMICSPLITSCREEN E ILUMINACIÓN DE MUELLE LIMPIO
        DynamicSplitScreen split = Object.FindAnyObjectByType<DynamicSplitScreen>();
        if (split != null)
        {
            Undo.RecordObject(split, "Ajustar DynamicSplitScreen para Chaos Docks");
            split.splitDistance = 11f;
            split.mergeDistance = 7.5f;
            EditorUtility.SetDirty(split);
        }

        AjustarIluminacionMuelle();

        EditorSceneManager.MarkSceneDirty(escenaActiva);
        Selection.activeGameObject = root;
        Debug.Log("[ChaosDocksMap2Builder] Mapa 2 'Chaos Docks' construido correctamente. Guarda la escena (Ctrl+S) para conservar los cambios.");
    }

    private static void DesactivarPlaceholdersAntiguos()
    {
        string[] posiblesAntiguos = { "MAP", "GROUND", "GROUND (2)", "GROUND (3)", "DEADZONE" };
        foreach (string nombre in posiblesAntiguos)
        {
            GameObject obj = GameObject.Find(nombre);
            if (obj != null && obj.activeSelf)
            {
                Undo.RecordObject(obj, $"Desactivar placeholder {nombre}");
                obj.SetActive(false);
            }
        }
    }

    private static void ColocarOReposicionarRecicladoras(Transform parent, Vector3 posA, Vector3 posB)
    {
        Recicladora[] existentes = Object.FindObjectsByType<Recicladora>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existentes.Length >= 2)
        {
            Undo.RecordObject(existentes[0].transform, "Posicionar Recicladora A");
            existentes[0].transform.position = posA;
            existentes[0].transform.rotation = Quaternion.Euler(0f, 135f, 0f);
            existentes[0].gameObject.name = "Recicladora_A_OesteNorte";

            Undo.RecordObject(existentes[1].transform, "Posicionar Recicladora B");
            existentes[1].transform.position = posB;
            existentes[1].transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            existentes[1].gameObject.name = "Recicladora_B_EsteSur";
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabRecicladora);
        if (prefab == null)
        {
            Debug.LogWarning($"[ChaosDocksMap2Builder] No se encontró {RutaPrefabRecicladora}.");
            return;
        }

        GameObject recA = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        recA.name = "Recicladora_A_OesteNorte";
        recA.transform.SetPositionAndRotation(posA, Quaternion.Euler(0f, 135f, 0f));

        GameObject recB = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        recB.name = "Recicladora_B_EsteSur";
        recB.transform.SetPositionAndRotation(posB, Quaternion.Euler(0f, -45f, 0f));
    }

    private static void ReposicionarJugadoresEnEscena(Vector3[] posiciones, Quaternion[] rotaciones)
    {
        Player_Movement[] jugadores = Object.FindObjectsByType<Player_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Player_Movement mov in jugadores)
        {
            int idx = Mathf.Clamp(mov.PlayerIndex, 0, 3);
            Undo.RecordObject(mov.transform, $"Posicionar P{idx + 1} en Chaos Docks");
            mov.transform.SetPositionAndRotation(posiciones[idx], rotaciones[idx]);
        }
    }

    private static void CrearTrashSpawner(string nombre, Transform parent, Vector3 pos, Vector3 tamano, GameObject prefab, float intervalo, int limite, int inicial)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;

        BoxCollider box = obj.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = tamano;

        Trash_Spawn spawner = obj.AddComponent<Trash_Spawn>();
        spawner.intervaloSpawn = intervalo;
        spawner.limiteCantidadBasura = limite;
        spawner.cantidadInicial = inicial;

        if (prefab != null)
        {
            spawner.prefabsBasura = new[]
            {
                new Trash_Spawn.TipoBasura { prefab = prefab, probabilidad = 10 }
            };
        }
    }

    private static void AjustarIluminacionMuelle()
    {
        Light[] luces = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Light l in luces)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Ajustar luz direccional Chaos Docks");
                l.color = new Color(0.88f, 0.96f, 1.0f);
                l.intensity = 1.2f;
                l.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
                EditorUtility.SetDirty(l);
                break;
            }
        }
    }

    private static Transform CrearGrupo(Transform parent, string nombre)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject CrearBloque(string nombre, Transform parent, Vector3 pos, Vector3 escala, Material mat, bool conCollider = true)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = nombre;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = escala;

        if (!conCollider)
        {
            Collider col = obj.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        if (mat != null)
        {
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        return obj;
    }

    private static Material CrearOGuardarMaterial(string nombre, Color color, float metallic, float smoothness, bool transparente = false)
    {
        string ruta = $"{CarpetaMateriales}/{nombre}.mat";
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);

        if (transparente)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
        }

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static PhysicsMaterial CrearOGuardarPhysicsMaterial(string nombre, float dynamicFriction, float staticFriction)
    {
        string ruta = $"{CarpetaMateriales}/{nombre}.physicMaterial";
        PhysicsMaterial existente = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(ruta);
        if (existente != null) return existente;

        PhysicsMaterial pm = new PhysicsMaterial(nombre)
        {
            dynamicFriction = dynamicFriction,
            staticFriction = staticFriction,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };

        AssetDatabase.CreateAsset(pm, ruta);
        return pm;
    }

    private static void AsegurarCarpeta(string rutaCarpeta)
    {
        if (AssetDatabase.IsValidFolder(rutaCarpeta)) return;

        string[] partes = rutaCarpeta.Split('/');
        string actual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string siguiente = $"{actual}/{partes[i]}";
            if (!AssetDatabase.IsValidFolder(siguiente))
            {
                AssetDatabase.CreateFolder(actual, partes[i]);
            }
            actual = siguiente;
        }
    }
}
