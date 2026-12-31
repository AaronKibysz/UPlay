# Plantilla de encargo a subagentes — GAME HUB

Usar para cada delegación. Un encargo sin los campos obligatorios no se lanza. Debe ser autocontenido.

```
Agente: [researcher | implementer | quality-engineer | documentation]

Objetivo: [una frase concreta y verificable]
Nivel de trabajo: [A | B | C]
Bloque/tarea: [ID de tasks.md o «ninguno»]
Por qué: [motivo en una línea]

Puede leer:
- [ruta o sección concreta]

Puede modificar:
- [ruta] (o «ninguno»)

Contexto necesario:
- [extracto o referencia: sección de spec/plan, requisito, informe]

Restricciones:
- No modificar archivos protegidos (AGENTS.md, opencode.jsonc, .opencode/**, docs/constitution.md).
- No modificar MEMORY.md, tasks.md raíz, spec.md ni decisiones aprobadas.
- No ejecutar operaciones Git que modifiquen el repositorio.
- No incluir datos del usuario, credenciales ni rutas personales en búsquedas o URLs.
- [restricciones específicas]

Dependencias: [tareas previas, o «ninguna»]

Verificación: [comando o revisión concreta; «no aplica» si es documental]

Criterio de finalización: [condición verificable]

Formato de entrega (un único informe):
- Hecho: [qué se hizo o revisó]
- Archivos: [rutas modificadas]
- Pruebas: [comando y resultado, o «no ejecutadas» con motivo]
- Hallazgos o bloqueos: [con severidad si aplica]
- Fuentes: [solo para researcher: URL y fecha]
```

## Formatos de informe por rol

- **researcher:** pregunta; hallazgos; fuentes (URL, fecha); limitaciones; riesgos; recomendación; impacto en la implementación.
- **implementer:** bloque implementado; archivos modificados; pruebas y resultado; bloqueos o dependencias.
- **quality-engineer:** pruebas ejecutadas y resultado; hallazgos por severidad (crítico, importante, menor, mejora, observación) con archivo, ubicación y corrección propuesta; criterios sin cobertura.
- **documentation:** documentos modificados; información actualizada; inconsistencias corregidas; contradicciones pendientes para el Orquestador.
