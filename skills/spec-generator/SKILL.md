---
name: spec-generator
description: Redacta y revisa especificaciones funcionales de GAME HUB (UPlay) siguiendo el workflow SDD. Úsala cuando el usuario pida crear, definir, aclarar o revisar una especificación de GAME HUB.
---

# Skill: spec-generator — GAME HUB

Esta skill cubre la redacción y la revisión de especificaciones funcionales. El proceso global (niveles, fases, aprobaciones y estados) está en `docs/workflow.md`. No redefinas el flujo aquí.

## Antes de empezar

Lee solo:
- `AGENTS.md`
- `MEMORY.md`
- `docs/constitution.md`
- `docs/specs/README.md`
- Las especificaciones directamente relacionadas (dependencias declaradas en `docs/specs/README.md`).

No leas todas las specs ni todos los ADR salvo que una dependencia lo requiera.

## Crear una especificación

1. **Determinar el nivel** (A, B o C) según `docs/workflow.md`, sección 2. Un cambio de nivel A no requiere spec.
2. **Identificar decisiones sin resolver** que afecten a comportamiento, alcance, privacidad, persistencia, descargas, casos límite o criterios de aceptación.
3. **Entrevistar al usuario:** una pregunta por vez, esperando cada respuesta. Máximo seis preguntas salvo que el usuario pida continuar. No preguntes lo que ya está en `docs/product/product-definition.md` o `docs/decisions/README.md`.
4. **No proponer soluciones técnicas durante la entrevista.** Pregunta qué debe hacer el sistema y por qué.
5. **Asignar identificador** libre `NNN` según `docs/specs/README.md`.
6. **Redactar** `docs/specs/NNN-slug/spec.md` con `skills/spec-generator/spec-template.md`. Estado: **Borrador**.
7. **Marcar dudas** con `[NECESITA ACLARACIÓN: ...]`.
8. **Presentar** la spec completa con estado **En revisión** y pedir revisión.
9. **Esperar aprobación explícita.** Mientras tanto no se redacta el plan técnico ni se implementa nada. Solo tras la aprobación pasa a **Aprobada**.

## Revisar una especificación

Sin modificarla. Presenta hallazgos en cuatro bloques:

1. Ambigüedades.
2. Contradicciones entre requisitos.
3. Casos límite no cubiertos.
4. Conflictos con la constitución o con decisiones confirmadas.

Para cada hallazgo: ubicación, texto original, problema, propuesta y justificación. Termina con un veredicto de `docs/workflow.md`, sección 4.1.

Distingue conflicto funcional de cuestión de implementación. No conviertas una preferencia técnica en requisito funcional.

## Reglas de redacción

- Describe qué debe hacer el sistema y por qué. No incluyas clases, archivos, tablas, endpoints, esquemas ni algoritmos.
- Incluye siempre la sección «Exclusiones».
- Cada requisito debe ser verificable. Evita adjetivos no medibles («rápido», «intuitivo», «robusto») salvo que se definan con criterios medibles.
- Numera los requisitos RF-n (funcionales) y RNF-n (no funcionales).
- Usa EARS en los criterios de aceptación cuando aporte claridad: Ubicuo, Evento, Estado, Opcional y Error.
- No inventes decisiones, límites, cifras ni requisitos. Las cifras de rendimiento se marcan como objetivos a medir.
- Distingue requisito aprobado, propuesta, recomendación y duda abierta.
- Referencia, no dupliques, requisitos de otras specs.
- Para funcionalidades que tocan datos del usuario, completa o declara no aplicables las secciones de privacidad, permisos, sin conexión y recuperación ante fallos.
- Considera, cuando corresponda: estados vacío, cargando, error y sin conexión; discos desconectados; cierres inesperados; rutas inexistentes; cambios de versión; permisos de Windows.

## Persistencia tras la aprobación

- Registrar el estado **Aprobada** en la cabecera de `spec.md`.
- Actualizar `docs/specs/README.md` y la tabla de `tasks.md` raíz.
- Actualizar `MEMORY.md` solo si la spec cambia una decisión o un hito (`docs/workflow.md`, sección 10).
- La spec aprobada es la única fuente autorizada para el plan técnico.
