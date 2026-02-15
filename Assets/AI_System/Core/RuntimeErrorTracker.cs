using System.Collections.Generic;
using UnityEngine;

public class RuntimeErrorTracker : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Capturar errores de runtime para feedback a la IA")]
    public bool captureErrors = true;

    private MemorySystem memory;
    private List<string> sessionErrors = new List<string>();
    private HashSet<string> seenErrors = new HashSet<string>(); // Evitar duplicados

    void Awake()
    {
        memory = FindObjectOfType<MemorySystem>();

        if (captureErrors)
        {
            Application.logMessageReceived += HandleLog;
            Debug.Log("[RuntimeErrorTracker] Activado - Capturando errores de runtime");
        }
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        if (!captureErrors) return;

        if (type == LogType.Error || type == LogType.Exception)
        {
            // Filtrar solo errores relevantes de scripts de IA
            if (IsRelevantError(logString))
            {
                string errorKey = GetErrorKey(logString);

                // Evitar duplicados en misma sesión
                if (!seenErrors.Contains(errorKey))
                {
                    seenErrors.Add(errorKey);

                    string errorSummary = ExtractErrorSummary(logString, stackTrace);
                    string fixSuggestion = GetFixSuggestion(logString);

                    sessionErrors.Add(errorSummary);

                    Debug.Log($"[RuntimeErrorTracker] ⚠️ Capturado error: {errorSummary}");

                    // Guardar en memoria
                    if (memory != null)
                    {
                        var mem = memory.GetMemory();
                        mem.codeKnowledge.pastErrors.Add(new CompilationError
                        {
                            code = "RUNTIME_ERROR",
                            error = errorSummary,
                            fix = fixSuggestion,
                            timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                        });

                        Debug.Log($"[RuntimeErrorTracker] Error guardado en memoria para próximo ciclo");
                    }
                }
            }
        }
    }

    bool IsRelevantError(string logString)
    {
        // Solo errores relacionados con scripts de IA
        return logString.Contains("MissingComponentException") ||
               logString.Contains("NullReferenceException") ||
               logString.Contains("AI_") ||
               logString.Contains("game object") ||
               logString.Contains("Rigidbody") ||
               logString.Contains("Collider");
    }

    string GetErrorKey(string logString)
    {
        // Crear key única para evitar duplicados
        if (logString.Contains("MissingComponentException"))
            return "MISSING_COMPONENT";
        if (logString.Contains("NullReferenceException"))
            return "NULL_REFERENCE";

        return logString.Substring(0, Mathf.Min(50, logString.Length));
    }

    string ExtractErrorSummary(string log, string stack)
    {
        // Extraer lo esencial del error
        if (log.Contains("MissingComponentException") && log.Contains("Rigidbody"))
        {
            return "RUNTIME ERROR: Tu script intenta usar Rigidbody pero el objeto no lo tiene.\n" +
                   "Solución: Verifica si existe antes de usar o añádelo con AddComponent.";
        }

        if (log.Contains("MissingComponentException") && log.Contains("Collider"))
        {
            return "RUNTIME ERROR: Tu script intenta usar Collider pero el objeto no lo tiene.\n" +
                   "Solución: Verifica si existe o añádelo con AddComponent.";
        }

        if (log.Contains("NullReferenceException"))
        {
            return "RUNTIME ERROR: Tu script intenta acceder a un objeto que es null.\n" +
                   "Solución: Verifica con 'if (variable != null)' antes de usar.";
        }

        // Error genérico
        string shortLog = log.Length > 200 ? log.Substring(0, 200) + "..." : log;
        return $"RUNTIME ERROR: {shortLog}";
    }

    string GetFixSuggestion(string error)
    {
        if (error.Contains("Rigidbody"))
        {
            return @"Ejemplo de corrección:
````````csharp
Rigidbody rb = GetComponent<Rigidbody>();
if (rb == null)
{
    rb = gameObject.AddComponent<Rigidbody>();
    rb.mass = 1f;
    rb.drag = 0.5f;
}
rb.AddForce(...);
```````";
        }

        if (error.Contains("Collider"))
        {
            return @"Ejemplo de corrección:
``````csharp
Collider col = GetComponent<Collider>();
if (col == null)
    gameObject.AddComponent<SphereCollider>();
`````";
        }

        if (error.Contains("NullReferenceException"))
        {
            return @"Ejemplo de corrección:
````csharp
if (objeto != null)
{
    objeto.HacerAlgo();
}
```";
        }

        return "Verifica que todos los componentes y objetos existan antes de usarlos.";
    }

    public List<string> GetSessionErrors()
    {
        return new List<string>(sessionErrors);
    }

    public void ClearSessionErrors()
    {
        sessionErrors.Clear();
        seenErrors.Clear();
        Debug.Log("[RuntimeErrorTracker] Errores de sesión limpiados");
    }
}



