using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generador automático del Mapa 3 ("Scrap Reactor"):
/// Anillo exterior + foso ácido central + isla del reactor con chatarra XL + 4 pasarelas radiales.
/// Uso en Unity: menú superior CAOS Cleaners -> Construir Mapa 3 (Scrap Reactor).
/// </summary>
public static class ScrapReactorMap3Builder
{
    private const string RutaEscenaMapa3 = "Assets/Scenes/map_3.unity";
    private const string CarpetaMateriales = "Assets/Scenes/Materials/Map3";
    private const string NombreRaizMapa = "--- SCRAP_REACTOR_MAP3 ---";

    private const string RutaPrefabRecicladora = "Assets/PreFabs/Recicladora.prefab";
    private const string RutaPrefabBasuraPeq = "Assets/PreFabs/BottleTrash_SMALL.prefab";
    private const string RutaPrefabBasuraMed = "Assets/PreFabs/MidTrash_.prefab";
    private const string RutaPrefabBasuraXL = "Assets/PreFabs/Big_TrashBag.prefab";

    [MenuItem("CAOS Cleaners/Construir Mapa 3 (Scrap Reactor)")]
    public static void ConstruirMapa3()
    {
        Scene escenaActiva = SceneManager.GetActiveScene();
        if (escenaActiva.path != RutaEscenaMapa3)
        {
            bool abrir = EditorUtility.DisplayDialog(
                "Abrir escena map_3",
                $"La escena actual es '{escenaActiva.name}'.\n¿Quieres abrir '{RutaEscenaMapa3}' antes de construir Scrap Reactor?",
                "Abrir map_3",
                "Construir en escena actual"
            );

            if (abrir)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                escenaActiva = EditorSceneManager.OpenScene(RutaEscenaMapa3, OpenSceneMode.Single);
            }
        }

        AsegurarCarpeta(CarpetaMateriales);

        GameObject previo = GameObject.Find(NombreRaizMapa);
        if (previo != null)
        {
            Undo.DestroyObjectImmediate(previo);
        }

        DesactivarPlaceholdersAntiguos();

        GameObject root = new GameObject(NombreRaizMapa);
        Undo.RegisterCreatedObjectUndo(root, "Construir Scrap Reactor (Mapa 3)");

        // Paleta Reactor Tóxico (grafito morado oscuro + verde neón + detalles amarillos)
        Material matAnillo = CrearOGuardarMaterial("Mat_Reactor_Anillo", new Color(0.14f, 0.13f, 0.20f), 0.30f, 0.45f);
        Material matIsla = CrearOGuardarMaterial("Mat_Reactor_IslaCentral", new Color(0.20f, 0.24f, 0.28f), 0.45f, 0.55f);
        Material matPasarela = CrearOGuardarMaterial("Mat_Reactor_Pasarela", new Color(0.18f, 0.36f, 0.26f), 0.35f, 0.50f);
        Material matMuro = CrearOGuardarMaterial("Mat_Reactor_MuroMorado", new Color(0.22f, 0.14f, 0.30f), 0.25f, 0.35f);
        Material matNeon = CrearOGuardarMaterial("Mat_Reactor_NeonVerde", new Color(0.28f, 0.96f, 0.44f), 0.10f, 0.70f);
        Material matAcido = CrearOGuardarMaterial("Mat_Reactor_Acido", new Color(0.16f, 0.85f, 0.32f, 0.86f), 0.05f, 0.92f, transparente: true);
        Material matResiduo = CrearOGuardarMaterial("Mat_Reactor_ResiduoDeslizante", new Color(0.55f, 1.0f, 0.25f, 0.78f), 0.05f, 0.94f, transparente: true);

        PhysicsMaterial physResiduo = CrearOGuardarPhysicsMaterial("Phys_Residuo_Toxico", 0.05f, 0.05f);

        // 1. ANILLO EXTERIOR (~44 x 44 m) RODEANDO EL FOSO CENTRAL (hueco interior de X=-9..+9, Z=-9..+9)
        Transform grpEstructura = CrearGrupo(root.transform, "01_Anillo_Y_Reactor");

