# Assignment 02 - Drone Gate Course

Open this folder as its own project in Unity 6000.3.24f1. Open Assets/Scenes/DroneGateCourse.unity and press Play.

W/S pitch; A/D roll; Q/E yaw; Space/Left Ctrl thrust; Tab auto-level; R reset. Fly forward through the yellow gates in order.

Original course brief: https://buildin.ai/share/1216901e-1cfb-4e29-95b9-1dd8fe6e2bc5

Play Mode smoke: Unity -batchmode -nographics -projectPath <this project> -executeMethod DroneSmoke.Run -logFile <log>

## Учебные сцены

- `Assets/Scenes/DroneManual.unity`: тяга и ручное управление по трём осям, без автовыравнивания.
- `Assets/Scenes/DroneAutoLevel.unity`: сравнение после отпускания ввода; корпус выравнивается, разворот остаётся ручным.
- `Assets/Scenes/DroneGateCourse.unity`: зачётная трасса; по-прежнему первая сцена в списке сборки.
