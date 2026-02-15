using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;

public class ActionExecutor : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject cubePrefab;
    public GameObject spherePrefab;
    public GameObject cylinderPrefab;

    [Header("Spawn Settings")]
    public Vector3 spawnCenter = Vector3.zero;
    public float spawnRadius = 20f;
    public float spawnHeight = 5f;

    [Header("Script Generation")]
    public DynamicCompiler compiler;
    public Transform scriptContainer; // Parent para objetos con scripts

    [Header("Vision System")]
    public PerceptionSystem perception;
    public VisionConnector visionConnector;
    public bool useVisionForObserve = true; // ✅ Activar/desactivar visión en OBSERVE

    [Header("Memory System")]
    public MemorySystem memory;

    // Cooldown para evitar spam de misma acción
    private string lastAction = "";
    private int sameActionCount = 0;
    private const int MAX_SAME_ACTION = 3;

    // ✅ NUEVO: Para manejar OBSERVE asíncrono
    private AICore currentAICore;
    private string currentObservationResult = "";

    public void ExecuteDecision(string aiResponse, AICore aiCore)
    {
        // ✅ Parsing mejorado - elimina ** y limpia
        string cleanResponse = aiResponse.Replace("**", "").Trim();

        string action = ExtractField(cleanResponse, "ACTION");
        string reasoning = ExtractField(cleanResponse, "REASONING");
        string emotion = ExtractField(cleanResponse, "EMOTION");

        // ✅ Limpiar action de espacios extra y normalizar
        action = action.Trim().ToUpper();

        Debug.Log($"[Executor] Ejecutando: {action}");
        Debug.Log($"[Executor] Razón: {reasoning}");
        Debug.Log($"[Executor] Emoción: {emotion}");

        // ✅ Cooldown check
        if (action == lastAction)
        {
            sameActionCount++;
            if (sameActionCount >= MAX_SAME_ACTION)
            {
                Debug.LogWarning($"[Executor] ⚠️ Bloqueado: {action} repetido {sameActionCount} veces. Forzando OBSERVE.");
                action = "OBSERVE";
                reasoning = "Bloqueado por repetición excesiva";
                sameActionCount = 0;
            }
        }
        else
        {
            sameActionCount = 1;
        }
        lastAction = action;

        bool success = false;
        string outcome = "";


        string[] actionParts = action.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);

        // ✅ Verificar que no esté vacío
        if (actionParts.Length == 0)
        {
            Debug.LogError($"[Executor] Acción vacía después de split. Response original:\n{aiResponse}");
            aiCore.RecordEpisode("EMPTY_ACTION", reasoning, emotion, "Acción no parseada correctamente", false);
            return;
        }

        string baseAction = actionParts[0];
        string parameter = actionParts.Length > 1 ? actionParts[1] : "";

        switch (baseAction)
        {
            case "CREATE_CUBE":
                success = CreateObject(cubePrefab, "Cube", parameter);
                outcome = success ? $"Cubo creado ({parameter})" : "Falló creación";
                break;

            case "CREATE_SPHERE":
                success = CreateObject(spherePrefab, "Sphere", parameter);
                outcome = success ? $"Esfera creada ({parameter})" : "Falló creación";
                break;

            case "CREATE_CYLINDER":
                success = CreateObject(cylinderPrefab, "Cylinder", parameter);
                outcome = success ? $"Cilindro creado ({parameter})" : "Falló creación";
                break;

            case "OBSERVE":
                // ✅ MEJORADO: Realmente observar con visión
                currentAICore = aiCore;
                StartCoroutine(ExecuteObserve(reasoning, emotion));
                return; // Salir temprano, el coroutine manejará el registro

            case "MODIFY_EXISTING":
                success = ModifyRandomObject();
                outcome = success ? "Objeto modificado" : "No había objetos para modificar";
                break;

            case "DESTROY_RANDOM":
                success = DestroyRandomObject();
                outcome = success ? "Objeto destruido" : "No había objetos para destruir";
                break;

            case "WRITE_SCRIPT":
                success = HandleScriptGeneration(cleanResponse, out outcome);
                break;

            default:
                Debug.LogWarning($"[Executor] Acción desconocida: {action}");
                outcome = "Acción no reconocida";
                break;
        }

        // Registrar en memoria


        aiCore.RecordEpisode(action, reasoning, emotion, outcome, success);
    }

    /// <summary>
    /// ✅ NUEVO: OBSERVE que realmente usa visión
    /// </summary>
    private IEnumerator ExecuteObserve(string reasoning, string emotion)
    {
        Debug.Log("[Executor] 👁️ IA decidió OBSERVAR con visión...");

        bool success = false;
        string outcome = "";

        // Verificar dependencias
        if (!useVisionForObserve || perception == null || visionConnector == null)
        {
            // Fallback a observación básica
            outcome = "Observando en silencio (sin visión)";
            success = true;
            Debug.Log("[Executor] OBSERVE sin visión (desactivado o componentes faltantes)");
        }
        else
        {
            // ✅ Capturar screenshot
            byte[] screenshot = perception.CaptureWorldScreenshot();

            if (screenshot == null || screenshot.Length == 0)
            {
                outcome = "Error capturando imagen";
                success = false;
                Debug.LogError("[Executor] No se pudo capturar screenshot");
            }
            else
            {
                // ✅ Analizar con modelo de visión
                bool visionComplete = false;
                string visionResult = "";

                yield return visionConnector.AnalyzeImage(
                    screenshot,
                    "Describe what you see in this 3D scene. What objects are present? What are their colors and arrangement? Be concise.",
                    result =>
                    {
                        visionResult = result;
                        visionComplete = true;
                    },
                    error =>
                    {
                        visionResult = $"Error de visión: {error}";
                        visionComplete = true;
                    }
                );

                // Esperar resultado
                float timeout = 30f;
                float elapsed = 0f;
                while (!visionComplete && elapsed < timeout)
                {
                    yield return new WaitForSeconds(0.5f);
                    elapsed += 0.5f;
                }

                if (visionComplete && !string.IsNullOrEmpty(visionResult))
                {
                    outcome = $"Observación visual: {visionResult}";
                    success = true;
                    currentObservationResult = visionResult;
                    Debug.Log($"[Executor] 👁️ Visión completada: {visionResult}");
                }
                else
                {
                    outcome = "Timeout en análisis visual";
                    success = false;
                    Debug.LogWarning("[Executor] Timeout esperando análisis visual");
                }
            }
        }

        // Registrar resultado
        if (currentAICore != null)
        {
            currentAICore.RecordEpisode("OBSERVE", reasoning, emotion, outcome, success);
        }
    }

    /// <summary>
    /// ✅ NUEVO: Obtener última observación visual (para usar en siguiente decisión)
    /// </summary>
    public string GetLastObservation()
    {
        return currentObservationResult;
    }

    /// <summary>
    /// ✅ MEJORADO: Crea objeto con color específico
    /// </summary>
    private bool CreateObject(GameObject prefab, string typeName, string colorName)
    {
        if (prefab == null)
        {
            Debug.LogError($"[Executor] Prefab para {typeName} no asignado!");
            return false;
        }

        Vector3 randomPos = spawnCenter + new Vector3(
            Random.Range(-spawnRadius, spawnRadius),
            spawnHeight,
            Random.Range(-spawnRadius, spawnRadius)
        );

        GameObject obj = Instantiate(prefab, randomPos, Random.rotation);
        obj.name = $"AI_{typeName}_{Time.frameCount}";
        obj.tag = "AICreated"; // ✅ Importante para tracking

        // ✅ Aplicar color si se especificó
        var renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            Color targetColor = ParseColor(colorName);
            renderer.material.color = targetColor;
        }

        Debug.Log($"[Executor] Creado {obj.name} en {randomPos} con color {colorName}");
        return true;
    }

    /// <summary>
    /// ✅ NUEVO: Modifica objeto random (cambia color, escala o rotación)
    /// </summary>
    private bool ModifyRandomObject()
    {
        GameObject[] aiObjects = GameObject.FindGameObjectsWithTag("AICreated");

        if (aiObjects.Length == 0)
        {
            Debug.Log("[Executor] No hay objetos para modificar");
            return false;
        }

        GameObject target = aiObjects[Random.Range(0, aiObjects.Length)];

        // Elegir tipo de modificación random
        int modType = Random.Range(0, 3);

        switch (modType)
        {
            case 0: // Cambiar color
                var renderer = target.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.material.color = Random.ColorHSV();
                    Debug.Log($"[Executor] Cambiado color de {target.name}");
                }
                break;

            case 1: // Cambiar escala
                float scaleFactor = Random.Range(0.5f, 2.0f);
                target.transform.localScale *= scaleFactor;
                Debug.Log($"[Executor] Cambiada escala de {target.name} x{scaleFactor:F2}");
                break;

            case 2: // Rotar
                target.transform.Rotate(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360));
                Debug.Log($"[Executor] Rotado {target.name}");
                break;
        }

        return true;
    }

    private bool DestroyRandomObject()
    {
        GameObject[] aiObjects = GameObject.FindGameObjectsWithTag("AICreated");

        if (aiObjects.Length == 0)
        {
            Debug.Log("[Executor] No hay objetos para destruir");
            return false;
        }

        GameObject target = aiObjects[Random.Range(0, aiObjects.Length)];
        Debug.Log($"[Executor] Destruyendo {target.name}");
        Destroy(target);
        return true;
    }

    /// <summary>
    /// ✅ MEJORADO: Maneja generación de scripts con DynamicCompiler
    /// </summary>
    private bool HandleScriptGeneration(string response, out string outcome)
    {
        if (compiler == null)
        {
            outcome = "Compiler no disponible";
            Debug.LogError("[Executor] DynamicCompiler no está asignado!");
            return false;
        }

        // Extraer className y código
        string className = ExtractField(response, "CLASSNAME");
        string code = ExtractCodeBlock(response);

        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log($"[DEBUG] RESPUESTA COMPLETA IA:\n{response}");
        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log($"[DEBUG] CLASSNAME EXTRAÍDO: '{className}'");
        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log($"[DEBUG] CÓDIGO EXTRAÍDO ({code.Length} chars):\n{code}");
        Debug.Log("═══════════════════════════════════════════════════");
        // ═══════════════════════════════════════════════════════

        if (string.IsNullOrEmpty(className) || string.IsNullOrEmpty(code))
        {
            outcome = "No se pudo extraer clase o código del prompt";
            Debug.LogError("[Executor] Script malformado en respuesta IA");
            return false;
        }

        Debug.Log($"[Executor] Intentando compilar script: {className}");
        Debug.Log($"[Executor] Código:\n{code}");

        // Compilar
        var result = compiler.CompileScript(code, className);

        if (!result.Success)
        {
            string errorsStr = string.Join("\n", result.Errors);
            outcome = $"Error de compilación: {result.Errors.Count} errores";
            Debug.LogError($"[Executor] Compilación falló:\n{errorsStr}");

            // ✅ Guardar error en memoria para que la IA aprenda
            if (memory != null)
            {
                var mem = memory.GetMemory();
                mem.codeKnowledge.pastErrors.Add(new CompilationError
                {
                    code = code,
                    error = errorsStr,
                    timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });

                Debug.Log($"[Executor] Error guardado en memoria para aprendizaje");
            }
            else
            {
                Debug.LogWarning("[Executor] MemorySystem no asignado, no se guardó el error");
            }

            return false;
        }

        // ═══════════════════════════════════════════════════════════
        // ✨ NUEVO: Detectar si es Ley Universal o Script Individual
        // ═══════════════════════════════════════════════════════════

        bool isUniversalLaw = className.Contains("Law") ||
                              className.Contains("Global") ||
                              className.Contains("Universal") ||
                              className.Contains("Physics") ||
                              className.Contains("Attraction") ||
                              className.Contains("Repulsion");

        if (isUniversalLaw)
        {
            // ═══ OPCIÓN B: LEY UNIVERSAL - Aplicar a TODOS ═══
            Debug.Log($"[Executor] 🌍 Detectada LEY UNIVERSAL: {className}");
            Debug.Log($"[Executor] Aplicando a TODOS los objetos con tag AICreated...");

            GameObject[] aiObjects = GameObject.FindGameObjectsWithTag("AICreated");

            if (aiObjects.Length == 0)
            {
                // Crear objetos semilla si no hay ninguno
                Debug.LogWarning("[Executor] No hay objetos. Creando 5 semillas para la ley...");
                for (int i = 0; i < 5; i++)
                {
                    CreateScriptTarget();
                }
                aiObjects = GameObject.FindGameObjectsWithTag("AICreated");
            }

            int objectsAffected = 0;
            foreach (var obj in aiObjects)
            {
                try
                {
                    obj.AddComponent(result.ScriptType);
                    objectsAffected++;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Executor] No se pudo añadir a {obj.name}: {e.Message}");
                }
            }

            if (objectsAffected > 0)
            {
                outcome = $"Ley universal {className} aplicada a {objectsAffected} objetos";
                Debug.Log($"[Executor] ✓ {outcome}");
                return true;
            }
            else
            {
                outcome = $"Ley {className} compiló pero no se aplicó a ningún objeto";
                return false;
            }
        }
        else
        {
            // ═══ OPCIÓN A: SCRIPT INDIVIDUAL - Aplicar a 1 objeto ═══
            Debug.Log($"[Executor] 🎯 Script individual: {className}");

            GameObject[] aiObjects = GameObject.FindGameObjectsWithTag("AICreated");
            GameObject target;

            if (aiObjects.Length > 0)
            {
                target = aiObjects[Random.Range(0, aiObjects.Length)];
            }
            else
            {
                // Si no hay objetos, crear uno nuevo
                target = CreateScriptTarget();
            }

            if (compiler.AttachScriptToObject(target, result.ScriptType))
            {
                outcome = $"Script {className} compilado y attachado a {target.name}";
                Debug.Log($"[Executor] ✓ {outcome}");
                return true;
            }
            else
            {
                outcome = $"Compiló OK pero falló al attachar a {target.name}";
                return false;
            }
        }
    }

    /// <summary>
    /// Crea un objeto target para scripts cuando no hay objetos en el mundo
    /// </summary>
    private GameObject CreateScriptTarget()
    {
        GameObject target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        target.name = $"AI_ScriptTarget_{Time.frameCount}";
        target.tag = "AICreated";
        target.transform.position = spawnCenter + Vector3.up * spawnHeight;

        var renderer = target.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material.color = Color.cyan;
        }

        Debug.Log($"[Executor] Creado target para script: {target.name}");
        return target;
    }

    /// <summary>
    /// ✅ MEJORADO: Parse color names a Color
    /// </summary>
    private Color ParseColor(string colorName)
    {
        if (string.IsNullOrEmpty(colorName))
            return Random.ColorHSV();

        colorName = colorName.ToLower().Trim();

        switch (colorName)
        {
            case "red": return Color.red;
            case "green": return Color.green;
            case "blue": return Color.blue;
            case "yellow": return Color.yellow;
            case "cyan": return Color.cyan;
            case "magenta": return Color.magenta;
            case "white": return Color.white;
            case "black": return Color.black;
            case "gray": case "grey": return Color.gray;
            case "orange": return new Color(1f, 0.5f, 0f);
            case "purple": return new Color(0.5f, 0f, 0.5f);
            case "pink": return new Color(1f, 0.5f, 0.75f);
            case "brown": return new Color(0.6f, 0.3f, 0f);
            default:
                Debug.LogWarning($"[Executor] Color '{colorName}' no reconocido, usando random");
                return Random.ColorHSV();
        }
    }

    /// <summary>
    /// ✅ MEJORADO: Extrae campos con mejor regex
    /// </summary>
    private string ExtractField(string text, string fieldName)
    {
        // Pattern: buscar FIELDNAME: hasta próximo campo o fin de línea significativo
        string pattern = $@"{fieldName}\s*:\s*(.+?)(?=\n(?:[A-Z_]+\s*:|$)|$)";
        Match match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (match.Success)
        {
            string value = match.Groups[1].Value.Trim().Replace("**", "").Replace("*", "");

            // Para CLASSNAME, solo tomar primera palabra (sin espacios)
            if (fieldName.Equals("CLASSNAME", System.StringComparison.OrdinalIgnoreCase))
            {
                value = value.Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)[0];
            }

            return value;
        }

        return "";
    }

    /// <summary>
    /// Extrae código entre ```csharp y ```
    /// </summary>
    private string ExtractCodeBlock(string text)
    {
        Debug.Log($"[ExtractCodeBlock] Input length: {text.Length} chars");

        // ════════ Intento 1: Markdown con ```csharp ════════
        string markdownPattern = @"```(?:csharp)?\s*(.*?)\s*```";
        var markdownMatch = System.Text.RegularExpressions.Regex.Match(
            text,
            markdownPattern,
            System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase
        );

        if (markdownMatch.Success)
        {
            string code = markdownMatch.Groups[1].Value.Trim();
            Debug.Log($"[ExtractCodeBlock] ✓ Extraído con markdown: {code.Length} chars");
            return code;
        }

        // ════════ Intento 2: Buscar "using UnityEngine" directamente ════════
        int usingIndex = text.IndexOf("using UnityEngine", System.StringComparison.OrdinalIgnoreCase);
        if (usingIndex != -1)
        {
            int lastBrace = text.LastIndexOf('}');
            if (lastBrace > usingIndex)
            {
                string code = text.Substring(usingIndex, lastBrace - usingIndex + 1).Trim();
                Debug.Log($"[ExtractCodeBlock] ✓ Extraído desde 'using UnityEngine': {code.Length} chars");
                return code;
            }
        }

        // ════════ Intento 3: Buscar "public class" directamente ════════
        int classIndex = text.IndexOf("public class", System.StringComparison.OrdinalIgnoreCase);
        if (classIndex != -1)
        {
            int lastBrace = text.LastIndexOf('}');
            if (lastBrace > classIndex)
            {
                string code = text.Substring(classIndex, lastBrace - classIndex + 1).Trim();

                // Añadir using si falta
                if (!code.Contains("using UnityEngine"))
                {
                    code = "using UnityEngine;\n\n" + code;
                }

                Debug.Log($"[ExtractCodeBlock] ✓ Extraído desde 'public class': {code.Length} chars");
                return code;
            }
        }

        // ════════ Intento 4: Fallback desde CODE: ════════
        int codeIndex = text.IndexOf("CODE:", System.StringComparison.OrdinalIgnoreCase);
        if (codeIndex != -1)
        {
            string afterCode = text.Substring(codeIndex + 5).Trim();

            // Buscar fin del código (próximo campo MAYÚSCULA: o final)
            var endPattern = @"\n[A-Z_]+\s*:";
            var endMatch = System.Text.RegularExpressions.Regex.Match(
                afterCode,
                endPattern,
                System.Text.RegularExpressions.RegexOptions.Multiline
            );

            string rawCode = endMatch.Success
                ? afterCode.Substring(0, endMatch.Index).Trim()
                : afterCode.Trim();

            // Limpiar código extraído
            string cleanedCode = CleanExtractedCode(rawCode);

            Debug.Log($"[ExtractCodeBlock] ⚠️ Extraído con fallback CODE:");
            Debug.Log($"[ExtractCodeBlock] Raw code length: {rawCode.Length}");
            Debug.Log($"[ExtractCodeBlock] Cleaned code length: {cleanedCode.Length}");
            Debug.Log($"[ExtractCodeBlock] Preview: {cleanedCode.Substring(0, Mathf.Min(200, cleanedCode.Length))}...");

            return cleanedCode;
        }

        Debug.LogError("[ExtractCodeBlock] ❌ No se pudo extraer código de ninguna forma");
        Debug.LogError($"[ExtractCodeBlock] Text preview: {text.Substring(0, Mathf.Min(500, text.Length))}");
        return "";
    }

    /// <summary>
    /// Limpia código extraído de posible basura del prompt
    /// </summary>
    private string CleanExtractedCode(string code)
    {
        var lines = code.Split('\n');
        var cleanedLines = new System.Collections.Generic.List<string>();

        bool foundCodeStart = false;

        foreach (var line in lines)
        {
            string trimmed = line.Trim();

            // Skip líneas vacías al principio
            if (!foundCodeStart && string.IsNullOrWhiteSpace(trimmed))
                continue;

            // Detectar inicio real del código
            if (trimmed.StartsWith("using ") ||
                trimmed.StartsWith("public class") ||
                trimmed.StartsWith("public struct") ||
                trimmed.Contains("{"))
            {
                foundCodeStart = true;
            }

            // Si ya encontramos código, añadir todo
            if (foundCodeStart)
            {
                cleanedLines.Add(line);
            }
        }

        string result = string.Join("\n", cleanedLines).Trim();

        // Si no tiene "using UnityEngine", añadirlo
        if (!result.Contains("using UnityEngine"))
        {
            result = "using UnityEngine;\nusing System.Collections;\n\n" + result;
        }

        return result;
    }
}