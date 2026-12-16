using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Construye desde cero un modelo 3D genérico y llamativo para los Power-Ups de Chaos Mode:
/// - Núcleo de cristal facetado (diamante procedural)
/// - Carcasa esférica translúcida
/// - Doble anillo orbital (toroides 3D procedurales)
/// - Satélites orbitales
/// - Aro indicador en el suelo (Ground Beacon)
/// </summary>
public static class ChaosPowerUpModel
{
    private static Mesh meshDiamante;
    private static Mesh meshToroideFino;
    private static Mesh meshToroideSuelo;

    public struct PartesAnimables
    {
        public Transform nucleo;
        public Transform anilloA;
        public Transform anilloB;
        public Transform grupoSatelites;
        public Transform aroSuelo;
    }

    public static PartesAnimables Construir(Transform parent, Color colorPrincipal, float alturaSobreSuelo)
    {
        AsegurarMallas();

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material matCristal = CrearMaterial(litShader, colorPrincipal, metallic: 0.25f, smoothness: 0.90f, emision: colorPrincipal * 1.45f);
        Material matAnilloColor = CrearMaterial(litShader, Color.Lerp(colorPrincipal, Color.white, 0.25f), metallic: 0.65f, smoothness: 0.85f, emision: colorPrincipal * 0.7f);
        Material matAnilloDorado = CrearMaterial(litShader, new Color(1.0f, 0.84f, 0.28f), metallic: 0.85f, smoothness: 0.90f, emision: new Color(0.45f, 0.32f, 0.05f));
        Material matCristalTranslucido = CrearMaterialTransparente(litShader, new Color(colorPrincipal.r, colorPrincipal.g, colorPrincipal.b, 0.22f), smoothness: 0.95f);
        Material matBeacon = CrearMaterialTransparente(litShader, new Color(colorPrincipal.r, colorPrincipal.g, colorPrincipal.b, 0.68f), smoothness: 0.80f, emision: colorPrincipal * 0.9f);

        // 1. Núcleo de cristal facetado (diamante)
        GameObject nucleoObj = CrearObjetoMalla("Core_Crystal", parent, meshDiamante, matCristal);
        nucleoObj.transform.localScale = new Vector3(0.55f, 0.75f, 0.55f);

        // 2. Carcasa translúcida esférica alrededor del cristal
        GameObject shellObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shellObj.name = "Glass_Shell";
        shellObj.transform.SetParent(parent, false);
        shellObj.transform.localScale = Vector3.one * 1.08f;
        Object.Destroy(shellObj.GetComponent<Collider>());
        Renderer shellRend = shellObj.GetComponent<Renderer>();
        if (shellRend != null) shellRend.sharedMaterial = matCristalTranslucido;

        // 3. Dos anillos orbitales (toroides) inclinados en ángulos opuestos
        GameObject ringAObj = CrearObjetoMalla("Orbit_Ring_A", parent, meshToroideFino, matAnilloDorado);
        ringAObj.transform.localRotation = Quaternion.Euler(28f, 0f, 18f);
        ringAObj.transform.localScale = Vector3.one * 0.92f;

        GameObject ringBObj = CrearObjetoMalla("Orbit_Ring_B", parent, meshToroideFino, matAnilloColor);
        ringBObj.transform.localRotation = Quaternion.Euler(-28f, 45f, -18f);
        ringBObj.transform.localScale = Vector3.one * 1.12f;

        // 4. Satélites (4 pequeños rombos orbitando)
        GameObject satGroup = new GameObject("Satellites");
        satGroup.transform.SetParent(parent, false);
        for (int i = 0; i < 4; i++)
        {
            float ang = i * Mathf.PI * 0.5f;
            GameObject sat = CrearObjetoMalla($"Spark_{i}", satGroup.transform, meshDiamante, matAnilloDorado);
            sat.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.85f, (i % 2 == 0 ? 0.14f : -0.14f), Mathf.Sin(ang) * 0.85f);
            sat.transform.localScale = new Vector3(0.14f, 0.20f, 0.14f);
        }

        // 5. Aro indicador en el suelo (para lectura cenital clara)
        GameObject beaconObj = CrearObjetoMalla("Ground_Beacon", parent, meshToroideSuelo, matBeacon);
        beaconObj.transform.localPosition = new Vector3(0f, -alturaSobreSuelo + 0.06f, 0f);
        beaconObj.transform.localScale = new Vector3(1.05f, 0.35f, 1.05f);