        // 4 tramos del anillo exterior (superficie Y=0)
        CrearBloque("Anillo_Norte", grpEstructura, new Vector3(0f, -0.6f, 15.5f), new Vector3(44f, 1.2f, 13f), matAnillo);
        CrearBloque("Anillo_Sur", grpEstructura, new Vector3(0f, -0.6f, -15.5f), new Vector3(44f, 1.2f, 13f), matAnillo);
        CrearBloque("Anillo_Oeste", grpEstructura, new Vector3(-15.5f, -0.6f, 0f), new Vector3(13f, 1.2f, 18f), matAnillo);
        CrearBloque("Anillo_Este", grpEstructura, new Vector3(15.5f, -0.6f, 0f), new Vector3(13f, 1.2f, 18f), matAnillo);

        // Bordes neón alrededor del foso interior
        CrearBloque("BordeFoso_N", grpEstructura, new Vector3(0f, 0.02f, 9.15f), new Vector3(18.6f, 0.04f, 0.3f), matNeon, conCollider: false);
        CrearBloque("BordeFoso_S", grpEstructura, new Vector3(0f, 0.02f, -9.15f), new Vector3(18.6f, 0.04f, 0.3f), matNeon, conCollider: false);
        CrearBloque("BordeFoso_O", grpEstructura, new Vector3(-9.15f, 0.02f, 0f), new Vector3(0.3f, 0.04f, 18.6f), matNeon, conCollider: false);
        CrearBloque("BordeFoso_E", grpEstructura, new Vector3(9.15f, 0.02f, 0f), new Vector3(0.3f, 0.04f, 18.6f), matNeon, conCollider: false);

        // 2. ISLA CENTRAL DEL REACTOR (8 x 8 m)
        CrearBloque("Isla_Reactor_Central", grpEstructura, new Vector3(0f, -0.35f, 0f), new Vector3(8f, 0.7f, 8f), matIsla);
        CrearBloque("Isla_Borde_N", grpEstructura, new Vector3(0f, 0.02f, 3.85f), new Vector3(8f, 0.04f, 0.3f), matNeon, conCollider: false);
        CrearBloque("Isla_Borde_S", grpEstructura, new Vector3(0f, 0.02f, -3.85f), new Vector3(8f, 0.04f, 0.3f), matNeon, conCollider: false);

        // 3. 4 PASARELAS RADIALES ESTRECHAS (conectan Z/X ±4 con ±9 -> longitud 5.4m, ancho 2.6m)
        CrearBloque("Pasarela_Norte", grpEstructura, new Vector3(0f, -0.25f, 6.5f), new Vector3(2.6f, 0.5f, 5.4f), matPasarela);
        CrearBloque("Pasarela_Sur", grpEstructura, new Vector3(0f, -0.25f, -6.5f), new Vector3(2.6f, 0.5f, 5.4f), matPasarela);
        CrearBloque("Pasarela_Oeste", grpEstructura, new Vector3(-6.5f, -0.25f, 0f), new Vector3(5.4f, 0.5f, 2.6f), matPasarela);
        CrearBloque("Pasarela_Este", grpEstructura, new Vector3(6.5f, -0.25f, 0f), new Vector3(5.4f, 0.5f, 2.6f), matPasarela);

        // Placas de residuo tóxico deslizante en las pasarelas Norte y Sur
        GameObject resN = CrearBloque("Residuo_Pasarela_N", grpEstructura, new Vector3(0f, 0.015f, 6.5f), new Vector3(2.2f, 0.03f, 2.4f), matResiduo);
        if (resN.GetComponent<BoxCollider>() != null) resN.GetComponent<BoxCollider>().material = physResiduo;

        GameObject resS = CrearBloque("Residuo_Pasarela_S", grpEstructura, new Vector3(0f, 0.015f, -6.5f), new Vector3(2.2f, 0.03f, 2.4f), matResiduo);
        if (resS.GetComponent<BoxCollider>() != null) resS.GetComponent<BoxCollider>().material = physResiduo;

        // 4. FOSO ÁCIDO Y DEADZONE
        Transform grpAcido = CrearGrupo(root.transform, "02_FosoAcido_Y_DeadZone");
        CrearBloque("Acido_Foso", grpAcido, new Vector3(0f, -1.7f, 0f), new Vector3(80f, 0.2f, 80f), matAcido, conCollider: false);

