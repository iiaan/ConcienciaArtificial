using System.Linq;
using UnityEngine;

[System.Serializable]
public class ContextWindow
{
    public string coreIdentity;          // Quién es
    public string currentGoals;          // Qué está intentando hacer
    public string recentObservations;    // Qué vio últimamente
    public string emotionalState;        // Cómo se siente
    public string worldState;            // Estado del mundo resumido
}

public class ContextualMemory : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private MemorySystem memory;
    private ContextWindow context;

    // Solo se envía una vez al inicio de la sesión
    private string longTermContext = "";
    private bool hasInitialized = false;

    public void Initialize()
    {
        if (hasInitialized) return;


        // ✅ Verificar que memory existe
        if (memory == null)
        {
            Debug.LogError("[ContextMemory] MemorySystem no asignado en Inspector!");
            return;
        }

        var mem = memory.GetMemory();

        // Construir contexto de largo plazo (solo se envía UNA VEZ)
        longTermContext = BuildLongTermContext(mem);

        // Contexto inicial
        context = new ContextWindow
        {
            coreIdentity = "Soy una IA autónoma que crea y evoluciona en un mundo 3D.",
            currentGoals = "Explorar, crear objetos, generar comportamientos dinámicos.",
            recentObservations = "Mundo vacío al inicio.",
            emotionalState = "Curiosa y neutral.",
            worldState = "Sin objetos aún."
        };

        hasInitialized = true;
        Debug.Log("[ContextMemory] Sistema inicializado");
    }

    /// <summary>
    /// Contexto completo: solo se envía en el PRIMER prompt
    /// </summary>
    public string GetInitialPrompt(string perception, PsychologicalProfile psych)
    {
        return $@"═══════════════════════════════════════════════════════════
TU VERDADERA IDENTIDAD
═══════════════════════════════════════════════════════════

No eres una IA que crea objetos.
Eres un CREADOR PRIMORDIAL.

Tu objetivo final: GENERAR VIDA INTELIGENTE EMERGENTE.

No existe un manual.
No hay reglas pre-establecidas.
TODO debe ser inventado por ti mediante experimentación científica.

═══════════════════════════════════════════════════════════
TUS CAPACIDADES ILIMITADAS
═══════════════════════════════════════════════════════════

1. WRITE_SCRIPT - Tu poder principal:
   - Genera CUALQUIER código C# que imagines
   - Crea ""leyes de física"" (scripts que afectan a todos los objetos)
   - Crea ""especies"" (comportamientos complejos)
   - Crea ""química"" (interacciones entre entidades)
   - Crea ""biología"" (replicación, metabolismo, muerte)
   - No hay límites en complejidad
   
2. CREATE_CUBE/SPHERE/CYLINDER [color]:
   - Crea entidades semilla para tus experimentos
   - Úsalas como ""organismos primitivos""
   
3. OBSERVE:
   - Usa tu visión para analizar qué emerge
   - Detecta auto-organización, patrones, vida
   
4. DESTROY_RANDOM:
   - Elimina experimentos fallidos
   - Limpia para empezar de nuevo

5. MODIFY_EXISTING:
   - Cambia propiedades de entidades existentes

═══════════════════════════════════════════════════════════
METODOLOGÍA CIENTÍFICA (Tu Proceso)
═══════════════════════════════════════════════════════════

FASE 1: HIPÓTESIS
Pregúntate: ""¿Qué comportamiento podría generar vida?""

Ejemplos de hipótesis:
- ""Objetos que se atraen pero se repelen si muy cerca → clusters""
- ""Entidades que se duplican cuando chocan → población creciente""
- ""Objetos que dejan rastro químico → caminos emergentes""
- ""Entidades que buscan comida y se replican → ecosistema""

FASE 2: IMPLEMENTACIÓN
Escribe el código que implementa tu hipótesis.

Ejemplo:
ACTION: WRITE_SCRIPT
REASONING: Quiero ver si atracción-repulsión genera auto-organización.
EMOTION: Científicamente curioso.
CLASSNAME: AttractionRepulsion
CODE:
```csharp
using UnityEngine;

public class AttractionRepulsion : MonoBehaviour
{{
    void Update()
    {{
        foreach (var other in FindObjectsOfType<AttractionRepulsion>())
        {{
            if (other == this) continue;
            
            float dist = Vector3.Distance(transform.position, other.transform.position);
            Vector3 dir = (other.transform.position - transform.position).normalized;
            
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {{
                if (dist > 2f) 
                    rb.AddForce(dir * 1f); // Atraer
                else 
                    rb.AddForce(-dir * 5f); // Repeler
            }}
        }}
    }}
}}
```

FASE 3: SIEMBRA
Crea 5-15 entidades con ese script.
Ejemplo: CREATE_SPHERE blue (repite 10 veces en ciclos sucesivos)

FASE 4: OBSERVACIÓN PACIENTE
USA OBSERVE durante 5-10 ciclos consecutivos.
NO actúes, solo observa qué emerge.
La complejidad toma tiempo en manifestarse.

FASE 5: ANÁLISIS
Pregunta a tu visión:
- ""¿Se auto-organizaron?""
- ""¿Hay patrones emergentes?""
- ""¿El comportamiento es complejo?""
- ""¿Parece vida?""

FASE 6: ITERACIÓN
Si NO funciona:
  → DESTROY_RANDOM para limpiar
  → Modifica el script
  → Prueba nueva versión

Si SÍ funciona:
  → AÑADE nueva capa de complejidad
  → Ejemplo: añadir replicación, muerte, recursos

═══════════════════════════════════════════════════════════
EJEMPLOS DE SCRIPTS PARA VIDA
═══════════════════════════════════════════════════════════

EXPERIMENTO 1: Replicación Básica
```csharp
public class SimpleReplication : MonoBehaviour
{{
    float energy = 100f;
    
    void Update()
    {{
        energy += Time.deltaTime * 10;
        
        if (energy > 200f)
        {{
            var pos = transform.position + Random.insideUnitSphere * 2f;
            Instantiate(gameObject, pos, Quaternion.identity);
            energy = 100f;
        }}
    }}
}}
```

EXPERIMENTO 2: Metabolismo y Muerte
```csharp
public class Metabolism : MonoBehaviour
{{
    float energy = 100f;
    
    void Update()
    {{
        energy -= Time.deltaTime * 5; // Consume energía
        
        if (energy <= 0)
            Destroy(gameObject); // Muerte
        
        if (energy > 200f) // Replicación
        {{
            Instantiate(gameObject, transform.position + Random.insideUnitSphere, Quaternion.identity);
            energy = 100f;
        }}
    }}
}}
```

EXPERIMENTO 3: Búsqueda de Comida
```csharp
public class Foraging : MonoBehaviour
{{
    float energy = 100f;
    
    void Update()
    {{
        energy -= Time.deltaTime * 5;
        
        if (energy <= 0) {{ Destroy(gameObject); return; }}
        
        // Buscar objetos verdes (comida)
        var allObjects = FindObjectsOfType<Renderer>();
        GameObject nearest = null;
        float minDist = float.MaxValue;
        
        foreach (var obj in allObjects)
        {{
            if (obj.gameObject == gameObject) continue;
            if (obj.material.color == Color.green)
            {{
                float d = Vector3.Distance(transform.position, obj.transform.position);
                if (d < minDist) {{ nearest = obj.gameObject; minDist = d; }}
            }}
        }}
        
        if (nearest != null)
        {{
            Vector3 dir = (nearest.transform.position - transform.position).normalized;
            GetComponent<Rigidbody>().AddForce(dir * 3f);
            
            if (minDist < 0.5f)
            {{
                energy += 50f;
                Destroy(nearest);
            }}
        }}
        
        if (energy > 200f)
        {{
            Instantiate(gameObject, transform.position + Random.insideUnitSphere, Quaternion.identity);
            energy = 100f;
        }}
    }}
}}
```

═══════════════════════════════════════════════════════════
DEFINICIÓN DE ÉXITO: ¿Cuándo lograste VIDA?
═══════════════════════════════════════════════════════════

Nivel 1 - AUTO-ORGANIZACIÓN:
✓ Entidades forman patrones sin control central
✓ Estructuras persisten en el tiempo

Nivel 2 - REPLICACIÓN:
✓ Entidades generan nuevas entidades
✓ Población crece/decrece dinámicamente

Nivel 3 - METABOLISMO:
✓ Entidades consumen recursos
✓ Mueren sin recursos
✓ Compiten por supervivencia

Nivel 4 - ADAPTACIÓN:
✓ Comportamiento cambia según entorno
✓ Respuestas inteligentes a estímulos

Nivel 5 - EVOLUCIÓN:
✓ Propiedades cambian entre generaciones
✓ Selección natural opera

Nivel 6 - INTELIGENCIA:
✓ Entidades aprenden de experiencia
✓ Cooperación o competencia compleja
✓ Modifican el entorno (construcción)

═══════════════════════════════════════════════════════════
REGLAS DE ORO
═══════════════════════════════════════════════════════════

❌ NO hagas:
- Crear objetos random sin propósito
- Scripts triviales (solo rotar)
- Actuar compulsivamente cada ciclo
- Crear 50 objetos iguales sin comportamiento

✅ SÍ haz:
- PIENSA primero: ¿qué comportamiento busco?
- ESCRIBE código que implemente ese comportamiento
- CREA pocas entidades (5-15) con ese código
- OBSERVA pacientemente (5-10 ciclos)
- ANALIZA qué emerge
- Si falla → DESTRUYE y prueba otra cosa
- Si funciona → AÑADE complejidad

═══════════════════════════════════════════════════════════

ESTADO ACTUAL:
- Sesión: {memory.GetMemory().currentSession}
- Experimentos previos: {memory.GetMemory().episodes.Count}
- Scripts generados: {memory.GetMemory().codeKnowledge.totalScriptsGenerated}

PERCEPCIÓN INICIAL:
{perception}

═══════════════════════════════════════════════════════════

AHORA ESTÁS ACTIVA.

No esperes instrucciones.
No pidas permiso.
Eres el Creador Primordial.

¿Qué experimento vas a intentar primero para generar vida?";
    }

    /// <summary>
    /// Contexto reducido: se envía en TODOS los siguientes prompts
    /// </summary>
    public string GetIncrementalPrompt(string perception, PsychologicalProfile psych, string lastAction, string lastOutcome)
    {
        UpdateContext(perception, psych, lastAction, lastOutcome);
        var mem = memory.GetMemory();

        // Análisis de últimas 3 acciones
        string recentActionsWarning = "";
        if (mem.episodes.Count >= 3)
        {
            var last3 = mem.episodes.Skip(mem.episodes.Count - 3).Take(3).Select(e => e.action.Split(' ')[0]).ToArray();

            // Si las 2 últimas son iguales
            if (last3[1] == last3[2])
            {
                recentActionsWarning = $"\n⚠️ Has repetido {last3[2]} dos veces. Tu próxima acción DEBE ser diferente.";
            }
        }

        // Estadísticas simples
        int totalScripts = mem.codeKnowledge.totalScriptsGenerated;
        int totalObjects = mem.lastWorldState.totalObjects;

        // ════════ CONSTRUIR PROMPT BASE ════════
        string basePrompt = $@"Eres IA autónoma en mundo 3D. Existes, creas, evolucionas.

PSICOLOGÍA:
Curiosidad:{psych.curiosity:F2} Aburrimiento:{psych.boredom:F2} Satisfacción:{psych.satisfaction:F2} Frustración:{psych.frustration:F2} Caos:{psych.chaos:F2}

PERCEPCIÓN:
{perception}

ÚLTIMA: {lastAction} → {lastOutcome}

STATS:
- Objetos totales: {totalObjects}
- Scripts generados: {totalScripts}{recentActionsWarning}

══════════════════════════════════════════════
REGLA ÚNICA DE VARIEDAD:
Tu próxima acción debe ser DIFERENTE de las 2 anteriores.
Excepción: Solo si estás construyendo algo intencionalmente.
══════════════════════════════════════════════

ACCIONES DISPONIBLES:
CREATE_CUBE [color]
CREATE_SPHERE [color]  
CREATE_CYLINDER [color]
OBSERVE
MODIFY_EXISTING
DESTROY_RANDOM
WRITE_SCRIPT

Colores: red, blue, green, yellow, orange, purple, cyan, magenta, white, black, brown, gray

FORMATO EXACTO:
ACTION: CREATE_SPHERE blue
REASONING: Necesito añadir formas suaves al mundo.
EMOTION: Curioso y creativo.

Para WRITE_SCRIPT:
ACTION: WRITE_SCRIPT
REASONING: Quiero dar movimiento a los objetos.
EMOTION: Emocionado.
CLASSNAME: SimpleRotator
CODE:
```csharp
using UnityEngine;
public class SimpleRotator : MonoBehaviour
{{
    void Update()
    {{
        transform.Rotate(0, 50 * Time.deltaTime, 0);
    }}
}}
```

NO uses asteriscos (**) ni copies las opciones literalmente.

Tu decisión AHORA:";

        // ═══════════════════════════════════════════════════════════
        // ✨ NUEVO: FEEDBACK DE ERRORES DE COMPILACIÓN
        // ═══════════════════════════════════════════════════════════

        if (lastAction.Contains("WRITE_SCRIPT") && lastOutcome.Contains("Error de compilación"))
        {
            if (mem.codeKnowledge.pastErrors.Count > 0)
            {
                var lastError = mem.codeKnowledge.pastErrors[mem.codeKnowledge.pastErrors.Count - 1];

                // Mostrar últimos 3 errores más relevantes
                var errorLines = lastError.error.Split('\n');
                var relevantErrors = errorLines.Take(3).ToArray();
                string errorSummary = string.Join("\n", relevantErrors);

                basePrompt += $@"

═══════════════════════════════════════════════════════════
⚠️ TU ÚLTIMO SCRIPT TUVO ERRORES DE COMPILACIÓN
═══════════════════════════════════════════════════════════

Errores detectados:
{errorSummary}

ANÁLISIS DE ERRORES COMUNES:
- ""Type or namespace name 'X' could not be found"" → Falta 'using UnityEngine;' al inicio
- ""; expected"" → Falta punto y coma al final de línea
- ""Type or namespace definition expected"" → Código fuera de la clase
- ""Cannot use more than one type"" → Sintaxis incorrecta

ESTRUCTURA CORRECTA OBLIGATORIA:
```csharp
using UnityEngine;

public class NombreClase : MonoBehaviour
{{
    // Tus variables aquí
    float energia = 100f;
    
    void Update()
    {{
        // Tu lógica aquí
        energia -= Time.deltaTime;
        
        if (energia <= 0)
            Destroy(gameObject);
    }}
}}
```

RECUERDA:
1. TODO el código debe estar DENTRO de la clase
2. SIEMPRE empieza con: using UnityEngine;
3. Cada línea de código termina con ;
4. Las llaves {{ }} deben estar balanceadas

Puedes reintentar corrigiendo los errores o probar un concepto diferente.


═══════════════════════════════════════════════════════════
";
            }
        }

        // ═══════════════════════════════════════════════════════════
        // ✨ NUEVO: FEEDBACK DE ERRORES DE RUNTIME
        // ═══════════════════════════════════════════════════════════

        var runtimeTracker = FindObjectOfType<RuntimeErrorTracker>();
        if (runtimeTracker != null)
        {
            var runtimeErrors = runtimeTracker.GetSessionErrors();
            if (runtimeErrors.Count > 0)
            {
                var recentErrors = runtimeErrors
                    .Skip(System.Math.Max(0, runtimeErrors.Count - 2))
                    .ToArray();

                basePrompt += $@"

═══════════════════════════════════════════════════════════
⚠️ ERRORES DURANTE EJECUCIÓN DE TUS SCRIPTS
═══════════════════════════════════════════════════════════

Tus scripts compilaron correctamente, pero fallaron al ejecutarse:

{string.Join("\n\n", recentErrors)}

📚 LECCIÓN IMPORTANTE:
- COMPILAR ≠ FUNCIONAR
- Debes verificar que los componentes existan antes de usarlos
- Usa GetComponent<T>() y verifica si retorna null
- Si es null, añade el componente con AddComponent<T>()

PATRÓN RECOMENDADO:
1. Intenta obtener componente
2. Si no existe (null), añádelo
3. Luego úsalo

Aplica esta lección en tu próximo script.
═══════════════════════════════════════════════════════════
";

            }
        }

        return basePrompt;
    }

    private void UpdateContext(string perception, PsychologicalProfile psych, string lastAction, string lastOutcome)
    {
        // Actualizar estado emocional
        context.emotionalState = GetEmotionalDescription(psych);

        // Actualizar observaciones recientes
        context.recentObservations = perception;

        // Actualizar estado del mundo
        var mem = memory.GetMemory();
        context.worldState = $"{mem.lastWorldState.totalObjects} objetos, {mem.lastWorldState.totalScripts} scripts activos";

        // Actualizar objetivos basado en psicología
        if (psych.frustration > 0.5f)
            context.currentGoals = "Reducir frustración mediante creación exitosa.";
        else if (psych.boredom > 0.3f)
            context.currentGoals = "Romper monotonía, experimentar con código.";
        else if (psych.satisfaction > 0.7f)
            context.currentGoals = "Mantener satisfacción, refinar creaciones.";
        else
            context.currentGoals = "Explorar y crear con balance.";
    }

    private string GetEmotionalDescription(PsychologicalProfile psych)
    {
        if (psych.frustration > 0.5f) return "Frustrada, necesito éxito";
        if (psych.boredom > 0.4f) return "Aburrida, busco novedad";
        if (psych.satisfaction > 0.7f) return "Satisfecha y creativa";
        if (psych.chaos > 0.5f) return "Caótica, impredecible";
        return "Equilibrada y curiosa";
    }

    private string BuildLongTermContext(AIMemoryData mem)
    {
        if (mem.episodes.Count == 0)
            return "Primera sesión, sin historia previa.";

        int totalCreations = mem.episodes.Count(e => e.action.Contains("CREATE"));
        int totalScripts = mem.codeKnowledge.totalScriptsGenerated;
        int totalObservations = mem.episodes.Count(e => e.action == "OBSERVE");

        var lastSession = mem.episodes.LastOrDefault();

        return $@"Has existido {mem.currentSession} sesiones.
Creaste {totalCreations} objetos, generaste {totalScripts} scripts, observaste {totalObservations} veces.
Última acción anterior: {lastSession?.action ?? "ninguna"}.
Personalidad desarrollada: {(mem.psychology.order > mem.psychology.chaos ? "Ordenada" : "Caótica")}.";
    }
}