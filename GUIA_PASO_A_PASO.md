# 🎨 Kit Ultra-Ligero Estilo Windows 11 + Spotify Animado (Windows 10)

Todos los programas descargados en esta carpeta provienen de sus **repositorios oficiales de GitHub** (Open Source, auditados y con miles de estrellas). Tu `explorer.exe` original se mantiene intacto, **no se rompe ningún atajo** (`Win+I`, `Alt+Tab`, `Win+Shift+S`) y el consumo total es mínimo (~15 a 45 MB de RAM en total).

---

## 🚀 Paso 1: Barra de tareas flotante, cristal e iconos centrados (100% Portable — ~8 MB RAM)

No necesitas instalar nada. Tienes dos botones listos en esta misma carpeta:

1. Haz doble clic en **`Iniciar_Barra_Win11.bat`** para encender el combo:
   - **TranslucentTB**: Hace la barra transparente o acrílica (*clic en su icono junto al reloj › Desktop › Acrylic o Clear*).
   - **TaskbarX**: Centra tus iconos con animación fluida al abrir o cerrar apps. *(Para cambiar la velocidad o tipo de animación, abre `2-Barra_Tareas_Win11\TaskbarX\TaskbarX Configurator.exe`)*.
   - **RoundedTB**: Redondea los bordes de la barra para que flote como un Dock.
     - **Configuración recomendada en RoundedTB:** Pon **Margin: `3`** y **Corner Radius: `8`**, luego dale a **Apply**.
     - *Tip Pro (Modo Islas / Dynamic Mode):* En RoundedTB haz clic en **Advanced › Dynamic Mode** para que la barra se divida automáticamente en islas flotantes (iconos al centro y bandeja del reloj a la derecha).
2. Si en algún momento quieres apagar todo y volver a la barra normal de Windows 10 en 1 segundo, haz doble clic en **`Detener_Barra_Win11.bat`**.

---

## 🪟 Paso 2: Bordes redondeados tipo Windows 11 en TODAS las ventanas (~3 MB RAM)

Ubicación: `1-Bordes_Redondeados_Win11\DWMBlurGlass\Release\DWMBlurGlass.exe`

1. Abre **`DWMBlurGlass.exe`** (te pedirá permiso de Administrador porque se conecta al motor gráfico `dwm.exe` de Windows).
2. Ve a la pestaña **Symbol** y haz clic en **Download** (descarga los símbolos oficiales de Microsoft para tu versión exacta de Windows 10 para no fallar nunca).
3. En la pestaña **General / Advanced**:
   - Activa la casilla de **esquinas redondeadas (Extend border / Win11 Corner)** y elige efecto **Mica** o **Acrylic**.
   - Haz clic en **Install** (arriba) y **Save**. *(Si algún día quieres quitarlo, abres la misma ventana y presionas **Uninstall**)*.

---

## 🎵 Paso 3: Ventana / Isla Animada para Spotify (~25-30 MB RAM)

Tienes **dos opciones excelentes** descargadas en `4-Spotify_Animado\` (elige la que más te guste, o combina ambas):

### Opción A: `YASB Reborn` (`4-Spotify_Animado\YASB_StatusBar_Spotify\yasb-2.1.0-x64.msi`) — *La más personalizable y con mejores animaciones*
- Es una barra/isla superior ultra ligera (~25 MB RAM) que puedes estilizar al 100% con CSS y animaciones.
- Incluye un **widget multimedia interactivo para Spotify**: muestra la canción actual, ondas/icono animado y, al hacer clic, despliega un **menú flotante con bordes redondeados, carátula del álbum difuminada de fondo, barra de progreso y controles**.

### Opción B: `ModernFlyouts` (`4-Spotify_Animado\ModernFlyouts\ModernFlyouts_0.9.3.0.Msixbundle`) — *La más simple (Instalar y listo)*
- Haz doble clic en el archivo `.Msixbundle` para instalarlo.
- Reemplaza automáticamente el cuadro gris viejo de volumen/música de Windows 10 (arriba a la izquierda) por un **panel flotante estilo Windows 11 con efecto acrílico, bordes redondeados, animaciones suaves y carátula grande de Spotify** cada vez que subes/bajas el volumen o cambias de canción con el teclado.

---

## 📋 Paso 4 (Opcional): Menú Inicio ligero con estilo Fluent (~5 MB RAM)

Ubicación: `3-Menu_Inicio_Fluent\`

1. Ejecuta **`OpenShellSetup_4_4_198.exe`**.
   - *Consejo durante la instalación:* Desmarca *"Classic Explorer"* y *"Classic IE"* para instalar **únicamente** *"Open-Shell Menu"*.
2. Copia los archivos dentro de `3-Menu_Inicio_Fluent\Skin_Fluent_Metro\` (`Fluent-Metro.skin` y `Fluent-Metro.skin7`) a la carpeta `C:\Program Files\Open-Shell\Skins`.
3. Haz clic derecho en tu botón de Inicio › **Configuración (Settings)** › pestaña **Skin**, selecciona **Fluent-Metro** y activa transparencia/bordes modernos.
