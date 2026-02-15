using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerceptionSystem : MonoBehaviour
{
    [Header("Sensors")]
    public Camera visionCamera;
    public Transform aiPosition;
    public float perceptionRadius = 50f;

    [Header("Analysis Settings")]
    public LayerMask objectLayer = -1; // Todos los layers
    public int raycastGridSize = 5; // Grid 5x5 = 25 raycasts

    [Header("Screenshot Settings")]
    [Tooltip("Resolución del screenshot (menor = más rápido, mayor = más detalle)")]
    public int screenshotWidth = 512;
    public int screenshotHeight = 512;
    [Range(50, 100)]
    public int jpegQuality = 75; // Calidad JPEG (75 = buen balance)

    private RenderTexture cameraTexture;

    void Start()
    {
        // ✅ Usar resolución configurable
        cameraTexture = new RenderTexture(screenshotWidth, screenshotHeight, 24);
        visionCamera.targetTexture = cameraTexture;

        Debug.Log($"[Perception] Cámara configurada: {screenshotWidth}x{screenshotHeight}");
    }

    public WorldSnapshot AnalyzeWorld()
    {
        var snapshot = new WorldSnapshot();

        // Contar todos los GameObjects en el mundo
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        snapshot.totalObjects = allObjects.Length;

        // Analizar tipos
        Dictionary<string, int> typeCounts = new Dictionary<string, int>();
        foreach (var obj in allObjects)
        {
            if (obj.GetComponent<MeshRenderer>() != null)
            {
                string type = obj.name.Contains("Cube") ? "Cube" :
                             obj.name.Contains("Sphere") ? "Sphere" :
                             obj.name.Contains("Cylinder") ? "Cylinder" : "Other";

                if (!typeCounts.ContainsKey(type))
                    typeCounts[type] = 0;
                typeCounts[type]++;
            }
        }

        snapshot.objectTypes = typeCounts.Select(kv => $"{kv.Key}:{kv.Value}").ToList();

        // Contar scripts activos
        var scripts = FindObjectsOfType<MonoBehaviour>();
        snapshot.totalScripts = scripts.Length;

        // Densidad espacial
        float volume = Mathf.Pow(perceptionRadius * 2, 3);
        snapshot.spatialDensity = snapshot.totalObjects / volume;

        // Color dominante
        snapshot.dominantColor = AnalyzeDominantColor();

        return snapshot;
    }

    /// <summary>
    /// Análisis visual detallado usando raycasts
    /// </summary>
    public VisualAnalysis AnalyzeVisualField()
    {
        var analysis = new VisualAnalysis();

        // Grid de raycasts desde la cámara
        Vector3 camPos = visionCamera.transform.position;
        Vector3 camForward = visionCamera.transform.forward;
        Vector3 camRight = visionCamera.transform.right;
        Vector3 camUp = visionCamera.transform.up;

        float fov = visionCamera.fieldOfView;
        float aspectRatio = visionCamera.aspect;

        List<GameObject> visibleObjects = new List<GameObject>();
        Dictionary<string, int> shapeDistribution = new Dictionary<string, int>();
        Dictionary<string, int> colorDistribution = new Dictionary<string, int>();
        List<float> distances = new List<float>();

        // Grid scan
        for (int y = 0; y < raycastGridSize; y++)
        {
            for (int x = 0; x < raycastGridSize; x++)
            {
                // Normalizar coordenadas (-1 a 1)
                float normX = (x / (float)(raycastGridSize - 1)) * 2f - 1f;
                float normY = (y / (float)(raycastGridSize - 1)) * 2f - 1f;

                // Calcular dirección del raycast
                float angleX = normX * fov * aspectRatio * 0.5f * Mathf.Deg2Rad;
                float angleY = normY * fov * 0.5f * Mathf.Deg2Rad;

                Vector3 direction = (camForward + camRight * Mathf.Tan(angleX) + camUp * Mathf.Tan(angleY)).normalized;

                // Raycast
                RaycastHit hit;
                if (Physics.Raycast(camPos, direction, out hit, perceptionRadius, objectLayer))
                {
                    GameObject obj = hit.collider.gameObject;

                    if (!visibleObjects.Contains(obj))
                    {
                        visibleObjects.Add(obj);

                        // Analizar forma
                        string shape = "unknown";
                        if (obj.name.Contains("Sphere")) shape = "sphere";
                        else if (obj.name.Contains("Cube")) shape = "cube";
                        else if (obj.name.Contains("Cylinder")) shape = "cylinder";

                        if (!shapeDistribution.ContainsKey(shape))
                            shapeDistribution[shape] = 0;
                        shapeDistribution[shape]++;

                        // Analizar color
                        var renderer = obj.GetComponent<Renderer>();
                        if (renderer != null && renderer.material != null)
                        {
                            string colorName = GetColorName(renderer.material.color);
                            if (!colorDistribution.ContainsKey(colorName))
                                colorDistribution[colorName] = 0;
                            colorDistribution[colorName]++;
                        }

                        // Distancia
                        distances.Add(hit.distance);
                    }
                }
            }
        }

        // Llenar análisis
        analysis.visibleObjectCount = visibleObjects.Count;
        analysis.shapes = shapeDistribution.OrderByDescending(kv => kv.Value)
            .Select(kv => $"{kv.Key}:{kv.Value}").ToList();
        analysis.colors = colorDistribution.OrderByDescending(kv => kv.Value)
            .Select(kv => $"{kv.Key}:{kv.Value}").ToList();
        analysis.averageDistance = distances.Count > 0 ? distances.Average() : 0;
        analysis.closestDistance = distances.Count > 0 ? distances.Min() : 0;
        analysis.farthestDistance = distances.Count > 0 ? distances.Max() : 0;

        // Análisis de distribución espacial
        analysis.spatialDistribution = AnalyzeSpatialDistribution(visibleObjects);

        // Detectar patrones
        analysis.detectedPatterns = DetectPatterns(visibleObjects);

        return analysis;
    }

    private string AnalyzeSpatialDistribution(List<GameObject> objects)
    {
        if (objects.Count == 0) return "empty";
        if (objects.Count == 1) return "isolated";

        // Calcular centro de masa
        Vector3 centerOfMass = Vector3.zero;
        foreach (var obj in objects)
            centerOfMass += obj.transform.position;
        centerOfMass /= objects.Count;

        // Calcular desviación desde el centro
        float avgDeviation = 0;
        foreach (var obj in objects)
            avgDeviation += Vector3.Distance(obj.transform.position, centerOfMass);
        avgDeviation /= objects.Count;

        if (avgDeviation < 5f) return "clustered";
        if (avgDeviation < 15f) return "scattered";
        return "dispersed";
    }

    private List<string> DetectPatterns(List<GameObject> objects)
    {
        List<string> patterns = new List<string>();

        if (objects.Count < 3) return patterns;

        // Detectar simetría
        Vector3 centerOfMass = Vector3.zero;
        foreach (var obj in objects)
            centerOfMass += obj.transform.position;
        centerOfMass /= objects.Count;

        // Detectar objetos en movimiento
        int movingObjects = 0;
        foreach (var obj in objects)
        {
            var rb = obj.GetComponent<Rigidbody>();
            if (rb != null && rb.linearVelocity.magnitude > 0.1f)
                movingObjects++;
        }

        if (movingObjects > objects.Count / 2)
            patterns.Add("majority_moving");

        // Detectar líneas/círculos
        if (IsLinearArrangement(objects))
            patterns.Add("linear_arrangement");

        if (IsCircularArrangement(objects, centerOfMass))
            patterns.Add("circular_arrangement");

        return patterns;
    }

    private bool IsLinearArrangement(List<GameObject> objects)
    {
        if (objects.Count < 3) return false;

        // Simplificado: verificar si están alineados en algún eje
        var positions = objects.Select(o => o.transform.position).ToList();

        float xVariance = positions.Select(p => p.x).Distinct().Count();
        float zVariance = positions.Select(p => p.z).Distinct().Count();

        return xVariance < 2 || zVariance < 2;
    }

    private bool IsCircularArrangement(List<GameObject> objects, Vector3 center)
    {
        if (objects.Count < 4) return false;

        // Verificar si están a distancia similar del centro
        var distances = objects.Select(o => Vector3.Distance(o.transform.position, center)).ToList();
        float avgDistance = distances.Average();
        float variance = distances.Select(d => Mathf.Abs(d - avgDistance)).Average();

        return variance < avgDistance * 0.3f; // Menos del 30% de variación
    }

    private string AnalyzeDominantColor()
    {
        var renderers = FindObjectsOfType<MeshRenderer>();
        Dictionary<string, int> colorCounts = new Dictionary<string, int>();

        foreach (var renderer in renderers)
        {
            if (renderer.material != null)
            {
                Color c = renderer.material.color;
                string colorName = GetColorName(c);

                if (!colorCounts.ContainsKey(colorName))
                    colorCounts[colorName] = 0;
                colorCounts[colorName]++;
            }
        }

        return colorCounts.Count > 0
            ? colorCounts.OrderByDescending(kv => kv.Value).First().Key
            : "none";
    }

    private string GetColorName(Color c)
    {
        if (c.r > 0.7f && c.g < 0.4f && c.b < 0.4f) return "red";
        if (c.g > 0.7f && c.r < 0.4f && c.b < 0.4f) return "green";
        if (c.b > 0.7f && c.r < 0.4f && c.g < 0.4f) return "blue";
        if (c.r > 0.7f && c.g > 0.7f && c.b < 0.4f) return "yellow";
        if (c.r < 0.4f && c.g > 0.6f && c.b > 0.6f) return "cyan";
        if (c.r > 0.6f && c.g < 0.4f && c.b > 0.6f) return "magenta";
        if (c.r > 0.8f && c.g > 0.8f && c.b > 0.8f) return "white";
        if (c.r < 0.2f && c.g < 0.2f && c.b < 0.2f) return "black";
        if (c.r > 0.8f && c.g > 0.4f && c.b < 0.3f) return "orange";
        if (c.r > 0.5f && c.g < 0.3f && c.b > 0.5f) return "purple";
        return "mixed";
    }

    public string GetVisualDescription()
    {
        var snapshot = AnalyzeWorld();
        return $"Mundo contiene {snapshot.totalObjects} objetos ({string.Join(", ", snapshot.objectTypes)}). " +
               $"Color dominante: {snapshot.dominantColor}. Densidad: {snapshot.spatialDensity:F4}";
    }

    public string GetDetailedVisualDescription()
    {
        var analysis = AnalyzeVisualField();

        string desc = $"Veo {analysis.visibleObjectCount} objetos en mi campo visual.\n";

        if (analysis.shapes.Count > 0)
            desc += $"Formas: {string.Join(", ", analysis.shapes)}.\n";

        if (analysis.colors.Count > 0)
            desc += $"Colores visibles: {string.Join(", ", analysis.colors)}.\n";

        desc += $"Distancias: más cercano {analysis.closestDistance:F1}m, más lejano {analysis.farthestDistance:F1}m, promedio {analysis.averageDistance:F1}m.\n";
        desc += $"Distribución espacial: {analysis.spatialDistribution}.\n";

        if (analysis.detectedPatterns.Count > 0)
            desc += $"Patrones detectados: {string.Join(", ", analysis.detectedPatterns)}.\n";
        else
            desc += "No detecto patrones geométricos claros.\n";

        return desc;
    }

    /// <summary>
    /// ✅ CORREGIDO: Captura screenshot en formato compatible con modelos de visión
    /// </summary>
    public byte[] CaptureWorldScreenshot()
    {
        // Forzar render de la cámara
        visionCamera.Render();

        // Crear texture temporal para leer pixels
        RenderTexture.active = cameraTexture;
        Texture2D screenshot = new Texture2D(cameraTexture.width, cameraTexture.height, TextureFormat.RGB24, false);
        screenshot.ReadPixels(new Rect(0, 0, cameraTexture.width, cameraTexture.height), 0, 0);
        screenshot.Apply();
        RenderTexture.active = null;

        // ✅ CRÍTICO: Usar JPG en vez de PNG (mejor compatibilidad)
        byte[] imageBytes = screenshot.EncodeToJPG(jpegQuality);

        Debug.Log($"[Perception] Screenshot: {imageBytes.Length / 1024}KB ({cameraTexture.width}x{cameraTexture.height} JPG@{jpegQuality}%)");

        // ✅ IMPORTANTE: Destruir texture temporal para evitar memory leak
        DestroyImmediate(screenshot);

        return imageBytes;
    }

    /// <summary>
    /// ✅ NUEVO: Test de captura - guarda imagen a disco para debugging
    /// </summary>
    public void SaveTestScreenshot()
    {
        byte[] imageBytes = CaptureWorldScreenshot();
        string path = System.IO.Path.Combine(Application.dataPath, "test_screenshot.jpg");
        System.IO.File.WriteAllBytes(path, imageBytes);
        Debug.Log($"[Perception] Test screenshot guardado en: {path}");
    }
}


[System.Serializable]
public class VisualAnalysis
{
    public int visibleObjectCount;
    public List<string> shapes = new List<string>();
    public List<string> colors = new List<string>();
    public float averageDistance;
    public float closestDistance;
    public float farthestDistance;
    public string spatialDistribution;
    public List<string> detectedPatterns = new List<string>();
}