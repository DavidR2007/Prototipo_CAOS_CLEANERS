using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generador automático del Mapa 1 ("Central Plant") siguiendo GUIA_DISENO_MAPAS.md.
/// Uso en Unity: menú superior CAOS Cleaners -> Construir Mapa 1 (Central Plant).
/// </summary>
public static class CentralPlantMap1Builder
{
    private const string RutaEscenaMapa1 = "Assets/Scenes/map_1.unity";
    private const string CarpetaMateriales = "Assets/Scenes/Materials/Map1";
    private const string NombreRaizMapa = "--- CENTRAL_PLANT_MAP1 ---";

    private const string RutaPrefabRecicladora = "Assets/PreFabs/Recicladora.prefab";
    private const string RutaPrefabBasuraPeq = "Assets/PreFabs/BottleTrash_SMALL.prefab";
    private const string RutaPrefabBasuraMed = "Assets/PreFabs/MidTrash_.prefab";
    private const string RutaPrefabBasuraXL = "Assets/PreFabs/Big_TrashBag.prefab";

    [MenuItem("CAOS Cleaners/Construir Mapa 1 (Central Plant)")]
    public static void ConstruirMapa1()
    {
        Scene escenaActiva = SceneManager.GetActiveScene();
        if (escenaActiva.path != RutaEscenaMapa1)
        {
            bool abrir = EditorUtility.DisplayDialog(
                "Abrir escena map_1",
                $"La escena actual es '{escenaActiva.name}'.\n¿Quieres abrir '{RutaEscenaMapa1}' antes de construir Central Plant?",
                "Abrir map_1",
                "Construir en escena actual"
            );

            if (abrir)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                escenaActiva = EditorSceneManager.OpenScene(RutaEscenaMapa1, OpenSceneMode.Single);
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
        Undo.RegisterCreatedObjectUndo(root, "Construir Central Plant (Mapa 1)");

        // Materiales industriales cálidos (naranja / óxido / acero)
        Material matSuelo = CrearOGuardarMaterial("Mat_Planta_SueloAcero", new Color(0.22f, 0.23f, 0.26f), 0.25f, 0.40f);
        Material matPlataforma = CrearOGuardarMaterial("Mat_Planta_PlataformaCentral", new Color(0.32f, 0.30f, 0.29f), 0.35f, 0.50f);
        Material matRampa = CrearOGuardarMaterial("Mat_Planta_Rampa", new Color(0.68f, 0.36f, 0.14f), 0.20f, 0.42f);
        Material matMuro = CrearOGuardarMaterial("Mat_Planta_MuroOxido", new Color(0.42f, 0.22f, 0.16f), 0.25f, 0.30f);
        Material matSeguridad = CrearOGuardarMaterial("Mat_Planta_AmarilloPeligro", new Color(0.98f, 0.72f, 0.10f), 0.15f, 0.45f);
        Material matNaranja = CrearOGuardarMaterial("Mat_Planta_NaranjaIndustrial", new Color(0.92f, 0.40f, 0.10f), 0.30f, 0.45f);
        Material matFoso = CrearOGuardarMaterial("Mat_Planta_FosoOscuro", new Color(0.08f, 0.05f, 0.05f), 0.05f, 0.20f);

        // 1. SUELO PRINCIPAL (~42 x 32 m) CON 2 FOSOS ABIERTOS EN NORTE Y SUR
        Transform grpEstructura = CrearGrupo(root.transform, "01_Arena_Y_Plataforma");

        // Cuerpo principal central (42 x 1.2 x 24 -> Z de -12 a +12, superficie Y=0)
        CrearBloque("Suelo_Central", grpEstructura, new Vector3(0f, -0.6f, 0f), new Vector3(42f, 1.2f, 24f), matSuelo);

        // 4 esquinas extendidas (Z de ±12 a ±16), dejando un foso abierto de 16m en el centro Norte y Sur
        CrearBloque("Esquina_Noroeste", grpEstructura, new Vector3(-14.5f, -0.6f, 14f), new Vector3(13f, 1.2f, 4f), matSuelo);
        CrearBloque("Esquina_Noreste", grpEstructura, new Vector3(14.5f, -0.6f, 14f), new Vector3(13f, 1.2f, 4f), matSuelo);
        CrearBloque("Esquina_Suroeste", grpEstructura, new Vector3(-14.5f, -0.6f, -14f), new Vector3(13f, 1.2f, 4f), matSuelo);
        CrearBloque("Esquina_Sureste", grpEstructura, new Vector3(14.5f, -0.6f, -14f), new Vector3(13f, 1.2f, 4f), matSuelo);

        // Bandas amarillas de peligro junto a los fosos Norte y Sur
        CrearBloque("BordePeligro_Norte", grpEstructura, new Vector3(0f, 0.02f, 11.75f), new Vector3(16f, 0.04f, 0.5f), matSeguridad, conCollider: false);
        CrearBloque("BordePeligro_Sur", grpEstructura, new Vector3(0f, 0.02f, -11.75f), new Vector3(16f, 0.04f, 0.5f), matSeguridad, conCollider: false);

        // 2. PLATAFORMA CENTRAL ELEVADA (Y + 0.6 m) CON 4 RAMPAS ANCHAS
        CrearBloque("Plataforma_Central_Elevada", grpEstructura, new Vector3(0f, 0.3f, 0f), new Vector3(8.5f, 0.6f, 8.5f), matPlataforma);
        CrearBloque("Borde_Plataforma_N", grpEstructura, new Vector3(0f, 0.61f, 4.1f), new Vector3(8.5f, 0.03f, 0.3f), matSeguridad, conCollider: false);
        CrearBloque("Borde_Plataforma_S", grpEstructura, new Vector3(0f, 0.61f, -4.1f), new Vector3(8.5f, 0.03f, 0.3f), matSeguridad, conCollider: false);
        CrearBloque("Borde_Plataforma_E", grpEstructura, new Vector3(4.1f, 0.61f, 0f), new Vector3(0.3f, 0.03f, 8.5f), matSeguridad, conCollider: false);
        CrearBloque("Borde_Plataforma_O", grpEstructura, new Vector3(-4.1f, 0.61f, 0f), new Vector3(0.3f, 0.03f, 8.5f), matSeguridad, conCollider: false);

        // 4 Rampas anchas (Norte, Sur, Este, Oeste) conectando Y=0 con Y=0.6
        CrearRampa("Rampa_Norte", grpEstructura, new Vector3(0f, 0.22f, 5.55f), new Vector3(4.2f, 0.25f, 3.0f), Quaternion.Euler(11.5f, 0f, 0f), matRampa);
        CrearRampa("Rampa_Sur", grpEstructura, new Vector3(0f, 0.22f, -5.55f), new Vector3(4.2f, 0.25f, 3.0f), Quaternion.Euler(-11.5f, 0f, 0f), matRampa);
        CrearRampa("Rampa_Este", grpEstructura, new Vector3(5.55f, 0.22f, 0f), new Vector3(3.0f, 0.25f, 4.2f), Quaternion.Euler(0f, 0f, -11.5f), matRampa);
        CrearRampa("Rampa_Oeste", grpEstructura, new Vector3(-5.55f, 0.22f, 0f), new Vector3(3.0f, 0.25f, 4.2f), Quaternion.Euler(0f, 0f, 11.5f), matRampa);

        // 3. MUROS INDUSTRIALES DE CONTENCIÓN (dejan abiertos los 2 fosos centrales Norte y Sur)
        Transform grpMuros = CrearGrupo(root.transform, "02_Muros_Y_Decoracion");
        // Muros laterales Oeste y Este completos
        CrearBloque("Muro_Oeste", grpMuros, new Vector3(-21.4f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 32.8f), matMuro);
        CrearBloque("Muro_Este", grpMuros, new Vector3(21.4f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 32.8f), matMuro);

        // Muros en esquinas Norte y Sur (dejan el hueco central de X=-8 a X=+8 abierto hacia el DeadZone)
        CrearBloque("Muro_Norte_Oeste", grpMuros, new Vector3(-14.5f, 0.9f, 16.4f), new Vector3(13f, 1.8f, 0.8f), matMuro);
        CrearBloque("Muro_Norte_Este", grpMuros, new Vector3(14.5f, 0.9f, 16.4f), new Vector3(13f, 1.8f, 0.8f), matMuro);
        CrearBloque("Muro_Sur_Oeste", grpMuros, new Vector3(-14.5f, 0.9f, -16.4f), new Vector3(13f, 1.8f, 0.8f), matMuro);
        CrearBloque("Muro_Sur_Este", grpMuros, new Vector3(14.5f, 0.9f, -16.4f), new Vector3(13f, 1.8f, 0.8f), matMuro);

        // Pilares industriales decorativos en las 4 esquinas exteriores
        CrearBloque("Pilar_NO", grpMuros, new Vector3(-20.2f, 1.4f, 15.2f), new Vector3(1.8f, 2.8f, 1.8f), matNaranja);
        CrearBloque("Pilar_NE", grpMuros, new Vector3(20.2f, 1.4f, 15.2f), new Vector3(1.8f, 2.8f, 1.8f), matNaranja);
        CrearBloque("Pilar_SO", grpMuros, new Vector3(-20.2f, 1.4f, -15.2f), new Vector3(1.8f, 2.8f, 1.8f), matNaranja);
        CrearBloque("Pilar_SE", grpMuros, new Vector3(20.2f, 1.4f, -15.2f), new Vector3(1.8f, 2.8f, 1.8f), matNaranja);

        // 4. FONDO OSCURO DE FOSOS Y DEADZONE
        Transform grpDeadZone = CrearGrupo(root.transform, "03_Fosos_Y_DeadZone");
        CrearBloque("Fondo_Fosos", grpDeadZone, new Vector3(0f, -2.6f, 0f), new Vector3(70f, 0.2f, 58f), matFoso, conCollider: false);

        GameObject deadZoneObj = new GameObject("DeadZone_Fosos");
        deadZoneObj.transform.SetParent(grpDeadZone, false);
        deadZoneObj.transform.position = new Vector3(0f, -3.5f, 0f);
        BoxCollider dzCol = deadZoneObj.AddComponent<BoxCollider>();
        dzCol.isTrigger = true;
        dzCol.size = new Vector3(80f, 3f, 68f);
        deadZoneObj.AddComponent<DeadZone>();

        // 5. RECICLADORA CENTRAL (1 unidad sobre la plataforma elevada)
        Transform grpRecicladora = CrearGrupo(root.transform, "04_Recicladora_Central");
        ColocarOReposicionarRecicladoraCentral(grpRecicladora, new Vector3(0f, 0.62f, 0f));

        // 6. SPAWNERS DE CHATARRA (Anillo interior Peq, Pasillos Med, 4 Esquinas XL)
        Transform grpSpawners = CrearGrupo(root.transform, "05_Trash_Spawners");
        GameObject prefabPeq = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraPeq);
        GameObject prefabMed = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraMed);
        GameObject prefabXL = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraXL);

        // Anillo interior (radio ~7.5m): chatarra pequeña (Req 0)
        CrearTrashSpawner("Spawner_Peq_NO", grpSpawners, new Vector3(-6.8f, 0.8f, 6.2f), new Vector3(4.5f, 1f, 4.5f), prefabPeq, 1.3f, 4, 2);
        CrearTrashSpawner("Spawner_Peq_NE", grpSpawners, new Vector3(6.8f, 0.8f, 6.2f), new Vector3(4.5f, 1f, 4.5f), prefabPeq, 1.3f, 4, 2);
        CrearTrashSpawner("Spawner_Peq_SO", grpSpawners, new Vector3(-6.8f, 0.8f, -6.2f), new Vector3(4.5f, 1f, 4.5f), prefabPeq, 1.3f, 4, 2);
        CrearTrashSpawner("Spawner_Peq_SE", grpSpawners, new Vector3(6.8f, 0.8f, -6.2f), new Vector3(4.5f, 1f, 4.5f), prefabPeq, 1.3f, 4, 2);

        // Pasillos laterales Este/Oeste: chatarra mediana (Req 20)
        CrearTrashSpawner("Spawner_Med_Oeste", grpSpawners, new Vector3(-15.5f, 0.8f, 0f), new Vector3(5.5f, 1f, 8f), prefabMed, 2.5f, 4, 2);
        CrearTrashSpawner("Spawner_Med_Este", grpSpawners, new Vector3(15.5f, 0.8f, 0f), new Vector3(5.5f, 1f, 8f), prefabMed, 2.5f, 4, 2);

        // 4 Esquinas: chatarra grande (Req 40)
        CrearTrashSpawner("Spawner_XL_NO", grpSpawners, new Vector3(-16.5f, 0.8f, 13.0f), new Vector3(4.5f, 1f, 3.2f), prefabXL, 5.5f, 1, 1);
        CrearTrashSpawner("Spawner_XL_NE", grpSpawners, new Vector3(16.5f, 0.8f, 13.0f), new Vector3(4.5f, 1f, 3.2f), prefabXL, 5.5f, 1, 1);
        CrearTrashSpawner("Spawner_XL_SO", grpSpawners, new Vector3(-16.5f, 0.8f, -13.0f), new Vector3(4.5f, 1f, 3.2f), prefabXL, 5.5f, 1, 1);
        CrearTrashSpawner("Spawner_XL_SE", grpSpawners, new Vector3(16.5f, 0.8f, -13.0f), new Vector3(4.5f, 1f, 3.2f), prefabXL, 5.5f, 1, 1);

        // 7. SPAWNS DE JUGADORES (P1-P4 en los 4 cuadrantes a ~10-11m mirando hacia el centro)
        Transform grpSpawns = CrearGrupo(root.transform, "06_Player_Spawns");
        Vector3[] posicionesSpawn =
        {
            new Vector3(-9.5f, 0.6f,  6.5f), // P1 (NO)
            new Vector3( 9.5f, 0.6f,  6.5f), // P2 (NE)
            new Vector3(-9.5f, 0.6f, -6.5f), // P3 (SO)
            new Vector3( 9.5f, 0.6f, -6.5f)  // P4 (SE)
        };
        Quaternion[] rotacionesSpawn =
        {
            Quaternion.LookRotation(new Vector3( 9.5f, 0f, -6.5f)),
            Quaternion.LookRotation(new Vector3(-9.5f, 0f, -6.5f)),
            Quaternion.LookRotation(new Vector3( 9.5f, 0f,  6.5f)),
            Quaternion.LookRotation(new Vector3(-9.5f, 0f,  6.5f))
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject marker = new GameObject($"Spawn_P{i + 1}");
            marker.transform.SetParent(grpSpawns, false);
            marker.transform.SetPositionAndRotation(posicionesSpawn[i], rotacionesSpawn[i]);
        }

        ReposicionarJugadoresEnEscena(posicionesSpawn, rotacionesSpawn);

        // 8. AJUSTAR DYNAMICSPLITSCREEN E ILUMINACIÓN INDUSTRIAL CÁLIDA
        DynamicSplitScreen split = Object.FindAnyObjectByType<DynamicSplitScreen>();
        if (split != null)
        {
            Undo.RecordObject(split, "Ajustar DynamicSplitScreen para Central Plant");
            split.splitDistance = 11f;
            split.mergeDistance = 7.5f;
            EditorUtility.SetDirty(split);
        }

        AjustarIluminacionIndustrial();

        EditorSceneManager.MarkSceneDirty(escenaActiva);
        Selection.activeGameObject = root;
        Debug.Log("[CentralPlantMap1Builder] Mapa 1 'Central Plant' construido correctamente. Guarda la escena (Ctrl+S) para conservar los cambios.");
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

    private static void ColocarOReposicionarRecicladoraCentral(Transform parent, Vector3 pos)
    {
        Recicladora[] existentes = Object.FindObjectsByType<Recicladora>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existentes.Length >= 1)
        {
            Undo.RecordObject(existentes[0].transform, "Posicionar Recicladora Central");
            existentes[0].transform.SetPositionAndRotation(pos, Quaternion.identity);
            existentes[0].gameObject.name = "Recicladora_Central";

            // Si hubiese recicladoras extra heredadas, las desactivamos para respetar el diseño de 1 recicladora en Mapa 1
            for (int i = 1; i < existentes.Length; i++)
            {
                Undo.RecordObject(existentes[i].gameObject, "Desactivar recicladora extra en Mapa 1");
                existentes[i].gameObject.SetActive(false);
            }
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabRecicladora);
        if (prefab == null)
        {
            Debug.LogWarning($"[CentralPlantMap1Builder] No se encontró {RutaPrefabRecicladora}.");
            return;
        }

        GameObject rec = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        rec.name = "Recicladora_Central";
        rec.transform.SetPositionAndRotation(pos, Quaternion.identity);
    }

    private static void ReposicionarJugadoresEnEscena(Vector3[] posiciones, Quaternion[] rotaciones)
    {
        Player_Movement[] jugadores = Object.FindObjectsByType<Player_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Player_Movement mov in jugadores)
        {
            int idx = Mathf.Clamp(mov.PlayerIndex, 0, 3);
            Undo.RecordObject(mov.transform, $"Posicionar P{idx + 1} en Central Plant");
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

    private static void AjustarIluminacionIndustrial()
    {
        Light[] luces = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Light l in luces)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Ajustar luz direccional Central Plant");
                l.color = new Color(1.0f, 0.90f, 0.78f);
                l.intensity = 1.25f;
                l.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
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

    private static void CrearRampa(string nombre, Transform parent, Vector3 pos, Vector3 escala, Quaternion rot, Material mat)
    {
        GameObject obj = CrearBloque(nombre, parent, pos, escala, mat, conCollider: true);
        obj.transform.localRotation = rot;
    }

    private static Material CrearOGuardarMaterial(string nombre, Color color, float metallic, float smoothness)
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

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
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
