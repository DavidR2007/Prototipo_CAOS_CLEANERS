using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generador automático del Nivel Tutorial ("Training Lab"):
/// Arena cerrada, limpia y luminosa pensada para completar las 5 fases del TutorialManager sin frustración.
/// Uso en Unity: menú superior CAOS Cleaners -> Construir Nivel Tutorial.
/// </summary>
public static class TutorialMapBuilder
{
    private const string RutaEscenaTutorial = "Assets/Scenes/TUTORIAL.unity";
    private const string CarpetaMateriales = "Assets/Scenes/Materials/Tutorial";
    private const string NombreRaizMapa = "--- TRAINING_LAB_TUTORIAL ---";

    private const string RutaPrefabRecicladora = "Assets/PreFabs/Recicladora.prefab";
    private const string RutaPrefabBasuraPeq = "Assets/PreFabs/BottleTrash_SMALL.prefab";
    private const string RutaPrefabBasuraMed = "Assets/PreFabs/MidTrash_.prefab";

    [MenuItem("CAOS Cleaners/Construir Nivel Tutorial")]
    public static void ConstruirTutorial()
    {
        Scene escenaActiva = SceneManager.GetActiveScene();
        if (escenaActiva.path != RutaEscenaTutorial)
        {
            bool abrir = EditorUtility.DisplayDialog(
                "Abrir escena TUTORIAL",
                $"La escena actual es '{escenaActiva.name}'.\n¿Quieres abrir '{RutaEscenaTutorial}' antes de construir el Tutorial?",
                "Abrir TUTORIAL",
                "Construir en escena actual"
            );

            if (abrir)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                escenaActiva = EditorSceneManager.OpenScene(RutaEscenaTutorial, OpenSceneMode.Single);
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
        Undo.RegisterCreatedObjectUndo(root, "Construir Nivel Tutorial");

        // Paleta limpia de laboratorio de entrenamiento (azul claro, blanco, turquesa y amarillo)
        Material matSuelo = CrearOGuardarMaterial("Mat_Tut_Suelo", new Color(0.14f, 0.25f, 0.36f), 0.12f, 0.45f);
        Material matZonaCentral = CrearOGuardarMaterial("Mat_Tut_ZonaCentral", new Color(0.18f, 0.34f, 0.48f), 0.15f, 0.50f);
        Material matTurquesa = CrearOGuardarMaterial("Mat_Tut_Turquesa", new Color(0.18f, 0.84f, 0.86f), 0.10f, 0.65f);
        Material matMuro = CrearOGuardarMaterial("Mat_Tut_Muro", new Color(0.76f, 0.85f, 0.92f), 0.15f, 0.40f);
        Material matAmarillo = CrearOGuardarMaterial("Mat_Tut_Amarillo", new Color(1.00f, 0.80f, 0.20f), 0.15f, 0.45f);

        // 1. ARENA CERRADA Y SENCILLA (34 x 26 m, superficie en Y = 0)
        Transform grpArena = CrearGrupo(root.transform, "01_Arena_Entrenamiento");
        CrearBloque("Suelo_Principal", grpArena, new Vector3(0f, -0.6f, 0f), new Vector3(34f, 1.2f, 26f), matSuelo);
        CrearBloque("Zona_Central_Decorativa", grpArena, new Vector3(0f, 0.01f, -1.5f), new Vector3(14f, 0.02f, 10f), matZonaCentral, conCollider: false);

        // Líneas guía turquesas hacia la Recicladora (ayuda visual para Fase 5)
        CrearBloque("LineaGuia_Centro", grpArena, new Vector3(0f, 0.015f, 3.2f), new Vector3(0.45f, 0.02f, 8.5f), matTurquesa, conCollider: false);
        CrearBloque("Plataforma_Recicladora", grpArena, new Vector3(0f, 0.02f, 8.8f), new Vector3(6.8f, 0.04f, 5.4f), matTurquesa, conCollider: false);

        // Muros bajos perimetrales en los 4 lados (sin caídas frustrantes)
        Transform grpMuros = CrearGrupo(root.transform, "02_Muros_Seguridad");
        CrearBloque("Muro_Norte", grpMuros, new Vector3(0f, 0.75f, 13.4f), new Vector3(35.6f, 1.5f, 0.8f), matMuro);
        CrearBloque("Muro_Sur", grpMuros, new Vector3(0f, 0.75f, -13.4f), new Vector3(35.6f, 1.5f, 0.8f), matMuro);
        CrearBloque("Muro_Oeste", grpMuros, new Vector3(-17.4f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 26.0f), matMuro);
        CrearBloque("Muro_Este", grpMuros, new Vector3(17.4f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 26.0f), matMuro);

        // Postes amarillos en las 4 esquinas
        CrearBloque("Poste_NO", grpMuros, new Vector3(-16.4f, 1.1f, 12.4f), new Vector3(1.2f, 2.2f, 1.2f), matAmarillo);
        CrearBloque("Poste_NE", grpMuros, new Vector3(16.4f, 1.1f, 12.4f), new Vector3(1.2f, 2.2f, 1.2f), matAmarillo);
        CrearBloque("Poste_SO", grpMuros, new Vector3(-16.4f, 1.1f, -12.4f), new Vector3(1.2f, 2.2f, 1.2f), matAmarillo);
        CrearBloque("Poste_SE", grpMuros, new Vector3(16.4f, 1.1f, -12.4f), new Vector3(1.2f, 2.2f, 1.2f), matAmarillo);

        // DeadZone de respaldo muy por debajo (por seguridad física)
        GameObject dzObj = new GameObject("DeadZone_Seguridad");
        dzObj.transform.SetParent(grpMuros, false);
        dzObj.transform.position = new Vector3(0f, -6f, 0f);
        BoxCollider dzCol = dzObj.AddComponent<BoxCollider>();
        dzCol.isTrigger = true;
        dzCol.size = new Vector3(60f, 3f, 50f);
        dzObj.AddComponent<DeadZone>();

        // 3. RECICLADORA EN ZONA NORTE (fácil de ver y alcanzar)
        Transform grpRec = CrearGrupo(root.transform, "03_Recicladora");
        ColocarOReposicionarRecicladora(grpRec, new Vector3(0f, 0.05f, 8.8f));

        // 4. SPAWNERS SENCILLOS DE CHATARRA (para Fase 2 y demostración de tamaño)
        Transform grpSpawners = CrearGrupo(root.transform, "04_Trash_Spawners");
        GameObject prefabPeq = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraPeq);
        GameObject prefabMed = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabBasuraMed);

