using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class OllamaRequest
{                          //qwen3-coder:30b
    public string model = "qwen2.5:7b";
    public string prompt;
    public bool stream = false;
    public int keep_alive = 600;
    public OllamaOptions options = new OllamaOptions();
}

[System.Serializable]
public class OllamaOptions
{
    public float temperature = 0.8f;
    public int num_predict = 1024;
    public int num_ctx = 8192;
}

[System.Serializable]
public class OllamaResponse
{
    public string response;
    public bool done;
}

public class OllamaConnector : MonoBehaviour

{
    [Header("Connection Settings")]
    [Tooltip("Ollama endpoint\n\nLocal: http://localhost:11434/api/generate\nRemote: http://192.168.1.50:11434/api/generate")]
    public string ollamaURL = "http://localhost:11434/api/generate";

    [Header("Model Settings")]
    public string model = "qwen2.5:7b";
    public float temperature = 0.9f;
    public int maxTokens = 900;

    [Header("Performance")]
    public bool logLatency = true;

    private Dictionary<string, string> responseCache = new Dictionary<string, string>();
    public bool useCache = true;

    private void Start()
    {
        // Verificar conexión al inicio
        StartCoroutine(TestConnection());
    }

    private IEnumerator TestConnection()
    {
        Debug.Log($"[Ollama] Probando conexión a {ollamaURL}...");

        string testURL = ollamaURL.Replace("/api/generate", "/api/tags");

        using (UnityWebRequest www = UnityWebRequest.Get(testURL))
        {
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Ollama] ✓ Conectado exitosamente a {ollamaURL}");
            }
            else
            {
                Debug.LogError($"[Ollama] ✗ No se pudo conectar: {www.error}");
                Debug.LogError($"[Ollama] Verifica que Ollama esté corriendo en esa dirección");
            }
        }
    }


    public IEnumerator SendPrompt(string prompt, Action<string> onComplete, Action<string> onError)
    {
        float startTime = Time.realtimeSinceStartup;

        string promptHash = prompt.GetHashCode().ToString();

        if (useCache && responseCache.ContainsKey(promptHash))
        {
            Debug.Log("[Ollama] ⚡ Respuesta desde cache");
            onComplete?.Invoke(responseCache[promptHash]);
            yield break;
        }

        var request = new OllamaRequest
        {
            prompt = prompt,
            options = new OllamaOptions
            {
                temperature = 0.4f,
                num_predict = 1024

            }

        };

        string jsonRequest = JsonUtility.ToJson(request);

        using (UnityWebRequest www = new UnityWebRequest(ollamaURL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.timeout = 600; // 60 segundos timeout

            if (logLatency)
                Debug.Log($"[Ollama] Enviando prompt ({prompt.Length} chars) a {ollamaURL}...");


            yield return www.SendWebRequest();

            float latency = Time.realtimeSinceStartup - startTime;

            if (www.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    OllamaResponse response = JsonUtility.FromJson<OllamaResponse>(www.downloadHandler.text);

                    if (useCache && response != null)
                    {
                        responseCache[promptHash] = response.response;

                        // Limpiar cache si es muy grande
                        if (responseCache.Count > 50)
                            responseCache.Clear();
                    }
                    Debug.Log($"[Ollama] Respuesta recibida ({response.response.Length} chars)");
                    onComplete?.Invoke(response.response);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Ollama] Error parseando respuesta: {e.Message}");
                    onError?.Invoke($"Parse error: {e.Message}");
                }
            }
            else
            {
                Debug.LogError($"[Ollama] Error de red: {www.error}");
                onError?.Invoke(www.error);

            }

        }


    }
}