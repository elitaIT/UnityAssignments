# Имитационное моделирование — четыре проекта Unity

**Unity 6000.3.24f1.** В Unity Hub выбери **Add → Add project from disk** и добавь папку одной работы, а не корень репозитория. Открой указанную сцену и нажми Play.

| Проект | Сцена | ТЗ |
|---|---|---|
| 01-CannonTargets | `Assets/Scenes/01-CannonTargets.unity` | [Пушка и мишени](https://buildin.ai/share/e7dce1b5-1284-404a-b5ca-c8f124e2c2d2) |
| 02-DroneGateCourse | `Assets/Scenes/DroneGateCourse.unity` | [Дрон сквозь рамки](https://buildin.ai/share/1216901e-1cfb-4e29-95b9-1dd8fe6e2bc5) |
| 03-Plane | `Assets/Scenes/Kukuruznik.unity` | [Кукурузник](https://buildin.ai/share/e1edf839-bd01-4b4d-a486-48fb476abdf4) |
| 04-Kart | `Assets/KartLab.unity` | [Картинг](https://buildin.ai/share/b4df7d13-3917-4ca0-9ab9-71fb0ea3c3d6) |

Управление и нюансы каждой сцены описаны в `START_HERE.txt` и README соответствующего проекта. Кэши Unity, локальные настройки, видео и сборки не включены в репозиторий.


## Учебные сцены

- **01-CannonTargets:** `Assets/Scenes/02-Ballistics.unity` (воздух и вакуум, масса и радиус), `Assets/Scenes/Rotations.unity` (углы Эйлера и кватернионы).
- **02-DroneGateCourse:** `Assets/Scenes/DroneManual.unity`, `Assets/Scenes/DroneAutoLevel.unity` (ручной режим и стабилизация).
- **03-Plane:** `Assets/Scenes/PlaneGlideLesson.unity` (безмоторное планирование). Обе сцены используют одну визуальную модель Ан-2 и общее оформление аэродрома. В основной сцене есть помощь рысканию, а в режиме планирования есть отдельное смягчение касания.
- **04-Kart:** `Assets/KartSuspensionLesson.unity` (дополнительное демо подвески и прижима). Для зачёта запускайте `Assets/KartLab.unity` в режиме Final.

В проектах 02–04 горный периметр построен из 3D-геометрии; видимая сетка используется и для коллизий. Сведения о сторонних ассетах и лицензиях сохранены в соответствующих папках проектов.
