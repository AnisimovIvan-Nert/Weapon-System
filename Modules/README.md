# Modules

Пакеты песочницы `Unity.Sandbox`. Весь код живёт только здесь, песочница подключает пакеты через `file:../../Modules/<пакет>`.

| Пакет | Назначение | Зависит от | Unity API |
|---|---|---|---|
| `com.nert.foundation` | контракт между simulation и presentation: `SubjectId`, `Revision`, события, `EventQueue`, `IEventSink`, `IEventHandler<T>` | — | нет |
| `com.nert.simulation` | однопоточная детерминированная симуляция: `World` выдаёт `SubjectId`, хранит компоненты-структуры в `ComponentStore<T>`, исполняет операции `IOperation` (правила `IRule<T>` → validate → execute → commit/rollback, ответ — `Verdict` с причиной) и шагает фиксированными тиками `Step`: сначала операции из `Schedule`, затем системы `ISystem`; отказ запланированной операции становится событием `OperationRejectedEvent`; `InputRecorder` пишет ввод из `Schedule` в двоичный `InputLog` через кодеки `IOperationCodec<T>`, `InputPlayer` воспроизводит его на свежем мире, `EventDigest` и `World.Digest()` дают отпечатки событий и состояния | foundation | нет |
| `com.nert.presentation` | модели чтения для UI: базовый аспект `IAspect` с `Subject`, `Version` и `On`, расширение `Observe` для любого аспекта, базовый класс модели `Model` с `Set` и `Compose`; `ModelRegistry` держит одну модель на субъект и выдаёт её под нужным аспектом через `Model.Handle<TAspect>` со счётчиком ссылок; составная модель держит `Model.Handle` дочерних и собирает состояние в `Compose` | foundation | нет |
| `com.nert.weapons` | домен оружия: магазины, модули и инвентарь — отдельные субъекты; компоненты `Magazine`, `Mod`, `ReloadSpeed`, `Suppressor`, `Inventory`, `StoredIn`, `AttachedTo`, `Firearm`, `InsertedMagazine`, `AmmoSource`, `WeaponStats`, `Reloading`; операции выстрела, хранения предметов, вставки и извлечения магазина, установки и снятия модулей, перезарядки; `ReloadSystem`, описания `FirearmDefinition` / `MagazineDefinition` / `ModDefinition` с ключом `ContentId`, каталог `WeaponCatalog`, стартовый набор `LoadoutDefinition` и `Firearms.SpawnLoadout`, причины отказа `WeaponRefusal`, правило `ReloadLock`, фасад `Firearms` с `IWeaponReader`, события, кодеки ввода `WeaponInputCodecs`; аспекты `IAmmoAspect`, `IStatsAspect`, `IModsAspect`, `IModAspect`, `IInventoryAspect`; модели `MagazineModel`, `ModModel`, составные `WeaponModel` и `InventoryModel` за интерфейсами `IMagazineModel`, `IModModel`, `IWeaponModel`, `IInventoryModel` | simulation, presentation | нет |
| `com.nert.unity` | мост с Unity: `SimulationHost` владеет миром, очередью и реестром, в `Update` накапливает время и вызывает `World.Step` с фиксированным шагом, в `LateUpdate` вызывает `ModelRegistry.Update`, `Restart` пересоздаёт все три, хуки `OnBeforeStep` / `OnStepped` окружают шаг; `AspectWindow<TAspect>` берёт `Model.Handle` на аспект при подключении к панели и освобождает при отключении | simulation, presentation | да |
| `com.nert.weapons.authoring` | ассеты содержимого: `FirearmAsset`, `MagazineAsset`, `ModAsset` с ключом и отображаемым именем, `LoadoutAsset` собирает из них `WeaponCatalog` и `LoadoutDefinition` | weapons | да |
| `com.nert.weapons.sandbox` | только для песочницы: сцена `Examples/WeaponSandbox.unity` со стартовым набором из ассетов `Examples/Content`, окнами HUD, инвентаря, журнала эффектов, модулей и характеристик; запись и воспроизведение сессии кнопками Record / Stop / Replay | weapons, weapons.authoring, unity | да |

