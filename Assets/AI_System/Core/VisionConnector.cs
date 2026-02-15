using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class VisionRequest
{
    public string model = "qwen3-vl:4b";
    public string prompt;
    public string[] images; // Base64 encoded images
    public bool stream = false;
    public VisionOptions options = new VisionOptions();
}

[System.Serializable]
public class VisionOptions
{
    public float temperature = 0.7f;
    public int num_predict = 512;
}

[System.Serializable]
public class VisionResponse
{
    public string response;
    public bool done;
}

public class VisionConnector : MonoBehaviour
{
    [Header("Connection Settings")]
    public string ollamaURL = "http://localhost:11434/api/generate";

    [Header("Model Settings")]
    public string visionModel = "qwen3-vl:4b";
    public float temperature = 0.7f;
    public int maxTokens = 512;

    [Header("Performance")]
    public bool logLatency = true;

    // ✅ Control de precarga
    private bool isModelLoaded = false;
    private bool isPreloading = false;

    void Start()
    {
        // Precargar modelo al inicio
        StartCoroutine(PreloadModel());
    }

    /// <summary>
    /// ✅ CORREGIDO: Precarga usando imagen JPG de prueba válida
    /// </summary>
    private IEnumerator PreloadModel()
    {
        if (isModelLoaded || isPreloading) yield break;

        isPreloading = true;
        Debug.Log($"[Vision] 🔄 Precargando modelo {visionModel}...");
        Debug.Log($"[Vision] Esto puede tardar 10-30s la primera vez...");

        // ✅ CRÍTICO: Crear imagen JPG de prueba en vez de PNG
        byte[] testImageJPG = CreateTestJPGImage();
        string base64TestImage = Convert.ToBase64String(testImageJPG);

        var preloadRequest = new VisionRequest
        {
            model = visionModel,
            prompt = "describe briefly",
            images = new string[] { base64TestImage },
            options = new VisionOptions
            {
                temperature = 0.1f,
                num_predict = 10
            }
        };

        string jsonRequest = JsonUtility.ToJson(preloadRequest);

        using (UnityWebRequest www = new UnityWebRequest(ollamaURL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.timeout = 120; // Primer load puede tardar

            float startTime = Time.realtimeSinceStartup;
            yield return www.SendWebRequest();
            float loadTime = Time.realtimeSinceStartup - startTime;

            if (www.result == UnityWebRequest.Result.Success)
            {
                isModelLoaded = true;
                Debug.Log($"[Vision] ✅ Modelo {visionModel} precargado en {loadTime:F1}s");
                Debug.Log($"[Vision] Siguientes requests serán ~2-4s");
            }
            else
            {
                Debug.LogWarning($"[Vision] ⚠️ No se pudo precargar (pero continuará funcionando)");
                Debug.LogWarning($"[Vision] Error: {www.error}");
                isModelLoaded = true; // Marcar como loaded para no bloquear
            }
        }

        isPreloading = false;
    }

    /// <summary>
    /// ✅ NUEVO: Crea imagen JPG de prueba válida (64x64 pixels - mínimo requerido es 32x32)
    /// </summary>
    private byte[] CreateTestJPGImage()
    {
        // Crear texture 64x64 gris (qwen3-vl requiere mínimo 32x32)
        Texture2D testTexture = new Texture2D(64, 64, TextureFormat.RGB24, false);
        Color[] pixels = new Color[64 * 64];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.gray;
        }
        testTexture.SetPixels(pixels);
        testTexture.Apply();

        // Convertir a JPG
        byte[] jpgBytes = testTexture.EncodeToJPG(75);

        // Cleanup
        DestroyImmediate(testTexture);

        Debug.Log($"[Vision] Imagen de prueba creada: {jpgBytes.Length / 1024}KB (64x64)");

        return jpgBytes;
    }

    public IEnumerator AnalyzeImage(byte[] imageBytes, string prompt, Action<string> onComplete, Action<string> onError)
    {
        // ✅ Esperar a que el modelo esté cargado (sin bloquear si falla)
        float waitTime = 0f;
        while (!isModelLoaded && waitTime < 30f)
        {
            yield return new WaitForSeconds(1f);
            waitTime += 1f;
        }

        float startTime = Time.realtimeSinceStartup;

        // Convertir imagen a base64
        string base64Image = Convert.ToBase64String(imageBytes);

        var request = new VisionRequest
        {
            model = visionModel,
            prompt = prompt,
            images = new string[] { base64Image },
            options = new VisionOptions
            {
                temperature = temperature,
                num_predict = maxTokens
            }
        };

        string jsonRequest = JsonUtility.ToJson(request);

        using (UnityWebRequest www = new UnityWebRequest(ollamaURL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.timeout = 60;

            if (logLatency)
                Debug.Log($"[Vision] Analizando imagen ({imageBytes.Length / 1024}KB)...");

            yield return www.SendWebRequest();

            float latency = Time.realtimeSinceStartup - startTime;

            if (www.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    VisionResponse response = JsonUtility.FromJson<VisionResponse>(www.downloadHandler.text);

                    if (logLatency)
                        Debug.Log($"[Vision] ✓ Análisis completado en {latency:F2}s");

                    onComplete?.Invoke(response.response);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Vision] Error parseando respuesta: {e.Message}");
                    onError?.Invoke($"Parse error: {e.Message}");
                }
            }
            else
            {
                Debug.LogError($"[Vision] Error después de {latency:F2}s: {www.error}");
                onError?.Invoke(www.error);
            }
        }
    }
}