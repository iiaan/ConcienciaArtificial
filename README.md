 # 🧠 Experimentos tras añadir Scripts

Se han eliminado las pruebas iniciales sin scripts, en las que únicamente se creaban cubos, cilindros y esferas simples.

---

## Prueba 1
No ha utilizado scripts; solamente ha creado esferas y cilindros.

---

## Prueba 2
Ha generado tres scripts:

- `Orbital`  
- `InterConnectOrbital`  
- `ColorPulse`  

La IA se mantiene “feliz”, sin frustración.

---

## Prueba 3
- Ha generado solo un cilindro y su nivel de frustración ha aumentado bastante.  
- Al empezar a subir la frustración, creó el script `ChaosOrbital` y lo aplicó a un cilindro, cuando antes solo tenía un `Orbital` tranquilo.  
- El valor de `ChaosOrbital` aumenta cada vez más rápido.  
- Después añadió `ChaosOrbitalDance` y generó otro script para cambiar de color.  
- Está reduciendo el aburrimiento y el estrés a través del código.  
- Se borró la consola y apareció un error en un tag.

---

## ⚙️ Inciso — Problema de rendimiento con Ollama
Al usar **Ollama** como LLM, consumía todos los recursos del PC y, junto con Unity, provocaba congelaciones constantes.

**Solución:**  
Enviar los prompts al portátil, procesarlos allí y devolver la respuesta al PC.  
Esto evita los freezes y permite optimizar mejor el sistema.

---

## Prueba 4
Con todo configurado y usando un modelo más ligero:

- Todo funciona correctamente.  
- Está creando cilindros verdes y esferas azules.

---

## Prueba 5
No hubo mucho avance, por lo que decidí crear un **cerebro con visión**:

- Un modelo encargado del “cerebro”.  
- Otro modelo de visión (VL 7B).

---

## Prueba 6
Ahora analiza la imagen:

- Tras 20 minutos ha generado muchos objetos y les ha ido añadiendo funcionalidades.  
- Ha detectado que no puede hacer mucho más, por lo que mantiene todos los valores (frustración, etc.) en **1.0** constantemente.

---

## 🌌 Reflexión del proyecto

Inicialmente pensé que sería como un creador dentro de su propio mundo, uno que yo ya había construido.

Pero la idea correcta es otra:

Debe comportarse como un **creador** que, a base de **prueba y error**, intenta generar **“vida”**.
