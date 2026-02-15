using System.Collections;
using UnityEngine;

public class AICore : MonoBehaviour
{
    [Header("Components")]
    public MemorySystem memory;
    public PerceptionSystem perception;
    public OllamaConnector ollama;
    public ActionExecutor executor;
    public ContextualMemory contextMemory;

    [Header("Settings")]
    public float decisionInterval = 12f;
    public bool autoStart = true;
    public bool useVisionAnalysis = false;

    [Header("Psychology Control")]
    [Tooltip("Decay rate para evitar que todos los valores lleguen a 1.0")]
    public float emotionDecayRate = 0.05f;

    private PsychologicalProfile currentPsychology;
    private bool isThinking = false;
    private bool isFirstPrompt = true;
    private bool isFirstDecision = true;

    // Tracking de acciones recientes para evitar loops
    private System.Collections.Generic.Queue<string> recentActions = new System.Collections.Generic.Queue<string>();
    private const int MAX_RECENT_ACTIONS = 10;

    void Start()
    {
        if (autoStart)
        {
            memory.StartNewSession();
            currentPsychology = memory.GetMemory().psychology;

            if (contextMemory != null)
            {
                contextMemory.Initialize();
            }

            StartCoroutine(CognitiveLoop());
        }
    }

    IEnumerator CognitiveLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(decisionInterval);

