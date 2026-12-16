# Guía de Diseño de Niveles — `map_1` y `map_2` (Chaos Cleaners)

Esta guía resume cómo estructurar **`map_1`** y **`map_2`** para que cada mapa tenga una personalidad distinta y aproveche al máximo las mecánicas del juego: dilema de tamaño/peso, robo con **Dash**, defensa con **Parry**, multiplicadores de la **Recicladora**, pantalla dividida dinámica (`DynamicSplitScreen`) y caídas a `DeadZone`.

---

## 1. `map_1` — _"Central Plant"_ (Arena Clásica y Frenética)

**Identidad:** mapa simétrico, rápido y muy centrado en peleas alrededor del núcleo central. Ideal para partidas ágiles donde todos convergen en el mismo punto para puntuar.

### Esquema Visual (Vista Cenital ~42 x 32 m)

```text
        [ MURO ]       [ DEADZONE NORTE ]       [ MURO ]
  +----------------------------------------------------------+
  | [Chatarra GRANDE]    ~ Foso Abierto ~   [Chatarra GRANDE]|
  |   (Req: 40)                                 (Req: 40)    |
  |                                                          |
  |   (P1)                                            (P2)   |
  |         [Chatarra Peq]           [Chatarra Peq]          |
  |                   \                 /                    |
  |                    +---------------+                     |
  |   [Chatarra Med]   |  RECICLADORA  |    [Chatarra Med]   |
  |     (Req: 20)      |   (Elevada)   |      (Req: 20)      |
  |                    +---------------+                     |
  |                   /                 \                    |
  |         [Chatarra Peq]           [Chatarra Peq]          |
  |   (P3)                                            (P4)   |
  |                                                          |
  | [Chatarra GRANDE]    ~ Foso Abierto ~   [Chatarra GRANDE]|
  |   (Req: 40)                                 (Req: 40)    |
  +----------------------------------------------------------+
        [ MURO ]       [ DEADZONE SUR ]         [ MURO ]
```

### Dónde colocar cada elemento

1. **Spawns de Jugadores (`P1`–`P4`):** en los 4 cuadrantes interiores mirando hacia el centro, a ~`10–12 m` de la Recicladora para que al empezar (`3, 2, 1, GO!`) puedan decidir si ir rápido a por chatarra pequeña o interceptar a un rival.
2. **Recicladora Central (1 unidad):**
   - Colócala en `(0, 0, 0)` sobre una plataforma ligeramente elevada (`Y + 0.6 m`) con **4 rampas anchas** (Norte, Sur, Este, Oeste) o 2 rampas enfrentadas.
   - Al estar en el centro, todos ven quién está reciclando y pueden lanzarse con **Dash** para interrumpirle antes de que termine el multiplicador `x1.5` / `x2.0`.
3. **Spawners de Chatarra (`Trash_Spawn`):**
   - **Anillo interior (radio `6–9 m`):** chatarra pequeña (`puntos = 10`, `cargaMinimaRequerida = 0`). Sirve para ganar fuerza inicial rápido y reponerse tras morir o ser robado.
   - **Pasillos laterales (Este/Oeste):** chatarra mediana (`puntos = 20`, `cargaMinimaRequerida = 20`).
   - **4 Esquinas:** chatarra grande (`puntos = 40–50`, `cargaMinimaRequerida = 30–40`). Obliga a separarse del grupo (activando `DynamicSplitScreen`) y volver lento y pesado hacia el centro.
4. **Fosos `DeadZone`:**
   - 2 zonas abiertas sin barandilla en los bordes **Norte** y **Sur** (cubiertas con un plano/trigger `DeadZone` por debajo del suelo).
   - Dan juego para empujar rivales pesados con Dash o castigar con un Parry mal calculado.

---

## 2. `map_2` — _"Chaos Docks"_ (Plataformas, Puentes y Emboscadas)