        GameObject deadZoneObj = new GameObject("DeadZone_Reactor");
        deadZoneObj.transform.SetParent(grpAcido, false);
        deadZoneObj.transform.position = new Vector3(0f, -3.5f, 0f);
        BoxCollider dzCol = deadZoneObj.AddComponent<BoxCollider>();
        dzCol.isTrigger = true;
        dzCol.size = new Vector3(90f, 3f, 90f);
        deadZoneObj.AddComponent<DeadZone>();

        // 5. MUROS PARCIALES EXTERIORES (dejan las 4 esquinas semiabiertas para riesgo extra)
        Transform grpMuros = CrearGrupo(root.transform, "03_Muros_Y_Torres");
        CrearBloque("Muro_Ext_Norte", grpMuros, new Vector3(0f, 0.8f, 22.3f), new Vector3(22f, 1.6f, 0.8f), matMuro);
        CrearBloque("Muro_Ext_Sur", grpMuros, new Vector3(0f, 0.8f, -22.3f), new Vector3(22f, 1.6f, 0.8f), matMuro);
        CrearBloque("Muro_Ext_Oeste", grpMuros, new Vector3(-22.3f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 22f), matMuro);
        CrearBloque("Muro_Ext_Este", grpMuros, new Vector3(22.3f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 22f), matMuro);

        // Torres de energía decorativas en el borde exterior
        CrearBloque("Torre_NO", grpMuros, new Vector3(-20.8f, 1.5f, 20.8f), new Vector3(2.2f, 3.0f, 2.2f), matNeon);
        CrearBloque("Torre_NE", grpMuros, new Vector3(20.8f, 1.5f, 20.8f), new Vector3(2.2f, 3.0f, 2.2f), matNeon);
        CrearBloque("Torre_SO", grpMuros, new Vector3(-20.8f, 1.5f, -20.8f), new Vector3(2.2f, 3.0f, 2.2f), matNeon);
        CrearBloque("Torre_SE", grpMuros, new Vector3(20.8f, 1.5f, -20.8f), new Vector3(2.2f, 3.0f, 2.2f), matNeon);

        // 6. DOS RECICLADORAS EN EXTREMOS OPUESTOS (Norte y Sur del anillo exterior)
        Transform grpRecicladoras = CrearGrupo(root.transform, "04_Recicladoras");
        ColocarOReposicionarRecicladoras(grpRecicladoras, new Vector3(0f, 0.05f, 17.5f), new Vector3(0f, 0.05f, -17.5f));

