# Clarity - Agents Context

## Arquitectura
- Local-first: SQLite primero, PostgreSQL solo backup
- Event Sourcing para sincronización
- MVVM en MAUI

## Convenciones
- Nombres en inglés
- Event payloads en JSON
- GUIDs para IDs
- Timestamps ISO 8601 UTC

## Decisiones clave
- Auth0 para portabilidad
- ML.NET offline + scikit-learn opcional
- Tasks reconstruidas desde eventos, no almacenadas directamente

## Comandos
```bash
dotnet ef migrations add [nombre]
dotnet build -c Release
```

## No hacer
- No almacenar estado de tareas directamente
- No usar numeración en listas de eventos
- No hardcodear configuración Auth0

## Commits

Formato: `tipo: descripción breve`

Tipos:
- feat: nueva funcionalidad
- fix: corrección de bug
- refactor: cambio de código sin alterar funcionalidad
- docs: solo documentación
- test: añadir o modificar tests
- chore: cambios en build, dependencias, config

Ejemplos:
- feat: add timer start/stop functionality
- fix: sync service retry logic not resetting
- refactor: extract event projection to separate service
- docs: update API endpoints in README
- test: add unit tests for TimerService
- chore: update EF Core to 8.0.1

Reglas:
- Commits atómicos (un cambio lógico por commit)
- Solo con mensaje
- Descripción en inglés, imperativo, minúscula
- Sin punto final
- Máximo 72 caracteres

## Desarrollo con Claude Code

NO ejecutar builds automáticamente. Avisar al finalizar cambios para build manual.

NO generar tests automáticamente. Avisar al finalizar para que sean escritos manualmente.

NO hacer commits automáticamente. Dar mensaje del commit.

Enfocarse solo en implementación de funcionalidad solicitada.