**Identidad:** mapa táctico dividido en dos grandes muelles separados por un canal peligroso. Cambia completamente el ritmo respecto a `map_1` porque hay **2 Recicladoras** y los puentes crean cuellos de botella.

### Esquema Visual (Vista Cenital ~48 x 34 m)

```text
  +--------------------+               +--------------------+
  |  MUELLE OESTE      |               |  MUELLE ESTE       |
  |                    |=== Puente N ==|                    |
  |  [Recicladora A]   |  (Estrecho)   |   (Chatarra Med)   |
  |                    |               |                    |
  |   (P1)      (P3)   |               |   (P2)      (P4)   |
  |                    |               |                    |
  |  [Chatarra Peq]    |===============|    [Chatarra Peq]  |
  |                    | Puente Central|                    |
  |                    | [Chatarra XL] |                    |
  |                    |===============|                    |
  |                    |               |                    |
  |   (Chatarra Med)   |=== Puente S ==|  [Recicladora B]   |
  |                    |  (Estrecho)   |                    |
  +--------------------+               +--------------------+
               ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
               ~ CANAL CENTRAL (DeadZone)    ~
               ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
```

### Dónde colocar cada elemento

1. **Dos Plataformas + Canal Central (`DeadZone`):**
   - Muelle Oeste (`X = -14`) y Muelle Este (`X = +14`), separados por un hueco de ~`6–8 m` con un gran trigger `DeadZone` debajo (agua/foso).
   - **3 Puentes** conectando ambos muelles:
     - **Puente Central (ancho, ~`4.5 m`):** aquí aparece la **chatarra XL / dorada** de mayor valor (`cargaMinimaRequerida = 40`, `puntos = 50`). Es la zona más disputada.
     - **Puente Norte y Puente Sur (estrechos, ~`2.2 m`, sin barandilla):** rutas rápidas para flanquear o escapar cuando vas cargado, pero un **Parry** bien tirado en el puente manda al atacante directo al `DeadZone`.
2. **Dos Recicladoras (en esquinas opuestas):**
   - **Recicladora A** en la esquina Noroeste del Muelle Oeste.
   - **Recicladora B** en la esquina Sureste del Muelle Este.
   - Esto obliga a elegir: ¿reciclas rápido en tu lado o cruzas al otro muelle donde hay menos gente vigilando?
3. **Spawns de Jugadores:**
   - `P1` y `P3` empiezan en el Muelle Oeste; `P2` y `P4` en el Muelle Este (equilibrado para `2`, `3` o `4` jugadores).
4. **Spawners de Chatarra:**
   - Chatarra pequeña (`req 0`) repartida cerca de los spawns en ambos muelles.
   - Chatarra mediana (`req 20`) en los extremos libres de cada muelle.
   - Chatarra grande (`req 40`) en el **Puente Central** y cerca del borde del canal para forzar riesgo real.
5. **Extra opcional fácil de añadir:**
   - **Zona de Jabón / Hielo** en el centro de los puentes o alrededor de la chatarra grande usando un `PhysicsMaterial` con fricción baja (`Dynamic Friction = 0.05`, `Static Friction = 0.05`) para que derrapen si entran haciendo Dash sin cuidado.

---

## 3. Recomendaciones Rápidas de Balanceo y Escena

- **Build Settings:** añade `MAIN_MENU`, `LOBBY`, `TUTORIAL`, `map_1` y `map_2` en **File > Build Settings** (con exactamente esos nombres).
- **Cámara / Split Screen (`DynamicSplitScreen`):**
  - En `map_1` y `map_2`, usa `splitDistance = 11` y `mergeDistance = 7.5` para que en puentes o esquinas se dividan las cámaras con suavidad y al juntarse en una recicladora se unifiquen.
- **Iluminación y Ambiente:**
  - `map_1`: tonos industriales cálidos (naranja/óxido/acero) como una planta de reciclaje.
  - `map_2`: tonos azules/aqua de muelle limpio (agua clara abajo, pasarelas metálicas y detalles amarillos de seguridad), contrastando visualmente con `map_1`.