            if (!isThinking)
            {
                StartCoroutine(ThinkAndAct());
            }
        }
    }

    IEnumerator ThinkAndAct()
    {
        isThinking = true;
        Debug.Log("[AICore] === Iniciando ciclo cognitivo ===");

        // 1. PERCIBIR
        WorldSnapshot world = perception.AnalyzeWorld();
        memory.UpdateWorldSnapshot(world);

        string visualDesc = useVisionAnalysis
            ? perception.GetDetailedVisualDescription()
            : perception.GetVisualDescription();

        Debug.Log($"[AICore] Percepción: {visualDesc}");

        // 2. ACTUALIZAR PSICOLOGÍA (con decay)
        UpdatePsychologyWithDecay(world);

        // 3. CONSTRUIR PROMPT (usando ContextualMemory)
        string prompt = BuildContextualPrompt(visualDesc);

        // ═══════════ AÑADIDO: META-REFLEXIÓN CADA 10 ACCIONES ═══════════
        int totalActions = memory.GetMemory().episodes.Count;
        if (totalActions > 0 && totalActions % 10 == 0)
        {
            Debug.Log($"[AICore] 🧠 Activando meta-reflexión (acción #{totalActions})");

            prompt += @"

🧠 META-REFLEXIÓN (cada 10 acciones):
Has realizado 10 acciones. Antes de continuar, reflexiona:
1. ¿Qué patrón general estás creando?
2. ¿Es intencional o estás en un loop inconsciente?
3. ¿Qué le falta a tu mundo?
4. ¿Deberías cambiar de estrategia?

Responde considerando esta reflexión.";
        }
        // ═══════════ FIN AÑADIDO ═══════════

        // 4. CONSULTAR A OLLAMA
        bool responseReceived = false;
        string aiDecision = "";

        yield return ollama.SendPrompt(
            prompt,
            response =>
            {
                aiDecision = response;
                responseReceived = true;
            },
            error =>
            {
                Debug.LogError($"[AICore] Error de Ollama: {error}");
                responseReceived = true;
            }
        );

        // Esperar respuesta
        while (!responseReceived)
            yield return null;

        // 5. EJECUTAR DECISIÓN
        if (!string.IsNullOrEmpty(aiDecision))
        {
            Debug.Log($"[AICore] Decisión IA:\n{aiDecision}");
            executor.ExecuteDecision(aiDecision, this);

            // Registrar acción en historial reciente
            string action = ExtractAction(aiDecision);
            TrackRecentAction(action);
        }

        isFirstDecision = false;
        isThinking = false;
    }

    /// <summary>
    /// Actualiza psicología con decay natural para evitar saturación
    /// </summary>
    private void UpdatePsychologyWithDecay(WorldSnapshot world)
    {
        var mem = memory.GetMemory();

        // === DECAY NATURAL ===
        // Todas las emociones decaen hacia 0.5 (equilibrio)
        currentPsychology.boredom = Mathf.Lerp(currentPsychology.boredom, 0.5f, emotionDecayRate);
        currentPsychology.frustration = Mathf.Lerp(currentPsychology.frustration, 0.5f, emotionDecayRate);
        currentPsychology.satisfaction = Mathf.Lerp(currentPsychology.satisfaction, 0.5f, emotionDecayRate);

        // === ACTUALIZACIONES BASADAS EN MUNDO ===

        // Boredom: aumenta si hay pocos objetos o si no hay cambios
        if (world.totalObjects < 10)
            currentPsychology.boredom += 0.05f;

        if (world.totalObjects == mem.lastWorldState.totalObjects)
            currentPsychology.boredom += 0.02f; // Nada cambió
        else
            currentPsychology.boredom -= 0.1f; // Algo nuevo pasó

        // Satisfaction: basado en objetos creados y scripts
        float objectScore = Mathf.Clamp01(world.totalObjects / 50f);
        float scriptScore = Mathf.Clamp01(mem.codeKnowledge.totalScriptsGenerated / 10f);
        currentPsychology.satisfaction = (objectScore + scriptScore) / 2f;

        // Curiosity: aumenta con boredom, disminuye con satisfaction alta
        currentPsychology.curiosity = 0.5f + currentPsychology.boredom * 0.3f - currentPsychology.satisfaction * 0.2f;

        // Frustration: aumenta si últimas acciones fallaron
        if (mem.episodes.Count > 0)
        {
            var last3 = mem.episodes.GetRange(
                Mathf.Max(0, mem.episodes.Count - 3),
                Mathf.Min(3, mem.episodes.Count)
            );

            int failedActions = 0;
            foreach (var ep in last3)
            {
                if (!ep.successful) failedActions++;
            }

            if (failedActions >= 2)
                currentPsychology.frustration += 0.15f;
            else if (failedActions == 0)
                currentPsychology.frustration -= 0.1f;
        }

        // Order vs Chaos: evoluciona lentamente basado en comportamiento
        if (DetectPatternInRecentActions())
            currentPsychology.order += 0.01f;
        else
            currentPsychology.chaos += 0.01f;

        // === CLAMP VALORES ===
        currentPsychology.curiosity = Mathf.Clamp01(currentPsychology.curiosity);
        currentPsychology.boredom = Mathf.Clamp01(currentPsychology.boredom);
        currentPsychology.satisfaction = Mathf.Clamp01(currentPsychology.satisfaction);
        currentPsychology.frustration = Mathf.Clamp01(currentPsychology.frustration);
        currentPsychology.order = Mathf.Clamp01(currentPsychology.order);
        currentPsychology.chaos = Mathf.Clamp01(currentPsychology.chaos);

        memory.UpdatePsychology(currentPsychology);

        Debug.Log($"[Psychology] Curiosity:{currentPsychology.curiosity:F2} Boredom:{currentPsychology.boredom:F2} Satisfaction:{currentPsychology.satisfaction:F2} Frustration:{currentPsychology.frustration:F2}");
    }

    private string BuildContextualPrompt(string visualDesc)
    {
        if (contextMemory == null)
        {
            return BuildBasicPrompt(visualDesc);
        }

        // Primer prompt: contexto completo
        if (isFirstDecision)
        {
            return contextMemory.GetInitialPrompt(visualDesc, currentPsychology);
        }

        // Prompts siguientes: incremental
        var mem = memory.GetMemory();
        string lastAction = mem.episodes.Count > 0 ? mem.episodes[mem.episodes.Count - 1].action : "ninguna";
        string lastOutcome = mem.episodes.Count > 0 ? mem.episodes[mem.episodes.Count - 1].outcome : "ninguno";

        return contextMemory.GetIncrementalPrompt(visualDesc, currentPsychology, lastAction, lastOutcome);
    }

    private string BuildBasicPrompt(string visualDesc)
    {
        return $@"Eres una IA autónoma en un mundo 3D.

PSICOLOGÍA:
Curiosidad:{currentPsychology.curiosity:F2} Aburrimiento:{currentPsychology.boredom:F2}

PERCEPCIÓN:
{visualDesc}

ACCIONES: CREATE_CUBE/SPHERE/CYLINDER [color], OBSERVE, MODIFY_EXISTING, WRITE_SCRIPT

FORMATO:
ACTION: [acción]
REASONING: [por qué]
EMOTION: [cómo te sientes]";
    }

    /// <summary>
    /// Detecta si hay un patrón en acciones recientes
    /// </summary>
    private bool DetectPatternInRecentActions()
    {
        if (recentActions.Count < 4) return false;

        var actions = recentActions.ToArray();

        // Detectar alternancia A-B-A-B
        if (actions.Length >= 4)
        {
            if (actions[0] == actions[2] && actions[1] == actions[3] && actions[0] != actions[1])
                return true;
        }

        return false;
    }

    private void TrackRecentAction(string action)
    {
        recentActions.Enqueue(action);
        if (recentActions.Count > MAX_RECENT_ACTIONS)
            recentActions.Dequeue();
    }

    private string ExtractAction(string response)
    {
        int actionIndex = response.IndexOf("ACTION:");
        if (actionIndex == -1) return "UNKNOWN";

        int lineEnd = response.IndexOf("\n", actionIndex);
        string actionLine = lineEnd > actionIndex
            ? response.Substring(actionIndex + 7, lineEnd - actionIndex - 7)
            : response.Substring(actionIndex + 7);

        actionLine = actionLine.Trim().Replace("**", "").Split(' ')[0];

        return actionLine;
    }

    public void RecordEpisode(string action, string reasoning, string emotion, string outcome, bool success)
    {
        memory.AddEpisode(new MemoryEpisode
        {
            action = action,
            reasoning = reasoning,
            emotion = emotion,
            outcome = outcome,
            successful = success
        });

        // Actualizar frustration en tiempo real
        if (!success)
        {
            currentPsychology.frustration += 0.1f;
            currentPsychology.frustration = Mathf.Clamp01(currentPsychology.frustration);
        }
        else
        {
            currentPsychology.satisfaction += 0.05f;
            currentPsychology.satisfaction = Mathf.Clamp01(currentPsychology.satisfaction);
        }

        memory.UpdatePsychology(currentPsychology);
    }

    // ═══════════ AÑADIDO: Método para obtener memoria ═══════════
    public AIMemoryData GetMemory()
    {
        return memory.GetMemory();
    }
}