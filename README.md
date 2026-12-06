# unity-modular-arm-digital-twin

Simulador de un brazo robótico en Unity que funciona tanto en **WebGL** (desde el navegador, con ratón, teclado o mando Xbox) como en **Android con Realidad Aumentada (AR Foundation / ARCore)**.

**Demo en vivo (WebGL):** [https://modular-arm-webgl.fedegarbar.workers.dev](https://modular-arm-webgl.fedegarbar.workers.dev)

Lo he creado como proyecto práctico de desarrollo XR para probar cómo se comporta una misma simulación en escritorio/navegador y en móvil AR, manteniendo la misma experiencia y controles.

## ¿Qué puedes hacer en la simulación?

- **Mover el brazo y la pinza a tu gusto:** gira la base, mueve el hombro y el codo, rota la pinza y abre o cierra los dedos. Cada eje puede comportarse con topes o girar de forma continua.
- **Usar teclado, mando Xbox y botones en pantalla a la vez:** no tienes que configurar nada ni andar cambiando de modo; todo viene listo con el New Input System y puedes combinar los controles como prefieras.
- **Agarrar y llevar la pieza a su sitio:** acerca los dedos a la pieza hasta tocarla con ambos, ciérrala superando el umbral de agarre, llévala hasta la zona objetivo y suéltala ahí. Cuando aciertas, la pieza vuelve sola a su posición inicial tras una breve pausa para que puedas repetirlo.
- **Ver la grúa desde distintos ángulos:** en el lado derecho tienes un panel con tres vistas de cámara para vigilar el agarre, el movimiento o la zona de entrega.

<p align="center">
  <img src="Media/ARFoundationDigitalTwin.jpg" alt="Captura del brazo robótico en Android AR" width="400">
</p>

## Controles (listos para usar)

Los controles ya vienen configurados y funcionan de forma simultánea desde el primer momento:

| Movimiento / Acción | Teclado | Mando Xbox | En pantalla |
| :--- | :--- | :--- | :--- |
| Girar base | `A` / `D` | Stick izquierdo (horizontal) | Base (`-` / `+`) |
| Mover hombro | `S` / `W` | Stick izquierdo (vertical) | Shoulder (`-` / `+`) |
| Mover codo | `Q` / `E` | Stick derecho (vertical) | Elbow (`-` / `+`) |
| Girar pinza | `Z` / `X` | Stick derecho (horizontal) | Gripper (`-` / `+`) |
| Abrir / cerrar dedos | `C` / `V` | Gatillos `LT` / `RT` | Fingers (`-` / `+`) |
| Soltar pieza | `Space` | Botón `X` | Botón **Release** |
| Reiniciar | `R` | Botón `Start` | Botón **Reset** |

Nota sobre el mando Xbox en WebGL: el soporte de mando Xbox está pensado para compilaciones de PC y el Editor de Unity configurado con el New Input System. En WebGL puede presentar limitaciones o no responder de forma fiable debido a restricciones de permisos, seguridad del navegador y compatibilidad del API de mandos en la web.

## Android AR (APK y demo)

- **APK para Android:** [Descargar APK](Releases/ARFoundationDigitalTwin.apk). Requiere un dispositivo Android compatible con **ARCore** y permisos de cámara.
  
<p align="center">
<img src="Media/ARFoundationDigitalTwin.gif" alt="Demo del brazo robótico en Android AR" width="300">
</p>

## Pensado para WebGL y Android AR

- **En WebGL:** ideal para probarlo rápido en el navegador con ratón, teclado o mando.
- **En Android AR:** la interfaz se puede escalar para que los botones sean cómodos de pulsar y las vistas secundarias están pensadas para no cargar de más el rendimiento en móvil.

## Credits & Attribution

- **3D Models:** Created by [Tim Sinitsyn](https://www.cgtrader.com/designers/tim-sinitsyn) and [Sergey Anzurov](https://www.cgtrader.com/designers/sergeyanzurov011) on CGTrader.
