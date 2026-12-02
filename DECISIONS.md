# Решения

- Сцены собираются editor-скриптами (`Assets/PracticeXX_*/Editor/*SceneBuilder.cs`) в batchmode: MCP Unity в сессии недоступен, ручная правка YAML сцен ненадёжна. Сборщики оставлены в проекте, чтобы сцену можно было пересобрать (меню Tools → Simulation Course).
- Код курса взят в итоговом виде из практик Buildin и дек (namespace `SimulationCourse`). Старые учебные файлы в `Assets/Sripts` и `Assets/test.unity` не тронуты: они в глобальном namespace и не конфликтуют.
- Дрон: варианта в проекте нет → базовый вариант условия №2 (DroneLift + DroneManualAttitude + DroneAutoLevel, без моторов/микшера). DroneLift — версия v2 из деки занятия 4 (компенсация наклона), DroneTelemetry и DroneFollowCamera — из той же деки.
- Камеры самолёта и картинга — тот же `DroneFollowCamera` из курса (у него обычное поле Transform target), своего скрипта камеры не пишем.
- `HudDrawer` лежит в Practice03_Plane и используется также телеметрией картинга; `GateCourse` лежит в Practice02_Drone и нужен для компиляции `PlaneHud`/`KartTelemetry` (поле `_course` оставлено пустым).
- Пушка: земля увеличена до (30,1,30) (300 м), угол дула 20° — чтобы линия заканчивалась на земле, а траектория проходила через зону мишеней (40 м, ~8 м высоты).
- Проверка Play Mode — PlayMode-тестами (`Assets/Tests/PlayMode`), ввод симулируется виртуальной клавиатурой Input System. Тесты — только проверка, в решение не входят.