        return new PartesAnimables
        {
            nucleo = nucleoObj.transform,
            anilloA = ringAObj.transform,
            anilloB = ringBObj.transform,
            grupoSatelites = satGroup.transform,
            aroSuelo = beaconObj.transform
        };
    }

    private static GameObject CrearObjetoMalla(string nombre, Transform parent, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(parent, false);
        MeshFilter mf = obj.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return obj;
    }

    private static Material CrearMaterial(Shader shader, Color baseColor, float metallic, float smoothness, Color? emision = null)
    {
        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_Color", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);

        if (emision.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision.Value);
        }
        return mat;
    }

    private static Material CrearMaterialTransparente(Shader shader, Color baseColor, float smoothness, Color? emision = null)
    {
        Material mat = CrearMaterial(shader, baseColor, 0.1f, smoothness, emision);
        mat.SetFloat("_Surface", 1f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        return mat;
    }

    private static void AsegurarMallas()
    {
        if (meshDiamante == null) meshDiamante = CrearMallaDiamante(lados: 6, radioMedio: 0.65f, altura: 0.85f);
        if (meshToroideFino == null) meshToroideFino = CrearMallaToroide(radioMayor: 0.72f, radioMenor: 0.055f, segMayor: 28, segMenor: 10);
        if (meshToroideSuelo == null) meshToroideSuelo = CrearMallaToroide(radioMayor: 0.82f, radioMenor: 0.07f, segMayor: 32, segMenor: 8);
    }

    /// <summary>
    /// Genera un cristal facetado (bipirámide con banda central biselada) con normales planas para reflejos nítidos.
    /// </summary>
    private static Mesh CrearMallaDiamante(int lados, float radioMedio, float altura)
    {
        Vector3 top = new Vector3(0f, altura * 0.65f, 0f);
        Vector3 bottom = new Vector3(0f, -altura * 0.65f, 0f);
        float yBandaSup = altura * 0.16f;
        float yBandaInf = -altura * 0.16f;

        Vector3[] anilloSup = new Vector3[lados];
        Vector3[] anilloInf = new Vector3[lados];
        for (int i = 0; i < lados; i++)
        {
            float ang = (i / (float)lados) * Mathf.PI * 2f;
            float x = Mathf.Cos(ang) * radioMedio;
            float z = Mathf.Sin(ang) * radioMedio;
            anilloSup[i] = new Vector3(x, yBandaSup, z);
            anilloInf[i] = new Vector3(x, yBandaInf, z);
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        void AddTri(Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        for (int i = 0; i < lados; i++)
        {
            int next = (i + 1) % lados;
            // Corona superior
            AddTri(top, anilloSup[next], anilloSup[i]);
            // Banda central
            AddTri(anilloSup[i], anilloSup[next], anilloInf[next]);
            AddTri(anilloSup[i], anilloInf[next], anilloInf[i]);
            // Punta inferior
            AddTri(bottom, anilloInf[i], anilloInf[next]);
        }

        Mesh m = new Mesh { name = "Procedural_PowerUp_Gem" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>
    /// Genera un toroide 3D suave en el plano XZ.
    /// </summary>
    private static Mesh CrearMallaToroide(float radioMayor, float radioMenor, int segMayor, int segMenor)
    {
        int vertCount = (segMayor + 1) * (segMenor + 1);
        Vector3[] verts = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        int[] tris = new int[segMayor * segMenor * 6];

        int v = 0;
        for (int i = 0; i <= segMayor; i++)
        {
            float u = (i / (float)segMayor) * Mathf.PI * 2f;
            Vector3 centroTubo = new Vector3(Mathf.Cos(u) * radioMayor, 0f, Mathf.Sin(u) * radioMayor);
            Vector3 radialDir = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));

            for (int j = 0; j <= segMenor; j++)
            {
                float w = (j / (float)segMenor) * Mathf.PI * 2f;
                Vector3 normal = radialDir * Mathf.Cos(w) + Vector3.up * Mathf.Sin(w);
                verts[v] = centroTubo + normal * radioMenor;
                normals[v] = normal.normalized;
                v++;
            }
        }

        int t = 0;
        int stride = segMenor + 1;
        for (int i = 0; i < segMayor; i++)
        {
            for (int j = 0; j < segMenor; j++)
            {
                int a = i * stride + j;
                int b = (i + 1) * stride + j;
                int c = (i + 1) * stride + (j + 1);
                int d = i * stride + (j + 1);

                tris[t++] = a; tris[t++] = b; tris[t++] = d;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        }

        Mesh m = new Mesh { name = "Procedural_PowerUp_Torus" };
        m.vertices = verts;
        m.normals = normals;
        m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }
}
