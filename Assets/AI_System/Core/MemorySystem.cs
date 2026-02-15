using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class AIMemoryData
{
    public int currentSession = 0;
    public List<MemoryEpisode> episodes = new List<MemoryEpisode>();
    public PsychologicalProfile psychology = new PsychologicalProfile();
    public WorldSnapshot lastWorldState = new WorldSnapshot();
    public CodeMemory codeKnowledge = new CodeMemory();
}

[System.Serializable]
public class MemoryEpisode
{
    public int session;
    public string timestamp;
    public string action;           // "created_cube", "wrote_script", etc
    public string reasoning;        // Por qué lo hizo
    public string emotion;          // Cómo se sintió
    public string outcome;          // Qué pasó
    public bool successful;
}

[System.Serializable]
public class PsychologicalProfile
{
    public float curiosity = 0.5f;
    public float order = 0.5f;
    public float chaos = 0.3f;
    public float preservation = 0.4f;
    public float boredom = 0.0f;
    public float satisfaction = 0.5f;
    public float frustration = 0.0f;

    public Vector2 personalityAxis = Vector2.zero; // (orden-caos, simple-complejo)

    public List<string> colorPreferences = new List<string>();
    public string architecturalStyle = "undefined";
}

[System.Serializable]
public class WorldSnapshot
{
    public int totalObjects;
    public int totalScripts;
    public List<string> objectTypes = new List<string>();
    public string dominantColor;
    public float spatialDensity;
}

[System.Serializable]
public class CodeMemory
{
    public List<string> successfulPatterns = new List<string>();
    public List<CompilationError> pastErrors = new List<CompilationError>();
    public int totalScriptsGenerated = 0;
    public int totalBugsFixed = 0;
}

[System.Serializable]
public class CompilationError
{
    public string code;
    public string error;
    public string fix;
    public string timestamp;
}

public class MemorySystem : MonoBehaviour
{
    private string memoryFilePath;
    private AIMemoryData memory;

    void Awake()
    {
        memoryFilePath = Path.Combine(Application.dataPath, "AI_System/Data/AIMemory.json");
        LoadMemory();
    }

    public void LoadMemory()
    {
        if (File.Exists(memoryFilePath))
        {
            string json = File.ReadAllText(memoryFilePath);
            memory = JsonUtility.FromJson<AIMemoryData>(json);
            Debug.Log($"[Memory] Cargada sesión {memory.currentSession} con {memory.episodes.Count} episodios");
        }
        else
        {
            memory = new AIMemoryData();
            Debug.Log("[Memory] Creando nueva memoria desde cero");
            SaveMemory();
        }
    }

    public void SaveMemory()
    {
        string json = JsonUtility.ToJson(memory, true);
        File.WriteAllText(memoryFilePath, json);
        Debug.Log($"[Memory] Guardada en {memoryFilePath}");
    }

    public void AddEpisode(MemoryEpisode episode)
    {
        episode.session = memory.currentSession;
        episode.timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        memory.episodes.Add(episode);

        // Mantener solo últimos 100 episodios
        if (memory.episodes.Count > 100)
            memory.episodes.RemoveAt(0);

        SaveMemory();
    }

    public void UpdatePsychology(PsychologicalProfile newState)
    {
        memory.psychology = newState;
        SaveMemory();
    }

    public void UpdateWorldSnapshot(WorldSnapshot snapshot)
    {
        memory.lastWorldState = snapshot;
        SaveMemory();
    }

    public AIMemoryData GetMemory() => memory;

    public void StartNewSession()
    {
        memory.currentSession++;
        Debug.Log($"[Memory] Nueva sesión #{memory.currentSession}");
        SaveMemory();
    }

    public string GetRecentHistory(int count = 5)
    {
        var recent = memory.episodes.Count > count
            ? memory.episodes.GetRange(memory.episodes.Count - count, count)
            : memory.episodes;

        string history = "";
        foreach (var ep in recent)
        {
            history += $"[Sesión {ep.session}] {ep.action}: {ep.reasoning} → {ep.outcome}\n";
        }
        return history;
    }
}