# AGENTS

- ODS 14 es un roguelike submarino 2D lateral para una jam de 24 horas. Priorizar un MVP modular con física 2D, gravedad cero, prefabs reutilizables y arte geométrico provisional.
- Trabajar en `Assets/Scripts/Gameplay` y `Assets/GameplayTest`. World Systems gestiona mapa, habitaciones, puertas, cámara y transiciones. Evitar cambios en sus archivos y en la configuración compartida.
- Usar el Input System ya configurado. Mantener los parámetros de movimiento en el Inspector. Inspeccionar solo archivos relevantes y evitar dependencias nuevas y commits automáticos.
- Al integrar los pisos, conservar la instancia del jugador y su estado de salud, inventario y mejoras. Identificar habitaciones y spawns de forma estable durante cada recorrido para conservar enemigos derrotados y recursos recogidos.
- Registrar impacto solo después de un consumo atómico exitoso. Recalcular dificultad y debuffs exclusivamente al descender de piso. Pesos provisionales por unidad: chatarra 0, minerales 2, combustible 4, biomasa 3, cristales 5, componentes 0.
