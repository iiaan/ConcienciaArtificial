using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class CompilationResult
{
    public bool Success;
    public List<string> Errors = new List<string>();
    public Assembly CompiledAssembly;
    public Type ScriptType;
}

public class DynamicCompiler : MonoBehaviour
{
    private int scriptCounter = 0;

    public CompilationResult CompileScript(string code, string className)
    {
        var result = new CompilationResult();

        try
        {
            // Añadir usings necesarios si no están
            if (!code.Contains("using UnityEngine;"))
            {
                code = "using UnityEngine;\nusing System.Collections;\n\n" + code;
            }

            Debug.Log($"[Compiler] Compilando clase: {className}");

            // Parse código
            SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(code);

            // ✅ REFERENCIAS COMPLETAS (esto es lo crítico)
            var unityEngineAssembly = typeof(UnityEngine.MonoBehaviour).Assembly;
            var systemRuntime = Assembly.Load("System.Runtime");
            var netstandard = Assembly.Load("netstandard");

            var references = new List<MetadataReference>
        {
            // Core .NET
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(System.Enum).Assembly.Location),
            MetadataReference.CreateFromFile(systemRuntime.Location),
            MetadataReference.CreateFromFile(netstandard.Location),
            
            // Unity Engine
            MetadataReference.CreateFromFile(unityEngineAssembly.Location),
            MetadataReference.CreateFromFile(typeof(UnityEngine.Object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(UnityEngine.Component).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(UnityEngine.Transform).Assembly.Location),
            
            // System assemblies adicionales
            MetadataReference.CreateFromFile(Assembly.Load("System.Collections").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Linq").Location),
        };

            // Añadir referencias de todos los assemblies cargados que contengan UnityEngine
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                {
                    if (assembly.FullName.Contains("UnityEngine"))
                    {
                        try
                        {
                            references.Add(MetadataReference.CreateFromFile(assembly.Location));
                        }
                        catch { /* Ignorar si no se puede cargar */ }
                    }
                }
            }

            // Compilación
            string assemblyName = $"AI_Generated_{className}_{scriptCounter++}";
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { syntaxTree },
                references,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    optimizationLevel: OptimizationLevel.Release,
                    allowUnsafe: false
                )
            );

            // Emitir a memoria
            using (var ms = new MemoryStream())
            {
                EmitResult emitResult = compilation.Emit(ms);

                if (!emitResult.Success)
                {
                    // Recolectar errores
                    result.Success = false;
                    foreach (Diagnostic diagnostic in emitResult.Diagnostics)
                    {
                        if (diagnostic.Severity == DiagnosticSeverity.Error)
                        {
                            string error = $"Line {diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1}: {diagnostic.GetMessage()}";
                            result.Errors.Add(error);
                            Debug.LogError($"[Compiler] {error}");
                        }
                    }
                    return result;
                }

                // Cargar assembly
                ms.Seek(0, SeekOrigin.Begin);
                byte[] assemblyBytes = ms.ToArray();
                Assembly assembly = Assembly.Load(assemblyBytes);

                // Encontrar el tipo
                Type scriptType = assembly.GetTypes().FirstOrDefault(t => t.Name == className);

                if (scriptType == null)
                {
                    result.Success = false;
                    result.Errors.Add($"No se encontró la clase '{className}' en el código compilado");
                    return result;
                }

                result.Success = true;
                result.CompiledAssembly = assembly;
                result.ScriptType = scriptType;

                Debug.Log($"[Compiler] ✓ Compilación exitosa: {className}");
                return result;
            }
        }
        catch (Exception e)
        {
            result.Success = false;
            result.Errors.Add($"Excepción durante compilación: {e.Message}");
            Debug.LogError($"[Compiler] Excepción: {e}");
            Debug.LogError($"[Compiler] Stack trace: {e.StackTrace}");
            return result;
        }
    }

    public bool AttachScriptToObject(GameObject target, Type scriptType)
    {
        try
        {
            target.AddComponent(scriptType);
            Debug.Log($"[Compiler] Script {scriptType.Name} attachado a {target.name}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Compiler] Error attachando script: {e.Message}");
            return false;
        }
    }
}