        CrearTrashSpawner("Spawner_Tut_Peq_Oeste", grpSpawners, new Vector3(-7.5f, 0.8f, 1.5f), new Vector3(5f, 1f, 6f), prefabPeq, 1.2f, 5, 3);
        CrearTrashSpawner("Spawner_Tut_Peq_Este", grpSpawners, new Vector3(7.5f, 0.8f, 1.5f), new Vector3(5f, 1f, 6f), prefabPeq, 1.2f, 5, 3);
        CrearTrashSpawner("Spawner_Tut_Peq_Centro", grpSpawners, new Vector3(0f, 0.8f, -1.5f), new Vector3(6f, 1f, 4.5f), prefabPeq, 1.2f, 4, 3);
        CrearTrashSpawner("Spawner_Tut_Med_Sur", grpSpawners, new Vector3(0f, 0.8f, -7.2f), new Vector3(5f, 1f, 3f), prefabMed, 3.0f, 2, 1);

        // 5. SPAWNS DE JUGADORES EN FILA / SEMICÍRCULO MIRANDO HACIA LA RECICLADORA
        Transform grpSpawns = CrearGrupo(root.transform, "05_Player_Spawns");
        Vector3[] posicionesSpawn =
        {
            new Vector3(-6.0f, 0.6f, -5.5f),
            new Vector3(-2.0f, 0.6f, -6.5f),
            new Vector3( 2.0f, 0.6f, -6.5f),
            new Vector3( 6.0f, 0.6f, -5.5f)
        };
        Quaternion[] rotacionesSpawn =
        {
            Quaternion.identity,
            Quaternion.identity,
            Quaternion.identity,
            Quaternion.identity
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject marker = new GameObject($"Spawn_P{i + 1}");
            marker.transform.SetParent(grpSpawns, false);
            marker.transform.SetPositionAndRotation(posicionesSpawn[i], rotacionesSpawn[i]);
        }

        ReposicionarJugadoresEnEscena(posicionesSpawn, rotacionesSpawn);

        // 6. DYNAMICSPLITSCREEN E ILUMINACIÓN LUMINOSA DE LABORATORIO
        DynamicSplitScreen split = Object.FindAnyObjectByType<DynamicSplitScreen>();
        if (split != null)
        {
            Undo.RecordObject(split, "Ajustar DynamicSplitScreen para Tutorial");
            split.splitDistance = 12f;
            split.mergeDistance = 8.5f;
            EditorUtility.SetDirty(split);
        }

        AjustarIluminacionTutorial();

        EditorSceneManager.MarkSceneDirty(escenaActiva);
        Selection.activeGameObject = root;
        Debug.Log("[TutorialMapBuilder] Nivel Tutorial construido correctamente. Guarda la escena (Ctrl+S) para conservar los cambios.");
    }

    private static void DesactivarPlaceholdersAntiguos()
    {
        string[] posiblesAntiguos = { "GROUND", "DEADZONE", "1", "1 (1)", "1 (3)", "1 (4)", "1 (5)", "1 (6)", "1 (7)", "1 (8)" };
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

    private static void ColocarOReposicionarRecicladora(Transform parent, Vector3 pos)
    {
        Recicladora[] existentes = Object.FindObjectsByType<Recicladora>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existentes.Length >= 1)
        {
            Undo.RecordObject(existentes[0].transform, "Posicionar Recicladora Tutorial");
            existentes[0].transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
            existentes[0].gameObject.name = "Recicladora_Tutorial";

            for (int i = 1; i < existentes.Length; i++)
            {
                Undo.RecordObject(existentes[i].gameObject, "Desactivar recicladora extra en Tutorial");
                existentes[i].gameObject.SetActive(false);
            }
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabRecicladora);
        if (prefab == null)
        {
            Debug.LogWarning($"[TutorialMapBuilder] No se encontró {RutaPrefabRecicladora}.");
            return;
        }

        GameObject rec = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        rec.name = "Recicladora_Tutorial";
        rec.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
    }

    private static void ReposicionarJugadoresEnEscena(Vector3[] posiciones, Quaternion[] rotaciones)
    {
        Player_Movement[] jugadores = Object.FindObjectsByType<Player_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Player_Movement mov in jugadores)
        {
            int idx = Mathf.Clamp(mov.PlayerIndex, 0, 3);
            Undo.RecordObject(mov.transform, $"Posicionar P{idx + 1} en Tutorial");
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

    private static void AjustarIluminacionTutorial()
    {
        Light[] luces = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Light l in luces)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Ajustar luz direccional Tutorial");
                l.color = new Color(0.95f, 0.99f, 1.0f);
                l.intensity = 1.25f;
                l.transform.rotation = Quaternion.Euler(52f, -25f, 0f);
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
