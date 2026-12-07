# Guía paso a paso para montar la Escena `LOBBY` — Chaos Cleaners

Los scripts `GameSessionConfig.cs` y `LobbyManager.cs` ya están creados y conectados con `MAIN_MENU` y `MAIN`. Solo te falta crear la escena en Unity siguiendo estos pasos:

---

## 1. Crear la escena `LOBBY`
1. En Unity, ve a **File → New Scene** (elige *Basic (URP)* o *Standard*).
2. Guárdala en `Assets/Scenes/LOBBY.unity` (**Ctrl + S**).

---

## 2. Añadir la escena al Build Profile / Build Settings
1. Ve a **File → Build Settings** (o **Build Profiles** en Unity 6).
2. Arrastra las escenas en este orden exacto:
   - `0`: `Assets/Scenes/MAIN_MENU.unity`
   - `1`: `Assets/Scenes/LOBBY.unity`
   - `2`: `Assets/Scenes/MAIN.unity`
3. *(Importante)*: en la escena `MAIN_MENU`, selecciona el objeto que tenga el script `MainMenu` y comprueba en el Inspector que **`Game Scene Name`** pone **`LOBBY`** (si estaba guardado como `MAIN` en la escena, cámbialo a `LOBBY`).

---

## 3. Montar los objetos en la escena `LOBBY`
1. **Asegura un `EventSystem`**:
   - Si creas un Canvas (**GameObject → UI → Canvas**), Unity crea el `EventSystem` solo.
   - En el `Canvas`, pon el `Canvas Scaler` en **Scale With Screen Size** (`1920 x 1080`).
2. **Crear el `LobbyManager`**:
   - Crea un objeto vacío llamado `LobbyManager` y añádele el componente `LobbyManager.cs`.
   - **Opción rápida (automática)**: deja vacíos los campos de UI del Inspector y dale a **Play**. El script generará automáticamente las 4 tarjetas (`P1` a `P4`), el contador y los botones **EMPEZAR PARTIDA** y **VOLVER**.
   - **Opción personalizada**: si prefieres diseñar tus propias tarjetas y botones en el Canvas, arrástralos a `Fondos Tarjeta (4)`, `Textos Estado (4)`, `Texto Contador`, `Boton Empezar` y `Boton Volver`.
3. **(Opcional) Mostrar el QR del mando móvil en el Lobby**:
   - Crea un `RawImage` en una esquina del Canvas del Lobby y añádele `QRCodeDisplay.cs` (como viene de `MAIN_MENU`, `NetworkServer.Instance` ya estará activo).

---

## 4. Cómo se unen los jugadores en el Lobby
- **P1**: `Espacio` (teclado), `A/✕` (Gamepad 1) o móvil conectado a `P1`. *(Salir: `Q` / `B`)*
- **P2**: `Shift Derecho` (teclado), `A/✕` (Gamepad 2) o móvil conectado a `P2`. *(Salir: `Supr` / `B`)*
- **P3**: `Ctrl Derecho` (teclado), `A/✕` (Gamepad 3) o móvil conectado a `P3`. *(Salir: `U` / `B`)*
- **P4**: `Numpad 0` (teclado), `A/✕` (Gamepad 4) o móvil conectado a `P4`. *(Salir: `R` / `B`)*
- Cuando haya **al menos 2 jugadores listos**, pulsa **EMPEZAR PARTIDA** (o `Enter` / `ACTION` desde el móvil): `MAIN` se cargará activando únicamente los robots de los jugadores que se unieron, y tanto `GestorPuntos` como `DynamicSplitScreen` se adaptarán solos a 2, 3 o 4 jugadores.
