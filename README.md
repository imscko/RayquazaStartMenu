# RayquazaStartMenu — Kit Ultra-Ligero Estilo Windows 11 + Tema Rayquaza

![Windows](https://img.shields.io/badge/OS-Windows%2010%20%7C%2011%20(64--bit)-0078D6?logo=windows)
![Version](https://img.shields.io/badge/Version-1.1.0-2ea44f)
![License](https://img.shields.io/badge/License-MIT-blue)
![Status](https://img.shields.io/badge/Portable-Yes-orange)

Suite portable y ultra-ligera para transformar la barra de tareas, el menú Inicio y los cursores de Windows 10 en una experiencia moderna estilo **Windows 11 + Rayquaza**, manteniendo `explorer.exe` intacto y sin romper ningún atajo del sistema (`Win+I`, `Alt+Tab`, `Win+Shift+S`).

---

## 🎯 ¿Qué problemas soluciona?

- **Personalización sin romper Windows:** Transforma la barra de tareas y el menú Inicio de Windows 10 al estilo Windows 11 sin modificar `explorer.exe` ni perder atajos nativos (`Win+I`, `Alt+Tab`, `Win+Shift+S`).
- **Bajo consumo de recursos:** Reemplaza alternativas pesadas manteniendo el consumo en ~15 a 45 MB de RAM.
- **Recuperación automática ante fallos de `explorer.exe`:** Corrige el error clásico de TaskbarX en Windows 10 donde, si el Explorador se reinicia, la barra vuelve a verse negra y con iconos a la izquierda (`TaskbarXWatchdog` la restaura solo).

---

## ✨ Características Principales

- **`RayquazaStartMenu.exe`**: Menú de Inicio nativo personalizado con temática Rayquaza y bajo consumo de memoria.
- **`TaskbarX.exe` + `TaskbarX Configurator.exe`**: Centrado animado de los iconos de la barra de tareas.
- **`GenRayquazaCursors.exe`**: Generador e instalador de cursores personalizados Rayquaza.
- **Scripts de control rápido**:
  - `Iniciar_Barra_Win11.bat` — Inicia toda la suite con un clic.
  - `Detener_Barra_Win11.bat` — Detiene todo y restaura la barra original en 1 segundo.
  - `AutoInicio_Silencioso.vbs` — Ejecución silenciosa al iniciar Windows.
- **Paquete portable listo para usar**: `BarraWin11_Rayquaza_Portable.zip` (descárgable desde [Releases](../../releases)).

---

## 📋 Requisitos del Sistema

| Componente | Requisito |
| :--- | :--- |
| **Sistema Operativo** | Windows 10 / Windows 11 (x64) |
| **Runtime** | **.NET Framework 4.7.2 o superior** (incluido en Windows 10/11 actualizado) |
| **Visual C++ Redistributable** | No requerido para los binarios incluidos |
| **Memoria RAM** | ~15 a 45 MB en total |
| **Permisos** | Usuario estándar (Administrador solo opcional para DWMBlurGlass / inicio global) |

---

## 🚀 Instalación y Uso

1. Descarga **`BarraWin11_Rayquaza_Portable.zip`** desde la sección de [Releases](../../releases).
2. Extrae la carpeta en cualquier ubicación (ej. `C:\Tools\RayquazaStartMenu`).
3. Ejecuta **`Iniciar_Barra_Win11.bat`** para activar la barra y el menú personalizado.
4. *(Opcional)* Configura animaciones con `TaskbarX Configurator.exe`.
5. Para volver al aspecto original en cualquier momento, ejecuta **`Detener_Barra_Win11.bat`**.

---

## 🗂️ Control de Versiones (Changelog)

### `v1.1.0` (2026-12-28)
- **Corrección automática de barra de tareas:** Se solucionó un fallo de Windows 10 en el que, si el Explorador de Windows (`explorer.exe`) se reiniciaba o cerraba, la barra perdía su estilo y volvía a verse negra con los iconos a la izquierda.
- **Vigilancia inteligente (`TaskbarXWatchdog`):** `RayquazaStartMenu.exe` ahora supervisa la barra cada 3 segundos y la restaura automáticamente en caso de reinicio o cierre inesperado, sin que el usuario tenga que hacer nada.
- **Paquete portable actualizado:** `BarraWin11_Rayquaza_Portable.zip` ya incluye esta mejora lista para usar en cualquier PC.

### `v1.0.0` (2026-12-28)
- Lanzamiento inicial con `RayquazaStartMenu.exe`, `GenRayquazaCursors.exe` y `TaskbarX`.
- Paquete portable `BarraWin11_Rayquaza_Portable.zip`.
- Scripts de inicio, detención y autoinicio silencioso.

---

## 💖 Apoya el Proyecto / Donaciones

Si este proyecto te ayudó a personalizar tu PC o te pareció una idea innovadora, puedes apoyar su desarrollo continuo con una donación:

- [![Donar con PayPal](https://img.shields.io/badge/PayPal-Donar%20con%20PayPal-00457C?logo=paypal&logoColor=white)](https://www.paypal.com/donate/?hosted_button_id=EJV2WGUVFABBU)
- 💳 **Enlace directo de PayPal**: [Apoyar con una donación](https://www.paypal.com/donate/?hosted_button_id=EJV2WGUVFABBU)
- ⭐ **GitHub**: ¡Deja una estrella en el repositorio para ayudar a que más personas lo descubran!

---

## 👤 Autor

Desarrollado por **imscko** — [@imscko](https://github.com/imscko)
