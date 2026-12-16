# Assignment 02 - Drone Gate Course

Откройте эту папку как отдельный проект в Unity **6000.3.24f1**. Затем откройте сцену `Assets/Scenes/DroneGateCourse.unity` и нажмите **Play**.

**W/S** — тангаж; **A/D** — крен; **Q/E** — рыскание; **пробел / левый Ctrl** — увеличить или уменьшить тягу; **Tab** — переключить автовыравнивание; **R** — сброс. Пролетайте ворота по порядку: жёлтым подсвечиваются следующие ворота.

Быстрая проверка в режиме игры: `Unity -batchmode -nographics -projectPath "<папка проекта>" -executeMethod DroneSmoke.Run -logFile "<файл журнала>"`.

## Учебные сцены

- `Assets/Scenes/DroneManual.unity`: тяга и ручное управление по трём осям, без автовыравнивания.
- `Assets/Scenes/DroneAutoLevel.unity`: сравнение после отпускания ввода; корпус выравнивается, разворот остаётся ручным.
- `Assets/Scenes/DroneGateCourse.unity`: зачётная трасса; по-прежнему первая сцена в списке сборки.