        // 7. SPAWNERS DE CHATARRA
        Transform grpSpawners = CrearGrupo(root.transform, "05_Trash_Spawners");
        GameObject prefabPeq = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraPeq);
        GameObject prefabMed = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraMed);
        GameObject prefabXL = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraXL);

        // Chatarra pequeña en las 4 esquinas del anillo (cerca de spawns)
        CrearTrashSpawner("Spawner_Peq_NO", grpSpawners, new Vector3(-15.5f, 0.8f, 15.5f), new Vector3(6f, 1f, 6f), prefabPeq, 1.3f, 5, 3);
        CrearTrashSpawner("Spawner_Peq_NE", grpSpawners, new Vector3(15.5f, 0.8f, 15.5f), new Vector3(6f, 1f, 6f), prefabPeq, 1.3f, 5, 3);
        CrearTrashSpawner("Spawner_Peq_SO", grpSpawners, new Vector3(-15.5f, 0.8f, -15.5f), new Vector3(6f, 1f, 6f), prefabPeq, 1.3f, 5, 3);
        CrearTrashSpawner("Spawner_Peq_SE", grpSpawners, new Vector3(15.5f, 0.8f, -15.5f), new Vector3(6f, 1f, 6f), prefabPeq, 1.3f, 5, 3);

        // Chatarra mediana en los tramos Oeste y Este del anillo
        CrearTrashSpawner("Spawner_Med_Oeste", grpSpawners, new Vector3(-16.0f, 0.8f, 0f), new Vector3(5.5f, 1f, 9f), prefabMed, 2.4f, 4, 2);
        CrearTrashSpawner("Spawner_Med_Este", grpSpawners, new Vector3(16.0f, 0.8f, 0f), new Vector3(5.5f, 1f, 9f), prefabMed, 2.4f, 4, 2);

        // Chatarra XL en la Isla Central del Reactor
        CrearTrashSpawner("Spawner_XL_ReactorCentral", grpSpawners, new Vector3(0f, 0.9f, 0f), new Vector3(4.5f, 1f, 4.5f), prefabXL, 4.5f, 2, 1);

        // 8. SPAWNS DE JUGADORES (P1-P4 en las 4 esquinas interiores del anillo mirando al reactor)
        Transform grpSpawns = CrearGrupo(root.transform, "06_Player_Spawns");
        Vector3[] posicionesSpawn =
        {
            new Vector3(-12.5f, 0.6f,  12.5f),
            new Vector3( 12.5f, 0.6f,  12.5f),
            new Vector3(-12.5f, 0.6f, -12.5f),
            new Vector3( 12.5f, 0.6f, -12.5f)
        };
        Quaternion[] rotacionesSpawn =
        {
            Quaternion.LookRotation(new Vector3( 12.5f, 0f, -12.5f)),
            Quaternion.LookRotation(new Vector3(-12.5f, 0f, -12.5f)),
            Quaternion.LookRotation(new Vector3( 12.5f, 0f,  12.5f)),
            Quaternion.LookRotation(new Vector3(-12.5f, 0f,  12.5f))
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject marker = new GameObject($"Spawn_P{i + 1}");
            marker.transform.SetParent(grpSpawns, false);
            marker.transform.SetPositionAndRotation(posicionesSpawn[i], rotacionesSpawn[i]);
        }

        ReposicionarJugadoresEnEscena(posicionesSpawn, rotacionesSpawn);

        // 9. DYNAMICSPLITSCREEN E ILUMINACIÓN TÓXICA
        DynamicSplitScreen split = Object.FindAnyObjectByType<DynamicSplitScreen>();
        if (split != null)
        {
            Undo.RecordObject(split, "Ajustar DynamicSplitScreen para Scrap Reactor");
            split.splitDistance = 11f;
            split.mergeDistance = 7.5f;
            EditorUtility.SetDirty(split);
        }

        AjustarIluminacionReactor();

        EditorSceneManager.MarkSceneDirty(escenaActiva);
        Selection.activeGameObject = root;
        Debug.Log("[ScrapReactorMap3Builder] Mapa 3 'Scrap Reactor' construido correctamente. Guarda la escena (Ctrl+S) para conservar los cambios.");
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

    private static void ColocarOReposicionarRecicladoras(Transform parent, Vector3 posNorte, Vector3 posSur)
    {
        Recicladora[] existentes = Object.FindObjectsByType<Recicladora>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existentes.Length >= 2)
        {
            Undo.RecordObject(existentes[0].transform, "Posicionar Recicladora Norte");
            existentes[0].transform.SetPositionAndRotation(posNorte, Quaternion.Euler(0f, 180f, 0f));
            existentes[0].gameObject.name = "Recicladora_A_Norte";

            Undo.RecordObject(existentes[1].transform, "Posicionar Recicladora Sur");
            existentes[1].transform.SetPositionAndRotation(posSur, Quaternion.identity);
            existentes[1].gameObject.name = "Recicladora_B_Sur";
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabRecicladora);
        if (prefab == null)
        {
            Debug.LogWarning($"[ScrapReactorMap3Builder] No se encontró {RutaPrefabRecicladora}.");
            return;
        }

        GameObject recA = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        recA.name = "Recicladora_A_Norte";
        recA.transform.SetPositionAndRotation(posNorte, Quaternion.Euler(0f, 180f, 0f));

        GameObject recB = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        recB.name = "Recicladora_B_Sur";
        recB.transform.SetPositionAndRotation(posSur, Quaternion.identity);
    }

    private static void ReposicionarJugadoresEnEscena(Vector3[] posiciones, Quaternion[] rotaciones)
    {
        Player_Movement[] jugadores = Object.FindObjectsByType<Player_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Player_Movement mov in jugadores)
        {
            int idx = Mathf.Clamp(mov.PlayerIndex, 0, 3);
            Undo.RecordObject(mov.transform, $"Posicionar P{idx + 1} en Scrap Reactor");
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

    private static void AjustarIluminacionReactor()
    {
        Light[] luces = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Light l in luces)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Ajustar luz direccional Scrap Reactor");
                l.color = new Color(0.84f, 1.0f, 0.88f);
                l.intensity = 1.15f;
                l.transform.rotation = Quaternion.Euler(55f, 45f, 0f);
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