## Правила

- Пакеты без Unity API собираются с `noEngineReferences: true`.
- `simulation` и `presentation` не знают друг о друге: их связывают только события из `foundation`.
- Пространство имён объявляется на уровне файла: `namespace Nert.Foundation;`, а не блоком `{ }`.
- Класс, не предназначенный для наследования, объявляется `sealed`, включая тестовые классы. Базовые классы объявляются `abstract`.
- Если базовый тип и интерфейсы не помещаются в строку объявления, каждый пишется на своей строке с отступом, `:` и `,` стоят в начале строки:
  ```csharp
  public sealed class MagazineModel(SubjectId magazine, MagazineSnapshot initial)
      : Model(magazine)
      , IMagazineModel
      , IEventHandler<RoundsChangedEvent>
  ```
- Член с телом-выражением, который не помещается в строку, переносит `=>` в начало следующей строки:
  ```csharp
  public void Handle(Revision revision, in RoundsChangedEvent @event)
      => Set(ref _ammo, _ammo with { Rounds = @event.Rounds });
  ```
- Конструктор пишется как primary constructor, если ему не нужен другой уровень доступа, чем у типа, и тело кроме присваиваний.
- Результат вызова метода сначала сохраняется в переменную, а не передаётся аргументом в другой вызов или конструктор: `var model = Create(type, subject); var entry = new Entry(model);`.
- Код пакета раскладывается по папкам фич, а аспекты, модели и снимки для UI лежат отдельно в `Presentation/Aspects/`, `Presentation/Models/` и `Presentation/Snapshots/`. В `com.nert.weapons`: `Content/`, `Firearm/`, `Magazines/`, `Inventory/`, `Mods/`, `Rules/`, `Input/`, `Presentation/`; фасад `Firearms` и `IWeaponReader` — в корне `Runtime/`. Внутри фичи операции лежат в `Operations/`, события — в `Events/`, а компоненты, системы и правила — в корне фичи. Папки служат только навигацией: пространство имён у всего пакета одно (`Nert.Weapons`).
- Вложенный тип выносится в отдельный файл частичного класса `Внешний.Вложенный.cs`: `EventQueue.Entry.cs`, `Model.Watcher.cs`.
- События называются в прошедшем времени с суффиксом `Event`, объявляются как `readonly record struct` и реализуют `ISubjectEvent`: `SubjectCreatedEvent`, `ShotFiredEvent`.
- Состояние симуляции меняется только внутри операции. `World.Execute` проверяет `Validate`, затем выполняет `Execute`; отказ или исключение откатывают компоненты, субъектов и события до точного прежнего состояния. Читают компоненты через `Read`, меняют через `Write`, `Add`, `Remove`.
- Проверка операции возвращает `Verdict(Target, Reason)`: 0 — принято, положительные причины объявляет домен (`WeaponRefusal`), отрицательные зарезервированы симуляцией (`ExecutionFailed`). Правило `IRule<T>` описывает состояние действующего, которое запрещает много действий (перезарядка), и проверяется до `Validate`; `Validate` проверяет предусловия самой операции. Отказ ввода из `Schedule` превращается в событие, отказ прямого `Execute` возвращается вызывающему без события.
- Ввод не меняет мир сразу: он ставит операцию в `World.Schedule`, и она исполняется в начале следующего тика. Длительности хранятся в тиках, а не в секундах: один и тот же ввод по тикам даёт одни и те же события.
- Вводом считается только `Schedule`, вызванный вне шага; операции, которые системы планируют во время `Step`, выводятся из ввода и не записываются. Начальная настройка мира не входит в запись: воспроизведение повторяет её тем же кодом. Каждая операция ввода регистрирует кодек с постоянным id; формат записи меняется только с повышением `InputLog.FormatVersion`.
- `World.Digest()` и `EventDigest` сравнивают прогоны одной сборки: хэш компонента берётся из `GetHashCode` структуры, поэтому отпечатки не переносятся между версиями кода и платформами.
- Связь между субъектами хранится на одной стороне: `StoredIn` и `AttachedTo` у предмета, `InsertedMagazine` у оружия. Данные субъекта меняются только событиями, адресованными ему: патроны магазина — `RoundsChangedEvent`, слоты инвентаря — `ItemStoredEvent` / `ItemTakenEvent`, магазин в оружии — `MagazineInsertedEvent` / `MagazineEjectedEvent`, модули и характеристики оружия — `ModAttachedEvent` / `ModDetachedEvent` / `StatsChangedEvent`.
- Содержимое описывается данными, а не кодом: ассет запекается в описание-структуру, и spawn-операция копирует его в компоненты, поэтому симуляция не знает ни каталога, ни ассетов. Предмет опознаётся по `ContentId` — стабильному хэшу строкового ключа (`nert.mod.suppressor`); ключ не меняют после появления записей, отображаемое имя живёт только в каталоге. Длительности в описаниях хранятся в целых миллисекундах и переводятся в тики через `World.MillisecondsToTicks`.
- Производные характеристики, от которых зависит игра, считает и хранит симуляция (`WeaponStats`), а модели их только отражают. Составная модель поверх другой составной может отставать на кадр: `Compose` идёт в порядке создания моделей.
- Составная операция вызывает вложенные через `World.Execute` в одной транзакции: отказ вложенной после проверки откатывает всю внешнюю.
- Составная модель при смене связи сначала берёт новый `Model.Handle`, затем освобождает старый; дочерняя модель, созданная посреди кадра, читает живое состояние и пропускает события этого кадра. Смена магазина выделяет память на хэндл и модель — это дискретное событие, а не установившийся режим.
- Аспект — интерфейс-наследник `IAspect` с одним снимком или срезом данных: `IAmmoAspect.Ammo`, `IStatsAspect.Stats`. Интерфейс модели наследует аспекты своего субъекта (`IWeaponModel : IAmmoAspect, IStatsAspect, IModsAspect`), класс модели реализует интерфейс модели и наследует `Model`. Один аспект могут реализовать модели разных субъектов: `IAmmoAspect` есть у оружия и у магазина.
- На субъект приходится одна модель. `ModelRegistry.Register(accepts, create)` выбирает фабрику по субъекту в порядке регистрации, `Acquire<TAspect>` отдаёт ту же модель под запрошенным аспектом и бросает исключение, если модель его не реализует. Окна и составные модели берут `Model.Handle` на аспект, а не на класс модели, и подписываются через `Observe(aspect => aspect.Ammo.Rounds, ...)`.
- Модель меняет своё состояние через `Set(ref field, value)`: равное значение не считается изменением, иначе растёт `Version` и в конце кадра срабатывают `Observe`.
- Модель получает начальное состояние в фабрике `ModelRegistry.Register` и пропускает события с ревизией не новее той, при которой создана. За кадр `ModelRegistry.Update` применяет события ко всем моделям, затем уведомляет `Observe`, затем доставляет `On` в порядке событий.
- В установившемся режиме код не выделяет управляемую память: буферы переиспользуются, данные хранятся в структурах. Горячие пути закрепляются тестами на ноль аллокаций (`GC.GetAllocatedBytesForCurrentThread`).
- В `package.json` зависимости указываются по версии; каждый пакет должен быть перечислен в манифесте песочницы через `file:`, иначе зависимость не разрешится.
- Тесты лежат в `Tests/` каждого пакета и включаются через `testables` в манифесте песочницы.
- Примеры не используют `Samples~`: они остаются в `com.nert.weapons.sandbox` и открываются из пакета напрямую.
