# Guía de Materiales desde Cero (Estilo Gang Beasts / Stumble Guys) — Chaos Cleaners

Esta guía explica cómo crear y ajustar los materiales en Unity (URP / Built-in) para lograr el acabado **cartoon *chunky* / plastilina-industrial** en tus modelos (`Recicladora_Stumble.obj`, `Chatarra_Bloque.obj` y futuros props).

---

## 1. Preparar las texturas importadas

Cuando Unity importe las texturas en `Assets/Models/Textures/`:

1. **`Chatarra_Albedo.png`** (Textura de color):
   - Selecciona la imagen en Unity.
   - `Texture Type`: **Default**
   - `sRGB (Color Texture)`: **Activado**
   - `Wrap Mode`: **Repeat**
   - Pulsa **Apply**.

2. **`Chatarra_Normal.png`** (Mapa de relieve/abolladuras):
   - Selecciona la imagen en Unity.
   - `Texture Type`: **Normal map** *(muy importante para que la luz reaccione bien a los remaches y placas)*.
   - Pulsa **Apply**.

---

## 2. Crear el Material del Bloque de Chatarra desde cero

1. En la ventana **Project**, haz clic derecho en `Assets/Materials` (o créala) → **Create → Material**.
2. Llámalo `M_Chatarra_Bloque`.
3. Configura el **Shader**:
   - Si usas **URP**: `Universal Render Pipeline/Lit` (o `Simple Lit` si quieres aún menos brillo realista y un look más plano tipo Stumble Guys).
   - Si usas **Built-in**: `Standard`.
4. En **Surface Inputs**:
   - **Base Map / Albedo**: arrastra `Chatarra_Albedo.png` y deja el color multiplicador en **Blanco (`#FFFFFF`)**.
   - **Normal Map**: arrastra `Chatarra_Normal.png` y ajusta la intensidad entre `0.8` y `1.2` para que se noten los bordes y remaches sin verse ruidoso.
   - **Metallic**: `0.25` *(bajo para que no parezca espejo oscuro realista, sino metal pintado de juguete)*.
   - **Smoothness**: `0.42` *(brillo suave tipo plástico/goma de Gang Beasts)*.

---

## 3. Crear los Materiales de Colores Sólidos (Recicladora, Flejes y Props)

Para el estilo *Stumble Guys / Friend Slop*, el secreto es usar **colores muy saturados, poco metálicos y con Smoothness media**:

| Material | Color Hex | Metallic | Smoothness | Uso |
| :--- | :--- | :--- | :--- | :--- |
| `M_NaranjaChunky` | `#FF7A19` | `0.05` | `0.50` | Cuerpo de la recicladora |
| `M_AmarilloPeligro` | `#FFD426` | `0.05` | `0.55` | Rampa, bolardos y detalles |
| `M_FlejeAcero` | `#3D4757` | `0.35` | `0.45` | Cintas de acero y rodillos |
| `M_VerdeReciclaje` | `#38E65C` | `0.05` | `0.55` | Aro y tuberías de reciclaje |
| `M_CianNeon` | `#26E6FF` | `0.00` | `0.70` | Baliza (puedes activar **Emission** con HDR suave) |

### Cómo aplicarlos a un modelo `.obj` importado
- Opción rápida: selecciona el `.obj` en Project → pestaña **Materials** → **Location: Use External Materials (Legacy)** o pulsa **Extract Materials...** para sacar los `.mat` editables a tu carpeta `Assets/Materials` y ajustarlos ahí directamente.

---

## 4. Cómo montar el Prefab de Chatarra Robada

1. Arrastra `Assets/Models/Chatarra_Bloque.obj` a la escena.
2. Asígnale `M_Chatarra_Bloque`, `M_FlejeAcero` y un toque naranja (`M_NaranjaChunky`).
3. Añade al objeto padre:
   - `BoxCollider` (tamaño `1, 1, 1`, `Is Trigger = false` para que rebote en el suelo).
   - `SphereCollider` adicional con **`Is Trigger = true`** y radio `0.75` (para que el `Player_TrashCollector` lo recoja fácil al pasar cerca).
   - `Rigidbody` (Mass `1`, `Collision Detection: Continuous`).
   - Script `Trash.cs`.
4. Arrastra ese objeto a tu carpeta de Prefabs para crear `Chatarra_Bloque.prefab`, bórralo de la escena y arrastra el prefab al campo **`Prefab Chatarra Suelta`** de cada jugador (`Player_TrashCollector`).
   - El script lo escalará automáticamente según la cantidad de puntos robados (`0.45x` hasta `1.35x`).
